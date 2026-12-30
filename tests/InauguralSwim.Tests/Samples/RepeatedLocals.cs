namespace InauguralSwim.Tests.Samples;

/// <summary>A rule of a style sheet, whose classes a switch tells apart.</summary>
internal abstract class SheetRule
{
}

internal sealed class PlainRule(int weight) : SheetRule
{
	public int Weight { get; } = weight;
}

internal sealed class NestedRules(List<PlainRule> rules) : SheetRule
{
	public List<PlainRule> Rules { get; } = rules;
}

/// <summary>An exception with a number that its catch clause reads.</summary>
internal sealed class SheetException : Exception
{
	public SheetException(int weight)
		: base("sheet")
	{
		Weight = weight;
	}

	public int Weight { get; }
}

/// <summary>
/// Locals of one name whose scopes in C# are apart, and which the output declares in one block or one in the scope of the
/// other, because it declares the local of a pattern and of out var before its statement.
/// </summary>
internal static class RepeatedLocals
{
	private static Stack<PlainRule> Stacked(params int[] weights)
	{
		var rules = new Stack<PlainRule>();
		foreach (var weight in weights)
			rules.Push(new PlainRule(weight));
		return rules;
	}

	/// <summary>A foreach in a section whose switch has a pattern's local of the name, as SvgWriter.AppendStyle of STM.</summary>
	private static int Weigh(List<SheetRule> sheet)
	{
		var sum = 0;
		foreach (var rule in sheet)
		{
			switch (rule)
			{
				case PlainRule plain when plain.Weight > 1:
					sum = sum * 31 + plain.Weight;
					break;
				case NestedRules nested:
					foreach (var plain in nested.Rules)
						sum = sum * 17 + plain.Weight;
					break;
			}
		}

		return sum;
	}

	/// <summary>A pattern's local in a loop after a while whose out var has the name, as CssDocument.Reorder of STM.</summary>
	private static int Reorder(Stack<PlainRule> rules)
	{
		var places = new PlainRule?[4];
		var end = 0;
		while (rules.TryPop(out var rule))
			places[end++] = rule;
		var sum = 0;
		for (var i = places.Length - 1; i >= 0; i--)
		{
			if (places[i] is { } rule)
				sum = sum * 31 + rule.Weight;
		}

		return sum;
	}

	/// <summary>Statements of one block that each declare a local of the name: out var, a pattern, a foreach, a for and a local with the name the output may give.</summary>
	private static int InOneBlock(Stack<PlainRule> first, Stack<PlainRule> second, SheetRule third, SheetRule fourth)
	{
		var sum = 0;
		while (first.TryPop(out var rule))
			sum = sum * 5 + rule.Weight;
		while (second.TryPop(out var rule))
		{
			var rule_2 = rule.Weight + 1;
			sum = sum * 5 + rule.Weight * rule_2;
		}

		switch (third)
		{
			case PlainRule rule:
				sum = sum * 5 + rule.Weight;
				break;
		}

		switch (fourth)
		{
			case NestedRules rule:
				sum = sum * 5 + rule.Rules.Count;
				break;
		}

		foreach (var rule in Stacked(8, 9))
			sum = sum * 5 + rule.Weight;
		for (var rule = 0; rule < 3; rule++)
			sum = sum * 5 + rule;
		return sum;
	}

	/// <summary>A lambda's parameter with the name of the local whose value it finds, and one with the name of a captured local that changes.</summary>
	private static int InLambdas(List<PlainRule> rules, int weight)
	{
		if (rules.Find(rule => rule.Weight == weight) is not { } rule)
			return -1;
		var count = 1;
		count += rules.Count;
		Func<int, int> scaled = value => value * count;
		Func<int, int> counted = count => scaled(count) + rule.Weight;
		return counted(rule.Weight) * 31 + count;
	}

	/// <summary>
	/// A local function whose local has the name of the local that a function it calls captures, which takes the captured
	/// one, and a try whose exception has the name of a pattern's local.
	/// </summary>
	private static int InFunctions(int seed, SheetRule rule)
	{
		var total = seed;
		var error = 0;
		while (rule is PlainRule { Weight: > 2 } caught && error < caught.Weight)
			error++;
		try
		{
			if (seed > 100)
				throw new SheetException(seed);
		}
		catch (SheetException caught)
		{
			error += caught.Weight;
		}

		Outer(3);
		Outer(4);
		return total * 31 + error;

		void Add(int value) => total += value;

		void Outer(int step)
		{
			for (var i = 0; i < 2; i++)
			{
				var total = step * 10 + i;
				foreach (var value in new[] { 1, i })
					error += value;
				Add(value: total);
			}
		}
	}

	public static int ProbeSwitch() =>
		Weigh([new PlainRule(5), new NestedRules([new PlainRule(3), new PlainRule(1)]), new PlainRule(1), new PlainRule(7)]);

	public static int ProbeOutThenPattern() => Reorder(Stacked(4, 5, 6));

	public static int ProbeOneBlock() => InOneBlock(Stacked(2, 3), Stacked(4, 5), new PlainRule(6), new NestedRules([new PlainRule(7)]));

	public static int ProbeLambdas()
	{
		var rules = new List<PlainRule> { new(2), new(9) };
		return InLambdas(rules, 9) * 31 + InLambdas(rules, 4);
	}

	public static int ProbeFunctions() => InFunctions(7, new PlainRule(5)) * 31 + InFunctions(101, new NestedRules([]));
}
