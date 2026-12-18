using System.Diagnostics;

namespace InauguralSwim.Features;

/// <summary>
/// <c>TimeProvider</c> as .NET has it. <see cref="System"/> reads each target's monotonic clock, in microseconds in
/// TypeScript and Dart from the feature clock and in nanoseconds in Java from <c>System.nanoTime</c>, and its UTC time in
/// milliseconds. A host gives another clock by a subclass that overrides <see cref="GetTimestamp"/>,
/// <see cref="TimestampFrequency"/> and <see cref="GetUtcNow"/>. GetElapsedTime is .NET's.
/// </summary>
internal class TimeProvider
{
	public static TimeProvider System { get; } = new();

	public virtual long TimestampFrequency => Frequency();

	public virtual long GetTimestamp() => Timestamp();

	public virtual DateTimeOffset GetUtcNow() => DateTimeOffset.FromUnixTimeMilliseconds(UnixMilliseconds());

	public TimeSpan GetElapsedTime(long startingTimestamp) => GetElapsedTime(startingTimestamp, GetTimestamp());

	public TimeSpan GetElapsedTime(long startingTimestamp, long endingTimestamp) =>
		TimeSpan.FromTicks((long)((endingTimestamp - startingTimestamp) * (10_000_000.0 / TimestampFrequency)));

	[Bind("ts", "clockTimestamp()", Import = "{ clockTimestamp } from './clock.ts'")]
	[Bind("dart", "clockTimestamp()", Import = "clock.dart")]
	[Bind("java", "System.nanoTime()")]
	private static long Timestamp() => Stopwatch.GetTimestamp();

	[Bind("ts", "1000000n")]
	[Bind("dart", "1000000")]
	[Bind("java", "1000000000L")]
	private static long Frequency() => Stopwatch.Frequency;

	[Bind("ts", "BigInt(Date.now())")]
	[Bind("dart", "DateTime.now().millisecondsSinceEpoch")]
	[Bind("java", "System.currentTimeMillis()")]
	private static long UnixMilliseconds() => global::System.DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
}
