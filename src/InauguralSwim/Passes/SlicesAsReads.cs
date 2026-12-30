namespace InauguralSwim;

/// <summary>
/// Writes the offset and the length of a returned slice without the packed number, for a target without
/// <see cref="Profile.PackedSpans"/>. The call names the body it runs, so the member is not virtual, abstract or an
/// override, and it takes no out or ref parameter.
/// <para>
/// A member whose body only reads is written at the call: <c>rest_o = this._text_o + this._position</c> for
/// <c>var rest = Rest;</c>. It returns one slice whose offset and length are fields, parameters, constants and arithmetic of
/// them, or the slice of another such member.
/// </para>
/// <para>
/// Any other member, as one that runs statements first or has several returns, passes the two through static scratch
/// cells of its class. Its body is the method <c>getSpan$cells</c>, which writes <c>$offset</c> and <c>$count</c> right
/// before each return, after it evaluates both, and the caller reads them right after the call, before anything else runs.
/// So a nested or a recursive call writes the cells only before the read of another call or after it. The member itself
/// calls that method and returns the packed number. A body with a <c>finally</c> keeps the packed number, because the
/// <c>finally</c> runs between the write and the read.
/// </para>
/// <para>
/// A private field that a call in another class then reads is written without <c>private</c>, as the field that
/// the member slices is. A call of a member of a feature of C# from another unit stays, because a published runtime may
/// hold another version of its body. The receiver and the arguments are read once and in C#'s order: where one of a slice
/// written at the call has a side effect, each is read into a local first. A private member that no call reaches any more
/// is dropped, because TypeScript's noUnusedLocals refuses it, and then each private member that only a
/// dropped one called. A private field that had a read before the pass and has none after it is written without
/// <c>private</c> for the same reason, whether a dropped member or a part of a slice that no one reads held the last one.
/// </para>
/// </summary>
internal sealed class SlicesAsReads : Pass
{
	public override string Name => "slices-as-reads";

	public override bool Selects(Profile profile) => !profile.PackedSpans;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var plan = new Plan(units);
		var before = Uses.Of(units);

		// These walks only find the members whose cells a call reads, in the units and then in the bodies of those members.
		foreach (var unit in units)
			new Writer(plan, unit).Rewrite(unit);
		while (plan.Unwalked.TryPop(out var key))
			new Writer(plan, units.First(unit => unit.Unit == key.Unit)).Walk(key);
		var written = units.Select(unit => new Writer(plan, unit).Rewrite(plan.WithCells(unit))).ToList();
		var after = Uses.Of(written);
		var dropped = Drop(plan, written, after);
		plan.Exposed.UnionWith(before.Fields.Keys.Where(field => after.Fields.GetValueOrDefault(field) == 0));
		return [.. written.Select(unit => unit with
		{
			Classes = [.. unit.Classes.Select(declaration => declaration with
			{
				Fields = [.. declaration.Fields.Select(field => plan.Exposed.Contains((unit.Unit, declaration.Identifier, field.Identifier)) ? field with { IsPrivate = false } : field)],
				Methods = [.. declaration.Methods.Where(method => !dropped.Contains(new MemberKey(unit.Unit, declaration.Identifier, method.Identifier, method.IsGetter)))],
			})],
		})];
	}

	/// <summary>
	/// The private members that no call reaches after calls were written in their place. What they name is taken from
	/// <paramref name="uses"/>.
	/// </summary>
	private static HashSet<MemberKey> Drop(Plan plan, List<LoweredUnit> written, Uses uses)
	{
		var members = new Dictionary<MemberKey, MethodDecl>();
		foreach (var unit in written)
		{
			foreach (var declaration in unit.Classes)
			{
				foreach (var method in declaration.Methods.Where(method => method is { IsPrivate: true, ReturnType.Kind: Kind.Packed }))
					members.TryAdd(new MemberKey(unit.Unit, declaration.Identifier, method.Identifier, method.IsGetter), method);
			}
		}

		var dropped = new HashSet<MemberKey>();
		var open = new Stack<MemberKey>(plan.Written);
		while (open.TryPop(out var key))
		{
			if (!members.TryGetValue(key, out var member) || uses.Members.GetValueOrDefault(key) > 0 || !dropped.Add(key))
				continue;
			var own = new Uses();
			own.Rewrite(member);
			foreach (var (called, count) in own.Members)
			{
				uses.Members[called] -= count;
				open.Push(called);
			}

			foreach (var (field, count) in own.Fields)
				uses.Fields[field] -= count;
		}

		return dropped;
	}

	private readonly record struct MemberKey(string Unit, string Type, string Member, bool IsGetter)
	{
		public static MemberKey Of(Call call) => new(call.Owner.Unit, call.Owner.Name, call.Method, call.IsGetter);
	}

	/// <summary>The offset and the length of the slice a member returns, which read its parameters and <c>this</c>.</summary>
	private sealed record Slice(IReadOnlyList<Parameter> Parameters, Expr Offset, Expr Count);

	private const string OffsetCell = "$offset";
	private const string CountCell = "$count";

	/// <summary>The name of the method that runs a member's body and writes the cells of its class.</summary>
	private static string CellsName(string member) => member + "$cells";

	private static FieldRef Cell(TypeReference owner, string name) => new(null, owner, name, IrType.Int);

	/// <summary>Whether evaluating a value only reads, so it may be evaluated twice, or later when nothing runs between.</summary>
	private static bool IsRead(Expr value) => value switch
	{
		Literal or NullLiteral or InauguralSwim.Name or ThisRef => true,
		NonNull nonNull => IsRead(nonNull.Operand),
		Unbox unbox => IsRead(unbox.Operand),
		Binary binary => IsRead(binary.Left) && IsRead(binary.Right),
		Unary unary => IsRead(unary.Operand),
		Convert conversion => IsRead(conversion.Operand),
		Conditional conditional => IsRead(conditional.Test) && IsRead(conditional.WhenTrue) && IsRead(conditional.WhenFalse),
		FieldRef field => field.Target is null || IsRead(field.Target),
		Element element => IsRead(element.Array) && IsRead(element.Index),
		Length length => IsRead(length.Operand),
		BoundCall { Target: null, Member: "Max" or "Min" } call => call.Bindings.Values.All(IsMath) && call.Arguments.All(IsRead),
		_ => false,
	};

	/// <summary>Whether a binding is <c>max</c> or <c>min</c> of the target's own Math.</summary>
	private static bool IsMath(Binding binding) =>
		binding.Segments is [{ Text: { } text }, ..] && text is "Math.max(" or "Math.min(" or "math.max(" or "math.min(";

	/// <summary>Whether a value costs no more to write twice than a local does.</summary>
	private static bool IsLight(Expr value) => value switch
	{
		Literal or NullLiteral or InauguralSwim.Name or ThisRef => true,
		NonNull nonNull => IsLight(nonNull.Operand),
		_ => false,
	};

	/// <summary>The slice each member of the run returns, as far as calls ask for it.</summary>
	private sealed class Plan
	{
		private readonly Dictionary<MemberKey, MethodDecl> _members = [];
		private readonly Dictionary<MemberKey, Slice?> _slices = [];
		private readonly HashSet<string> _features = new(StringComparer.Ordinal);
		private readonly Dictionary<(string Unit, string Type), (string Unit, string Type)> _bases = [];

		public Plan(IReadOnlyList<LoweredUnit> units)
		{
			var repeated = new HashSet<MemberKey>();
			foreach (var unit in units)
			{
				if (unit.IsFeature)
					_features.Add(unit.Unit);
				foreach (var declaration in unit.Classes)
				{
					if (declaration.Base is { } extended)
						_bases[(unit.Unit, declaration.Identifier)] = (extended.Unit, extended.Name);
					foreach (var method in declaration.Methods.Where(method => method.ReturnType.Kind == Kind.Packed))
					{
						var key = new MemberKey(unit.Unit, declaration.Identifier, method.Identifier, method.IsGetter);
						if (!_members.TryAdd(key, method))
							repeated.Add(key);
					}
				}
			}

			foreach (var key in repeated)
				_members.Remove(key);
		}

		/// <summary>The members that a call was written in place of.</summary>
		public HashSet<MemberKey> Written { get; } = [];

		/// <summary>The fields to write without <c>private</c>: those another class reads, and those nothing reads any more.</summary>
		public HashSet<(string Unit, string Type, string Field)> Exposed { get; } = [];

		/// <summary>The members whose cells a call reads.</summary>
		private readonly HashSet<MemberKey> _celled = [];

		/// <summary>Those of <see cref="_celled"/> whose bodies no walk has read as methods that write cells.</summary>
		public Stack<MemberKey> Unwalked { get; } = [];

		/// <summary>The slice that a call in a unit gives, or null when the member does more than read or the call stays.</summary>
		public Slice? Of(Call call, string unit)
		{
			var key = MemberKey.Of(call);
			return (_features.Contains(key.Unit) && key.Unit != unit) || SliceOf(key) is not { } slice || slice.Parameters.Count != call.Arguments.Count ? null : slice;
		}

		/// <summary>Whether a call in a unit gives its slice in the cells of the member's class, which the member then writes.</summary>
		public bool TakesCells(Call call, string unit)
		{
			var key = MemberKey.Of(call);
			if ((_features.Contains(key.Unit) && key.Unit != unit) || SliceOf(key) is not null || !_members.TryGetValue(key, out var member) || !IsKnown(member)
				|| member.Parameters.Count != call.Arguments.Count || FinallyFinder.In(member.Body))
				return false;
			if (_celled.Add(key))
				Unwalked.Push(key);
			return true;
		}

		/// <summary>The method that runs a member's body and writes the cells of its class in the place of each return.</summary>
		public MethodDecl Cells(MemberKey key)
		{
			var member = _members[key];
			return member with
			{
				Identifier = CellsName(member.Identifier),
				ReturnType = IrType.Void,
				IsGetter = false,
				Body = new CellReturns(new TypeReference(key.Type, key.Unit, false)).Body(member.Body),
			};
		}

		/// <summary>
		/// A unit with the cells of each class that a call reads them of, and with each member that writes them as two: the
		/// method of <see cref="Cells"/>, and the member, which calls it and returns the packed number.
		/// </summary>
		public LoweredUnit WithCells(LoweredUnit unit) => unit with
		{
			Classes = [.. unit.Classes.Select(declaration =>
			{
				var methods = new List<MethodDecl>();
				foreach (var method in declaration.Methods)
				{
					var key = new MemberKey(unit.Unit, declaration.Identifier, method.Identifier, method.IsGetter);
					if (method.ReturnType.Kind != Kind.Packed || !_celled.Contains(key))
					{
						methods.Add(method);
						continue;
					}

					var owner = new TypeReference(declaration.Identifier, unit.Unit, false, IsValue: declaration.IsValue, IsStruct: declaration.IsStruct);
					var self = method.IsStatic ? null : new ThisRef(new IrType(Kind.Object, Reference: owner));
					var call = new Call(self, owner, CellsName(method.Identifier), [.. method.Parameters.Select(parameter => new Name(parameter.Identifier, parameter.Type))], false, IrType.Void);
					methods.Add(method with { Body = [new Evaluate(call), new ReturnValue(new Intrinsic(IntrinsicKind.Pack, [Cell(owner, OffsetCell), Cell(owner, CountCell)], IrType.Packed))] });
					methods.Add(Cells(key));
				}

				if (methods.Count == declaration.Methods.Count)
					return declaration;
				var isOverride = InheritsCells((unit.Unit, declaration.Identifier));
				var cells = new[] { OffsetCell, CountCell }.Select(cell => new FieldDecl(cell, IrType.Int, true, false, false, new Literal(0, IrType.Int)) { IsOverride = isOverride });
				return declaration with { Methods = methods, Fields = [.. declaration.Fields, .. cells] };
			})],
		};

		/// <summary>Whether a class that a type extends, in its unit or another, has cells of its own.</summary>
		private bool InheritsCells((string Unit, string Type) type)
		{
			while (_bases.TryGetValue(type, out type))
			{
				if (_celled.Any(key => (key.Unit, key.Type) == type))
					return true;
			}

			return false;
		}

		/// <summary>Whether every call of a member runs its body and passes only values.</summary>
		private static bool IsKnown(MethodDecl member) =>
			member is { IsVirtual: false, IsAbstract: false, IsOverride: false } && member.Parameters.All(parameter => parameter.Passed == Passing.Value);

		private Slice? SliceOf(MemberKey key)
		{
			if (_slices.TryGetValue(key, out var known))
				return known;
			_slices[key] = null;
			if (!_members.TryGetValue(key, out var member) || !IsKnown(member))
				return null;
			return _slices[key] = Read(member);
		}

		/// <summary>The slice of a body that declares locals of reads and returns a slice, or null for another body.</summary>
		private Slice? Read(MethodDecl member)
		{
			var values = new Dictionary<string, Expr>(StringComparer.Ordinal);
			var packed = new Dictionary<string, (Expr Offset, Expr Count)>(StringComparer.Ordinal);
			for (var i = 0; i < member.Body.Count; i++)
			{
				switch (member.Body[i])
				{
					case Declare { Value: Call { Type.Kind: Kind.Packed } call } declaration:
						if (Nested(call, values) is not { } nested)
							return null;
						packed[declaration.Identifier] = nested;
						break;
					case Declare { Value: Intrinsic { Function: IntrinsicKind.PackedOffset or IntrinsicKind.PackedLength, Arguments: [InauguralSwim.Name name] } part } declaration when packed.TryGetValue(name.Identifier, out var parts):
						values[declaration.Identifier] = part.Function == IntrinsicKind.PackedOffset ? parts.Offset : parts.Count;
						break;
					case Declare { Value: { } value } declaration when IsRead(value):
						if (!IsLight(value) && member.Body.Skip(i + 1).Sum(statement => Finder.Count(statement, declaration.Identifier)) > 1)
							return null;
						values[declaration.Identifier] = Substitution.Of(value, values, null);
						break;
					case ReturnValue { Value: { } value } when i == member.Body.Count - 1:
						(Expr Offset, Expr Count)? slice = value switch
						{
							Intrinsic { Function: IntrinsicKind.Pack, Arguments: [var offset, var count] } when IsRead(offset) && IsRead(count) =>
								(Substitution.Of(offset, values, null), Substitution.Of(count, values, null)),
							Literal { Value: 0 } => (new Literal(0, IrType.Int), new Literal(0, IrType.Int)),
							Call { Type.Kind: Kind.Packed } call => Nested(call, values),
							_ => null,
						};
						return slice is { } found ? new Slice(member.Parameters, found.Offset, found.Count) : null;
					default:
						return null;
				}
			}

			return null;
		}

		/// <summary>The slice of a call in a body, whose receiver and arguments only read.</summary>
		private (Expr Offset, Expr Count)? Nested(Call call, Dictionary<string, Expr> values)
		{
			var key = MemberKey.Of(call);
			if (_features.Contains(key.Unit) || SliceOf(key) is not { } slice || slice.Parameters.Count != call.Arguments.Count || !IsReadCall(call))
				return null;
			var bound = (Call)Substitution.Of(call, values, null);
			return (Bind(slice.Offset, slice, bound.Target, bound.Arguments), Bind(slice.Count, slice, bound.Target, bound.Arguments));
		}
	}

	private static bool IsReadCall(Call call) => (call.Target is null or BaseRef || IsRead(call.Target)) && call.Arguments.All(IsRead);

	/// <summary>A part of a slice with the receiver and the arguments of a call in it.</summary>
	private static Expr Bind(Expr part, Slice slice, Expr? target, IReadOnlyList<Expr> arguments) =>
		Substitution.Of(part, slice.Parameters.Zip(arguments).ToDictionary(pair => pair.First.Identifier, pair => pair.Second, StringComparer.Ordinal), target is BaseRef ? null : target);

	/// <summary>Puts values in the place of names, and an object in the place of <c>this</c>.</summary>
	private sealed class Substitution(IReadOnlyDictionary<string, Expr> values, Expr? target) : Rewriter
	{
		public static Expr Of(Expr value, IReadOnlyDictionary<string, Expr> values, Expr? target) => new Substitution(values, target).Expression(value);

		public override Expr Rewrite(Name node) => values.GetValueOrDefault(node.Identifier) ?? node;

		public override Expr Rewrite(ThisRef node) => target ?? node;
	}

	/// <summary>Whether a body has a <c>finally</c> outside its lambdas and local functions.</summary>
	private sealed class FinallyFinder : Rewriter
	{
		private bool _found;

		public static bool In(IReadOnlyList<Stmt> body)
		{
			var finder = new FinallyFinder();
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
	/// Writes the cells of a class in the place of each value that a body returns. An offset or a length that does more than
	/// read, and the slice of a call, are read into locals first, because they may write the cells too.
	/// </summary>
	private sealed class CellReturns(TypeReference owner) : Rewriter
	{
		private int _fresh;

		public List<Stmt> Body(IReadOnlyList<Stmt> body)
		{
			var written = Statements(body);
			return written is [.., Block { Statements: [.., ReturnValue] } last] ? [.. written.SkipLast(1), .. last.Statements.SkipLast(1)] : written;
		}

		public override Stmt Rewrite(ReturnValue node)
		{
			var number = ++_fresh;
			switch (node.Value)
			{
				case Literal { Value: 0 }:
					return Written([], new Literal(0, IrType.Int), new Literal(0, IrType.Int));
				case Intrinsic { Function: IntrinsicKind.Pack, Arguments: [var offset, var count] } when IsRead(offset) && IsRead(count):
					return Written([], offset, count);
				case Intrinsic { Function: IntrinsicKind.Pack, Arguments: [var offset, var count] }:
					return Held([], offset, count);
				default:
					var packed = new Name($"$p{number}", IrType.Packed);
					return Held([new Declare(packed.Identifier, packed.Type, node.Value)],
						new Intrinsic(IntrinsicKind.PackedOffset, [packed], IrType.Int), new Intrinsic(IntrinsicKind.PackedLength, [packed], IrType.Int));
			}

			Block Held(IReadOnlyList<Stmt> before, Expr offset, Expr count)
			{
				var heldOffset = new Name($"$o{number}", IrType.Int);
				var heldCount = new Name($"$n{number}", IrType.Int);
				return Written([.. before, new Declare(heldOffset.Identifier, IrType.Int, offset), new Declare(heldCount.Identifier, IrType.Int, count)], heldOffset, heldCount);
			}

			Block Written(IReadOnlyList<Stmt> before, Expr offset, Expr count) => new(
			[
				.. before, new Evaluate(new Assign(Cell(owner, OffsetCell), offset, IrType.Int)), new Evaluate(new Assign(Cell(owner, CountCell), count, IrType.Int)), new ReturnValue(null),
			]);
		}

		public override Expr Rewrite(Lambda node) => node;

		public override Stmt Rewrite(LocalFunction node) => node;
	}

	/// <summary>Counts the nodes of a tree that a test gives.</summary>
	private sealed class Finder(Func<Expr, bool> test) : Rewriter
	{
		private int _count;

		public static int Count(Stmt statement, string identifier)
		{
			var finder = new Finder(node => node is Name name && name.Identifier == identifier);
			finder.Statement(statement);
			return finder._count;
		}

		public static int Count(Expr value, Func<Expr, bool> test)
		{
			var finder = new Finder(test);
			finder.Expression(value);
			return finder._count;
		}

		public override Expr Rewrite(Name node) => Found(node, node);

		public override Expr Rewrite(ThisRef node) => Found(node, node);

		public override Expr Rewrite(FieldRef node) => Found(node, base.Rewrite(node));

		private Expr Found(Expr node, Expr rewritten)
		{
			_count += test(node) ? 1 : 0;
			return rewritten;
		}
	}

	/// <summary>
	/// How often calls and method references name each member, and how often each field is read. A write is no read, and
	/// neither is a value that the output leaves out: a list's capacity, and an argument that a target's binding does not
	/// write, as the capacity of a StringBuilder.
	/// </summary>
	private sealed class Uses : Rewriter
	{
		private bool _isLeftOut;

		public Dictionary<MemberKey, int> Members { get; } = [];

		public Dictionary<(string Unit, string Type, string Field), int> Fields { get; } = [];

		public static Uses Of(IReadOnlyList<LoweredUnit> units)
		{
			var uses = new Uses();
			foreach (var unit in units)
				uses.Rewrite(unit);
			return uses;
		}

		public override Expr Rewrite(NewArray node)
		{
			Argument(node.Count, node.Type.Kind == Kind.List);
			return node;
		}

		public override Expr Rewrite(BoundCall node)
		{
			if (node.Target is { } target)
				Expression(target);
			for (var i = 0; i < node.Arguments.Count; i++)
				Argument(node.Arguments[i], node.Bindings.Values.Any(binding => !binding.Slots.Contains(i)));
			return node;
		}

		public override Expr Rewrite(Call node)
		{
			Add(Members, MemberKey.Of(node));
			return base.Rewrite(node);
		}

		public override Expr Rewrite(MethodReference node)
		{
			Add(Members, new MemberKey(node.Owner.Unit, node.Owner.Name, node.Method, false));
			return base.Rewrite(node);
		}

		public override Expr Rewrite(FieldRef node)
		{
			if (!_isLeftOut)
				Add(Fields, (node.Owner.Unit, node.Owner.Name, node.Field));
			return base.Rewrite(node);
		}

		public override Expr Rewrite(Assign node)
		{
			Written(node.Target);
			Expression(node.Value);
			return node;
		}

		public override Expr Rewrite(CompoundAssign node)
		{
			Written(node.Target);
			Expression(node.Value);
			return node;
		}

		public override Expr Rewrite(Step node)
		{
			Written(node.Target);
			return node;
		}

		private void Argument(Expr value, bool isLeftOut)
		{
			var outer = _isLeftOut;
			_isLeftOut |= isLeftOut;
			Expression(value);
			_isLeftOut = outer;
		}

		private void Written(Expr target)
		{
			if (target is not FieldRef field)
				Expression(target);
			else if (field.Target is { } holder)
				Expression(holder);
		}

		private static void Add<TKey>(Dictionary<TKey, int> counts, TKey key) where TKey : notnull => counts[key] = counts.GetValueOrDefault(key) + 1;
	}

	private sealed class Writer(Plan plan, LoweredUnit unit) : Rewriter
	{
		private string _type = "";
		private int _fresh;

		public override ClassDecl Rewrite(ClassDecl declaration)
		{
			_type = declaration.Identifier;
			return base.Rewrite(declaration);
		}

		/// <summary>Reads the body of a member that writes cells, for the members whose slices it reads.</summary>
		public void Walk(MemberKey key)
		{
			_type = key.Type;
			Rewrite(plan.Cells(key));
		}

		protected override List<Stmt> Statements(IEnumerable<Stmt> statements)
		{
			var list = statements.ToList();
			var written = new List<Stmt>();
			for (var i = 0; i < list.Count; i++)
			{
				if (list[i] is Declare { Value: Call { Type.Kind: Kind.Packed } call } packed && Parts(list, i, packed.Identifier) is { } parts
					&& (plan.Of(call, unit.Unit) is { } slice ? Reads((Call)Expression(call), slice, parts.Offset, parts.Count)
						: plan.TakesCells(call, unit.Unit) ? CellReads((Call)Expression(call), parts.Offset, parts.Count) : null) is { } reads)
				{
					plan.Written.Add(MemberKey.Of(call));
					written.AddRange(reads);
					list.RemoveAll(statement => ReferenceEquals(statement, parts.Offset?.Declaration) || ReferenceEquals(statement, parts.Count?.Declaration));
					continue;
				}

				written.Add(Statement(list[i]));
			}

			return written;
		}

		/// <summary>A local that holds the offset or the length of a packed number, and whether a later statement names it.</summary>
		private sealed record Part(Declare Declaration, bool IsNamed);

		/// <summary>The locals of the parts of a packed local, or null when anything else reads it.</summary>
		private static (Part? Offset, Part? Count)? Parts(List<Stmt> list, int at, string packed)
		{
			Part? offset = null;
			Part? count = null;
			var reads = 0;
			for (var i = at + 1; i < list.Count; i++)
			{
				reads += Finder.Count(list[i], packed);
				if (list[i] is not Declare { Value: Intrinsic { Arguments: [Name name] } part } declaration || name.Identifier != packed)
					continue;
				var held = new Part(declaration, list.Skip(i + 1).Any(statement => Finder.Count(statement, declaration.Identifier) > 0));
				if (part.Function == IntrinsicKind.PackedOffset && offset is null)
					offset = held;
				else if (part.Function == IntrinsicKind.PackedLength && count is null)
					count = held;
			}

			return reads == (offset is null ? 0 : 1) + (count is null ? 0 : 1) ? (offset, count) : null;
		}

		/// <summary>The call of the method that writes the cells, and the locals of the offset and the length, which read them.</summary>
		private static List<Stmt> CellReads(Call call, Part? offset, Part? count)
		{
			var owner = call.Owner.Erased();
			return
			[
				new Evaluate(call with { Method = CellsName(call.Method), IsGetter = false, Type = IrType.Void }),
				.. new[] { (Part: offset, Cell: OffsetCell), (Part: count, Cell: CountCell) }
					.Where(part => part.Part is { IsNamed: true })
					.Select(part => part.Part!.Declaration with { Value = Cell(owner, part.Cell) }),
			];
		}

		/// <summary>
		/// The locals of a slice's offset and length, in the place of the call. A receiver or an argument that is written more
		/// than once, or that comes before the last side effect, is read into a local first.
		/// </summary>
		private IEnumerable<Stmt> Reads(Call call, Slice slice, Part? offset, Part? count)
		{
			var parts = new[] { (Part: offset, Value: slice.Offset), (Part: count, Value: slice.Count) }.Where(part => part.Part is { IsNamed: true }).ToList();
			var held = new List<Stmt>();
			var target = call.Target is BaseRef ? null : call.Target;

			// The receiver, at 0, and the arguments up to the last one with a side effect are read in C#'s order.
			List<Expr?> inputs = [target, .. call.Arguments];
			var last = inputs.FindLastIndex(input => input is not null && !IsRead(input));
			for (var i = 0; i < inputs.Count; i++)
			{
				if (inputs[i] is { } input && input is not (Literal or NullLiteral or ThisRef) && (i <= last || (!IsLight(input) && Uses(i) > 1)))
					inputs[i] = Hold(input);
			}

			return [.. held, .. parts.Select(part => part.Part!.Declaration with { Value = Written(part.Value, slice, inputs[0], [.. inputs.Skip(1).Select(input => input!)]) })];

			int Uses(int input) => parts.Sum(part => Finder.Count(part.Value, node => input == 0 ? node is ThisRef : node is Name name && name.Identifier == slice.Parameters[input - 1].Identifier));

			Name Hold(Expr value)
			{
				var name = new Name($"$s{++_fresh}", value.Type);
				held.Add(new Declare(name.Identifier, value.Type, value));
				return name;
			}
		}

		/// <summary>A part of a call that no local can be read for before its statement, as in a loop's condition.</summary>
		public override Expr Rewrite(Intrinsic node)
		{
			if (node is not { Function: IntrinsicKind.PackedOffset or IntrinsicKind.PackedLength, Arguments: [Call call] } || !IsReadCall(call) || plan.Of(call, unit.Unit) is not { } slice)
				return base.Rewrite(node);
			plan.Written.Add(MemberKey.Of(call));
			return Written(node.Function == IntrinsicKind.PackedOffset ? slice.Offset : slice.Count, slice, call.Target, call.Arguments);
		}

		/// <summary>A part of a slice in the class being written, which exposes each field of another class that it reads.</summary>
		private Expr Written(Expr part, Slice slice, Expr? target, IReadOnlyList<Expr> arguments)
		{
			Finder.Count(part, node =>
			{
				if (node is FieldRef field && (field.Owner.Unit != unit.Unit || field.Owner.Name != _type))
					plan.Exposed.Add((field.Owner.Unit, field.Owner.Name, field.Field));
				return false;
			});
			return Bind(part, slice, target, arguments);
		}
	}
}
