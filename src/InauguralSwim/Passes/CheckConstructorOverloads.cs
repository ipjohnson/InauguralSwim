namespace InauguralSwim;

/// <summary>
/// Refuses two constructors of a type that take the same types in the output, for a target with constructor
/// overloads. An enum is an int in the output, so a constructor of <c>(int)</c> and one of <c>(Side)</c> would be one
/// overload. The pass rewrites nothing.
/// </summary>
internal sealed class CheckConstructorOverloads : Pass
{
	public override string Name => "check-constructor-overloads";

	public override bool Selects(Profile profile) => profile.ConstructorOverloads;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		foreach (var declaration in units.SelectMany(unit => unit.Classes))
		{
			var signatures = new HashSet<string>(StringComparer.Ordinal);
			foreach (var constructor in declaration.Constructors)
			{
				var signature = string.Join(",", constructor.Parameters.Select(parameter => parameter.Type with { Nullable = false }));
				if (!signatures.Add(signature))
				{
					problems.Add(Refuse(
						constructor.Place, "overload",
						$"Two constructors of {declaration.Identifier} take the same types in the output, where an enum is an int, and a target with constructor overloads cannot tell them apart."));
				}
			}
		}

		return units;
	}
}
