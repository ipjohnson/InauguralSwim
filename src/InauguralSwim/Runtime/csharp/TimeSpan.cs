namespace InauguralSwim.Features;

/// <summary>
/// <c>System.TimeSpan</c> as .NET has it: a count of ticks of 100 nanoseconds in a long. The subset declares no operator,
/// so each operator of .NET's is a static method named after it, as <c>Addition</c> of <c>op_Addition</c>, which the
/// transpiler calls, and <c>==</c> compares the struct's one field, as of any readonly struct. Each result and each
/// exception is .NET's.
/// </summary>
internal readonly struct TimeSpan
{
	private const long TicksPerMillisecond = 10_000;
	private const long TicksPerSecond = 10_000_000;
	private const long TicksPerHour = 36_000_000_000;
	private const long MaxMilliseconds = long.MaxValue / TicksPerMillisecond;
	private const long MinMilliseconds = long.MinValue / TicksPerMillisecond;
	private const long MaxSeconds = long.MaxValue / TicksPerSecond;
	private const long MinSeconds = long.MinValue / TicksPerSecond;
	private const long MaxHours = long.MaxValue / TicksPerHour;
	private const long MinHours = long.MinValue / TicksPerHour;

	private readonly long _ticks;

	internal TimeSpan(long ticks)
	{
		_ticks = ticks;
	}

	public static TimeSpan Zero => new(0);

	public static TimeSpan MaxValue => new(long.MaxValue);

	public static TimeSpan MinValue => new(long.MinValue);

	public long Ticks => _ticks;

	public double TotalSeconds => (double)_ticks / TicksPerSecond;

	public double TotalMilliseconds
	{
		get
		{
			var milliseconds = (double)_ticks / TicksPerMillisecond;
			if (milliseconds > MaxMilliseconds)
				return MaxMilliseconds;
			if (milliseconds < MinMilliseconds)
				return MinMilliseconds;
			return milliseconds;
		}
	}

	public static TimeSpan FromTicks(long value) => new(value);

	public static TimeSpan FromMilliseconds(long milliseconds) => FromUnits(milliseconds, TicksPerMillisecond, MinMilliseconds, MaxMilliseconds);

	public static TimeSpan FromMilliseconds(double value) => Interval(value, TicksPerMillisecond);

	public static TimeSpan FromSeconds(long seconds) => FromUnits(seconds, TicksPerSecond, MinSeconds, MaxSeconds);

	public static TimeSpan FromSeconds(double value) => Interval(value, TicksPerSecond);

	public static TimeSpan FromHours(int hours) => FromUnits(hours, TicksPerHour, MinHours, MaxHours);

	public static TimeSpan FromHours(double value) => Interval(value, TicksPerHour);

	public int CompareTo(TimeSpan value) => _ticks > value._ticks ? 1 : _ticks < value._ticks ? -1 : 0;

	public TimeSpan Duration()
	{
		if (_ticks == long.MinValue)
			throw new OverflowException("The duration cannot be returned for TimeSpan.MinValue because the absolute value of TimeSpan.MinValue exceeds the value of TimeSpan.MaxValue.");
		return new(_ticks >= 0 ? _ticks : -_ticks);
	}

	public static TimeSpan Addition(TimeSpan t1, TimeSpan t2)
	{
		// A long is exact in TypeScript and wraps elsewhere, so the sum is tested before it is made.
		if (t2._ticks > 0 ? t1._ticks > long.MaxValue - t2._ticks : t1._ticks < long.MinValue - t2._ticks)
			throw new OverflowException("TimeSpan overflowed because the duration is too long.");
		return new(t1._ticks + t2._ticks);
	}

	public static TimeSpan Subtraction(TimeSpan t1, TimeSpan t2)
	{
		if (t2._ticks < 0 ? t1._ticks > long.MaxValue + t2._ticks : t1._ticks < long.MinValue + t2._ticks)
			throw new OverflowException("TimeSpan overflowed because the duration is too long.");
		return new(t1._ticks - t2._ticks);
	}

	public static TimeSpan UnaryNegation(TimeSpan t)
	{
		if (t._ticks == long.MinValue)
			throw new OverflowException("Negating the minimum value of a twos complement number is invalid.");
		return new(-t._ticks);
	}

	public static TimeSpan Division(TimeSpan timeSpan, double divisor)
	{
		if (double.IsNaN(divisor))
			throw new ArgumentException("TimeSpan does not accept floating point Not-a-Number values.");
		return IntervalFromDoubleTicks(Math.Round(timeSpan._ticks / divisor));
	}

	public static bool LessThan(TimeSpan t1, TimeSpan t2) => t1._ticks < t2._ticks;

	public static bool LessThanOrEqual(TimeSpan t1, TimeSpan t2) => t1._ticks <= t2._ticks;

	public static bool GreaterThan(TimeSpan t1, TimeSpan t2) => t1._ticks > t2._ticks;

	public static bool GreaterThanOrEqual(TimeSpan t1, TimeSpan t2) => t1._ticks >= t2._ticks;

	/// <summary><c>new TimeSpan[count]</c>, whose elements are the zero, where an array of a readonly struct holds null.</summary>
	public static TimeSpan[] NewArray(int count)
	{
		var made = new TimeSpan[count];
		var zero = new TimeSpan(0);
		for (var i = 0; i < count; i++)
			made[i] = zero;
		return made;
	}

	private static TimeSpan FromUnits(long units, long ticksPerUnit, long minUnits, long maxUnits)
	{
		if (units > maxUnits || units < minUnits)
			throw new ArgumentOutOfRangeException(null, "TimeSpan overflowed because the duration is too long.");
		return new(units * ticksPerUnit);
	}

	private static TimeSpan Interval(double value, double scale)
	{
		if (double.IsNaN(value))
			throw new ArgumentException("TimeSpan does not accept floating point Not-a-Number values.");
		return IntervalFromDoubleTicks(value * scale);
	}

	private static TimeSpan IntervalFromDoubleTicks(double ticks)
	{
		if (ticks > long.MaxValue || ticks < long.MinValue || double.IsNaN(ticks))
			throw new OverflowException("TimeSpan overflowed because the duration is too long.");
		if (ticks == long.MaxValue)
			return MaxValue;
		return new((long)ticks);
	}
}
