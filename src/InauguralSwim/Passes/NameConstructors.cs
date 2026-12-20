namespace InauguralSwim;

/// <summary>
/// Names each constructor of a type with several, for a target without overloads, and each <see cref="New"/>,
/// <see cref="ThisCall"/> and <see cref="BaseCall"/> that calls one. The name is <c>of</c> and the
/// <see cref="ConstructorDecl.Signature"/>, such as <c>ofIntArrayInt</c>, or <c>of</c>, the type's name and the
/// signature, such as <c>ofCircleInt</c>, where a class it extends has a constructor of the first name. A class that such
/// a type extends, and whose constructor takes a parameter, has its one constructor named too, because the type's
/// object is made before its named constructor runs, with no argument for its base. A class without a constructor that
/// extends a class with named ones gets a constructor that calls the base's without parameters. A constructor whose
/// name is a method's, as <c>ofInt</c> is <c>OfInt</c>'s, or a field's, an auto-property's included, of the type or of
/// a class it extends, is refused. The zero of a struct, <see cref="ConstructorDecl.IsZero"/>, keeps no name, so
/// <c>new S()</c> makes it.
/// </summary>
internal sealed class NameConstructors : Pass
{
	public override string Name => "name-constructors";

	public override bool Selects(Profile profile) => !profile.Overloads;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var classes = units.SelectMany(unit => unit.Classes.Select(declaration => (Key: (unit.Unit, declaration.Identifier), Declaration: declaration)))
			.GroupBy(pair => pair.Key).ToDictionary(group => group.Key, group => group.First().Declaration);
		var named = classes.Where(pair => pair.Value.Constructors.Count > 1).Select(pair => pair.Key).ToHashSet();
		if (named.Count == 0)
			return units;

		// A base whose constructor takes a parameter is named with the type, up to the first base that takes none.
		var next = new Queue<(string Unit, string Name)>(named);
		while (next.TryDequeue(out var key))
		{
			if (BaseOf(classes, classes[key]) is { } extended && extended.Value.Constructors.Any(constructor => constructor.Parameters.Count > 0) && named.Add(extended.Key))
				next.Enqueue(extended.Key);
		}

		var zeroed = classes.Where(pair => pair.Value.Constructors.Any(constructor => constructor.IsZero)).Select(pair => pair.Key).ToHashSet();
		var names = new Dictionary<(string Unit, string Name), Dictionary<string, string>>();
		foreach (var key in named)
			NamesOf(key, classes, named, names, problems);
		foreach (var (key, declaration) in classes.Where(pair => pair.Value.Constructors.Count == 0 && pair.Value.Kind != ClassKind.Interface && pair.Value.Place is not null))
		{
			if (BaseOf(classes, declaration) is { } extended && names.TryGetValue(extended.Key, out var given) && !given.ContainsKey(""))
				problems.Add(Refuse(declaration.Place!, "overload", $"{key.Identifier} declares no constructor and extends {extended.Key.Name}, whose constructors TypeScript and Dart name and which has none without parameters. Declare a constructor that calls one of them."));
		}

		var namer = new Namer(names, zeroed, classes);
		return [.. units.Select(namer.Rewrite)];
	}

	public static string Of(IReadOnlyList<string> signature) => "of" + string.Concat(signature);

	private static string Key(IReadOnlyList<string> signature) => string.Join(",", signature);

	private static KeyValuePair<(string Unit, string Name), ClassDecl>? BaseOf(Dictionary<(string Unit, string Name), ClassDecl> classes, ClassDecl declaration) =>
		declaration.Base is { } extended && classes.TryGetValue((extended.Unit, extended.Name), out var found) ? new((extended.Unit, extended.Name), found) : null;

	/// <summary>The name of each constructor of a type by its signature, after those of the classes it extends.</summary>
	private static Dictionary<string, string> NamesOf(
		(string Unit, string Name) key, Dictionary<(string Unit, string Name), ClassDecl> classes, HashSet<(string Unit, string Name)> named,
		Dictionary<(string Unit, string Name), Dictionary<string, string>> names, List<Problem> problems)
	{
		if (names.TryGetValue(key, out var given))
			return given;
		var declaration = classes[key];
		var above = new List<ClassDecl>();
		var taken = new HashSet<string>(StringComparer.Ordinal);
		for (var extended = BaseOf(classes, declaration); extended is { } found; extended = BaseOf(classes, found.Value))
		{
			above.Add(found.Value);
			if (named.Contains(found.Key))
				taken.UnionWith(NamesOf(found.Key, classes, named, names, problems).Values);
		}

		given = names[key] = new Dictionary<string, string>(StringComparer.Ordinal);
		foreach (var constructor in declaration.Constructors.Where(constructor => !constructor.IsZero))
		{
			var name = Of(constructor.Signature);
			if (taken.Contains(name))
				name = "of" + declaration.Identifier + string.Concat(constructor.Signature);
			given[Key(constructor.Signature)] = name;
			if (taken.Contains(name))
				problems.Add(Refuse(constructor.Place, "overload", $"The constructor {name} of {declaration.Identifier} has the name of a constructor of a class it extends."));
			else if (above.Prepend(declaration).Any(type => type.Methods.Any(method => method.Identifier.Length > 0 && char.ToLowerInvariant(method.Identifier[0]) + method.Identifier[1..] == name)))
				problems.Add(Refuse(constructor.Place, "overload", $"The constructor {name} has the name of a method of {declaration.Identifier}."));
			else if (above.Prepend(declaration).Any(type => type.Fields.Any(field => field.Identifier == name)))
				problems.Add(Refuse(constructor.Place, "overload", $"The constructor {name} has the name of a field of {declaration.Identifier}."));
		}

		return given;
	}

	private sealed class Namer(
		Dictionary<(string Unit, string Name), Dictionary<string, string>> names, HashSet<(string Unit, string Name)> zeroed, Dictionary<(string Unit, string Name), ClassDecl> classes) : Rewriter
	{
		private string _unit = "";

		public override LoweredUnit Rewrite(LoweredUnit unit)
		{
			_unit = unit.Unit;
			return base.Rewrite(unit);
		}

		public override ClassDecl Rewrite(ClassDecl declaration)
		{
			// C# gives a class without a constructor one that calls its base's without parameters, which is named here.
			if (declaration.Constructors.Count == 0 && declaration.Kind != ClassKind.Interface && declaration.Base is { } extended && declaration.Place is { } place
				&& Named(extended, []) is not null)
				declaration = declaration with { Constructors = [new ConstructorDecl([], [], [new BaseCall(extended, [], [])], place)] };
			var rewritten = base.Rewrite(declaration);
			return names.TryGetValue((_unit, declaration.Identifier), out var given)
				? rewritten with { Constructors = [.. rewritten.Constructors.Select(constructor => constructor.IsZero ? constructor : constructor with { Name = given[Key(constructor.Signature)] })] }
				: rewritten;
		}

		public override Expr Rewrite(New node) =>
			base.Rewrite(node.Signature.Count == 0 && zeroed.Contains((node.Owner.Unit, node.Owner.Name)) ? node : node with { Constructor = Named(node.Owner, node.Signature) });

		public override Stmt Rewrite(ThisCall node) => base.Rewrite(node with { Constructor = Named(node.Owner, node.Signature) });

		public override Stmt Rewrite(BaseCall node) => base.Rewrite(node with { Constructor = Named(node.Owner, node.Signature) });

		private string? Named(TypeReference owner, IReadOnlyList<string> signature) =>
			classes.ContainsKey((owner.Unit, owner.Name)) && names.TryGetValue((owner.Unit, owner.Name), out var given) ? given.GetValueOrDefault(Key(signature)) : null;
	}
}
