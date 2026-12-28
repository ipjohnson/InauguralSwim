namespace InauguralSwim;

/// <summary>
/// Refuses two methods of one name that take the same types in the output, for a target with overloads. An enum is an
/// int in the output, so a method of <c>(int)</c> and one of <c>(Side)</c> would be one overload, and an <c>out int</c>
/// is an <c>int[]</c>. Java erases type arguments, so <c>(Box&lt;int&gt;)</c> and <c>(Box&lt;string&gt;)</c> are one
/// overload too, and a type parameter is its constraint. <see cref="MarkConstructors"/> has told a type's constructors
/// apart before it. The pass rewrites nothing.
/// </summary>
internal sealed class CheckOverloads : Pass
{
	public override string Name => "check-overloads";

	public override bool Selects(Profile profile) => profile.Overloads;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		foreach (var declaration in units.SelectMany(unit => unit.Classes))
		{
			foreach (var overloads in declaration.Methods.Where(method => !method.IsGetter && !method.IsSetter).GroupBy(method => method.Identifier).Where(group => group.Count() > 1))
			{
				var methods = new HashSet<string>(StringComparer.Ordinal);
				foreach (var method in overloads.Where(method => !methods.Add(Types(method.Parameters, [.. method.TypeParameters, .. declaration.TypeParameters])) && method.Place is not null))
				{
					problems.Add(Refuse(
						method.Place!, "overload",
						$"Two overloads of {declaration.Identifier}.{method.Identifier} take the same types in the output, where an enum is an int, an out or ref parameter is an array and a type argument is erased, and a target with overloads cannot tell them apart."));
				}
			}
		}

		return units;
	}

	/// <summary>The types of a list of parameters as Java tells overloads apart.</summary>
	public static string Types(IReadOnlyList<Parameter> parameters, IReadOnlyList<TypeParameter> typeParameters) =>
		string.Join(",", parameters.Select(parameter => Erasure(parameter.Type, typeParameters)));

	/// <summary>A type as Java tells overloads apart: without its type arguments, and a type parameter as its constraint.</summary>
	private static string Erasure(IrType type, IReadOnlyList<TypeParameter> typeParameters) => type.Kind switch
	{
		Kind.Parameter => typeParameters.FirstOrDefault(parameter => parameter.Name == type.Reference!.Name)?.Constraint is { } constraint ? Erasure(constraint, []) : "Object",
		Kind.Object or Kind.Delegate or Kind.Function => $"{type.Kind}:{type.Reference!.Unit}.{type.Reference.Name}/{(type.Kind == Kind.Function ? type.Reference.Arguments.Count : 0)}",
		_ => (type with { Nullable = false }).ToString(),
	};
}
