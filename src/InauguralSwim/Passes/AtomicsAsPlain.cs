namespace InauguralSwim;

/// <summary>
/// Writes each <see cref="Atomic"/> as plain reads and writes of its location and each <see cref="LockStatement"/> as its
/// body, for a target whose code runs on one thread, as TypeScript's and Dart's code of one worker or isolate does. Read is
/// the location and Write an assignment. Add assigns the location its sum with the value, which wraps as .NET's does.
/// Exchange, CompareExchange and Add of an element or of a value that is not a name or a constant hold the location's
/// array and index, the value and the comparand in locals, in C#'s order, then read the old value and write the new one:
/// as statements of their own where the statement is the call, and in a lambda called at once elsewhere, which returns
/// the old value, or the sum of Add. A reference is compared by its identity, as .NET compares it. A lock's object is evaluated
/// before its body, as C# evaluates it, which reads a field that holds a Lock only there. The locals are named by a count of the run.
/// </summary>
internal sealed class AtomicsAsPlain : Pass
{
	public override string Name => "atomics-as-plain";

	public override bool Selects(Profile profile) => !profile.Threads;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var writer = new Writer();
		return [.. units.Select(writer.Rewrite)];
	}

	private sealed class Writer : Rewriter
	{
		private int _locals;

		public override Stmt Rewrite(Evaluate node)
		{
			if (node.Expression is not Atomic { Op: AtomicOp.Exchange or AtomicOp.CompareExchange or AtomicOp.Add } atomic)
				return base.Rewrite(node);
			return new Block(Swap(Held((Atomic)base.Rewrite(atomic)), returns: false));
		}

		public override Stmt Rewrite(LockStatement node)
		{
			var monitor = Expression(node.Monitor);
			var body = Statements(node.Body);
			return new Block([new Evaluate(monitor), .. body]);
		}

		public override Expr Rewrite(Atomic node)
		{
			var atomic = (Atomic)base.Rewrite(node);
			return atomic.Op switch
			{
				AtomicOp.Read => atomic.Location,
				AtomicOp.Write => new Assign(atomic.Location, atomic.Values[0], atomic.Location.Type),
				AtomicOp.Add when atomic.Location is FieldRef { Target: null or ThisRef } && atomic.Values[0] is Literal or InauguralSwim.Name => Sum(atomic),
				_ => new Invoke(new Lambda([], atomic.Type, Swap(Held(atomic), returns: true), new IrType(Kind.Function)), [], atomic.Type),
			};
		}

		/// <summary>The statements that hold the parts of an exchange in locals, then the exchange of its location.</summary>
		private (List<Stmt> Before, Atomic Atomic) Held(Atomic atomic)
		{
			var before = new List<Stmt>();
			var location = atomic.Location;
			if (location is Element element)
				location = element with { Array = Hold(element.Array, before), Index = Hold(element.Index, before) };
			else if (location is FieldRef { Target: { } target and not ThisRef } field)
				location = field with { Target = Hold(target, before) };
			var values = atomic.Values.Select(value => Hold(value, before)).ToList();
			return (before, atomic with { Location = location, Values = values });
		}

		private Expr Hold(Expr value, List<Stmt> before)
		{
			if (value is Literal or NullLiteral or ThisRef or InauguralSwim.Name)
				return value;
			var local = new InauguralSwim.Name($"t{++_locals}_atomic", value.Type);
			before.Add(new Declare(local.Identifier, local.Type, value));
			return local;
		}

		/// <summary>
		/// The exchange of a held location: the old value, the test of the comparand, the write and, in a lambda, the return
		/// of the old value.
		/// </summary>
		private List<Stmt> Swap((List<Stmt> Before, Atomic Atomic) held, bool returns)
		{
			var (statements, atomic) = held;
			var location = atomic.Location;
			if (atomic.Op == AtomicOp.Add)
			{
				statements.Add(new Evaluate(Sum(atomic)));
				if (returns)
					statements.Add(new ReturnValue(location));
				return statements;
			}

			Stmt write = new Evaluate(new Assign(location, atomic.Values[0], location.Type));
			if (!returns)
			{
				statements.Add(atomic.Op == AtomicOp.CompareExchange ? new IfElse(Same(location, atomic.Values[1]), write, null) : write);
				return statements;
			}

			var old = new InauguralSwim.Name($"t{++_locals}_atomic", location.Type);
			statements.Add(new Declare(old.Identifier, old.Type, location));
			statements.Add(atomic.Op == AtomicOp.CompareExchange ? new IfElse(Same(old, atomic.Values[1]), write, null) : write);
			statements.Add(new ReturnValue(old));
			return statements;
		}

		/// <summary>The location assigned its sum with the value, which wraps as Interlocked.Add does.</summary>
		private static Expr Sum(Atomic atomic) =>
			new Assign(atomic.Location, new Binary(BinaryOp.Add, atomic.Location, atomic.Values[0], true, atomic.Type), atomic.Type);

		private static Expr Same(Expr left, Expr right) => left.Type.Kind is Kind.Int or Kind.Long
			? new Binary(BinaryOp.Equal, left, right, false, IrType.Bool)
			: new Intrinsic(IntrinsicKind.Same, [left, right], IrType.Bool);
	}
}
