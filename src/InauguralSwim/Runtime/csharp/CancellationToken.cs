namespace InauguralSwim.Features;

/// <summary>
/// <c>CancellationToken</c> as .NET has it for work that polls: a readonly struct over the source that cancels it, or over
/// none, as <c>None</c> and <c>default</c> are, which is never cancelled. The token reads its source each time it is asked,
/// so it sees a later Cancel. It has no callbacks, so Register is not declared.
/// </summary>
internal readonly struct CancellationToken
{
	private readonly CancellationTokenSource? _source;

	public CancellationToken(bool canceled) => _source = canceled ? CancellationTokenSource.Canceled() : null;

	internal CancellationToken(CancellationTokenSource source) => _source = source;

	public static CancellationToken None => new(false);

	public bool IsCancellationRequested => _source is not null && _source.IsCancellationRequested;

	public bool CanBeCanceled => _source is not null;

	public void ThrowIfCancellationRequested()
	{
		if (IsCancellationRequested)
			throw new OperationCanceledException(this);
	}
}
