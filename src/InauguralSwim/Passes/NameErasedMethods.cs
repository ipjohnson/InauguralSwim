namespace InauguralSwim;

/// <summary>
/// Names each overload of a method that takes the same types in the output as another, for a target with overloads, as
/// <see cref="NameMethods"/> names every overload for a target without them. An enum is an int in the output, so
/// <c>Pick(int)</c> and <c>Pick(Side)</c> are <c>pickInt</c> and <c>pickSide</c>, and an <c>out int</c> is an
/// <c>int[]</c>. Java erases type arguments, so <c>(Box&lt;int&gt;)</c> and <c>(Box&lt;string&gt;)</c> take the same
/// types too, and a type parameter is its constraint. The overloads are those of the classes and interfaces joined by
/// extending and implementing, because one of a derived class would override its base's. An overload whose types are its
/// own keeps its name, and so does an override of a member of <c>object</c>. A name that another method of those classes
/// has in the output, with the same types, is refused.
/// </summary>
internal sealed class NameErasedMethods : Pass
{
	public override string Name => "name-erased-methods";

	public override bool Selects(Profile profile) => profile.Overloads;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var classes = units.SelectMany(unit => unit.Classes.Select(declaration => (unit.Unit, Declaration: declaration))).ToList();
		var family = MethodNamer.Families(classes);
		var methods = classes.SelectMany(pair => pair.Declaration.Methods.Where(method => !method.IsGetter && !method.IsSetter)
				.Select(method => (
					Family: family((pair.Unit, pair.Declaration.Identifier)),
					pair.Declaration,
					Method: method,
					Signature: Key(method.Signature),
					Types: Types(method.Parameters, [.. method.TypeParameters, .. pair.Declaration.TypeParameters]))))
			.ToList();
		var renamed = methods.GroupBy(method => (method.Family, method.Method.Identifier, method.Types))
			.Where(group => group.Select(method => method.Signature).Distinct(StringComparer.Ordinal).Count() > 1)
			.SelectMany(group => group.Select(method => (method.Family, method.Method.Identifier, method.Signature)))
			.ToHashSet();
		renamed.ExceptWith(methods.Where(method => method.Method.Overrides != ObjectMember.None).Select(method => (method.Family, method.Method.Identifier, method.Signature)));
		if (renamed.Count == 0)
			return units;

		bool Renames((string Unit, string Type) owner, string method, IReadOnlyList<string>? signature) => renamed.Contains((family(owner), method, Key(signature)));

		// The overloads that keep their names come first, so the one that a pass named is the one refused.
		var named = new Dictionary<((string Unit, string Name) Family, string Name, string Types), (string Identifier, string Signature)>();
		foreach (var method in methods.OrderBy(method => renamed.Contains((method.Family, method.Method.Identifier, method.Signature)) ? 1 : 0))
		{
			var isRenamed = renamed.Contains((method.Family, method.Method.Identifier, method.Signature));
			var name = isRenamed ? MethodNamer.Of(method.Method.Identifier, method.Method.Signature) : method.Method.Identifier;
			var own = (method.Method.Identifier, method.Signature);
			if (!named.TryAdd((method.Family, MethodNamer.Key(name), method.Types), own) && isRenamed
				&& named[(method.Family, MethodNamer.Key(name), method.Types)] != own && method.Method.Place is { } place)
				problems.Add(Refuse(place, "overload", $"The overload {name} of {method.Declaration.Identifier} has the name of another member in the output."));
		}

		return [.. units.Select(new MethodNamer(Renames).Rewrite)];
	}

	/// <summary>The types of a list of parameters as Java tells overloads apart.</summary>
	public static string Types(IReadOnlyList<Parameter> parameters, IReadOnlyList<TypeParameter> typeParameters) =>
		string.Join(",", parameters.Select(parameter => Erasure(parameter.Type, typeParameters)));

	private static string Key(IReadOnlyList<string>? signature) => string.Join(",", signature ?? []);

	/// <summary>
	/// A type as Java tells overloads apart: without its type arguments, a type parameter as its constraint, and a uint and
	/// a ulong as the int and the long that hold them. A value that may be null counts as the value.
	/// </summary>
	private static string Erasure(IrType type, IReadOnlyList<TypeParameter> typeParameters) => type.Kind switch
	{
		Kind.Parameter => typeParameters.FirstOrDefault(parameter => parameter.Name == type.Reference!.Name)?.Constraint is { } constraint ? Erasure(constraint, []) : "Object",
		Kind.Any or Kind.TextOrChars => "Object",
		Kind.Object or Kind.Delegate or Kind.Function => $"{type.Kind}:{type.Reference!.Unit}.{type.Reference.Name}/{(type.Kind == Kind.Function ? type.Reference.Arguments.Count : 0)}",
		Kind.Array when type.Element == Kind.Array => Erasure(type.Elements![0], typeParameters) + "[]",
		Kind.Array => Erasure(new IrType(type.Element, Reference: type.Reference), typeParameters) + "[]",
		Kind.UInt => nameof(Kind.Int),
		Kind.ULong or Kind.Packed => nameof(Kind.Long),
		_ => $"{type.Kind}",
	};
}
