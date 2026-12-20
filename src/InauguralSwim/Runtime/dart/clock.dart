// The feature clock of InauguralSwim's runtime: the monotonic clock of TimeProvider.System.

final Stopwatch _clock = Stopwatch()..start();

/// The monotonic clock in microseconds since the first read, as a timestamp of TimeProvider of the frequency 1000000.
int clockTimestamp() => _clock.elapsedMicroseconds;
