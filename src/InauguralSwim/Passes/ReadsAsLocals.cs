namespace InauguralSwim;

/// <summary>
/// Makes each statement that reads a value and does not call, assign or make an object a local that holds the value, as
/// <c>int t1_discard = box.value;</c>, for a target whose statement is not any expression, as Java's is not. The local is
/// named by a count of the run, so it shadows no other local. A statement that only reads comes of <c>_ = value</c>.
/// </summary>
internal sealed class ReadsAsLocals : Pass
{
	public override string Name => "reads-as-locals";

	public override bool Selects(Profile profile) => !profile.ValueStatements;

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
			var value = Expression(node.Expression);
			return value is Call or BoundCall or Intrinsic or Assign or CompoundAssign or Step or New or Invoke or LocalCall or Atomic
				? new Evaluate(value)
				: new Declare($"t{++_locals}_discard", value.Type, value);
		}
	}
}
