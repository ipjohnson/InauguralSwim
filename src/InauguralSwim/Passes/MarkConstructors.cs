namespace InauguralSwim;

/// <summary>
/// Gives each constructor of a type whose parameters are the types of an earlier constructor's in the output a last
/// parameter <c>boolean $overload</c>, for a target with overloads, and each <see cref="New"/>, <see cref="ThisCall"/>
/// and <see cref="BaseCall"/> that calls it the argument <c>false</c>. An enum is an int in the output, so constructors
/// of <c>(Kind kind, int line)</c> and <c>(Origin origin, int line)</c> are <c>(int, int)</c> and
/// <c>(int, int, boolean)</c>. A constructor whose types with that parameter are another constructor's takes another,
/// <c>$overload2</c>, until its types are its own. C# has no identifier with a <c>$</c>, so no name of the sources is the
/// parameter's.
/// </summary>
internal sealed class MarkConstructors : Pass
{
	public override string Name => "mark-constructors";

	public override bool Selects(Profile profile) => profile.Overloads;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var marks = new Dictionary<(string Unit, string Name), Dictionary<string, int>>();
		foreach (var unit in units)
		{
			foreach (var declaration in unit.Classes)
			{
				var types = declaration.Constructors.Select(constructor => NameErasedMethods.Types(constructor.Parameters, declaration.TypeParameters)).ToList();
				var taken = types.ToHashSet(StringComparer.Ordinal);
				if (taken.Count == types.Count)
					continue;

				var seen = new HashSet<string>(StringComparer.Ordinal);
				var counts = new Dictionary<string, int>(StringComparer.Ordinal);
				for (var i = 0; i < types.Count; i++)
				{
					if (seen.Add(types[i]))
						continue;
					var constructor = declaration.Constructors[i];
					var count = 1;
					while (!taken.Add(NameErasedMethods.Types([.. constructor.Parameters, .. Marks(count)], declaration.TypeParameters)))
						count++;
					counts[Key(constructor.Signature)] = count;
				}

				marks[(unit.Unit, declaration.Identifier)] = counts;
			}
		}

		if (marks.Count == 0)
			return units;
		var marker = new Marker(marks);
		return [.. units.Select(marker.Rewrite)];
	}

	private static string Key(IReadOnlyList<string> signature) => string.Join(",", signature);

	private static IEnumerable<Parameter> Marks(int count) =>
		Enumerable.Range(1, count).Select(index => new Parameter(index == 1 ? "$overload" : "$overload" + index, IrType.Bool));

	private sealed class Marker(Dictionary<(string Unit, string Name), Dictionary<string, int>> marks) : Rewriter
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
			return marks.TryGetValue((_unit, declaration.Identifier), out var counts)
				? rewritten with
				{
					Constructors = [.. rewritten.Constructors.Select(constructor => counts.TryGetValue(Key(constructor.Signature), out var count)
						? constructor with { Parameters = [.. constructor.Parameters, .. Marks(count)] }
						: constructor)],
				}
				: rewritten;
		}

		public override Expr Rewrite(New node)
		{
			var rewritten = (New)base.Rewrite(node);
			return rewritten with { Arguments = Marked(node.Owner, node.Signature, rewritten.Arguments) };
		}

		public override Stmt Rewrite(ThisCall node)
		{
			var rewritten = (ThisCall)base.Rewrite(node);
			return rewritten with { Arguments = Marked(node.Owner, node.Signature, rewritten.Arguments) };
		}

		public override Stmt Rewrite(BaseCall node)
		{
			var rewritten = (BaseCall)base.Rewrite(node);
			return rewritten with { Arguments = Marked(node.Owner, node.Signature, rewritten.Arguments) };
		}

		private IReadOnlyList<Expr> Marked(TypeReference owner, IReadOnlyList<string> signature, IReadOnlyList<Expr> arguments) =>
			marks.TryGetValue((owner.Unit, owner.Name), out var counts) && counts.TryGetValue(Key(signature), out var count)
				? [.. arguments, .. Enumerable.Repeat<Expr>(new Literal(false, IrType.Bool), count)]
				: arguments;
	}
}
