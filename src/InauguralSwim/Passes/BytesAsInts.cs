namespace InauguralSwim;

/// <summary>
/// Writes each array of <see cref="Kind.Byte"/> as an array of ints, and each stackalloc of bytes as one of ints, for a
/// target without <see cref="Profile.ByteArrays"/>. An element read of either is an int from 0 to 255, and each write
/// is of a value that C# has wrapped to a byte, so no expression changes but its type.
/// </summary>
internal sealed class BytesAsInts : Pass
{
	public override string Name => "bytes-as-ints";

	public override bool Selects(Profile profile) => !profile.ByteArrays;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var writer = new Writer();
		return [.. units.Select(writer.Rewrite)];
	}

	private sealed class Writer : Rewriter
	{
		public override IrType Rewrite(IrType type)
		{
			type = base.Rewrite(type);
			return type.Element == Kind.Byte ? type with { Element = Kind.Int } : type;
		}

		public override Stmt Rewrite(StackAllocate node)
		{
			var rewritten = (StackAllocate)base.Rewrite(node);
			return rewritten.Element == Kind.Byte ? rewritten with { Element = Kind.Int } : rewritten;
		}
	}
}
