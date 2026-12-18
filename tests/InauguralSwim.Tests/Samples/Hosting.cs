namespace InauguralSwim.Tests.Samples;

/// <summary>A word made once, which the caches of Hosting publish with Interlocked.CompareExchange.</summary>
internal sealed class Made(string text)
{
	public string Text { get; } = text;
}

/// <summary>
/// What STM's hosts use: a CancellationToken that a CancellationTokenSource cancels, OperationCanceledException thrown and
/// caught, caches published with Volatile and Interlocked, a counter under lock, and TimeProvider's clock and UTC time,
/// whose values are not printed, only that elapsed time is not negative.
/// </summary>
internal sealed class Hosting
{
	private readonly Made?[] _slots = new Made?[4];
	private readonly Lock _adding = new();
	private Made? _made;
	private Made? _once;
	private long _clock;
	private int _count;
	private bool _done;
	private double _scale;

	public static int ProbeCancellation()
	{
		var sum = 0;
		var source = new CancellationTokenSource();
		var token = source.Token;
		sum = Mix(sum, Flags(token.IsCancellationRequested, token.CanBeCanceled, source.IsCancellationRequested));
		sum = Mix(sum, Flags(CancellationToken.None.CanBeCanceled, default(CancellationToken).IsCancellationRequested, new CancellationToken(true).IsCancellationRequested));
		sum = Mix(sum, Steps(5, token));
		var linked = CancellationTokenSource.CreateLinkedTokenSource(token);
		var later = new CancellationTokenSource();
		later.CancelAfter(TimeSpan.FromHours(1));
		sum = Mix(sum, Flags(linked.IsCancellationRequested, later.IsCancellationRequested, later.Token.CanBeCanceled));
		source.Cancel();
		sum = Mix(sum, Flags(token.IsCancellationRequested, linked.Token.IsCancellationRequested, later.IsCancellationRequested));
		sum = Mix(sum, Steps(5, token));
		sum = Mix(sum, Steps(5));
		try
		{
			token.ThrowIfCancellationRequested();
			sum = Mix(sum, 7);
		}
		catch (OperationCanceledException canceled)
		{
			sum = Mix(sum, canceled.CancellationToken.IsCancellationRequested ? 11 : 13);
		}

		using (var timed = new CancellationTokenSource(TimeSpan.FromHours(1)))
			sum = Mix(sum, timed.IsCancellationRequested ? 17 : 19);
		return sum;
	}

	public static int ProbeAtomics() => new Hosting().Atomics();

	public static int ProbeClock()
	{
		var clock = TimeProvider.System;
		var start = clock.GetTimestamp();
		var spent = 0L;
		for (var i = 0; i < 1000; i++)
			spent += i;
		var elapsed = clock.GetElapsedTime(start);
		var between = clock.GetElapsedTime(start, clock.GetTimestamp());
		var sum = Flags(elapsed >= TimeSpan.Zero, between >= TimeSpan.Zero, clock.TimestampFrequency > 0);
		var now = clock.GetUtcNow();
		DateTimeOffset? given = null;
		var chosen = given ?? now;
		sum = Mix(sum, Flags(chosen.ToUnixTimeMilliseconds() > 1_700_000_000_000L, chosen.Offset == TimeSpan.Zero, spent == 499500));
		var epoch = DateTimeOffset.FromUnixTimeMilliseconds(1_234_567_890_123L);
		sum = Mix(sum, (int)(epoch.ToUnixTimeMilliseconds() % 1_000_003));
		sum = Mix(sum, (int)(epoch.ToUnixTimeSeconds() % 1_000_003));
		sum = Mix(sum, (int)(epoch.UtcTicks % 1_000_003));
		sum = Mix(sum, (int)(DateTimeOffset.UnixEpoch.Ticks % 1_000_003));
		try
		{
			DateTimeOffset.FromUnixTimeMilliseconds(long.MaxValue);
			sum = Mix(sum, 1);
		}
		catch (ArgumentException)
		{
			sum = Mix(sum, 2);
		}

		return sum;
	}

	/// <summary>Each member of Volatile and Interlocked of the fields and the elements of this object.</summary>
	private int Atomics()
	{
		var sum = 0;
		var first = Word("a");
		var second = Word("b");
		sum = Mix(sum, first.Text == "a" ? 1 : 2);
		sum = Mix(sum, ReferenceEquals(first, second) ? 3 : 4);
		for (var i = 0; i < 6; i++)
			sum = Mix(sum, Slot(i % 4, "s" + i).Text.Length + i);
		var taken = Interlocked.Exchange(ref _slots[1], null);
		sum = Mix(sum, taken?.Text == "s1" ? 5 : 6);
		sum = Mix(sum, Volatile.Read(ref _slots[1]) is null ? 7 : 8);
		for (var i = 0; i < 3; i++)
			Use();
		sum = Mix(sum, (int)LastUse);
		sum = Mix(sum, Interlocked.Decrement(ref _count));
		sum = Mix(sum, Interlocked.Add(ref _count, 40));
		sum = Mix(sum, Interlocked.CompareExchange(ref _count, 7, 42));
		sum = Mix(sum, Interlocked.CompareExchange(ref _count, 9, 42));
		sum = Mix(sum, Interlocked.Exchange(ref _count, 3));
		Volatile.Write(ref _done, true);
		Volatile.Write(ref _scale, 1.5);
		sum = Mix(sum, Volatile.Read(ref _done) ? (int)(Volatile.Read(ref _scale) * 10) : 0);
		sum = Mix(sum, Once.Text.Length + (ReferenceEquals(Once, Once) ? 1 : 2));
		Interlocked.CompareExchange(ref this._made, new Made("other"), null);
		sum = Mix(sum, Volatile.Read(ref this._made)!.Text.Length);
		return Mix(sum, Interlocked.Read(ref _clock) == 3 ? 9 : 10);
	}

	/// <summary>The steps a loop runs before its token stops it, which is none of a cancelled token and all of one that is not.</summary>
	private static int Steps(int count, CancellationToken cancellationToken = default)
	{
		var done = 0;
		try
		{
			for (var i = 0; i < count; i++)
			{
				cancellationToken.ThrowIfCancellationRequested();
				done++;
			}
		}
		catch (OperationCanceledException)
		{
			return -done - 1;
		}

		return done;
	}

	/// <summary>The word of the cache, made once, as STM's styles publish what they make.</summary>
	private Made Word(string text)
	{
		if (Volatile.Read(ref _made) is { } made)
			return made;
		var fresh = new Made(text);
		return Interlocked.CompareExchange(ref _made, fresh, null) ?? fresh;
	}

	/// <summary>The word of a slot, made once, as STM's measurers publish their tables.</summary>
	private Made Slot(int index, string text)
	{
		if (Volatile.Read(ref _slots[index]) is { } kept)
			return kept;
		Interlocked.CompareExchange(ref _slots[index], new Made(text), null);
		return _slots[index]!;
	}

	/// <summary>The word made on first use through a ref parameter, as STM's theme styles make theirs.</summary>
	private Made Once => Publish(ref _once, "once", static text => new Made(text));

	private static T Publish<T>(ref T? field, string text, Func<string, T> make)
		where T : class
	{
		if (Volatile.Read(ref field) is { } made)
			return made;
		Interlocked.CompareExchange(ref field, make(text), null);
		return field;
	}

	/// <summary>A use of the cache under its lock, as STM's caches count their uses.</summary>
	private void Use()
	{
		lock (_adding)
		{
			Volatile.Write(ref _clock, Interlocked.Increment(ref _clock));
			Interlocked.Increment(ref _count);
		}
	}

	private long LastUse => Volatile.Read(ref _clock);

	private static int Flags(bool a, bool b, bool c) => (a ? 4 : 0) + (b ? 2 : 0) + (c ? 1 : 0);

	private static int Mix(int sum, int value) => unchecked((sum * 31) + value);
}
