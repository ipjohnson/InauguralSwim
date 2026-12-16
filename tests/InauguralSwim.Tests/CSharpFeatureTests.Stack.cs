namespace InauguralSwim.Tests;

/// <summary>Holds the feature stack, the list that replaces Stack&lt;T&gt;, to .NET's Stack&lt;T&gt;.</summary>
public sealed partial class CSharpFeatureTests
{
	/// <summary>
	/// The feature stack gives what Stack&lt;T&gt; gives for runs of random Push, Pop, Peek, TryPop, TryPeek and Clear,
	/// with its Count and its elements from the top after each, and throws InvalidOperationException where Stack&lt;T&gt;
	/// does.
	/// </summary>
	[VerifyTest]
	public void TheFeatureStackGivesWhatStackGives()
	{
		var differ = new List<string>();
		for (var seed = 0; seed < 200; seed++)
		{
			var random = new Random(seed);
			var expected = new System.Collections.Generic.Stack<int>();
			var actual = new InauguralSwim.Features.Stack<int>();
			for (var step = 0; step < 300 && differ.Count == 0; step++)
			{
				var value = random.Next(1000);
				var (want, got) = random.Next(13) switch
				{
					< 5 => (Run(() => { expected.Push(value); return 0; }), Run(() => { actual.Push(value); return 0; })),
					< 8 => (Run(expected.Pop), Run(actual.Pop)),
					8 => (Run(expected.Peek), Run(actual.Peek)),
					< 11 => (Run(() => expected.TryPop(out var taken) ? taken : -taken - 1), Run(() => actual.TryPop(out var taken, 0) ? taken : -taken - 1)),
					11 => (Run(() => expected.TryPeek(out var seen) ? seen : -seen - 1), Run(() => actual.TryPeek(out var seen, 0) ? seen : -seen - 1)),
					_ => (Run(() => { expected.Clear(); return 0; }), Run(() => { actual.Clear(); return 0; })),
				};
				var held = new List<int>();
				for (var i = 0; i < actual.Count; i++)
					held.Add(actual.At(i));
				want += $" {expected.Count}: {string.Join(',', expected)}";
				got += $" {actual.Count}: {string.Join(',', held)}";
				if (got != want)
					differ.Add($"Seed {seed}, step {step}: the feature gives {got}, and Stack gives {want}.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>The feature stack holds null as Stack&lt;string?&gt; does, and TryPop of an empty one writes the default it is given.</summary>
	[VerifyTest]
	public void TheFeatureStackHoldsNullAndWritesTheDefaultItIsGiven()
	{
		var stack = new InauguralSwim.Features.Stack<string?>();
		stack.Push(null);
		stack.Push("a");
		stack.Pop().Should().Be("a");
		stack.Peek().Should().BeNull();
		stack.TryPop(out var held, "absent").Should().BeTrue();
		held.Should().BeNull();
		stack.TryPop(out var none, "absent").Should().BeFalse();
		none.Should().Be("absent");
		stack.TryPeek(out var unseen, "absent").Should().BeFalse();
		unseen.Should().Be("absent");
	}
}
