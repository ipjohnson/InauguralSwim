namespace InauguralSwim.Features;

/// <summary>
/// <c>OperationCanceledException</c>, which <c>ThrowIfCancellationRequested</c> throws, of the token that was cancelled.
/// Its message is .NET's. It has the one constructor of a token, because an exception of the subset has one constructor
/// when TypeScript or Dart is a target.
/// </summary>
internal sealed class OperationCanceledException : Exception
{
	public OperationCanceledException(CancellationToken token)
		: base("The operation was canceled.") => CancellationToken = token;

	public CancellationToken CancellationToken { get; }
}
