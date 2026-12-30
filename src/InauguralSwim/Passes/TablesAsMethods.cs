namespace InauguralSwim;

/// <summary>
/// Makes each array and list that a static field of a class with large tables holds what a private static method of the
/// class returns, <c>makeAdvances0()</c>, for a target that makes every static field of a class in one method of a limited
/// size, as the JVM does. The fields are made in the same order, each once, as before the pass.
/// </summary>
internal sealed class TablesAsMethods : Pass
{
	// The JVM takes 64 KB for a method, and an element that is a number takes up to 8 bytes of it. A class whose fields hold
	// fewer elements than this in all leaves half of the 64 KB to its other fields.
	private const int MostElements = 4096;

	public override string Name => "tables-as-methods";

	public override bool Selects(Profile profile) => !profile.LargeStaticValues;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems) =>
		[.. units.Select(unit => unit with { Classes = [.. unit.Classes.Select(declaration => Rewrite(unit.Unit, declaration))] })];

	private static ClassDecl Rewrite(string unit, ClassDecl declaration)
	{
		// Two fields may have one name here, because the passes run on a class whose names the front end refused too.
		var elements = declaration.Fields.Select(field => field is { IsStatic: true, Initializer: { } value } ? Elements.In(value) : 0).ToList();
		if (elements.Sum() <= MostElements)
			return declaration;

		var owner = new TypeReference(declaration.Identifier, unit, false, IsValue: declaration.IsValue, IsStruct: declaration.IsStruct);
		var taken = declaration.Fields.Select(field => field.Identifier).Concat(declaration.Methods.Select(method => method.Identifier)).ToHashSet(StringComparer.Ordinal);
		var fields = new List<FieldDecl>();
		var makers = new List<MethodDecl>();
		foreach (var (field, count) in declaration.Fields.Zip(elements))
		{
			if (count == 0)
			{
				fields.Add(field);
				continue;
			}

			var plain = field.Identifier.TrimStart('_');
			var made = "make" + plain[..Math.Min(1, plain.Length)].ToUpperInvariant() + plain[Math.Min(1, plain.Length)..];
			var name = made;
			for (var i = 2; !taken.Add(name); i++)
				name = $"{made}_{i}";
			makers.Add(new MethodDecl(name, [], field.Type, true, true, false, [new ReturnValue(field.Initializer)], Place: field.Place));
			fields.Add(field with { Initializer = new Call(null, owner, name, [], false, field.Type) });
		}

		return declaration with { Fields = fields, Methods = [.. declaration.Methods, .. makers] };
	}

	/// <summary>Counts the elements of the arrays and lists a value makes.</summary>
	private sealed class Elements : Rewriter
	{
		private int _count;

		public static int In(Expr value)
		{
			var elements = new Elements();
			elements.Expression(value);
			return elements._count;
		}

		public override Expr Rewrite(ArrayLiteral node)
		{
			_count += node.Elements.Count;
			return base.Rewrite(node);
		}
	}
}
