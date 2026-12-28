namespace InauguralSwim;

/// <summary>
/// Passes an out or ref argument of a local through a static scratch cell, for a target with <see cref="Profile.OutCells"/>.
/// The callee takes no array for an out parameter and the value for a ref one, works in a local of the parameter's name,
/// and writes the cell right before each return, after it evaluates the value it returns. The caller reads the cell into
/// its local right after the call, before anything else runs, with a <see cref="Sequence"/> where the call is inside an
/// expression. A double's cell is a slot of the static Float64Array <c>$doubles</c> of the callee's class, and any other
/// value's is the static field <c>method$parameter</c>. A recursive call writes the cell, and its caller reads it before
/// it writes the cell itself.
/// <para>
/// A method has one form, so it takes cells only where every call of it is in the run and can take them: a method of
/// <see cref="MethodDecl.IsDirect"/> that no method reference names and whose body has no <c>finally</c>, whose parameter
/// is of a type that names no type parameter and is not a struct that is not readonly. Every argument of that parameter is
/// a discard, or a local or such a parameter of its caller that takes a cell too. A local takes a cell when it is declared
/// once in its member, every read and write of it is of its element, no lambda or local function names it, no call that
/// passes it is inside a <c>try</c> with a <c>catch</c> or a <c>finally</c> of its function, no call passes it twice, and
/// every call that passes it takes a cell for it. The rest keep the array of one element. The out argument of
/// <see cref="IntrinsicKind.DictionaryTryGetValue"/> and <see cref="IntrinsicKind.DoubleTryParse"/> is the array its
/// feature exports when it is a discard or such a local.
/// </para>
/// </summary>
internal sealed class OutsAsCells : Pass
{
	private const string Doubles = "$doubles";

	public override string Name => "outs-as-cells";

	public override bool Selects(Profile profile) => profile.OutCells;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var plan = new Plan(units);
		return [.. units.Select(unit => new Writer(plan, unit.Unit).Rewrite(unit))];
	}

	/// <summary>The value a cell or a local holds before it is written.</summary>
	private static Expr Zero(IrType type) => type switch
	{
		{ Nullable: true } => new NullLiteral(type),
		{ Kind: Kind.Int } => new Literal(0, type),
		{ Kind: Kind.UInt } => new Literal(0u, type),
		{ Kind: Kind.Long } => new Literal(0L, type),
		{ Kind: Kind.ULong } => new Literal(0ul, type),
		{ Kind: Kind.Double } => new Literal(0.0, type),
		{ Kind: Kind.Char } => new Literal('\0', type),
		{ Kind: Kind.Bool } => new Literal(false, type),
		_ => new NullLiteral(type with { Nullable = true }),
	};

	/// <summary>
	/// Whether a value held in an array of the type may be held in a cell: one whose type names no type parameter, as a
	/// static field's may not, and that is not a struct that is not readonly, which the output holds as one object.
	/// </summary>
	private static bool Holds(IrType box)
	{
		if (box.Kind != Kind.Array || (box.Element == Kind.Array && box.Elements![0].IsPrimitive))
			return false;
		var element = box.ElementType();
		return !(element is { Kind: Kind.Object, Nullable: false, Reference.IsStruct: true }) && !NamesParameter(element);
	}

	private static bool NamesParameter(IrType type) =>
		type.Kind == Kind.Parameter
		|| (type.Elements?.Any(NamesParameter) ?? false)
		|| (type.Reference?.Arguments.Any(NamesParameter) ?? false);

	/// <summary>The index of the out argument of an intrinsic that writes one, or -1.</summary>
	private static int OutOf(Intrinsic intrinsic) => intrinsic.Function switch
	{
		IntrinsicKind.DictionaryTryGetValue => 2,
		IntrinsicKind.DoubleTryParse => intrinsic.Arguments.Count - 1,
		_ => -1,
	};

	private static bool IsDiscard(Expr argument) => argument is NewArray;

	private static bool IsFirstElement(Element element) => element is { Array: InauguralSwim.Name, Index: Literal { Value: 0 } };

	private readonly record struct MethodKey(string Unit, string Type, string Method);

	/// <summary>A local or an out or ref parameter that the output holds in an array of one element.</summary>
	private sealed class Variable(IrType box, int body)
	{
		public IrType Box { get; } = box;

		public IrType Value => Box.ElementType();

		/// <summary>The function body of its member that declares it, 0 for the member's own.</summary>
		public int Body { get; } = body;

		public bool Takes { get; set; } = Holds(box);

		/// <summary>The variables that take a cell only with this one: a parameter it is passed to, or a local passed to it.</summary>
		public List<Variable> Linked { get; } = [];
	}

	/// <summary>A method's parameter that may take a cell, and the class that holds its cell.</summary>
	private sealed record Slot(Variable Variable, Parameter Parameter, MethodKey Method, int Double);

	/// <summary>Which methods' parameters and which locals of each member take cells.</summary>
	private sealed class Plan
	{
		private readonly Dictionary<object, Dictionary<(int Body, string Identifier), Variable>> _variables = new(ReferenceEqualityComparer.Instance);
		private readonly Dictionary<MethodKey, List<Slot?>> _slots = [];

		public Plan(IReadOnlyList<LoweredUnit> units)
		{
			var seen = new HashSet<MethodKey>();
			var repeated = new HashSet<MethodKey>();
			foreach (var unit in units)
			{
				foreach (var declaration in unit.Classes)
				{
					var doubles = 0;
					foreach (var method in declaration.Methods)
					{
						var key = new MethodKey(unit.Unit, declaration.Identifier, method.Identifier);
						if (!seen.Add(key))
							repeated.Add(key);
						var direct = method is { IsDirect: true, IsAbstract: false, IsGetter: false, IsSetter: false } && !Finally.In(method.Body);
						var variables = Of(method);
						var slots = new List<Slot?>();
						foreach (var parameter in method.Parameters)
						{
							if (parameter.Passed == Passing.Value)
							{
								slots.Add(null);
								continue;
							}

							var variable = new Variable(parameter.Type, 0);
							variable.Takes &= direct;
							variables[(0, parameter.Identifier)] = variable;
							var isDouble = variable.Value is { Kind: Kind.Double, Nullable: false };
							slots.Add(new Slot(variable, parameter, key, isDouble ? doubles++ : -1));
						}

						if (_slots.TryGetValue(key, out var other))
							_slots[key] = [.. other, .. slots];
						else
							_slots[key] = slots;
					}
				}
			}

			var walker = new Walker(this);
			foreach (var unit in units)
				walker.Rewrite(unit);
			foreach (var key in repeated.Concat(walker.Referenced))
			{
				foreach (var slot in _slots.GetValueOrDefault(key) ?? [])
					slot?.Variable.Takes = false;
			}

			var refused = new Stack<Variable>(_variables.Values.SelectMany(variables => variables.Values).Where(variable => !variable.Takes));
			while (refused.TryPop(out var variable))
			{
				foreach (var linked in variable.Linked.Where(linked => linked.Takes))
				{
					linked.Takes = false;
					refused.Push(linked);
				}
			}
		}

		/// <summary>The variables of a member, a method, a constructor or a field, by the function body that declares each and its name.</summary>
		public Dictionary<(int Body, string Identifier), Variable> Of(object member)
		{
			if (!_variables.TryGetValue(member, out var variables))
				_variables[member] = variables = [];
			return variables;
		}

		/// <summary>The slot of each parameter of a method of the run, null for one that is passed by value, or null for a method the run does not declare.</summary>
		public IReadOnlyList<Slot?>? SlotsOf(TypeReference owner, string method) => _slots.GetValueOrDefault(new MethodKey(owner.Unit, owner.Name, method));

		public IReadOnlyList<Slot?>? SlotsOf(MethodKey key) => _slots.GetValueOrDefault(key);

		/// <summary>The slots of a class's methods that take cells.</summary>
		public IEnumerable<Slot> CellsOf(string unit, string type) =>
			_slots.Where(pair => pair.Key.Unit == unit && pair.Key.Type == type).SelectMany(pair => pair.Value).OfType<Slot>().Where(slot => slot.Variable.Takes);
	}

	/// <summary>Whether a body has a <c>finally</c> outside its lambdas and local functions, which may change a parameter after a return writes its cell.</summary>
	private sealed class Finally : Rewriter
	{
		private bool _found;

		public static bool In(IReadOnlyList<Stmt> body)
		{
			var finder = new Finally();
			foreach (var statement in body)
				finder.Statement(statement);
			return finder._found;
		}

		public override Stmt Rewrite(TryStatement node)
		{
			_found |= node.Finally is not null;
			return base.Rewrite(node);
		}

		public override Expr Rewrite(Lambda node) => node;

		public override Stmt Rewrite(LocalFunction node) => node;
	}

	/// <summary>
	/// The function bodies around the node being read: the member's own, 0, and each lambda and local function inside it,
	/// numbered in the order the member holds them. A name is the variable of the innermost of them that declares it.
	/// </summary>
	private sealed class Scope
	{
		private readonly List<int> _open = [0];
		private int _made;

		public int Body => _open[^1];

		public void Reset()
		{
			_open.Clear();
			_open.Add(0);
			_made = 0;
		}

		public T Inside<T>(Func<T> rewrite)
		{
			_open.Add(++_made);
			var rewritten = rewrite();
			_open.RemoveAt(_open.Count - 1);
			return rewritten;
		}

		public Variable? Find(Dictionary<(int Body, string Identifier), Variable> variables, string identifier)
		{
			for (var i = _open.Count - 1; i >= 0; i--)
			{
				if (variables.TryGetValue((_open[i], identifier), out var variable))
					return variable;
			}

			return null;
		}
	}

	/// <summary>Finds each local of an array of one element, each use of it and of an out or ref parameter, and each method reference.</summary>
	private sealed class Walker(Plan plan) : Rewriter
	{
		private readonly Scope _scope = new();
		private Dictionary<(int Body, string Identifier), Variable> _variables = [];
		private int _tries;

		public HashSet<MethodKey> Referenced { get; } = [];

		public override FieldDecl Rewrite(FieldDecl declaration)
		{
			Enter(declaration);
			return base.Rewrite(declaration);
		}

		public override ConstructorDecl Rewrite(ConstructorDecl declaration)
		{
			Enter(declaration);
			return base.Rewrite(declaration);
		}

		public override MethodDecl Rewrite(MethodDecl declaration)
		{
			Enter(declaration);
			return base.Rewrite(declaration);
		}

		private void Enter(object member)
		{
			_variables = plan.Of(member);
			_scope.Reset();
			_tries = 0;
		}

		public override Declare Rewrite(Declare node)
		{
			if (node.IsBox)
			{
				if (_variables.TryGetValue((_scope.Body, node.Identifier), out var declared))
					declared.Takes = false;
				else
					_variables[(_scope.Body, node.Identifier)] = new Variable(node.Type, _scope.Body);
			}

			return base.Rewrite(node);
		}

		public override Expr Rewrite(Element node)
		{
			if (IsFirstElement(node) && _scope.Find(_variables, ((Name)node.Array).Identifier) is { } variable)
			{
				Used(variable, false);
				return node;
			}

			return base.Rewrite(node);
		}

		public override Expr Rewrite(Name node)
		{
			_scope.Find(_variables, node.Identifier)?.Takes = false;
			return node;
		}

		public override Expr Rewrite(Call node)
		{
			var slots = plan.SlotsOf(node.Owner, node.Method);
			if (slots is null || slots.Count != node.Arguments.Count)
				return base.Rewrite(node);
			var passed = new HashSet<Variable>(ReferenceEqualityComparer.Instance);
			if (node.Target is { } target)
				Expression(target);
			for (var i = 0; i < node.Arguments.Count; i++)
			{
				var argument = node.Arguments[i];
				if (slots[i] is not { } slot)
				{
					Expression(argument);
					continue;
				}

				if (IsDiscard(argument))
					continue;
				if (argument is Name name && _scope.Find(_variables, name.Identifier) is { } variable)
				{
					Used(variable, true);
					if (!passed.Add(variable))
						variable.Takes = false;
					variable.Linked.Add(slot.Variable);
					slot.Variable.Linked.Add(variable);
					continue;
				}

				slot.Variable.Takes = false;
				Expression(argument);
			}

			return node;
		}

		public override Expr Rewrite(Intrinsic node)
		{
			var at = OutOf(node);
			if (at < 0 || node.Arguments[at] is not Name name || _scope.Find(_variables, name.Identifier) is not { } variable)
				return base.Rewrite(node);
			Used(variable, true);
			foreach (var argument in node.Arguments.Where((_, i) => i != at))
				Expression(argument);
			return node;
		}

		public override Expr Rewrite(MethodReference node)
		{
			Referenced.Add(new MethodKey(node.Owner.Unit, node.Owner.Name, node.Method));
			return base.Rewrite(node);
		}

		public override Expr Rewrite(Lambda node) => Inside(() => base.Rewrite(node));

		public override Stmt Rewrite(LocalFunction node) => Inside(() => base.Rewrite(node));

		public override Stmt Rewrite(TryStatement node)
		{
			var handles = node.Catches.Count > 0 || node.Finally is not null;
			_tries += handles ? 1 : 0;
			var rewritten = base.Rewrite(node);
			_tries -= handles ? 1 : 0;
			return rewritten;
		}

		/// <summary>A use of a variable, which keeps its array when a function other than its own names it, or when a call passes it inside a try.</summary>
		private void Used(Variable variable, bool passed)
		{
			if (variable.Body != _scope.Body || (passed && _tries > 0))
				variable.Takes = false;
		}

		private T Inside<T>(Func<T> rewrite)
		{
			var tries = _tries;
			_tries = 0;
			var rewritten = _scope.Inside(rewrite);
			_tries = tries;
			return rewritten;
		}
	}

	/// <summary>Writes the cells the plan gives.</summary>
	private sealed class Writer(Plan plan, string unit) : Rewriter
	{
		private readonly Scope _scope = new();
		private Dictionary<(int Body, string Identifier), Variable> _variables = [];
		private readonly Stack<List<Declare>> _temporaries = new();
		private ClassDecl _declaration = null!;
		private int _fresh;

		public override ClassDecl Rewrite(ClassDecl declaration)
		{
			_declaration = declaration;
			var rewritten = base.Rewrite(declaration);
			var cells = plan.CellsOf(unit, declaration.Identifier).ToList();
			if (cells.Count == 0)
				return rewritten;
			var doubles = cells.Max(cell => cell.Double) + 1;
			List<FieldDecl> fields = [.. cells.Where(cell => cell.Double < 0).Select(cell => new FieldDecl(CellName(cell), cell.Variable.Value, true, false, false, Zero(cell.Variable.Value)))];
			if (doubles > 0)
				fields.Insert(0, new FieldDecl(Doubles, IrType.ArrayOf(Kind.Double), true, true, false, new NewArray(new Literal(doubles, IrType.Int), IrType.ArrayOf(Kind.Double))));
			return rewritten with { Fields = [.. rewritten.Fields, .. fields] };
		}

		public override FieldDecl Rewrite(FieldDecl declaration)
		{
			_variables = plan.Of(declaration);
			_scope.Reset();
			return base.Rewrite(declaration);
		}

		public override ConstructorDecl Rewrite(ConstructorDecl declaration)
		{
			_variables = plan.Of(declaration);
			_scope.Reset();
			_temporaries.Push([]);
			var constructor = base.Rewrite(declaration);
			var calls = declaration.Body is [ThisCall or BaseCall or ExceptionCall, ..] ? 1 : 0;
			return constructor with { Body = [.. constructor.Body.Take(calls), .. _temporaries.Pop(), .. constructor.Body.Skip(calls)] };
		}

		public override MethodDecl Rewrite(MethodDecl declaration)
		{
			_variables = plan.Of(declaration);
			_scope.Reset();
			_temporaries.Push([]);
			var method = base.Rewrite(declaration);
			var slots = plan.SlotsOf(new MethodKey(unit, _declaration.Identifier, declaration.Identifier))?.OfType<Slot>().Where(slot => slot.Variable.Takes).ToList() ?? [];
			List<Stmt> body = [.. _temporaries.Pop(), .. method.Body];
			if (slots.Count == 0)
				return method with { Body = body };

			var owner = new TypeReference(_declaration.Identifier, unit, false, IsValue: _declaration.IsValue, IsStruct: _declaration.IsStruct);
			var writes = slots.Select(slot => (Stmt)new Evaluate(new Assign(Cell(slot, owner), new Name(slot.Parameter.Identifier, slot.Variable.Value), slot.Variable.Value))).ToList();
			var ends = method.ReturnType.Kind == Kind.Void && body is not [.., ReturnValue or Throw or ThrowValue or Rethrow];
			body = new Returns(writes, this).Body(body);
			if (ends)
				body.AddRange(writes);
			var outs = slots.Where(slot => slot.Parameter.Passed == Passing.Out).Select(slot => (Stmt)new Declare(slot.Parameter.Identifier, slot.Variable.Value, Zero(slot.Variable.Value)));
			var parameters = method.Parameters
				.Where(parameter => !slots.Exists(slot => slot.Parameter.Identifier == parameter.Identifier && parameter.Passed == Passing.Out))
				.Select(parameter => slots.Exists(slot => slot.Parameter.Identifier == parameter.Identifier) ? parameter with { Type = parameter.Type.ElementType(), Passed = Passing.Value } : parameter);
			return method with { Parameters = [.. parameters], Body = [.. outs, .. body] };
		}

		public override Expr Rewrite(Lambda node)
		{
			_temporaries.Push([]);
			var lambda = (Lambda)_scope.Inside(() => base.Rewrite(node));
			return lambda with { Body = [.. _temporaries.Pop(), .. lambda.Body] };
		}

		public override Stmt Rewrite(LocalFunction node)
		{
			_temporaries.Push([]);
			var function = (LocalFunction)_scope.Inside(() => base.Rewrite(node));
			return function with { Body = [.. _temporaries.Pop(), .. function.Body] };
		}

		public override Declare Rewrite(Declare node) =>
			node.IsBox && _variables.TryGetValue((_scope.Body, node.Identifier), out var variable) && variable.Takes
				? new Declare(node.Identifier, variable.Value, Zero(variable.Value)) { Held = node.Held }
				: base.Rewrite(node);

		public override Expr Rewrite(Element node) =>
			IsFirstElement(node) && Taking(((Name)node.Array).Identifier) is { } variable
				? new Name(((Name)node.Array).Identifier, variable.Value)
				: base.Rewrite(node);

		public override Expr Rewrite(Call node)
		{
			var slots = plan.SlotsOf(node.Owner, node.Method);
			if (slots is null || slots.Count != node.Arguments.Count || !slots.Any(slot => slot?.Variable.Takes == true))
				return base.Rewrite(node);
			var arguments = new List<Expr>();
			var reads = new List<Expr>();
			var owner = node.Owner.Erased();
			for (var i = 0; i < node.Arguments.Count; i++)
			{
				var argument = node.Arguments[i];
				if (slots[i] is not { Variable.Takes: true } slot)
				{
					arguments.Add(argument);
					continue;
				}

				if (argument is Name name)
				{
					var value = slot.Variable.Value;
					if (slot.Parameter.Passed == Passing.Ref)
						arguments.Add(new Name(name.Identifier, value));
					reads.Add(new Assign(new Name(name.Identifier, value), Cell(slot, owner), value));
				}
			}

			return Read((Expr)base.Rewrite(node with { Arguments = arguments }), reads);
		}

		public override Expr Rewrite(Intrinsic node)
		{
			var at = OutOf(node);
			if (at < 0)
				return base.Rewrite(node);
			var argument = node.Arguments[at];
			var variable = argument is Name name ? Taking(name.Identifier) : null;
			if (variable is null && !IsDiscard(argument))
				return base.Rewrite(node);
			var value = (variable?.Box ?? argument.Type).ElementType();
			var cell = node.Function == IntrinsicKind.DoubleTryParse
				? new Intrinsic(IntrinsicKind.DoubleParsedCell, [], IrType.ArrayOf(Kind.Double))
				: new Intrinsic(IntrinsicKind.DictionaryValueCell, [], IrType.BoxOf(value));
			var arguments = node.Arguments.ToList();
			arguments[at] = cell;
			var call = base.Rewrite(node with { Arguments = arguments });
			return variable is null
				? call
				: Read(call, [new Assign(new Name(((Name)argument).Identifier, value), new Element(cell, new Literal(0, IrType.Int), value), value)]);
		}

		protected override List<Stmt> Statements(IEnumerable<Stmt> statements) => Unwrapped(base.Statements(statements));

		private Variable? Taking(string identifier) => _scope.Find(_variables, identifier) is { Takes: true } variable ? variable : null;

		/// <summary>A call, then the reads of its cells, giving the call's value.</summary>
		private Expr Read(Expr call, List<Expr> reads)
		{
			if (reads.Count == 0)
				return call;
			if (call.Type.Kind == Kind.Void)
				return new Sequence([call, .. reads[..^1]], reads[^1]);
			var temporary = Temporary(call.Type);
			return new Sequence([new Assign(temporary, call, call.Type), .. reads], temporary);
		}

		/// <summary>A new local of the function being written, declared at its start, which a sequence holds a call's value in.</summary>
		public Name Temporary(IrType type)
		{
			var name = new Name($"$t{++_fresh}", type);
			_temporaries.Peek().Add(new Declare(name.Identifier, type, null));
			return name;
		}

		public Name Fresh(IrType type) => new($"$t{++_fresh}", type);

		private static string CellName(Slot slot) => $"{slot.Method.Method}${slot.Parameter.Identifier}";

		/// <summary>The cell of a slot, read or written through the class that holds it.</summary>
		private static Expr Cell(Slot slot, TypeReference owner) => slot.Double >= 0
			? new Element(new FieldRef(null, owner, Doubles, IrType.ArrayOf(Kind.Double)), new Literal(slot.Double, IrType.Int), IrType.Double)
			: new FieldRef(null, owner, CellName(slot), slot.Variable.Value);
	}

	/// <summary>
	/// The statements with the read of each cell after a call that is a statement, a local's value or the value assigned to
	/// a local that no read of a cell assigns, written as statements of their own.
	/// </summary>
	private static List<Stmt> Unwrapped(IEnumerable<Stmt> statements)
	{
		var written = new List<Stmt>();
		foreach (var statement in statements)
		{
			switch (statement)
			{
				case Evaluate { Expression: Sequence sequence }:
					written.AddRange((Held(sequence) is { } held ? [held, .. sequence.Effects.Skip(1)] : sequence.Effects.Append(sequence.Value)).Select(expression => (Stmt)new Evaluate(expression)));
					break;
				case Declare { Value: Sequence sequence } declaration when Held(sequence) is { } value:
					written.Add(declaration with { Value = value });
					written.AddRange(sequence.Effects.Skip(1).Select(read => (Stmt)new Evaluate(read)));
					break;
				case Evaluate { Expression: Assign { Target: Name target, Value: Sequence sequence } assign } when Held(sequence) is { } assigned
					&& !sequence.Effects.Skip(1).Any(read => read is Assign { Target: Name local } && local.Identifier == target.Identifier):
					written.Add(new Evaluate(assign with { Value = assigned }));
					written.AddRange(sequence.Effects.Skip(1).Select(read => (Stmt)new Evaluate(read)));
					break;
				default:
					written.Add(statement);
					break;
			}
		}

		return written;
	}

	/// <summary>The call of a sequence that holds the call's value in one of the pass's locals and gives it.</summary>
	private static Expr? Held(Sequence sequence) =>
		sequence is { Effects: [Assign { Target: Name temporary, Value: var call }, ..], Value: Name value } && value.Identifier == temporary.Identifier
			&& temporary.Identifier.StartsWith('$')
			? call
			: null;

	/// <summary>Writes the cells of a method's parameters before each return of its own body, after the value it returns is evaluated.</summary>
	private sealed class Returns(IReadOnlyList<Stmt> writes, Writer writer) : Rewriter
	{
		public List<Stmt> Body(IReadOnlyList<Stmt> body) => Statements(body);

		public override Stmt Rewrite(ReturnValue node)
		{
			if (node.Value is null || IsQuiet(node.Value))
				return new Block([.. writes, node]);
			var value = writer.Fresh(node.Value.Type);
			return new Block(Unwrapped([new Declare(value.Identifier, value.Type, node.Value), .. writes, new ReturnValue(value)]));
		}

		public override Expr Rewrite(Lambda node) => node;

		public override Stmt Rewrite(LocalFunction node) => node;

		/// <summary>Whether evaluating a value runs no code that may write a cell.</summary>
		private static bool IsQuiet(Expr value) => value switch
		{
			Literal or NullLiteral or InauguralSwim.Name or ThisRef => true,
			NonNull nonNull => IsQuiet(nonNull.Operand),
			Unbox unbox => IsQuiet(unbox.Operand),
			Binary binary => IsQuiet(binary.Left) && IsQuiet(binary.Right),
			Unary unary => IsQuiet(unary.Operand),
			Convert conversion => IsQuiet(conversion.Operand),
			Conditional conditional => IsQuiet(conditional.Test) && IsQuiet(conditional.WhenTrue) && IsQuiet(conditional.WhenFalse),
			FieldRef field => field.Target is null || IsQuiet(field.Target),
			Element element => IsQuiet(element.Array) && IsQuiet(element.Index),
			Length length => IsQuiet(length.Operand),
			CharAt at => IsQuiet(at.Text) && IsQuiet(at.Index),
			_ => false,
		};
	}
}
