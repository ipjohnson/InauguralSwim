# Cancellation, threads and time

A host cancels a call with a `CancellationToken`, and a library publishes its caches with `Volatile` and
`Interlocked`, counts under `lock` and reads the time of a `TimeProvider`. TypeScript and Dart run the code of one
worker or isolate on one thread, so `Volatile`, `Interlocked` and `lock` are plain reads and writes there, which the
pass `AtomicsAsPlain` writes for a target without the capability `Threads`. Java runs code on several threads, so it
writes each in a block synchronized on one lock. The token, its source, `OperationCanceledException`, `TimeProvider`,
`DateTimeOffset` and `Lock` are C# of the subset in `src/InauguralSwim/Runtime/csharp`, which every target transpiles,
as `CSharpFeatureTests` holds them to .NET's.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `CancellationToken`, `CancellationToken.None`, `default`, `new CancellationToken(true)` | `CancellationToken` of the feature `cancellation_token`, `CancellationToken.none`, `new CancellationToken()`, `new CancellationToken().ofBool(true)` | the same, without `new` | `CancellationToken`, `CancellationToken.none()`, `new CancellationToken()`, `new CancellationToken(true)` |
| `token.IsCancellationRequested`, `token.CanBeCanceled`, `token.ThrowIfCancellationRequested()` | `token.isCancellationRequested`, `token.canBeCanceled`, `token.throwIfCancellationRequested()` | the same | `token.isCancellationRequested()` and so on |
| `new CancellationTokenSource()`, `new CancellationTokenSource(delay)`, `source.Token`, `Cancel()`, `CancelAfter(delay)`, `CancelAfter(ms)`, `IsCancellationRequested`, `Dispose()` | `CancellationTokenSource` of the feature `cancellation_token_source`, `new CancellationTokenSource().of()`, `.ofTimeSpan(delay)`, and its members | the same, without `new` | `new CancellationTokenSource()`, `new CancellationTokenSource(delay)`, and its members |
| `CancellationTokenSource.CreateLinkedTokenSource(a)`, `(a, b)` | `CancellationTokenSource.createLinkedTokenSourceCancellationToken(a)` and the one of two tokens | the same | `CancellationTokenSource.createLinkedTokenSource(a)` |
| `throw new OperationCanceledException(token)`, `catch (OperationCanceledException e)`, `e.CancellationToken` | `OperationCanceledException` of the feature `operation_canceled_exception`, a class of the sources that extends the target's exception | the same | the same |
| `Volatile.Read(ref _f)`, `Volatile.Write(ref _f, v)` | `this._f`, `this._f = v` | the same | `Atomics.read(() -> this._f)`, `Atomics.write(held$ -> this._f = held$, v)` of the feature `atomics` |
| `Volatile.Read(ref _a[i])` | `this._a[i]` | the same | `Atomics.read(this._a, i)` |
| `Interlocked.CompareExchange(ref _f, v, null)` | `((): T \| null => { let t1_atomic = this._f; if (t1_atomic === null) { this._f = v; } return t1_atomic; })()`, and the `let` and the `if` alone as a statement | the same, with `identical` | `Atomics.compareExchange(() -> this._f, held$ -> this._f = held$, v, null)` |
| `Interlocked.Exchange(ref _a[i], v)` | the array, the index and `v` in locals, then the old value and the write, in a lambda called at once | the same | `Atomics.exchange(this._a, i, v)` |
| `Interlocked.Increment(ref _n)`, `Decrement`, `Add(ref _n, v)`, `Interlocked.Read(ref _n)` | `this._n = (this._n + 1) \| 0`, `BigInt.asIntN(64, this._n + 1n)` of a long | `this._n = this._n + 1` | `Atomics.addInt(() -> this._n, held$ -> this._n = held$, 1)`, `addLong` of a long |
| `Lock`, `new Lock()`, `lock (_adding) { }` | `Lock` of the feature `lock`, `new Lock()`, `this._adding;` and the body in a block | the same | `Lock`, `new Lock()`, `synchronized (this._adding) { }` |
| `TimeProvider.System`, `GetTimestamp()`, `TimestampFrequency`, `GetElapsedTime(start)`, `GetElapsedTime(start, end)`, `GetUtcNow()` | `TimeProvider` of the feature `time_provider`, `TimeProvider.system`, `getTimestamp()`, `timestampFrequency`, `getElapsedTimeLong(start)` and so on | the same | `TimeProvider.system()`, `getTimestamp()` and so on |
| `DateTimeOffset`, `DateTimeOffset?`, `DateTimeOffset.FromUnixTimeMilliseconds(ms)`, `UnixEpoch`, `ToUnixTimeMilliseconds()`, `ToUnixTimeSeconds()`, `UtcTicks`, `Ticks`, `Offset` | `DateTimeOffset` of the feature `date_time_offset` and its members | the same | the same |

- **A token polls its source.** `CancellationToken` is a readonly struct over the source that cancels it, or over none,
  as `None`, `default` and the default of an optional parameter are, which is never cancelled. Its
  `IsCancellationRequested` reads the source each time, so the work sees a later `Cancel` at its next check. `Register`
  and `WaitHandle`, which run callbacks and wait on another thread, are refused as members the feature does not declare.
  **The cost** is an allocation for each token, as of any readonly struct of the sources, and a call for each check.
- **A source cancels when it is asked after its delay.** `Cancel` cancels it at once. `CancelAfter` and the constructor
  of a delay keep the time of the call on the monotonic clock of `TimeProvider.System`, and the source is cancelled
  when it or its token is next asked once that much time has passed, where .NET's timer cancels it on another thread.
  `CancelAfter(-1)` is no delay, and a delay below -1 millisecond or past 4294967294 throws `ArgumentOutOfRangeException`
  as .NET's does. A linked source is cancelled when one of its tokens is. The source reads and writes its state with
  `Volatile`, so a worker in Java sees a `Cancel` or a `CancelAfter` that a host calls from another thread, through
  `Atomics` of the feature `atomics`. `Dispose` releases nothing, because the source holds no timer. **What differs
  from .NET:** `CancelAfter(0)` cancels at once, where .NET's timer cancels a moment later.
- **`OperationCanceledException` is a class of the sources**, which `ThrowIfCancellationRequested` throws with .NET's
  message, so a catch of it catches it in every target. It has the one constructor of a token, because an exception of
  the subset has one constructor when TypeScript or Dart is a target. Another constructor is refused with the rule
  `expression`.
- **`Volatile` and `Interlocked` take a field of `this`, a static field, an element of an array of one dimension or a
  ref parameter.** Java's getter and setter lambdas read no local, so a local, a parameter passed by value and another
  object's field are refused with the rule `call`. A ref parameter is the element of its array of one, as
  [Types, members and statements](types-members-and-statements.md) gives, so `Volatile.Read(ref field)` of
  `T Once<T>(ref T? field)` is `Atomics.read(field, 0)` in Java and `field[0]` in TypeScript and Dart. A field passed to
  it by ref is copied in and out around the call, so in Java the call is atomic on the array, and the field is written
  after it without the lock. `Volatile` takes an int, a long, a bool, a double or a reference, and `Interlocked` an int, a long or
  a reference. A uint, a double of `Interlocked` and the other members, as `MemoryBarrier`, are refused with the rule
  `call`. `CompareExchange` compares a reference by its identity, as .NET does: `===` in TypeScript, `identical` in Dart
  and `==` in Java. `Increment`, `Decrement` and `Add` wrap as .NET's do. **The cost** is nothing in TypeScript and Dart
  but the lambda of an exchange whose value is read. In Java it is a synchronized block on one lock of the feature
  `atomics` for each, and a lambda for each getter and setter of a field. **What differs from .NET:** Java's lock is one
  for every location, so two threads that publish to different fields wait on each other, and Java reads
  `Volatile.Read(ref x) ?? y` twice when `y` has a side effect, as it reads a field on the left of `??` twice.
- **`lock` is its body in TypeScript and Dart and `synchronized` in Java.** It takes an object of a class, a `Lock`
  included. A value of a type parameter is refused with the rule `statement`. TypeScript and Dart read the object as a
  statement before the body, as C# evaluates it. `Lock`'s own members, as `EnterScope`, are refused. It costs nothing in
  TypeScript and Dart, and a monitor in Java. A static field of a `Lock` or a `TimeProvider` is not refused as global
  mutable state, because neither holds state that changes.
- **`TimeProvider.System` reads each target's clock.** `GetTimestamp` is the monotonic clock: `performance.now()` in
  microseconds in TypeScript and a `Stopwatch` in microseconds in Dart, both from the feature `clock`, and
  `System.nanoTime()` in Java, whose `TimestampFrequency` is 1000000 or 1000000000. `GetElapsedTime` converts as .NET's
  does. `GetUtcNow` is `Date.now()`, `DateTime.now()` and `System.currentTimeMillis()` in milliseconds. A host gives
  another clock by a subclass that overrides `GetTimestamp`, `TimestampFrequency` and `GetUtcNow`. **The cost** is the
  target's clock, and an allocation for each `TimeSpan` and `DateTimeOffset` it gives.
- **`DateTimeOffset` is UTC.** The feature's readonly struct holds its ticks since 0001-01-01, and its offset is zero,
  because `GetUtcNow` and `FromUnixTimeMilliseconds` make only UTC. `FromUnixTimeMilliseconds` throws
  `ArgumentOutOfRangeException` out of .NET's range. Its other members, as `Year` and its constructors, are refused with
  the rule `member` or `expression`.

`tests/InauguralSwim.Tests/Samples/Hosting.cs` cancels a token through its source, links a source to it, throws and
catches `OperationCanceledException`, publishes caches with `Volatile.Read` and `Interlocked.CompareExchange` of fields
and elements and through a ref parameter, counts under `lock`, and reads the clock and the UTC time. The probes `Hosting.ProbeCancellation`,
`Hosting.ProbeAtomics` and `Hosting.ProbeClock` give .NET's results in every target. A clock's value is not printed,
only that elapsed time is not negative.
