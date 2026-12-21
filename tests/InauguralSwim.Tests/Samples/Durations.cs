namespace InauguralSwim.Tests.Samples;

/// <summary>A keyframe at a time, a record compared by its fields, its TimeSpan's ticks included.</summary>
internal sealed record Cue(TimeSpan At, string Name);

/// <summary>A view at a time, a readonly record struct that holds a TimeSpan.</summary>
internal readonly record struct Pose(TimeSpan At, double Scale);

/// <summary>
/// TimeSpan as STM's animations use it, the struct of the feature time_span in every target: made from seconds,
/// milliseconds and ticks, added, subtracted, negated, compared, read as ticks and seconds, held nullable, in fields,
/// lists, tuples, arrays, records and dictionaries, and its overflows.
/// </summary>
internal sealed class Durations
{
	private static readonly TimeSpan Step = TimeSpan.FromMilliseconds(1);

	private TimeSpan? _hold;
	private TimeSpan _end;

	public static int Probe()
	{
		var sum = Builds();
		sum = Mix(sum, Compares());
		sum = Mix(sum, Holds());
		sum = Mix(sum, Collects());
		sum = Mix(sum, Overflows());
		return sum;
	}

	/// <summary>FromSeconds of a double and of an int, FromMilliseconds, FromHours, FromTicks, Zero, MaxValue and MinValue, and what they read.</summary>
	private static int Builds()
	{
		var sum = 0;
		TimeSpan[] made =
		[
			TimeSpan.FromSeconds(1.5), TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(-0.0000001234), TimeSpan.FromMilliseconds(250),
			TimeSpan.FromMilliseconds(0.3333), TimeSpan.FromHours(1), TimeSpan.FromTicks(123456789), TimeSpan.Zero, TimeSpan.MaxValue, Step,
			TimeSpan.MinValue,
		];
		foreach (var time in made)
		{
			sum = Mix(sum, (int)(time.Ticks % 1000003));
			sum = Mix(sum, (int)Math.Round(time.TotalSeconds * 1000 % 1000003));
			sum = Mix(sum, (int)(time.TotalMilliseconds % 1000003));
			sum = Mix(sum, (int)(time.Ticks / TimeSpan.TicksPerMillisecond % 1000));
		}

		return Mix(sum, Seconds(TimeSpan.FromMilliseconds(1250)) > 1.2 ? 1 : 2);
	}

	/// <summary>+, -, unary -, +=, -=, the orders, ==, !=, CompareTo, Duration and a property pattern of Ticks.</summary>
	private static int Compares()
	{
		var sum = 0;
		var a = TimeSpan.FromMilliseconds(400);
		var b = TimeSpan.FromSeconds(0.25);
		var total = TimeSpan.Zero;
		total += a;
		total += b;
		total -= Step;
		sum = Mix(sum, (int)total.Ticks);
		sum = Mix(sum, (int)(a + b).Ticks);
		sum = Mix(sum, (int)(a - b).Ticks);
		sum = Mix(sum, (int)(-a).Ticks);
		sum = Mix(sum, (int)(b - a).Duration().Ticks);
		sum = Mix(sum, (int)(a + (b - a) / 2).Ticks);
		sum = Mix(sum, (int)(TimeSpan.FromTicks(5) / 2).Ticks);
		sum = Mix(sum, (int)(TimeSpan.FromTicks(7) / -2.0).Ticks);
		sum = Mix(sum, a < b ? 1 : 2);
		sum = Mix(sum, a <= TimeSpan.FromTicks(a.Ticks) ? 1 : 2);
		sum = Mix(sum, a > b ? 1 : 2);
		sum = Mix(sum, b >= a ? 1 : 2);
		sum = Mix(sum, a == TimeSpan.FromTicks(4000000) ? 1 : 2);
		sum = Mix(sum, a != b ? 1 : 2);
		sum = Mix(sum, a.Equals(b) ? 1 : 2);
		sum = Mix(sum, a.CompareTo(b) * 10 + b.CompareTo(a) * 3 + a.CompareTo(a));
		sum = Mix(sum, Max(a, b) == a ? 1 : 2);
		sum = Mix(sum, a is { Ticks: > 0 } ? 1 : 2);
		sum = Mix(sum, -a is { Ticks: > 0 } ? 1 : 2);
		return sum;
	}

	/// <summary>A nullable TimeSpan with ??, ??= and HasValue, a field without a value, and default of a parameter.</summary>
	private static int Holds()
	{
		var durations = new Durations();
		var sum = Mix(0, (int)durations._end.Ticks);
		sum = Mix(sum, durations._hold.HasValue ? 1 : 2);
		sum = Mix(sum, (int)(durations._hold ?? TimeSpan.FromSeconds(1)).Ticks);
		durations._hold ??= TimeSpan.Zero;
		sum = Mix(sum, durations._hold.HasValue ? 1 : 2);
		durations._end = durations._hold.Value + TimeSpan.FromMilliseconds(5);
		sum = Mix(sum, (int)durations._end.Ticks);
		TimeSpan? none = null;
		sum = Mix(sum, none is null ? 1 : 2);
		sum = Mix(sum, (int)After(Step).Ticks);
		sum = Mix(sum, (int)After(Step, TimeSpan.FromTicks(7)).Ticks);
		return sum;
	}

	/// <summary>A list of TimeSpans, a list of tuples, an array with a count, records, record structs and a dictionary of them.</summary>
	private static int Collects()
	{
		var sum = 0;
		var times = new List<TimeSpan> { TimeSpan.FromSeconds(2), TimeSpan.Zero, TimeSpan.FromMilliseconds(5) };
		times.Sort((x, y) => x.CompareTo(y));
		foreach (var time in times)
			sum = Mix(sum, (int)time.Ticks);
		var keys = new List<(TimeSpan At, double Factor)> { (TimeSpan.Zero, 1), (TimeSpan.FromSeconds(1), 0.5) };
		foreach (var (at, factor) in keys)
			sum = Mix(sum, (int)(at.TotalSeconds * 100 + factor * 10));
		var begins = new TimeSpan[3];
		sum = Mix(sum, (int)begins[2].Ticks);
		for (var i = 0; i < begins.Length; i++)
			begins[i] = TimeSpan.FromTicks(i * 10) + Step;
		sum = Mix(sum, (int)begins[2].Ticks);
		var cue = new Cue(TimeSpan.FromSeconds(1), "a");
		sum = Mix(sum, cue == new Cue(TimeSpan.FromMilliseconds(1000), "a") ? 1 : 2);
		sum = Mix(sum, cue == new Cue(TimeSpan.FromMilliseconds(999), "a") ? 1 : 2);
		var pose = new Pose(TimeSpan.FromSeconds(1), 2);
		sum = Mix(sum, pose == new Pose(TimeSpan.FromTicks(10000000), 2) ? 1 : 2);
		var landed = new Dictionary<string, TimeSpan>(StringComparer.Ordinal) { ["a"] = TimeSpan.FromSeconds(3) };
		sum = Mix(sum, landed.TryGetValue("a", out var found) ? (int)found.Ticks : -1);
		sum = Mix(sum, landed.TryGetValue("b", out var missing) ? 1 : (int)missing.Ticks + 2);
		var seen = new HashSet<TimeSpan> { TimeSpan.FromSeconds(1), TimeSpan.FromMilliseconds(1000), Step };
		return Mix(sum, seen.Count);
	}

	/// <summary>The overflows of a sum, a difference, a negation, Duration, FromSeconds and FromHours, and NaN.</summary>
	private static int Overflows()
	{
		var sum = 0;
		sum = Mix(sum, Ending(() => TimeSpan.MaxValue + Step));
		sum = Mix(sum, Ending(() => -TimeSpan.MaxValue - TimeSpan.FromTicks(1)));
		sum = Mix(sum, Ending(() => -TimeSpan.MaxValue - Step));
		sum = Mix(sum, Ending(() => -(-TimeSpan.MaxValue - TimeSpan.FromTicks(1))));
		sum = Mix(sum, Ending(() => (-TimeSpan.MaxValue - TimeSpan.FromTicks(1)).Duration()));
		sum = Mix(sum, Ending(() => TimeSpan.FromSeconds(1e300)));
		sum = Mix(sum, Ending(() => TimeSpan.FromSeconds(double.NaN)));
		sum = Mix(sum, Ending(() => Step / double.NaN));
		sum = Mix(sum, Ending(() => TimeSpan.MaxValue / 0.5));
		sum = Mix(sum, Ending(() => TimeSpan.FromHours(int.MaxValue)));
		sum = Mix(sum, Ending(() => TimeSpan.MinValue - Step));
		sum = Mix(sum, Ending(() => -TimeSpan.MinValue));
		sum = Mix(sum, Ending(() => TimeSpan.MinValue.Duration()));
		sum = Mix(sum, TimeSpan.MinValue < -TimeSpan.MaxValue ? 1 : 2);
		return Mix(sum, Ending(() => TimeSpan.MaxValue - Step));
	}

	private static int Ending(Func<TimeSpan> make)
	{
		try
		{
			return (int)(make().Ticks % 1000);
		}
		catch (ArgumentException)
		{
			return -1;
		}
		catch
		{
			return -2;
		}
	}

	private static TimeSpan Max(TimeSpan a, TimeSpan b) => a > b ? a : b;

	private static TimeSpan After(TimeSpan at, TimeSpan from = default) => at + from;

	private static double Seconds(TimeSpan time) => time.Ticks / (double)TimeSpan.TicksPerSecond;

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
