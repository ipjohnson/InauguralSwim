namespace InauguralSwim;

/// <summary>
/// Gives a local a name of its own, <c>style_2</c>, where the output would declare it twice. <see cref="Lowerer"/>
/// declares the local of a pattern and of <c>out var</c> before its statement, so it is in scope to the end of the block
/// and C#'s ends with the statement. No target declares two locals of one name in one block. A target without
/// <see cref="Profile.Shadowing"/>, as Java, also declares none, a lambda's parameter included, that has the name of a
/// local or a parameter in scope around it. <paramref name="shadowing"/> is that capability of the targets it is for. It
/// runs before <see cref="HoldCapturedLocals"/> and <see cref="LocalFunctionsAsMethods"/>, which pass a captured local on by
/// its name.
/// </summary>
internal sealed class NameLocals(bool shadowing) : Pass
{
	public override string Name => "name-locals";

	public override bool Selects(Profile profile) => profile.Shadowing == shadowing;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var namer = new Namer(shadowing);
		return [.. units.Select(namer.Rewrite)];
	}

	/// <summary>The locals a block, a lambda or a member declares, by their names before the pass.</summary>
	private sealed class Scope(Scope? outer)
	{
		private readonly Dictionary<string, string> _names = new(StringComparer.Ordinal);
		private readonly HashSet<string> _declared = new(StringComparer.Ordinal);
		private readonly HashSet<string> _made = new(StringComparer.Ordinal);

		public string Of(string name) => _names.GetValueOrDefault(name) ?? outer?.Of(name) ?? name;

		/// <summary>
		/// Declares a local and gives its name in the output. <paramref name="parts"/> are what the output adds to the
		/// name for each local it declares, which is one local of the name itself when they are one empty text.
		/// </summary>
		public string Declare(string name, bool shadowing, IReadOnlyList<string> parts)
		{
			var declared = name;
			if (parts.Any(part => _declared.Contains(name + part) || (shadowing ? IsMade(name + part) : IsInScope(name + part))))
			{
				for (var i = 2; parts.Any(part => IsInScope(declared + part)); i++)
					declared = $"{name}_{i}";
				_made.UnionWith(parts.Select(part => declared + part));
			}

			foreach (var part in parts)
			{
				_declared.Add(declared + part);
				_names[name + part] = declared + part;
			}

			return declared;
		}

		/// <summary>The scope of the method that LocalFunctionsAsMethods makes of a local function, which takes its captures by their names in the output.</summary>
		public static Scope OfMethod(IReadOnlyList<(string Name, string Output)> captures)
		{
			var scope = new Scope(null);
			foreach (var (name, output) in captures)
			{
				scope._declared.Add(output);
				scope._names[name] = output;
			}

			return scope;
		}

		private bool IsInScope(string name) => _declared.Contains(name) || outer?.IsInScope(name) == true;

		// A local of a name the pass made would hide the local that has it now.
		private bool IsMade(string name) => _made.Contains(name) || outer?.IsMade(name) == true;
	}

	private sealed class Namer(bool shadowing) : Rewriter
	{
		private static readonly string[] Itself = [""];

		// The locals each emitter declares for a stackalloc: the span's array, offset and length, and the two that free it.
		private static readonly string[] SpanParts = ["_a", "_o", "_n", "_ma", "_mo"];

		private Scope _scope = new(null);

		private T In<T>(Scope scope, Func<T> rewrite)
		{
			var around = _scope;
			_scope = scope;
			var rewritten = rewrite();
			_scope = around;
			return rewritten;
		}

		private T Inside<T>(Func<T> rewrite) => In(new Scope(_scope), rewrite);

		private string Declared(string name) => _scope.Declare(name, shadowing, Itself);

		private List<Parameter> Declared(IReadOnlyList<Parameter> parameters) =>
			[.. parameters.Select(parameter => parameter with { Identifier = Declared(parameter.Identifier) })];

		public override FieldDecl Rewrite(FieldDecl declaration) => In(new Scope(null), () => base.Rewrite(declaration));

		public override MethodDecl Rewrite(MethodDecl declaration) => In(new Scope(null), () =>
		{
			Declared(declaration.Parameters);
			return base.Rewrite(declaration);
		});

		public override ConstructorDecl Rewrite(ConstructorDecl declaration) => In(new Scope(null), () =>
		{
			Declared(declaration.Parameters);
			return base.Rewrite(declaration);
		});

		public override Expr Rewrite(Lambda node) => Inside(() => node with { Parameters = Declared(node.Parameters), Body = Statements(node.Body) });

		// A target without shadowing has no local functions, so only the captures are in scope around the function's locals.
		public override Stmt Rewrite(LocalFunction node)
		{
			var captures = node.Captures.Select(capture => capture with { Identifier = _scope.Of(capture.Identifier) }).ToList();
			return In(shadowing ? new Scope(_scope) : Scope.OfMethod([.. node.Captures.Select((capture, i) => (capture.Identifier, captures[i].Identifier))]), () => node with { Captures = captures, Parameters = Declared(node.Parameters), Body = Statements(node.Body) });
		}

		public override Expr Rewrite(Name node) => node with { Identifier = _scope.Of(node.Identifier) };

		// A local is in scope in its own value, where a lambda may have a parameter of its name.
		public override Declare Rewrite(Declare node)
		{
			var name = Declared(node.Identifier);
			return base.Rewrite(node) with { Identifier = name };
		}

		public override Stmt Rewrite(StackAllocate node)
		{
			var count = Expression(node.Count);
			var name = _scope.Declare(node.Identifier, shadowing, SpanParts);
			return node with { Identifier = name, Count = count, Body = Statements(node.Body) };
		}

		public override Stmt Rewrite(Block node) => Inside(() => base.Rewrite(node));

		public override Stmt Rewrite(ForLoop node) => Inside(() => base.Rewrite(node));

		public override Stmt Rewrite(LockStatement node) => Inside(() => base.Rewrite(node));

		public override Stmt Rewrite(ForEachLoop node)
		{
			var collection = Expression(node.Collection);
			return Inside(() => node with
			{
				Collection = collection,
				Item = node.Item is { } item ? item with { Identifier = Declared(item.Identifier) } : null,
				Value = node.Value is { } value ? value with { Identifier = Declared(value.Identifier) } : null,
				Body = Statement(node.Body),
			});
		}

		public override Stmt Rewrite(TryStatement node) => node with
		{
			Body = Inside(() => Statements(node.Body)),
			Catches = [.. node.Catches.Select(Rewrite)],
			Finally = node.Finally is { } last ? Inside(() => Statements(last)) : null,
		};

		public override CatchClause Rewrite(CatchClause clause) =>
			Inside(() => clause with { Identifier = Declared(clause.Identifier), Body = Statements(clause.Body) });

		public override Stmt Rewrite(Rethrow node) => node with { Identifier = _scope.Of(node.Identifier) };
	}
}
