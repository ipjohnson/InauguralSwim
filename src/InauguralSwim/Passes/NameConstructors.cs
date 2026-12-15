namespace InauguralSwim;

/// <summary>
/// Names each constructor of a type with several, for a target without overloads, and each <see cref="New"/> and
/// <see cref="ThisCall"/> that calls one. The name is <c>of</c> and the <see cref="ConstructorDecl.Signature"/>, such as
/// <c>ofIntArrayInt</c>. A constructor whose name is a method's, as <c>ofInt</c> is <c>OfInt</c>'s, or a field's, an
/// auto-property's included, is refused. So is a type with several constructors that extends a class of the sources or
/// .NET's Exception, or that one extends, because a class's constructor calls its base's by C#'s order only when each has one.
/// </summary>
internal sealed class NameConstructors : Pass
{
	public override string Name => "name-constructors";

	public override bool Selects(Profile profile) => !profile.Overloads;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var several = units.SelectMany(unit => unit.Classes.Select(declaration => (unit.Unit, Declaration: declaration))).Where(pair => pair.Declaration.Constructors.Count > 1).ToList();
		var extended = units.SelectMany(unit => unit.Classes).Select(declaration => declaration.Base).OfType<TypeReference>().Select(type => (type.Unit, type.Name)).ToHashSet();
		foreach (var (unit, declaration) in several)
		{
			if (declaration.Base is not null || declaration.IsException || extended.Contains((unit, declaration.Identifier)))
			{
				var relation = declaration.Base is not null ? "extends a class" : declaration.IsException ? "extends Exception" : "a class extends it";
				problems.Add(Refuse(
					declaration.Constructors[0].Place, "overload",
					$"{declaration.Identifier} has several constructors and {relation}. TypeScript and Dart make such a type by a constructor's name, which a base's or a derived type's constructor does not call."));
				continue;
			}

			foreach (var constructor in declaration.Constructors)
			{
				var name = Of(constructor.Signature);
				if (declaration.Methods.Any(method => method.Identifier.Length > 0 && char.ToLowerInvariant(method.Identifier[0]) + method.Identifier[1..] == name))
					problems.Add(Refuse(constructor.Place, "overload", $"The constructor {name} has the name of a method of {declaration.Identifier}."));
				else if (declaration.Fields.Any(field => field.Identifier == name))
					problems.Add(Refuse(constructor.Place, "overload", $"The constructor {name} has the name of a field of {declaration.Identifier}."));
			}
		}

		var namer = new Namer([.. several.Select(pair => (pair.Unit, pair.Declaration.Identifier))]);
		return [.. units.Select(namer.Rewrite)];
	}

	public static string Of(IReadOnlyList<string> signature) => "of" + string.Concat(signature);

	private sealed class Namer(HashSet<(string Unit, string Name)> several) : Rewriter
	{
		private string _unit = "";

		public override LoweredUnit Rewrite(LoweredUnit unit)
		{
			_unit = unit.Unit;
			return base.Rewrite(unit);
		}

		public override ClassDecl Rewrite(ClassDecl declaration)
		{
			var rewritten = base.Rewrite(declaration);
			return several.Contains((_unit, declaration.Identifier))
				? rewritten with { Constructors = [.. rewritten.Constructors.Select(constructor => constructor with { Name = Of(constructor.Signature) })] }
				: rewritten;
		}

		public override Expr Rewrite(New node) =>
			base.Rewrite(several.Contains((node.Owner.Unit, node.Owner.Name)) ? node with { Constructor = Of(node.Signature) } : node);

		public override Stmt Rewrite(ThisCall node) => base.Rewrite(node with { Constructor = Of(node.Signature) });
	}
}
