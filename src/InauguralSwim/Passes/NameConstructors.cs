namespace InauguralSwim;

/// <summary>
/// Names each constructor of a type with several, for a target without overloads, and each <see cref="New"/> and
/// <see cref="ThisCall"/> that calls one. The name is <c>of</c> and the <see cref="ConstructorDecl.Signature"/>, such as
/// <c>ofIntArrayInt</c>. A constructor whose name is a method's, as <c>ofInt</c> is <c>OfInt</c>'s, or a field's, an
/// auto-property's included, is refused.
/// </summary>
internal sealed class NameConstructors : Pass
{
	public override string Name => "name-constructors";

	public override bool Selects(Profile profile) => !profile.Overloads;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var several = units.SelectMany(unit => unit.Classes).Where(declaration => declaration.Constructors.Count > 1).ToList();
		foreach (var declaration in several)
		{
			foreach (var constructor in declaration.Constructors)
			{
				var name = Of(constructor.Signature);
				if (declaration.Methods.Any(method => method.Identifier.Length > 0 && char.ToLowerInvariant(method.Identifier[0]) + method.Identifier[1..] == name))
					problems.Add(Refuse(constructor.Place, "overload", $"The constructor {name} has the name of a method of {declaration.Identifier}."));
				else if (declaration.Fields.Any(field => field.Identifier == name))
					problems.Add(Refuse(constructor.Place, "overload", $"The constructor {name} has the name of a field of {declaration.Identifier}."));
			}
		}

		var namer = new Namer([.. several.Select(declaration => declaration.Identifier)]);
		return [.. units.Select(namer.Rewrite)];
	}

	public static string Of(IReadOnlyList<string> signature) => "of" + string.Concat(signature);

	private sealed class Namer(HashSet<string> several) : Rewriter
	{
		public override ClassDecl Rewrite(ClassDecl declaration)
		{
			var rewritten = base.Rewrite(declaration);
			return several.Contains(declaration.Identifier)
				? rewritten with { Constructors = [.. rewritten.Constructors.Select(constructor => constructor with { Name = Of(constructor.Signature) })] }
				: rewritten;
		}

		public override Expr Rewrite(New node) =>
			base.Rewrite(several.Contains(node.Owner.Name) ? node with { Constructor = Of(node.Signature) } : node);

		public override Stmt Rewrite(ThisCall node) => base.Rewrite(node with { Constructor = Of(node.Signature) });
	}
}
