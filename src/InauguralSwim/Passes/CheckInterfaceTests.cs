namespace InauguralSwim;

/// <summary>
/// Refuses a type test and <c>as</c> of an interface, for a target without interface types, as TypeScript erases an
/// interface and its <c>instanceof</c> takes a class. The pass rewrites nothing.
/// </summary>
internal sealed class CheckInterfaceTests : Pass
{
	public override string Name => "check-interface-tests";

	public override bool Selects(Profile profile) => !profile.InterfaceTypes;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var checker = new Checker(problems);
		foreach (var unit in units)
			checker.Rewrite(unit);
		return units;
	}

	private sealed class Checker(List<Problem> problems) : Rewriter
	{
		public override Expr Rewrite(TypeTest node)
		{
			Check(node.Tested, node.Place);
			return base.Rewrite(node);
		}

		public override Expr Rewrite(TypeAs node)
		{
			Check(node.Tested, node.Place);
			return base.Rewrite(node);
		}

		private void Check(TypeReference tested, Place place)
		{
			if (tested.IsInterface)
				problems.Add(Refuse(place, "expression", $"{tested.Name} is an interface, which TypeScript erases, so an object is not tested for it. Test for a class."));
		}
	}
}
