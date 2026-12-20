# Writers, streams and pools

`System.Text.Json.Utf8JsonWriter`, `JsonWriterOptions` and `JavaScriptEncoder`, `System.IO.Stream` and `MemoryStream`,
`TextWriter` and `StringWriter`, and `TextReader` and `StringReader` are each a class or a struct of a feature of C# of
the subset, in `src/InauguralSwim/Runtime/csharp`, which every target transpiles and writes in its runtime, as
`CSharpFeatureTests` holds each to .NET's type. Each member is the class's member of its name and parameters, as
[Queues and stacks](queues-and-stacks.md) gives for a queue. `ArrayPool<T>.Shared` is no class of the output: its
`Rent` is a new array and its `Return` keeps nothing.

| .NET | Feature | Class | TypeScript, Dart, Java |
|---|---|---|---|
| `Utf8JsonWriter` | `utf8_json_writer` | `Utf8JsonWriter` | `utf8_json_writer.ts`, `utf8_json_writer.dart`, `Utf8JsonWriter.java` |
| `JsonWriterOptions` | `json_writer_options` | the readonly struct `JsonWriterOptions` | `json_writer_options.ts`, `json_writer_options.dart`, `JsonWriterOptions.java` |
| `JavaScriptEncoder` | `java_script_encoder` | `JavaScriptEncoder` | `java_script_encoder.ts`, `java_script_encoder.dart`, `JavaScriptEncoder.java` |
| `Stream`, `MemoryStream` | `memory_stream` | `MemoryStream` | `memory_stream.ts`, `memory_stream.dart`, `MemoryStream.java` |
| `TextWriter`, `StringWriter` | `string_writer` | `StringWriter` | `string_writer.ts`, `string_writer.dart`, `StringWriter.java` |
| `TextReader`, `StringReader` | `string_reader` | `StringReader` | `string_reader.ts`, `string_reader.dart`, `StringReader.java` |
| `ArrayPool<T>.Shared.Rent` | `array_pool` | `ArrayPool`, its `RentLength` | `array_pool.ts`, `array_pool.dart`, `ArrayPool.java` |

The memory stream, the string writer and the string reader are the one stream, text writer and text reader the subset
makes, so `Stream`, `TextWriter` and `TextReader` are their classes, as `Encoding` is the class of `UTF8Encoding`.

## The JSON writer

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `new Utf8JsonWriter(buffer)` of an `ArrayBufferWriter<byte>` | `new Utf8JsonWriter().ofArrayBufferWriter(buffer)` | `Utf8JsonWriter.ofArrayBufferWriter(buffer)` | `new Utf8JsonWriter(buffer)` |
| `new Utf8JsonWriter(stream, options)` | `new Utf8JsonWriter().ofMemoryStreamJsonWriterOptions(stream, options)` | `Utf8JsonWriter.ofMemoryStreamJsonWriterOptions(stream, options)` | `new Utf8JsonWriter(stream, options)` |
| `using (var json = new Utf8JsonWriter(...)) { }` | a `try` whose `finally` calls `json.dispose()` | the same | the same |
| `json.WriteStartObject()`, `WriteStartObject("a")`, `WriteStartArray(...)`, `WriteEndObject()`, `WriteEndArray()` | `json.writeStartObject()`, `json.writeStartObjectString("a")`, ... | the same | `json.writeStartObject()`, `json.writeStartObject("a")`, ... |
| `json.WritePropertyName("a")`, `WriteString("a", s)`, `WriteStringValue(s)` | `json.writePropertyName("a")`, `writeString("a", s)`, `writeStringValue(s)` | the same | the same |
| `json.WriteNumber("a", x)`, `WriteNumberValue(x)` of an `int`, a `long` or a `double` | `json.writeNumberStringInt("a", x)`, `writeNumberValueDouble(x)`, ... | the same | `json.writeNumber("a", x)`, `json.writeNumberValue(x)` |
| `json.WriteBoolean("a", b)`, `WriteBooleanValue(b)`, `WriteNull("a")`, `WriteNullValue()` | `json.writeBoolean("a", b)`, ... | the same | the same |
| `json.Flush()`, `json.BytesPending`, `json.BytesCommitted`, `json.CurrentDepth` | `json.flush()`, `json.bytesPending`, ... | the same | `json.flush()`, `json.bytesPending()`, ... |

- **The writer writes UTF-8 into an array of its own**, which `Flush` and `Dispose` write to its output. Into a
  stream, .NET's writer does the same, so `BytesPending`, `BytesCommitted` and the stream are .NET's after each call.
  Into an `ArrayBufferWriter<byte>`, .NET's writer also commits each time the memory it took from the buffer writer
  runs out, so before `Flush` its `BytesPending`, its `BytesCommitted` and the buffer writer's bytes can differ from the
  feature's, and their sum is the same. After `Flush` and `Dispose` each is .NET's, but the buffer writer's capacity,
  which grows by what .NET's writer asks of it.
- **Strings and property names are escaped as the options' encoder escapes them**, `JavaScriptEncoder.Default` when
  the options have none. `Default` keeps the printable ASCII chars but `"&'+<>\` and the backtick.
  `UnsafeRelaxedJsonEscaping` keeps every char but `"`, `\`, U+FEFF, the spaces but U+0020, and the controls, the
  unassigned chars, the private use chars and the line and paragraph separators of .NET's char categories, which the
  feature `char_category` gives. Each escapes both halves of a surrogate pair, and writes a lone surrogate as an escaped
  U+FFFD. `\b`, `\t`, `\n`, `\f`, `\r` and `\\` are escaped by a letter, `"` by `\"` under the relaxed encoder and by
  `\u0022` under the default one, and any other char by four upper case hex digits.
  `CSharpFeatureTests` holds every UTF-16 unit of each encoder to .NET's.
- **A double is written as `double.ToString` writes it**, through the feature `double_to_string`, so `1E+21`, `-0` and
  `1.5E-07` are .NET's. NaN and the infinities throw `ArgumentException`, as .NET's do.
- **Indented JSON indents by two spaces and ends a line with `"\n"`**, which is .NET's on Linux and macOS. On Windows
  .NET's `NewLine` is `"\r\n"`.
- **The writer checks what it writes, as .NET's does**, unless `SkipValidation` is set: a value in an object without
  a property name, a property name in an array, a second value at the root, an end that does not match, and a depth
  past `MaxDepth`, 1000 when it is 0, throw `InvalidOperationException` with .NET's message. A null property name
  throws `ArgumentNullException`, and a null string is written as `null`.
- **A write after `Dispose` throws `ObjectDisposedException`**, which the targets throw as `InvalidOperationException`,
  where .NET's writer throws `NullReferenceException`.

## The options

`JsonWriterOptions` is a readonly struct of the feature, with `Encoder`, `Indented`, `MaxDepth` and `SkipValidation`.
The subset declares no setter of a readonly struct, so the struct has a method `WithIndented` and the like, which gives
a copy with the member set, and its object initializer is a chain of them in the initializer's order. It is one
expression, so a static readonly field's value may be one.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `new JsonWriterOptions()`, `default` | `new JsonWriterOptions()` | `JsonWriterOptions()` | `new JsonWriterOptions()` |
| `new() { Indented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }` | `(new JsonWriterOptions()).withIndented(true).withEncoder(JavaScriptEncoder.unsafeRelaxedJsonEscaping)` | the same, without `new` | the same, with `unsafeRelaxedJsonEscaping()` |
| `JavaScriptEncoder.Default` | `JavaScriptEncoder.default_`, because `default` is a word of the language | the same | `JavaScriptEncoder.default_()` |

`JavaScriptEncoder.Default` and `UnsafeRelaxedJsonEscaping` each make a new encoder of the feature, which holds only
which of the two it is.

## Streams

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `new MemoryStream()`, `new MemoryStream(256)`, `new MemoryStream(bytes)` | `new MemoryStream().of()`, `.ofInt(256)`, `.ofByteArray(bytes)` | `MemoryStream.of()`, ... | `new MemoryStream()`, ... |
| `s.Write(bytes, offset, count)`, `s.WriteByte(b)` | `s.write(bytes, offset, count)`, `s.writeByte(b)` | the same | the same |
| `s.Read(bytes, offset, count)`, `s.ReadByte()` | `s.read(bytes, offset, count)`, `s.readByte()` | the same | the same |
| `s.Length`, `s.Position`, `s.Position = 3`, `s.Capacity` | `s.length`, `s.position`, `s.position = 3n`, `s.capacity` | `s.length`, ... | `s.length()`, `s.position()`, `s.setPosition(3)`, ... |
| `s.ToArray()`, `s.GetBuffer()`, `s.CopyTo(other)`, `s.Flush()`, `s.Dispose()` | `s.toArray()`, `s.getBuffer()`, `s.copyTo(other)`, ... | the same | the same |

- **The stream is an array whose start holds its bytes**, which grows as .NET's does, to the larger of the length asked,
  256 and twice its size, so `Capacity` and `GetBuffer` are .NET's. A write past the end after the position moved past
  it fills the gap with zeros. A stream made of an array has that array, which does not grow, and `GetBuffer` of it
  throws `UnauthorizedAccessException`.
- **Each exception is .NET's**: `ArgumentNullException` and `ArgumentOutOfRangeException` for the arguments,
  `NotSupportedException` for a write past a stream made of an array, and `ObjectDisposedException` for a read, a
  write, `Length` and `Position` after `Dispose`. `ToArray` and `GetBuffer` still give the bytes after it.

## Text writers and readers

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `TextWriter w = new StringWriter()` | `let w: StringWriter = new StringWriter()` | `StringWriter w = StringWriter()` | `StringWriter w = new StringWriter()` |
| `w.Write("a")`, `w.Write('c')`, `w.WriteLine("a")`, `w.WriteLine()` | `w.writeString("a")`, `w.writeChar(99)`, `w.writeLineString("a")`, `w.writeLine()` | the same | `w.write("a")`, `w.write('c')`, `w.writeLine("a")`, `w.writeLine()` |
| `w.NewLine = "\r\n"`, `w.ToString()`, `w.GetStringBuilder()` | `w.newLine = "\r\n"`, `w.toString()`, ... | the same | `w.setNewLine("\r\n")`, `w.toString()`, ... |
| `TextReader r = new StringReader(text)` | `new StringReader(text)` | `StringReader(text)` | `new StringReader(text)` |
| `r.Peek()`, `r.Read()`, `r.ReadLine()`, `r.ReadToEnd()` | `r.peek()`, `r.read()`, `r.readLine()`, `r.readToEnd()` | the same | the same |

- **The writer's `NewLine` is `"\n"`**, .NET's `Environment.NewLine` but on Windows. A `NewLine` set to null, which
  .NET takes as `Environment.NewLine`, writes nothing at the end of a line.
- **A line of the reader ends at `"\n"`, `"\r"` or `"\r\n"`**, as .NET's does, and `ReadLine` at the end gives null.
- **After `Dispose`**, a write or a read throws `ObjectDisposedException`, and the writer's `ToString` still gives its text.

## ArrayPool

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `ArrayPool<int>.Shared.Rent(n)` | `new Int32Array(ArrayPool.rentLength(n))` | `Int32List(ArrayPool.rentLength(n))` | `new int[ArrayPool.rentLength(n)]` |
| `ArrayPool<T>.Shared.Rent(n)` | a new array of `T` of `ArrayPool.rentLength(n)` | the same | the same, through the feature `generic_array` |
| `ArrayPool<int>.Shared.Return(a)`, `Return(a, true)` | nothing, or the arguments' effects | the same | the same |
| `RuntimeHelpers.IsReferenceOrContainsReferences<Tally>()` | `true` | the same | the same |

- **The output keeps no pool.** `Rent` makes a new array of the length .NET's shared pool gives: none for 0, the least
  power of two from 16 to 2^30 that holds the length asked, and the length asked past 2^30. A negative length throws
  `ArgumentOutOfRangeException`. **The cost** is an allocation per `Rent`, where .NET reuses the arrays it is given back.
- **A rented array's elements are zero or null**, where .NET's may hold what an earlier renter wrote. A renter reads no
  element before it writes it, so `Rent` of a type parameter is not refused as `new T[n]` is.
- **`Return` does nothing**, so it does not throw for an array the pool did not give, where .NET's does. Its
  `clearArray` of `RuntimeHelpers.IsReferenceOrContainsReferences<T>()` is not read, as it has no effect.
- **`RuntimeHelpers.IsReferenceOrContainsReferences<T>()` of a type that C# knows is the constant .NET gives**: true
  for a reference type and a struct with a field that holds one, and false for a number, a char, a bool, an enum and a
  struct of them. Of a type parameter it depends on the type argument, which TypeScript and Java erase, so it is refused
  with the rule `call` but as the `clearArray` of `Return`. A pooled list that clears the elements past its count only
  when its type argument holds references clears them always, which changes no element it reads.
  `Samples/StructArguments.cs` rents and returns arrays of a type parameter and asks the five kinds of type, and its
  probe `StructArguments.Probe` gives .NET's results in every target.

## What stays refused

- With the rule `type`: a `Utf8JsonWriter` over an `IBufferWriter<byte>` of another class, because the subset refuses
  `IBufferWriter<byte>` by design, as [Buffer writers](buffer-writers.md) gives; a stream that is not a `MemoryStream`,
  as a `FileStream`; and `Rent` of an array of a replaced struct, as `TimeSpan`.
- With the rule `call`: `Write(ReadOnlySpan<byte>)` and `Read(Span<byte>)` of a stream, whose class takes the array, the
  offset and the count, because Java writes both as the same overload; `Seek` and `SetLength`; the members of
  `TextWriter` other than those above, as `Write(int)`; `Read(char[], int, int)` of a reader; the members of the JSON
  writer other than those above, as `WriteRawValue`; and a pool other than `ArrayPool<T>.Shared`, as `ArrayPool<T>.Create()`.
- With the rule `initializer`: a member of `JsonWriterOptions` set outside its object initializer, and a member the
  feature has no `With` method of, as `NewLine` and `IndentSize`.
- With the rule `static-state`: a static field of a stream, a text writer, a text reader or a JSON writer, which is
  global mutable state.

`tests/InauguralSwim.Tests/Samples/JsonWriting.cs` writes nested JSON with escaped strings and doubles through a
`Utf8JsonWriter`, compact into an `ArrayBufferWriter<byte>` and indented into a `MemoryStream` with options of a static
field, escapes each kind of char under each encoder and throws from bad writes; writes lines through a `TextWriter` and
reads them back through a `TextReader`; writes, reads and copies streams; and rents arrays of ints, chars, bytes and a
type parameter. Its probes give .NET's results in every target.
