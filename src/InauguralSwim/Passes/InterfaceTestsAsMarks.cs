namespace InauguralSwim;

/// <summary>
/// Gives each class that implements an interface that a type test or <c>as</c> names a getter that is true, for a target
/// without interface types, as TypeScript erases an interface and its <c>instanceof</c> takes a class. The getter is
/// <c>is</c> and the interface's name, such as <c>isIRanked</c>, and the test reads it, as its
/// <see cref="TypeTest.Mark"/>. A class has the getter when it lists the interface or one that extends it, and no class
/// it extends has it already. A class with a member of the getter's name is refused, and so is a test of a generic
/// interface, whose type arguments the target erases.
/// </summary>
internal sealed class InterfaceTestsAsMarks : Pass
{
	public override string Name => "interface-tests-as-marks";

	public override bool Selects(Profile profile) => !profile.InterfaceTypes;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var finder = new Finder(problems);
		foreach (var unit in units)
			finder.Rewrite(unit);
		if (finder.Tested.Count == 0)
			return units;

		var classes = units.SelectMany(unit => unit.Classes.Select(declaration => (Key: (unit.Unit, declaration.Identifier), Declaration: declaration)))
			.GroupBy(pair => pair.Key).ToDictionary(group => group.Key, group => group.First().Declaration);
		var marker = new Marker(finder.Tested, classes, problems);
		return [.. units.Select(marker.Rewrite)];
	}

	/// <summary>The getter's name in the output for an interface, by the interface's name in C#.</summary>
	private static string MarkOf(string name) => "is" + name;

	private sealed class Finder(List<Problem> problems) : Rewriter
	{
		public HashSet<(string Unit, string Name)> Tested { get; } = [];

		public override Expr Rewrite(TypeTest node)
		{
			Find(node.Tested, node.Place);
			return base.Rewrite(node);
		}

		public override Expr Rewrite(TypeAs node)
		{
			Find(node.Tested, node.Place);
			return base.Rewrite(node);
		}

		private void Find(TypeReference tested, Place place)
		{
			if (!tested.IsInterface)
				return;
			if (tested.Arguments.Count > 0 || tested.IsNative || tested.Feature is not null || tested.Bound is not null)
				problems.Add(Refuse(place, "expression", $"{tested.Name} is an interface, which TypeScript erases, and it is generic, native or of the runtime, so no class has a getter that a test reads. Test for a class."));
			else
				Tested.Add((tested.Unit, tested.Name));
		}
	}

	private sealed class Marker(HashSet<(string Unit, string Name)> tested, Dictionary<(string Unit, string Name), ClassDecl> classes, List<Problem> problems) : Rewriter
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
			if (declaration.Kind == ClassKind.Interface)
				return rewritten;
			var own = Implemented(declaration);
			for (var above = BaseOf(declaration); above is not null && own.Count > 0; above = BaseOf(above))
				own.ExceptWith(Implemented(above));
			if (own.Count == 0)
				return rewritten;
			var methods = rewritten.Methods.ToList();
			foreach (var (_, name) in own.OrderBy(pair => pair.Unit, StringComparer.Ordinal).ThenBy(pair => pair.Name, StringComparer.Ordinal))
			{
				var mark = MarkOf(name);
				if (declaration.Place is { } place && Lineage(declaration).Any(type => type.Methods.Any(method => Emitter.Camel(method.Identifier) == mark) || type.Fields.Any(field => field.Identifier == mark)))
					problems.Add(Refuse(place, "expression", $"{declaration.Identifier} implements {name}, which a type test names, so TypeScript gives it the getter {mark}, and it or a class it extends has a member of that name."));
				methods.Add(new MethodDecl(mark, [], IrType.Bool, false, false, true, [new ReturnValue(new Literal(true, IrType.Bool))]) { IsField = true });
			}

			return rewritten with { Methods = methods };
		}

		public override Expr Rewrite(TypeTest node) => base.Rewrite(tested.Contains((node.Tested.Unit, node.Tested.Name)) && node.Tested.IsInterface ? node with { Mark = MarkOf(node.Tested.Name) } : node);

		public override Expr Rewrite(TypeAs node) => base.Rewrite(tested.Contains((node.Tested.Unit, node.Tested.Name)) && node.Tested.IsInterface ? node with { Mark = MarkOf(node.Tested.Name) } : node);

		private ClassDecl? BaseOf(ClassDecl declaration) =>
			declaration.Base is { } extended && classes.TryGetValue((extended.Unit, extended.Name), out var found) ? found : null;

		private IEnumerable<ClassDecl> Lineage(ClassDecl declaration)
		{
			for (var at = declaration; at is not null; at = BaseOf(at))
				yield return at;
		}

		/// <summary>The tested interfaces that a class lists, or that an interface it lists extends.</summary>
		private HashSet<(string Unit, string Name)> Implemented(ClassDecl declaration)
		{
			var found = new HashSet<(string Unit, string Name)>();
			var seen = new HashSet<(string Unit, string Name)>();
			var next = new Queue<TypeReference>(declaration.Interfaces);
			while (next.TryDequeue(out var listed))
			{
				var key = (listed.Unit, listed.Name);
				if (!seen.Add(key))
					continue;
				if (tested.Contains(key))
					found.Add(key);
				if (classes.TryGetValue(key, out var extended))
				{
					foreach (var parent in extended.Interfaces)
						next.Enqueue(parent);
				}
			}

			return found;
		}
	}
}
