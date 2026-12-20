# Buffer writers

`System.Buffers.ArrayBufferWriter<byte>` is the class `ArrayBufferWriter` of the feature `array_buffer_writer`, C# of the
subset in `src/InauguralSwim/Runtime/csharp/ArrayBufferWriter.cs`, which every target writes as `array_buffer_writer.ts`,
`array_buffer_writer.dart` and `ArrayBufferWriter.java` in its runtime, as `CSharpFeatureTests` holds it to .NET's
`ArrayBufferWriter<byte>`. Each member is the class's member of its name, and `BuffersExtensions.Write` of one is the
class's `Write`.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `ArrayBufferWriter<byte>`, `new ArrayBufferWriter<byte>()`, `new(256)` | `ArrayBufferWriter`, `new ArrayBufferWriter().of()`, `new ArrayBufferWriter().ofInt(256)` | `ArrayBufferWriter`, `ArrayBufferWriter.of()`, `ArrayBufferWriter.ofInt(256)` | `ArrayBufferWriter`, `new ArrayBufferWriter()`, `new ArrayBufferWriter(256)` |
| `w.Write(bytes)` | `w.write(a, o, n)` | the same | the same |
| `var s = w.GetSpan(n);`, `w.Advance(n)` | `let s_p = w.getSpan(n);`, `s_a = w.Buffer`, then `w.advance(n)` | the same | `long s_p = w.getSpan(n);`, `int[] s_a = w.Buffer`, then the same |
| `w.WrittenSpan` | `w.writtenSpan`, of the array `w.Buffer` | the same | `w.writtenSpan()`, of the array `w.Buffer` |
| `w.WrittenCount`, `w.Capacity`, `w.FreeCapacity` | `w.writtenCount`, `w.capacity`, `w.freeCapacity` | the same | `w.writtenCount()`, `w.capacity()`, `w.freeCapacity()` |
| `w.Clear()`, `w.ResetWrittenCount()` | `w.clear()`, `w.resetWrittenCount()` | the same | the same |

- **The writer grows as .NET's does**: by the larger of the size asked and its length, and to 256 bytes from empty, so
  `Capacity` and `FreeCapacity` are .NET's after each call. `Write` fills the free span and asks for one more byte
  until the value is written, as `BuffersExtensions.Write` does.
- **`GetSpan` and `WrittenSpan` return a slice of the field `Buffer`**, as [a span that a method
  returns](spans.md#a-span-that-a-method-returns) gives, so the caller reads the array after the call, and nothing is allocated
  for the span. The field has no underscore, because Dart would make it private to the feature's library.
- **Each exception is .NET's**: `ArgumentException` for a capacity under 1, a negative count of `Advance` and a negative
  size of `GetSpan`, and `InvalidOperationException` for `Advance` past the array's end. Past an array of 0x7FFFFFC7
  bytes, where .NET throws `OutOfMemoryException`, the feature throws `InvalidOperationException`.
- **What stays refused.** With the rule `type`: `ArrayBufferWriter<T>` of another element, because the subset has no span
  of a type parameter; `IBufferWriter<byte>` as a type, a base or an interface, because a span that a call through an
  interface returns has no array a caller can read, as a span returned by a class's own field has; `Memory<T>`, so
  `GetMemory` and `WrittenMemory` too. `ArrayPool<T>.Shared` and a `Utf8JsonWriter` that writes into an
  `ArrayBufferWriter<byte>` are in [Writers, streams and pools](writers-and-streams.md).

`tests/InauguralSwim.Tests/Samples/ByteBuffers.cs` writes bytes through `Write` and through `GetSpan` and `Advance`, from
empty and from a capacity, reads the written span, its counts and `ToArray`, clears and resets a writer, and throws from
`Advance` and a capacity of 0. It indexes generic structs of bytes, ints and strings and structs whose indexer gives a
ref, and its probe `ByteBuffers.Probe` gives .NET's results in every target.
