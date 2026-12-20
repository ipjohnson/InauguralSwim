namespace InauguralSwim.Features;

/// <summary>
/// <c>DateTimeOffset</c> of UTC, as <c>TimeProvider.GetUtcNow</c> and <c>FromUnixTimeMilliseconds</c> make it: a readonly
/// struct over its ticks since 0001-01-01, whose offset is zero. Its members are .NET's of the same names.
/// </summary>
internal readonly struct DateTimeOffset
{
	private const long TicksPerMillisecond = 10_000;
	private const long UnixEpochTicks = 621_355_968_000_000_000;
	private const long UnixEpochMilliseconds = UnixEpochTicks / TicksPerMillisecond;
	private const long MinMilliseconds = -UnixEpochMilliseconds;
	private const long MaxMilliseconds = 253_402_300_799_999;

	private readonly long _utcTicks;

	private DateTimeOffset(long utcTicks) => _utcTicks = utcTicks;

	public static DateTimeOffset UnixEpoch => new(UnixEpochTicks);

	public long UtcTicks => _utcTicks;

	public long Ticks => _utcTicks;

	public TimeSpan Offset => TimeSpan.Zero;

	public static DateTimeOffset FromUnixTimeMilliseconds(long milliseconds)
	{
		if (milliseconds < MinMilliseconds || milliseconds > MaxMilliseconds)
			throw new ArgumentOutOfRangeException(nameof(milliseconds));
		return new DateTimeOffset((milliseconds * TicksPerMillisecond) + UnixEpochTicks);
	}

	public long ToUnixTimeMilliseconds() => (_utcTicks / TicksPerMillisecond) - UnixEpochMilliseconds;

	public long ToUnixTimeSeconds() => (_utcTicks / (TicksPerMillisecond * 1000)) - (UnixEpochMilliseconds / 1000);
}
