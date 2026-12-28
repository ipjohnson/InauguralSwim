namespace InauguralSwim;

/// <summary>
/// Reads and writes each element of an array of <see cref="Kind.Byte"/> as C#'s byte, from 0 to 255, for a target whose
/// own byte is signed, as Java's is. A read is masked with <see cref="Conversion.IntToByte"/>, and a write is cast with
/// <see cref="Conversion.IntToByteElement"/>, which keeps the low 8 bits, as C#'s wrap does. A constant from -128 to 127
/// is written without the cast in an assignment and in an array's initializer, where Java narrows a constant. An
/// assignment, a step or a compound assignment of an element whose value is read is masked too, because Java gives the
/// byte it wrote, and one that is a statement is not, because Java takes no mask there.
/// </summary>
internal sealed class BytesAsSigned : Pass
{
	public override string Name => "bytes-as-signed";

	public override bool Selects(Profile profile) => profile.ByteArrays && profile.SignedBytes;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var writer = new Writer();
		return [.. units.Select(writer.Rewrite)];
	}

	private static bool IsByteElement(Expr expression) => expression is Element { Array.Type: { Kind: Kind.Array, Element: Kind.Byte } };

	/// <summary>Whether the expression writes an element of an array of bytes, whose value in Java is the byte it wrote.</summary>
	private static bool IsWrite(Expr expression) => expression switch
	{
		Assign assign => IsByteElement(assign.Target),
		CompoundAssign assign => IsByteElement(assign.Target),
		Step step => IsByteElement(step.Target),
		_ => false,
	};

	private static Convert Masked(Expr expression) => new(Conversion.IntToByte, expression, IrType.Int);

	/// <summary>An expression evaluated for its effect alone, without the mask of a write.</summary>
	private static Expr Unmasked(Expr expression) =>
		expression is Convert { Conversion: Conversion.IntToByte, Operand: var operand } && IsWrite(operand) ? operand : expression;

	/// <summary>
	/// The value written to an element of an array of bytes. A wrap to a byte is dropped, because the cast keeps the same
	/// bits, and a value Java holds as a byte already, an element or a write of one, is written as it stands.
	/// </summary>
	private static Expr Written(Expr value, bool constants)
	{
		if (value is Convert { Conversion: Conversion.IntToByte, Operand: var operand })
		{
			if (IsByteElement(operand) || IsWrite(operand))
				return operand;
			value = operand;
		}

		return value is Literal { Value: int number } && constants && number is >= sbyte.MinValue and <= sbyte.MaxValue
			? value
			: new Convert(Conversion.IntToByteElement, value, IrType.Int);
	}

	private sealed class Writer : Rewriter
	{
		public override Expr Rewrite(Element node)
		{
			var rewritten = base.Rewrite(node);
			return IsByteElement(rewritten) ? Masked(rewritten) : rewritten;
		}

		public override Expr Rewrite(Assign node) => IsByteElement(node.Target)
			? Masked(node with { Target = Place((Element)node.Target), Value = Written(Expression(node.Value), constants: true) })
			: base.Rewrite(node);

		public override Expr Rewrite(CompoundAssign node) => IsByteElement(node.Target)
			? Masked(node with { Target = Place((Element)node.Target), Value = Expression(node.Value) })
			: base.Rewrite(node);

		public override Expr Rewrite(Step node) => IsByteElement(node.Target)
			? Masked(node with { Target = Place((Element)node.Target) })
			: base.Rewrite(node);

		public override Stmt Rewrite(Evaluate node) => node with { Expression = Unmasked(Expression(node.Expression)) };

		public override Stmt Rewrite(ForLoop node)
		{
			var rewritten = (ForLoop)base.Rewrite(node);
			return rewritten with { Initializers = [.. rewritten.Initializers.Select(Unmasked)], Incrementors = [.. rewritten.Incrementors.Select(Unmasked)] };
		}

		public override Expr Rewrite(Sequence node)
		{
			var rewritten = (Sequence)base.Rewrite(node);
			return rewritten with { Effects = [.. rewritten.Effects.Select(Unmasked)] };
		}

		public override Expr Rewrite(ArrayLiteral node)
		{
			var rewritten = (ArrayLiteral)base.Rewrite(node);
			return rewritten.Type is { Kind: Kind.Array, Element: Kind.Byte }
				? rewritten with { Elements = [.. rewritten.Elements.Select(element => Written(element, constants: true))] }
				: rewritten;
		}

		// Java's Arrays.fill of bytes takes a byte, and an argument is not narrowed as a constant is in an assignment.
		public override Expr Rewrite(Intrinsic node)
		{
			var rewritten = (Intrinsic)base.Rewrite(node);
			return rewritten is { Function: IntrinsicKind.Fill, Arguments: [{ Type: { Kind: Kind.Array, Element: Kind.Byte } } array, var offset, var count, var value] }
				? rewritten with { Arguments = [array, offset, count, Written(value, constants: false)] }
				: rewritten;
		}

		/// <summary>An element that is written, whose array and index are rewritten and which is not masked.</summary>
		private Element Place(Element element) => element with { Array = Expression(element.Array), Index = Expression(element.Index) };
	}
}
