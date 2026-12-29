namespace InauguralSwim;

/// <summary>
/// Points each call of the entry of a method or a local function with a body per kind of its spans, as
/// <see cref="SpanEntry"/> gives, at the body of the kinds of its arguments, when the array of each span it tests is a
/// string or an array of chars and the entry tests no field. Then it drops each body that no call reaches, and each entry
/// that calls of the run reached before and no call reaches now, except the entry of a method that a caller outside the run
/// may call with either kind. An entry that no call of the run reaches is written, as the method was. It runs after
/// <see cref="FeatureCalls"/> and before every other pass, in every target.
/// </summary>
internal sealed class SpanBodies : Pass
{
	public override string Name => "span-bodies";

	public override bool Selects(Profile profile) => true;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var entries = new Dictionary<(string Unit, string Type, string Method), List<(IReadOnlyList<string>? Signature, SpanEntry Entry)>>();
		foreach (var unit in units)
		{
			foreach (var declaration in unit.Classes)
			{
				foreach (var method in declaration.Methods.Where(method => method.SpanEntry is { ReadsFields: false }))
				{
					var key = (unit.Unit, declaration.Identifier, method.Identifier);
					if (!entries.TryGetValue(key, out var overloads))
						entries[key] = overloads = [];
					overloads.Add((method.Signature, method.SpanEntry!));
				}
			}
		}

		var called = new Reached();
		foreach (var unit in units)
			called.Rewrite(unit);
		var pointer = new Pointer(entries);
		return Prune([.. units.Select(pointer.Rewrite)], called);
	}

	/// <summary>Whether the array of a span is a string, an array of chars, or of a kind known only when the program runs.</summary>
	private static bool? IsText(Expr array) => array.Type.Kind switch
	{
		Kind.String => true,
		Kind.Array when array.Type.Element == Kind.Char => false,
		_ => null,
	};

	/// <summary>The body of an entry for the kinds of a call's arguments, or null when one of them is known only when the program runs.</summary>
	private static string? BodyOf(SpanEntry entry, IReadOnlyList<Expr> arguments)
	{
		var texts = new List<bool>();
		foreach (var index in entry.Parameters)
		{
			if (index >= arguments.Count || IsText(arguments[index]) is not { } text)
				return null;
			texts.Add(text);
		}

		return entry.BodyName(texts);
	}

	private sealed class Pointer(Dictionary<(string Unit, string Type, string Method), List<(IReadOnlyList<string>? Signature, SpanEntry Entry)>> entries) : Rewriter
	{
		private readonly Dictionary<string, SpanEntry> _local = new(StringComparer.Ordinal);

		public override MethodDecl Rewrite(MethodDecl declaration)
		{
			Collect(declaration.Body);
			return base.Rewrite(declaration);
		}

		public override ConstructorDecl Rewrite(ConstructorDecl declaration)
		{
			Collect(declaration.Body);
			return base.Rewrite(declaration);
		}

		private void Collect(IReadOnlyList<Stmt> body)
		{
			_local.Clear();
			var found = new LocalFunctions();
			found.Walk(body);
			foreach (var function in found.Found.Where(function => function.SpanEntry is not null))
				_local[function.Identifier] = function.SpanEntry!;
		}

		public override Expr Rewrite(Call node)
		{
			var call = (Call)base.Rewrite(node);
			if (!entries.TryGetValue((call.Owner.Unit, call.Owner.Name, call.Method), out var overloads))
				return call;
			var matched = overloads.Where(overload => call.Signature is null || overload.Signature is null || overload.Signature.SequenceEqual(call.Signature)).ToList();
			return matched is [var (_, entry)] && BodyOf(entry, call.Arguments) is { } body ? call with { Method = body } : call;
		}

		public override Expr Rewrite(LocalCall node)
		{
			var call = (LocalCall)base.Rewrite(node);
			return _local.TryGetValue(call.Function, out var entry) && BodyOf(entry, call.Arguments) is { } body ? call with { Function = body } : call;
		}
	}

	/// <summary>The local functions of a body, at any depth.</summary>
	private sealed class LocalFunctions : Rewriter
	{
		public List<LocalFunction> Found { get; } = [];

		public void Walk(IEnumerable<Stmt> statements) => Statements(statements);

		public override Stmt Rewrite(LocalFunction node)
		{
			Found.Add(node);
			return base.Rewrite(node);
		}
	}

	private static bool Prunable(MethodDecl method, (string Unit, string Type) owner, Reached called) =>
		method.IsSpanBody || (method.SpanEntry is { IsPublished: false } && called.Reaches(owner.Unit, owner.Type, method));

	private static bool Prunable(LocalFunction function) => function.IsSpanBody || function.SpanEntry is not null;

	/// <summary>The units without the bodies and entries that no call reaches, from a method that is neither or from one that a call reaches.</summary>
	private static List<LoweredUnit> Prune(List<LoweredUnit> units, Reached called)
	{
		var reached = new Reached();
		var held = units.SelectMany(unit => unit.Classes.SelectMany(declaration => declaration.Methods.Where(method => Prunable(method, (unit.Unit, declaration.Identifier), called))
			.Select(method => (Owner: (unit.Unit, declaration.Identifier), Method: method)))).ToList();
		foreach (var unit in units)
		{
			reached.Rewrite(unit with
			{
				Classes = [.. unit.Classes.Select(declaration => declaration with { Methods = [.. declaration.Methods.Where(method => !Prunable(method, (unit.Unit, declaration.Identifier), called))] })],
			});
		}

		var read = new HashSet<int>();
		for (var grew = true; grew;)
		{
			grew = false;
			for (var i = 0; i < held.Count; i++)
			{
				if (!reached.Reaches(held[i].Owner.Item1, held[i].Owner.Item2, held[i].Method) || !read.Add(i))
					continue;
				reached.Rewrite(held[i].Method);
				grew = true;
			}
		}

		var locals = new LocalPruner();
		return [.. units.Select(unit => locals.Rewrite(unit with
		{
			Classes = [.. unit.Classes.Select(declaration => declaration with
			{
				Methods = [.. declaration.Methods.Where(method => !Prunable(method, (unit.Unit, declaration.Identifier), called) || reached.Reaches(unit.Unit, declaration.Identifier, method))],
			})],
		}))];
	}

	/// <summary>
	/// The methods that the trees it rewrites call or name, by unit, type, name and signature, which tells overloads apart.
	/// A call without a signature reaches every overload of its name.
	/// </summary>
	private sealed class Reached : Rewriter
	{
		private readonly HashSet<(string Unit, string Type, string Method)> _named = [];
		private readonly HashSet<(string Unit, string Type, string Method, string Signature)> _signed = [];

		public bool Reaches(string unit, string type, MethodDecl method) =>
			_named.Contains((unit, type, method.Identifier)) || _signed.Contains((unit, type, method.Identifier, SignatureKey(method.Signature)));

		private void Add(TypeReference owner, string method, IReadOnlyList<string>? signature)
		{
			if (signature is null)
				_named.Add((owner.Unit, owner.Name, method));
			else
				_signed.Add((owner.Unit, owner.Name, method, SignatureKey(signature)));
		}

		private static string SignatureKey(IReadOnlyList<string>? signature) => string.Join(",", signature ?? []);

		public override Expr Rewrite(Call node)
		{
			Add(node.Owner, node.Method, node.Signature);
			return base.Rewrite(node);
		}

		public override Expr Rewrite(MethodReference node)
		{
			Add(node.Owner, node.Method, node.Signature);
			return base.Rewrite(node);
		}
	}

	/// <summary>Drops from each body the local functions of <see cref="Prunable(LocalFunction)"/> that no call of the body reaches.</summary>
	private sealed class LocalPruner : Rewriter
	{
		public override MethodDecl Rewrite(MethodDecl declaration) => base.Rewrite(declaration with { Body = Pruned(declaration.Body) });

		public override ConstructorDecl Rewrite(ConstructorDecl declaration) => base.Rewrite(declaration with { Body = Pruned(declaration.Body) });

		private static List<Stmt> Pruned(IReadOnlyList<Stmt> body)
		{
			var calls = new LocalCalls();
			calls.Walk(body);
			return calls.Unreached.Count == 0 ? [.. body] : new Dropper(calls.Unreached).Walk(body);
		}
	}

	/// <summary>
	/// The local functions of <see cref="Prunable(LocalFunction)"/> of a body that no call of it reaches. A call reaches
	/// the function of its name in the blocks around it, because a local function inside another that has a body per kind is
	/// written once in each of those bodies.
	/// </summary>
	private sealed class LocalCalls : Rewriter
	{
		private readonly Dictionary<LocalFunction, Scope> _held = new(ReferenceEqualityComparer.Instance);
		private readonly Queue<(LocalFunction Function, Scope Scope)> _reached = [];
		private Scope? _scope;

		public ICollection<LocalFunction> Unreached => _held.Keys;

		public void Walk(IEnumerable<Stmt> statements)
		{
			Statements(statements);
			while (_reached.TryDequeue(out var next))
			{
				_scope = next.Scope;
				base.Rewrite(next.Function);
			}
		}

		protected override List<Stmt> Statements(IEnumerable<Stmt> statements)
		{
			var outer = _scope;
			var functions = statements.OfType<LocalFunction>().Where(Prunable).ToList();
			if (functions.Count > 0)
				_scope = new Scope(outer, functions);
			foreach (var function in functions)
				_held.Add(function, _scope!);
			var rewritten = base.Statements(statements);
			_scope = outer;
			return rewritten;
		}

		public override Expr Rewrite(LocalCall node)
		{
			for (var scope = _scope; scope is not null; scope = scope.Outer)
			{
				if (scope.Functions.Find(function => function.Identifier == node.Function) is not { } function)
					continue;
				if (_held.Remove(function))
					_reached.Enqueue((function, scope));
				break;
			}

			return base.Rewrite(node);
		}

		public override Stmt Rewrite(LocalFunction node) => Prunable(node) ? node : base.Rewrite(node);

		private sealed record Scope(Scope? Outer, List<LocalFunction> Functions);
	}

	private sealed class Dropper(IEnumerable<LocalFunction> dropped) : Rewriter
	{
		private readonly HashSet<LocalFunction> _dropped = new(dropped, ReferenceEqualityComparer.Instance);

		public List<Stmt> Walk(IEnumerable<Stmt> statements) => Statements(statements);

		protected override List<Stmt> Statements(IEnumerable<Stmt> statements) =>
			base.Statements(statements.Where(statement => statement is not LocalFunction function || !_dropped.Contains(function)));
	}
}
