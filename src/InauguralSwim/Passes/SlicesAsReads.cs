namespace InauguralSwim;

/// <summary>
/// Writes the offset and the length of a returned slice at the call, in place of the packed number, for a target without
/// <see cref="Profile.PackedSpans"/>: <c>rest_o = this._text_o + this._position</c> for <c>var rest = Rest;</c>. It does so
/// for a member whose body only reads: it returns one slice whose offset and length are fields, parameters, constants and
/// arithmetic of them, or the slice of another such member.
/// <para>
/// The call runs the member's body, so the member is not virtual, abstract or an override, and it takes no out or ref
/// parameter. A private field that a call in another class then reads is written without <c>private</c>, as the field that
/// the member slices is. A call of a member of a feature of C# from another unit stays, because a published runtime may
/// hold another version of its body. The receiver and the arguments are read once and in C#'s order: where one has a side
/// effect, each is read into a local first. Every other member returns the packed number. A private member that no call
/// reaches any more is dropped, because TypeScript's noUnusedLocals refuses it, and then each private member that only a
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
		var written = units.Select(unit => new Writer(plan, unit).Rewrite(unit)).ToList();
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

		public Plan(IReadOnlyList<LoweredUnit> units)
		{
			var repeated = new HashSet<MemberKey>();
			foreach (var unit in units)
			{
				if (unit.IsFeature)
					_features.Add(unit.Unit);
				foreach (var declaration in unit.Classes)
				{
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

		/// <summary>The slice that a call in a unit gives, or null when the call stays.</summary>
		public Slice? Of(Call call, string unit)
		{
			var key = MemberKey.Of(call);
			return (_features.Contains(key.Unit) && key.Unit != unit) || SliceOf(key) is not { } slice || slice.Parameters.Count != call.Arguments.Count ? null : slice;
		}

		private Slice? SliceOf(MemberKey key)
		{
			if (_slices.TryGetValue(key, out var known))
				return known;
			_slices[key] = null;
			if (!_members.TryGetValue(key, out var member) || member.IsVirtual || member.IsAbstract || member.IsOverride || member.Parameters.Any(parameter => parameter.Passed != Passing.Value))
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

		protected override List<Stmt> Statements(IEnumerable<Stmt> statements)
		{
			var list = statements.ToList();
			var written = new List<Stmt>();
			for (var i = 0; i < list.Count; i++)
			{
				if (list[i] is Declare { Value: Call { Type.Kind: Kind.Packed } call } packed && plan.Of(call, unit.Unit) is { } slice
					&& Parts(list, i, packed.Identifier) is { } parts)
				{
					plan.Written.Add(MemberKey.Of(call));
					written.AddRange(Reads((Call)Expression(call), slice, parts.Offset, parts.Count));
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
