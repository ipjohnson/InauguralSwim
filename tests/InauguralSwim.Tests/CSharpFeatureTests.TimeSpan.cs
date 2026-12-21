using System.Globalization;
using Ticked = InauguralSwim.Features.TimeSpan;

namespace InauguralSwim.Tests;

/// <summary>Holds the feature time_span, the struct that replaces System.TimeSpan, to .NET's TimeSpan.</summary>
public sealed partial class CSharpFeatureTests
{
	/// <summary>
	/// The feature time_span makes what TimeSpan makes from each count of ticks, milliseconds, seconds and hours, the
	/// edges of each range among them, and throws the exception TimeSpan throws for one out of range and for NaN.
	/// </summary>
	[VerifyTest]
	public void TheFeatureTimeSpanMakesWhatTimeSpanMakes()
	{
		var differ = new List<string>();
		foreach (var value in TimeSpanDoubles())
		{
			CompareTimeSpan(differ, $"FromMilliseconds({value})", () => TimeSpan.FromMilliseconds(value).Ticks, () => Ticked.FromMilliseconds(value).Ticks);
			CompareTimeSpan(differ, $"FromSeconds({value})", () => TimeSpan.FromSeconds(value).Ticks, () => Ticked.FromSeconds(value).Ticks);
			CompareTimeSpan(differ, $"FromHours({value})", () => TimeSpan.FromHours(value).Ticks, () => Ticked.FromHours(value).Ticks);
		}

		foreach (var value in TimeSpanLongs())
		{
			CompareTimeSpan(differ, $"FromTicks({value})", () => TimeSpan.FromTicks(value).Ticks, () => Ticked.FromTicks(value).Ticks);
			CompareTimeSpan(differ, $"FromMilliseconds({value}L)", () => TimeSpan.FromMilliseconds(value).Ticks, () => Ticked.FromMilliseconds(value).Ticks);
			CompareTimeSpan(differ, $"FromSeconds({value}L)", () => TimeSpan.FromSeconds(value).Ticks, () => Ticked.FromSeconds(value).Ticks);
			var hours = (int)Math.Clamp(value, int.MinValue, int.MaxValue);
			CompareTimeSpan(differ, $"FromHours({hours})", () => TimeSpan.FromHours(hours).Ticks, () => Ticked.FromHours(hours).Ticks);
		}

		CompareTimeSpan(differ, "MaxValue", () => TimeSpan.MaxValue.Ticks, () => Ticked.MaxValue.Ticks);
		CompareTimeSpan(differ, "MinValue", () => TimeSpan.MinValue.Ticks, () => Ticked.MinValue.Ticks);
		CompareTimeSpan(differ, "Zero", () => TimeSpan.Zero.Ticks, () => Ticked.Zero.Ticks);
		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The feature time_span gives what TimeSpan gives for TotalSeconds, TotalMilliseconds, Duration, CompareTo, equality
	/// and each operator of pairs of counts of ticks, the edges of a long among them, and throws where TimeSpan throws.
	/// </summary>
	[VerifyTest]
	public void TheFeatureTimeSpanComputesWhatTimeSpanComputes()
	{
		var differ = new List<string>();
		var longs = TimeSpanLongs().ToList();
		foreach (var a in longs)
		{
			var (expected, actual) = (TimeSpan.FromTicks(a), Ticked.FromTicks(a));
			CompareTimeSpan(differ, $"{a}.TotalSeconds", () => expected.TotalSeconds, () => actual.TotalSeconds);
			CompareTimeSpan(differ, $"{a}.TotalMilliseconds", () => expected.TotalMilliseconds, () => actual.TotalMilliseconds);
			CompareTimeSpan(differ, $"{a}.Duration()", () => expected.Duration().Ticks, () => actual.Duration().Ticks);
			foreach (var divisor in new[] { 2.0, -2.0, 3.0, 0.5, 1e-300, 0.0, -0.0, double.NaN, double.PositiveInfinity, 1e300 })
				CompareTimeSpan(differ, $"{a} / {divisor}", () => (expected / divisor).Ticks, () => Ticked.Division(actual, divisor).Ticks);
			CompareTimeSpan(differ, $"-{a}", () => (-expected).Ticks, () => Ticked.UnaryNegation(actual).Ticks);
			foreach (var b in longs)
			{
				var (other, theirs) = (TimeSpan.FromTicks(b), Ticked.FromTicks(b));
				var pair = $"{a}, {b}";
				CompareTimeSpan(differ, $"{pair}: +", () => (expected + other).Ticks, () => Ticked.Addition(actual, theirs).Ticks);
				CompareTimeSpan(differ, $"{pair}: -", () => (expected - other).Ticks, () => Ticked.Subtraction(actual, theirs).Ticks);
				CompareTimeSpan(differ, $"{pair}: CompareTo", () => expected.CompareTo(other), () => actual.CompareTo(theirs));
				var orders = $"{expected < other} {expected <= other} {expected > other} {expected >= other} {expected == other}";
				var given = $"{Ticked.LessThan(actual, theirs)} {Ticked.LessThanOrEqual(actual, theirs)} {Ticked.GreaterThan(actual, theirs)} {Ticked.GreaterThanOrEqual(actual, theirs)} {actual.Equals(theirs)}";
				if (orders != given)
					differ.Add($"{pair}: the feature orders {given}, and TimeSpan {orders}.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>NewArray of the feature time_span holds the zero in each element, as new TimeSpan[n] does.</summary>
	[VerifyTest]
	public void TheFeatureTimeSpanMakesAnArrayOfZeros()
	{
		var made = Ticked.NewArray(3);
		made.Should().HaveCount(3);
		made.Should().OnlyContain(element => element.Ticks == 0);
	}

	/// <summary>Counts of ticks: the edges of a long, of each unit's range and of a double's exact integers, and random ones of each size.</summary>
	private static IEnumerable<long> TimeSpanLongs()
	{
		long[] edges =
		[
			0, 1, -1, 9999, 10000, 10001, long.MaxValue, long.MinValue, long.MaxValue - 1, long.MinValue + 1,
			long.MaxValue / 10_000, long.MinValue / 10_000, long.MaxValue / 10_000 + 1, long.MinValue / 10_000 - 1,
			long.MaxValue / 10_000_000, long.MinValue / 10_000_000, long.MaxValue / 10_000_000 + 1, long.MinValue / 10_000_000 - 1,
			long.MaxValue / 36_000_000_000, long.MinValue / 36_000_000_000, long.MaxValue / 36_000_000_000 + 1, long.MinValue / 36_000_000_000 - 1,
			1L << 53, (1L << 53) + 1, -(1L << 53) - 1, long.MaxValue / 2, long.MinValue / 2,
		];
		foreach (var edge in edges)
			yield return edge;
		var random = new Random(7);
		for (var bits = 1; bits < 64; bits += 3)
			yield return random.NextInt64(-(1L << bits), 1L << bits);
	}

	/// <summary>Counts of a unit: NaN, the infinities, the edges of a long's ticks, fractions that truncate, and random ones of each size.</summary>
	private static IEnumerable<double> TimeSpanDoubles()
	{
		double[] edges =
		[
			0, -0.0, 0.5, -0.5, 1.5, 0.3333, 1e-7, 1.234e-7, -1.234e-7, 0.00005, 250, 1e300, -1e300, double.NaN,
			double.PositiveInfinity, double.NegativeInfinity, long.MaxValue / 1e4, long.MinValue / 1e4, long.MaxValue / 1e7,
			long.MinValue / 1e7, long.MaxValue / 3.6e10, long.MinValue / 3.6e10, 922337203685.4775, -922337203685.4775,
			Math.BitDecrement(long.MaxValue / 1e7), Math.BitIncrement(long.MinValue / 1e7),
		];
		foreach (var edge in edges)
			yield return edge;
		var random = new Random(11);
		for (var exponent = -8; exponent < 16; exponent++)
			yield return (random.NextDouble() * 2 - 1) * Math.Pow(10, exponent);
	}

	private static void CompareTimeSpan<T>(List<string> differ, string call, Func<T> expected, Func<T> actual)
	{
		var (want, got) = (TimeSpanOutcome(expected), TimeSpanOutcome(actual));
		if (want != got)
			differ.Add($"{call}: the feature gives {got}, and TimeSpan gives {want}.");
	}

	private static string TimeSpanOutcome<T>(Func<T> call)
	{
		try
		{
			return string.Format(CultureInfo.InvariantCulture, "{0}", call());
		}
		catch (Exception exception) when (exception is OverflowException or ArgumentException)
		{
			return exception.GetType().Name;
		}
	}
}
