namespace InauguralSwim;

/// <summary>
/// Writes <c>StartsWith</c> of a span of chars and a literal of up to <see cref="Longest"/> chars as a test of the span's
/// length and one compare per char, <c>n >= 2 &amp;&amp; a[o] == '-' &amp;&amp; a[o + 1] == '>'</c>, in place of a call of the
/// feature char_span. The front end has read a receiver with a side effect into a local, and the pass writes in place only
/// a span whose array, offset and length are made of names, fields and constants, so a second read costs little and does
/// nothing else. Then it drops the bodies of the features that no call reaches now. It runs before
/// <see cref="NameMethods"/>, which names the overloads of the feature.
/// </summary>
internal sealed class PrefixesInPlace : Pass
{
	/// <summary>The longest literal written in place, chosen as docs/subset/spans.md gives.</summary>
	private const int Longest = 8;

	private const string CharSpanFeature = "char_span";

	public override string Name => "prefixes-in-place";

	public override bool Selects(Profile profile) => profile.InPlacePrefixes;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var writer = new Writer();
		List<LoweredUnit> written = [.. units.Select(writer.Rewrite)];
		// A run of features alone writes the published runtime, whose bodies another run calls.
		return written.All(unit => unit.IsFeature) ? written : Lowerer.PruneTextBodies(written);
	}

	private sealed class Writer : Rewriter
	{
		public override Expr Rewrite(Call node)
		{
			var call = (Call)base.Rewrite(node);
			return call is { Owner.Unit: CharSpanFeature, Method: "StartsWith" or "StartsWithOnTextText" or "StartsWithOnCharsText" }
				&& call.Arguments is [var array, var offset, var count, Literal { Value: string literal }, Literal { Value: 0 }, Literal { Value: int length }]
				&& length == literal.Length && length <= Longest && IsPlain(array) && IsPlain(offset) && IsPlain(count)
					? Compares(array, offset, count, literal)
					: call;
		}

		private static Expr Compares(Expr array, Expr offset, Expr count, string literal)
		{
			Expr test = new Binary(BinaryOp.GreaterOrEqual, count, new Literal(literal.Length, IrType.Int), false, IrType.Bool);
			for (var i = 0; i < literal.Length; i++)
			{
				var index = At(offset, i);
				Expr read = array.Type.Kind == Kind.String ? new CharAt(array, index) : new Element(array, index, IrType.Char);
				test = new Binary(BinaryOp.And, test, new Binary(BinaryOp.Equal, read, new Literal(literal[i], IrType.Char), false, IrType.Bool), false, IrType.Bool);
			}

			return test;
		}

		private static Expr At(Expr offset, int index) => (offset, index) switch
		{
			(_, 0) => offset,
			(Literal { Value: int start }, _) => new Literal(start + index, IrType.Int),
			_ => new Binary(BinaryOp.Add, offset, new Literal(index, IrType.Int), false, IrType.Int),
		};

		/// <summary>Whether reading a value again gives it again and runs no code of the sources.</summary>
		private static bool IsPlain(Expr value) => value switch
		{
			Literal or InauguralSwim.Name or ThisRef => true,
			FieldRef { Target: var target } => target is null || IsPlain(target),
			Element { Array: InauguralSwim.Name, Index: Literal } => true,
			NonNull { Operand: var operand } => IsPlain(operand),
			Cast { Operand: var operand } => IsPlain(operand),
			Length { Operand: var operand } => IsPlain(operand),
			Binary { Op: BinaryOp.Add or BinaryOp.Subtract or BinaryOp.Multiply } arithmetic => IsPlain(arithmetic.Left) && IsPlain(arithmetic.Right),
			_ => false,
		};
	}
}
