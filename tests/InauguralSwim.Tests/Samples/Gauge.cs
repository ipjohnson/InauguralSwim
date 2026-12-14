namespace InauguralSwim.Tests.Samples;

/// <summary>Readings that may be missing: int?, double? and bool? with HasValue, Value, GetValueOrDefault and ??.</summary>
internal sealed class Gauge
{
	private int? _last;

	public double? Calibration { get; set; }

	public int Reads { get; private set; }

	public int? Last => _last;

	public void Record(int value)
	{
		_last = value;
		Reads++;
	}

	public int LastOr(int fallback) => _last ?? fallback;

	public double Scaled(int value) => value * (Calibration ?? 1.0);

	public static int? IndexOf(int[] values, int wanted)
	{
		for (var i = 0; i < values.Length; i++)
		{
			if (values[i] == wanted)
				return i;
		}

		return null;
	}

	public static double? Ratio(int a, int b) => b == 0 ? null : (double)a / b;

	public static bool? Order(int a, int b) => a == b ? null : a < b;

	public static int Total(int? a, int? b)
	{
		var sum = 0;
		if (a.HasValue)
			sum += a.Value;
		if (b is not null)
			sum += b.Value * 10;
		return sum + a.GetValueOrDefault() * 100 + b.GetValueOrDefault(7) * 1000;
	}
}
