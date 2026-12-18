namespace InauguralSwim.Features;

/// <summary>
/// <c>CancellationTokenSource</c> as .NET has it for work that polls its token. Cancel cancels it at once. CancelAfter
/// keeps the time of the call on the monotonic clock of <see cref="TimeProvider.System"/>, and the source is cancelled
/// once that much time has passed when it is next asked, where .NET's timer cancels it on another thread. A linked source
/// is cancelled when one of the tokens it was made from is. It runs no callbacks and holds no timer, so Dispose has
/// nothing to release.
/// </summary>
internal sealed class CancellationTokenSource : IDisposable
{
	private const long Infinite = -1;

	private readonly CancellationToken _first;
	private readonly CancellationToken _second;
	private bool _canceled;
	private long _delayTicks = Infinite;
	private long _start;

	public CancellationTokenSource()
	{
		_first = CancellationToken.None;
		_second = CancellationToken.None;
	}

	public CancellationTokenSource(TimeSpan delay)
		: this() => CancelAfter(delay);

	private CancellationTokenSource(CancellationToken first, CancellationToken second)
	{
		_first = first;
		_second = second;
	}

	public CancellationToken Token => new(this);

	public bool IsCancellationRequested
	{
		get
		{
			if (!_canceled && (_first.IsCancellationRequested || _second.IsCancellationRequested
				|| (_delayTicks != Infinite && TimeProvider.System.GetElapsedTime(_start).Ticks >= _delayTicks)))
				_canceled = true;
			return _canceled;
		}
	}

	public static CancellationTokenSource CreateLinkedTokenSource(CancellationToken token) => new(token, CancellationToken.None);

	public static CancellationTokenSource CreateLinkedTokenSource(CancellationToken token1, CancellationToken token2) => new(token1, token2);

	public void Cancel() => _canceled = true;

	public void CancelAfter(TimeSpan delay)
	{
		var milliseconds = (long)delay.TotalMilliseconds;
		if (milliseconds < -1 || milliseconds > 4_294_967_294L)
			throw new ArgumentOutOfRangeException(nameof(delay));
		Delay(milliseconds);
	}

	public void CancelAfter(int millisecondsDelay)
	{
		if (millisecondsDelay < -1)
			throw new ArgumentOutOfRangeException(nameof(millisecondsDelay));
		Delay(millisecondsDelay);
	}

	public void Dispose()
	{
	}

	internal static CancellationTokenSource Canceled()
	{
		var source = new CancellationTokenSource();
		source.Cancel();
		return source;
	}

	private void Delay(long milliseconds)
	{
		if (_canceled)
			return;
		_start = TimeProvider.System.GetTimestamp();
		_delayTicks = milliseconds == -1 ? Infinite : TimeSpan.FromMilliseconds(milliseconds).Ticks;
	}
}
