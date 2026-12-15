namespace InauguralSwim.Tests;

/// <summary>Holds the feature queue, the ring buffer that replaces Queue&lt;T&gt;, to .NET's Queue&lt;T&gt;.</summary>
public sealed partial class CSharpFeatureTests
{
	/// <summary>
	/// The feature queue gives what Queue&lt;T&gt; gives for runs of random Enqueue, Dequeue, Peek, TryDequeue and Clear,
	/// with its Count and its elements from the head after each, as the ring grows and wraps, and throws
	/// InvalidOperationException where Queue&lt;T&gt; does.
	/// </summary>
	[VerifyTest]
	public void TheFeatureQueueGivesWhatQueueGives()
	{
		var differ = new List<string>();
		for (var seed = 0; seed < 200; seed++)
		{
			var random = new Random(seed);
			var expected = new System.Collections.Generic.Queue<int>();
			var actual = new InauguralSwim.Features.Queue<int>();
			for (var step = 0; step < 300 && differ.Count == 0; step++)
			{
				var value = random.Next(1000);
				var (want, got) = random.Next(12) switch
				{
					< 5 => (Run(() => { expected.Enqueue(value); return 0; }), Run(() => { actual.Enqueue(value); return 0; })),
					< 8 => (Run(expected.Dequeue), Run(actual.Dequeue)),
					8 => (Run(expected.Peek), Run(actual.Peek)),
					< 11 => (Run(() => expected.TryDequeue(out var taken) ? taken : -taken - 1), Run(() => actual.TryDequeue(out var taken, 0) ? taken : -taken - 1)),
					_ => (Run(() => { expected.Clear(); return 0; }), Run(() => { actual.Clear(); return 0; })),
				};
				var held = new List<int>();
				for (var i = 0; i < actual.Count; i++)
					held.Add(actual.At(i));
				want += $" {expected.Count}: {string.Join(',', expected)}";
				got += $" {actual.Count}: {string.Join(',', held)}";
				if (got != want)
					differ.Add($"Seed {seed}, step {step}: the feature gives {got}, and Queue gives {want}.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>The feature queue holds null as Queue&lt;string?&gt; does, and TryDequeue of an empty one writes the default it is given.</summary>
	[VerifyTest]
	public void TheFeatureQueueHoldsNullAndWritesTheDefaultItIsGiven()
	{
		var queue = new InauguralSwim.Features.Queue<string?>();
		queue.Enqueue("a");
		queue.Enqueue(null);
		queue.Dequeue().Should().Be("a");
		queue.Peek().Should().BeNull();
		queue.TryDequeue(out var held, "absent").Should().BeTrue();
		held.Should().BeNull();
		queue.TryDequeue(out var none, "absent").Should().BeFalse();
		none.Should().Be("absent");
	}

	private static string Run(Func<int> call)
	{
		try
		{
			return call().ToString(System.Globalization.CultureInfo.InvariantCulture);
		}
		catch (InvalidOperationException exception)
		{
			return exception.GetType().Name;
		}
	}
}
