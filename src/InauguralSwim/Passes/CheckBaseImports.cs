namespace InauguralSwim;

/// <summary>
/// Refuses a class whose base names it, directly or through the types it names, for a target without base import
/// cycles. TypeScript runs a module's imports before the module, so a module that the base's imports reach and that
/// extends the base would run while the base is not defined. An interface and a delegate are imported as types and
/// run nothing. The pass rewrites nothing.
/// </summary>
internal sealed class CheckBaseImports : Pass
{
	public override string Name => "check-base-imports";

	public override bool Selects(Profile profile) => !profile.BaseImportCycles;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var classes = units.SelectMany(unit => unit.Classes).ToList();
		if (!classes.Any(declaration => declaration.Base is not null))
			return units;
		var imports = new Dictionary<string, List<string>>(StringComparer.Ordinal);
		foreach (var file in units.SelectMany(unit => unit.Files()))
			imports.TryAdd(file.Identifier, [.. References.Of([file]).Types.Where(type => !type.IsInterface && !type.IsDelegate && type.Name != file.Identifier).Select(type => type.Name)]);
		foreach (var declaration in classes.Where(declaration => declaration.Base is not null && declaration.Place is not null))
		{
			if (Reaches(imports, declaration.Base!.Name, declaration.Identifier))
			{
				problems.Add(Refuse(
					declaration.Place!, "load",
					$"{declaration.Base.Name} names {declaration.Identifier}, directly or through the types it names, and TypeScript would run {declaration.Identifier}, which extends {declaration.Base.Name}, before {declaration.Base.Name} is defined."));
			}
		}

		return units;
	}

	private static bool Reaches(Dictionary<string, List<string>> imports, string from, string to)
	{
		var seen = new HashSet<string>(StringComparer.Ordinal) { from };
		var next = new Queue<string>([from]);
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
