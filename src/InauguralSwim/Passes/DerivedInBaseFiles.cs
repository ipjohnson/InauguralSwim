namespace InauguralSwim;

/// <summary>
/// Gives a class whose base names it, directly or through the types it names, the file of its base, for a target without
/// base import cycles. TypeScript runs a module's imports before the module, so a module that the base's imports reach
/// and that extends the base would run while the base is not defined. In the base's module the class is written after
/// its base, whichever module runs first. A class that such a class extends and that names it is in that module too, so
/// the module holds the base and each class under it that it names, a base before the classes that extend it. An
/// interface and a delegate are imported as types and run nothing.
/// </summary>
internal sealed class DerivedInBaseFiles : Pass
{
	public override string Name => "derived-in-base-files";

	public override bool Selects(Profile profile) => !profile.BaseImportCycles;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		if (!units.Any(unit => unit.Classes.Any(declaration => declaration.Base is not null)))
			return units;
		var imports = new Dictionary<(string Unit, string Name), List<(string Unit, string Name)>>();
		foreach (var file in units.SelectMany(unit => unit.Files()))
		{
			imports.TryAdd(
				(file.Unit, file.Identifier),
				[.. References.Of([file]).Types.Where(type => !type.IsInterface && !type.IsDelegate && (type.Unit, type.Name) != (file.Unit, file.Identifier)).Select(type => (type.Unit, type.Name))]);
		}

		return [.. units.Select(unit => Host(unit, imports))];
	}

	/// <summary>The unit with the host of each class whose base names it: its base, or the host of its base.</summary>
	private static LoweredUnit Host(LoweredUnit unit, Dictionary<(string Unit, string Name), List<(string Unit, string Name)>> imports)
	{
		var named = unit.Classes
			.Where(declaration => declaration.Base is { } extended && extended.Unit == unit.Unit && Reaches(imports, (extended.Unit, extended.Name), (unit.Unit, declaration.Identifier)))
			.ToDictionary(declaration => declaration.Identifier, declaration => declaration.Base!, StringComparer.Ordinal);
		if (named.Count == 0)
			return unit;
		return unit with
		{
			Classes =
			[
				.. unit.Classes.Select(declaration =>
				{
					if (!named.TryGetValue(declaration.Identifier, out var host))
						return declaration;
					while (named.TryGetValue(host.Name, out var above))
						host = above;
					return declaration with { Host = host.Erased() };
				}),
			],
		};
	}

	private static bool Reaches(Dictionary<(string Unit, string Name), List<(string Unit, string Name)>> imports, (string Unit, string Name) from, (string Unit, string Name) to)
	{
		var seen = new HashSet<(string Unit, string Name)> { from };
		var next = new Queue<(string Unit, string Name)>([from]);
		while (next.TryDequeue(out var at))
		{
			foreach (var imported in imports.GetValueOrDefault(at) ?? [])
			{
				if (imported == to)
					return true;
				if (seen.Add(imported))
					next.Enqueue(imported);
			}
		}

		return false;
	}
}
