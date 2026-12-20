using Canceled = InauguralSwim.Features.OperationCanceledException;
using Clock = InauguralSwim.Features.TimeProvider;
using Instant = InauguralSwim.Features.DateTimeOffset;
using Source = InauguralSwim.Features.CancellationTokenSource;
using Token = InauguralSwim.Features.CancellationToken;

namespace InauguralSwim.Tests;

/// <summary>
/// Holds the features cancellation_token, cancellation_token_source, operation_canceled_exception, date_time_offset and
/// time_provider to the types of .NET they replace.
/// </summary>
public sealed partial class CSharpFeatureTests
{
	/// <summary>
	/// The token and the source of the features give what .NET's give before and after Cancel, of None, default and
	/// new CancellationToken(bool), of a source linked to one token and to two, and of CancelAfter of a delay that has
	/// not passed and of the infinite delay, and ThrowIfCancellationRequested throws as .NET's does.
	/// </summary>
	[VerifyTest]
	public void TheFeatureTokenAndSourceCancelAsDotNetsDo()
	{
		var expected = new List<string>();
		var source = new CancellationTokenSource();
		var other = new CancellationTokenSource();
		var linked = CancellationTokenSource.CreateLinkedTokenSource(source.Token);
		var both = CancellationTokenSource.CreateLinkedTokenSource(other.Token, source.Token);
		var later = new CancellationTokenSource(TimeSpan.FromHours(1));
		var never = new CancellationTokenSource();
		never.CancelAfter(-1);
		expected.Add(Flags(CancellationToken.None.CanBeCanceled, CancellationToken.None.IsCancellationRequested, default(CancellationToken).CanBeCanceled, new CancellationToken(true).IsCancellationRequested, new CancellationToken(false).CanBeCanceled));
		expected.Add(Flags(source.IsCancellationRequested, source.Token.CanBeCanceled, linked.IsCancellationRequested, both.IsCancellationRequested, later.IsCancellationRequested, never.IsCancellationRequested));
		expected.Add(Throws(source.Token.ThrowIfCancellationRequested));
		source.Cancel();
		expected.Add(Flags(source.IsCancellationRequested, source.Token.IsCancellationRequested, linked.IsCancellationRequested, linked.Token.IsCancellationRequested, both.IsCancellationRequested, other.IsCancellationRequested));
		expected.Add(Throws(source.Token.ThrowIfCancellationRequested));
		expected.Add(Throws(() => never.CancelAfter(-2)));
		expected.Add(Throws(() => never.CancelAfter(TimeSpan.FromMilliseconds(-2))));
		expected.Add(Throws(() => never.CancelAfter(TimeSpan.FromMilliseconds(uint.MaxValue))));

		var actual = new List<string>();
		var made = new Source();
		var made2 = new Source();
		var madeLinked = Source.CreateLinkedTokenSource(made.Token);
		var madeBoth = Source.CreateLinkedTokenSource(made2.Token, made.Token);
		var madeLater = new Source(Features.TimeSpan.FromHours(1));
		var madeNever = new Source();
		madeNever.CancelAfter(-1);
		actual.Add(Flags(Token.None.CanBeCanceled, Token.None.IsCancellationRequested, default(Token).CanBeCanceled, new Token(true).IsCancellationRequested, new Token(false).CanBeCanceled));
		actual.Add(Flags(made.IsCancellationRequested, made.Token.CanBeCanceled, madeLinked.IsCancellationRequested, madeBoth.IsCancellationRequested, madeLater.IsCancellationRequested, madeNever.IsCancellationRequested));
		actual.Add(Throws(made.Token.ThrowIfCancellationRequested));
		made.Cancel();
		actual.Add(Flags(made.IsCancellationRequested, made.Token.IsCancellationRequested, madeLinked.IsCancellationRequested, madeLinked.Token.IsCancellationRequested, madeBoth.IsCancellationRequested, made2.IsCancellationRequested));
		actual.Add(Throws(made.Token.ThrowIfCancellationRequested));
		actual.Add(Throws(() => madeNever.CancelAfter(-2)));
		actual.Add(Throws(() => madeNever.CancelAfter(Features.TimeSpan.FromMilliseconds(-2))));
		actual.Add(Throws(() => madeNever.CancelAfter(Features.TimeSpan.FromMilliseconds((long)uint.MaxValue))));

		actual.Should().Equal(expected);
	}

	/// <summary>A source cancels once the delay of CancelAfter has passed, as .NET's timer cancels it, and a linked source with it.</summary>
	[VerifyTest]
	public void TheFeatureSourceCancelsOnceItsDelayHasPassed()
	{
		var source = new Source();
		var linked = Source.CreateLinkedTokenSource(source.Token);
		source.CancelAfter(20);
		var before = source.IsCancellationRequested;
		Thread.Sleep(200);

		before.Should().BeFalse();
		source.IsCancellationRequested.Should().BeTrue();
		linked.Token.IsCancellationRequested.Should().BeTrue();
	}

	/// <summary>OperationCanceledException of the feature has .NET's message and the token it was made of.</summary>
	[VerifyTest]
	public void TheFeatureOperationCanceledExceptionHasDotNetsMessageAndItsToken()
	{
		var token = new Token(true);
		var made = new Canceled(token);

		made.Message.Should().Be(new OperationCanceledException(new CancellationToken(true)).Message);
		made.CancellationToken.IsCancellationRequested.Should().BeTrue();
	}

	/// <summary>
	/// DateTimeOffset of the feature gives what .NET's gives from each count of milliseconds since 1970, the edges of the
	/// range and negative counts included, and throws the exception .NET's throws out of the range.
	/// </summary>
	[VerifyTest]
	public void TheFeatureDateTimeOffsetGivesWhatDateTimeOffsetGives()
	{
		var random = new Random(7);
		long[] edges = [0, 1, -1, 999, -999, 1000, -1001, 1_234_567_890_123, -62_135_596_800_000, -62_135_596_800_001, 253_402_300_799_999, 253_402_300_800_000, long.MinValue, long.MaxValue];
		var differ = new List<string>();
		foreach (var milliseconds in edges.Concat(Enumerable.Range(0, 500).Select(_ => random.NextInt64(-62_135_596_800_000, 253_402_300_799_999))))
		{
			var want = Throws(() =>
			{
				var made = DateTimeOffset.FromUnixTimeMilliseconds(milliseconds);
				return $"{made.UtcTicks} {made.Ticks} {made.ToUnixTimeMilliseconds()} {made.ToUnixTimeSeconds()} {made.Offset.Ticks}";
			});
			var got = Throws(() =>
			{
				var made = Instant.FromUnixTimeMilliseconds(milliseconds);
				return $"{made.UtcTicks} {made.Ticks} {made.ToUnixTimeMilliseconds()} {made.ToUnixTimeSeconds()} {made.Offset.Ticks}";
			});
			if (want != got)
				differ.Add($"FromUnixTimeMilliseconds({milliseconds}): the feature gives {got}, and .NET gives {want}.");
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
		Instant.UnixEpoch.UtcTicks.Should().Be(DateTimeOffset.UnixEpoch.UtcTicks);
	}

	/// <summary>
	/// TimeProvider of the feature gives the elapsed time .NET's gives between two timestamps of its clock, which in .NET is
	/// Stopwatch's, and a UTC time within a second of .NET's.
	/// </summary>
	[VerifyTest]
	public void TheFeatureTimeProviderGivesWhatTimeProviderGives()
	{
		var random = new Random(3);
		var clock = Clock.System;
		var differ = new List<string>();
		for (var i = 0; i < 200; i++)
		{
			var start = random.NextInt64(0, long.MaxValue / 4);
			var end = start + random.NextInt64(-1_000_000_000, 1_000_000_000_000);
			var want = TimeProvider.System.GetElapsedTime(start, end).Ticks;
			var got = clock.GetElapsedTime(start, end).Ticks;
			if (want != got)
				differ.Add($"GetElapsedTime({start}, {end}): the feature gives {got}, and .NET gives {want}.");
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
		clock.TimestampFrequency.Should().Be(TimeProvider.System.TimestampFrequency);
		clock.GetElapsedTime(clock.GetTimestamp()).Ticks.Should().BeGreaterThanOrEqualTo(0);
		Math.Abs(clock.GetUtcNow().ToUnixTimeMilliseconds() - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()).Should().BeLessThan(1000);
	}

	private static string Flags(params bool[] flags) => string.Concat(flags.Select(flag => flag ? '1' : '0'));

	private static string Throws(Action call) => Throws(() =>
	{
		call();
		return "none";
	});

	private static string Throws(Func<string> call)
	{
		try
		{
			return call();
		}
		catch (Exception exception)
		{
			return exception.GetType().Name;
		}
	}
}
