# JSON

`System.Text.Json`'s reader and document are structs and a class of features of C# of the subset, in
`src/InauguralSwim/Runtime/csharp`, which every target writes in its runtime, as `CSharpFeatureTests` holds them to
.NET's. Each member is the feature's member of its name and parameters, as for [TimeSpan](timespan.md).

| C# | Feature | TypeScript | Dart | Java |
|---|---|---|---|---|
| `Utf8JsonReader` | `utf8_json_reader`, a struct that is not readonly | `Utf8JsonReader` | the same | the same |
| `JsonReaderOptions` | `json_reader_options`, a struct that is not readonly | `JsonReaderOptions` | the same | the same |
| `JsonDocument` | `json_document`, a class | `JsonDocument` | the same | the same |
| `JsonDocumentOptions` | `json_document_options`, a struct that is not readonly | `JsonDocumentOptions` | the same | the same |
| `JsonElement` | `json_element`, a readonly struct | `JsonElement` | the same | the same |
| `JsonProperty` | `json_property`, a readonly struct | `JsonProperty` | the same | the same |
| `JsonElement.ObjectEnumerator`, `JsonElement.ArrayEnumerator` | `json_object_enumerator` and `json_array_enumerator`, structs that are not readonly | `JsonObjectEnumerator`, `JsonArrayEnumerator` | the same | the same |
| `JsonTokenType`, `JsonValueKind`, `JsonCommentHandling` | none | `number` | `int` | `int` |
| `JsonException`, `new JsonException(text)` | `exceptions` | `JsonException`, a class that extends `Error` | `JsonException`, a class that implements `Exception` | `Exceptions.JsonException`, which extends `RuntimeException` |

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `new Utf8JsonReader(bytes)`, `new Utf8JsonReader(span, options)` | `new Utf8JsonReader().ofByteSpanJsonReaderOptions(bytes, 0, bytes.length, new JsonReaderOptions())` | `Utf8JsonReader.ofByteSpanJsonReaderOptions(...)` | `new Utf8JsonReader(bytes, 0, bytes.length, new JsonReaderOptions())` |
| `new JsonReaderOptions { MaxDepth = 16, AllowTrailingCommas = true }` | a local of `new JsonReaderOptions()` before the statement, whose properties are set in order | the same | the same |
| `reader.Read()`, `reader.TokenType`, `reader.CurrentDepth`, `reader.GetString()`, `reader.Skip()` | `reader.read()`, `reader.tokenType`, `reader.currentDepth`, `reader.getString()`, `reader.skip()` | the same | `reader.read()`, `reader.tokenType()`, `reader.currentDepth()` and so on |
| `reader.TryGetDouble(out var d)`, `reader.TryGetInt32(out var i)` | `reader.tryGetDouble(d)` of an array of one element | the same | the same |
| `reader.ValueSpan` | the reader's array `Data` and its run, as of any member that returns a span | the same | the same |
| `void Read(ref Utf8JsonReader reader)`, `Read(ref reader)` | `read(reader: Utf8JsonReader)`, `read(reader)` | the same | the same |
| `using var document = JsonDocument.Parse(text, options);` | `let document: JsonDocument = JsonDocument.parseStringJsonDocumentOptions(text, options); try { ... } finally { document.dispose(); }` | the same | `JsonDocument document = JsonDocument.parse(text, options);` and the same try |
| `document.RootElement`, `element.ValueKind`, `element.GetString()`, `element.GetDouble()` | `document.rootElement`, `element.valueKind`, `element.getString()`, `element.getDouble()` | the same | `document.rootElement()` and so on |
| `foreach (var p in element.EnumerateObject()) { ... p.Name ... p.Value ... }` | `let e: JsonObjectEnumerator = element.enumerateObject().getEnumerator(); while (e.moveNext()) { let p: JsonProperty = e.current; ... }` | the same | the same |

- **The reader reads the whole input**, as .NET's reads one made over bytes or a span of bytes, whose block is the
  final one. Its constructor copies the bytes, because a struct of the output holds no span. Each `Read` gives the next
  token, a comment's when the options allow comments, and throws `JsonException` where .NET's throws: for a token that
  is not JSON, a second value, an object or an array past `MaxDepth`, where 0 is .NET's 64, a comment the options do not
  take, a trailing comma they do not allow, and input that ends inside a value, an object or an array. A comment token
  after a value in an object or an array may be followed by the next value without a ',', as .NET's reader takes it. `Skip` and
  `TrySkip` read past the children of an object, an array or a property's value, as .NET's do. `GetString`,
  `GetBoolean`, `GetDouble`, `TryGetDouble`, `GetInt32`, `TryGetInt32` and `ValueTextEquals` of a string throw
  `InvalidOperationException` for a token of another type, and `GetInt32` throws `FormatException` for a number that is
  not an int, as .NET's do. `Read` does not check the UTF-8 of a string. `GetString` does, and throws
  `InvalidOperationException` for invalid UTF-8 or an escape of a lone surrogate. A number is parsed by `double.Parse`
  of its text, so `GetDouble` is .NET's double in every target, an infinity past a double's range, and `TryGetDouble`
  of a number is always true, as .NET 10's is. **The cost** is a copy of the input and, in TypeScript and Dart, the
  allocation of each reader and of each string the reader gives.
- **The reader is a struct that is not readonly**, as [Records and structs](records-and-structs.md) gives: a copy of
  it reads on from where it was made, apart from the reader it was copied from. A `ref Utf8JsonReader` parameter holds
  the caller's object, as a ref parameter of such a struct does, so the callee's reads move the caller's reader. Its
  stack of open objects and arrays is a string, which a copy shares and neither changes.
- **The options are structs with properties**, made with an object initializer into a local before their statement,
  as an object of the sources is. A setter throws where .NET's throws: a negative `MaxDepth`, a `CommentHandling` past
  `Allow`, and for a document, `Allow`, whose comments a document does not keep. An options argument that a call leaves
  out is the options' zero, as .NET's `default` is.
- **A document is the tokens of one value**, which the reader reads, so `Parse` throws `JsonException` where the reader
  throws, and `ArgumentException` for a string with a lone surrogate, as .NET's does. An element is its document and the
  row of its value, and a property the row of its name. `ValueKind`, `GetString`, `GetDouble`, `EnumerateObject` and
  `EnumerateArray` give what .NET's give, or throw `InvalidOperationException` for an element of another kind and for the
  zero element, whose kind is `Undefined`. After `Dispose`, each member of the document and of its elements throws
  `ObjectDisposedException`, which is thrown as `InvalidOperationException`, as [Exceptions](exceptions.md) gives a new
  exception of .NET that derives from a bound one. `JsonDocument.Parse` of a `ReadOnlyMemory<byte>` takes an array of
  bytes, which is what converts to one in C#. **The cost** is a list of the type, the start, the length and the end of
  each token, as .NET's own rows are, and the text of a string is read each time it is asked for.
- **`foreach` over `EnumerateObject()` or `EnumerateArray()` is the loop C# compiles** over the enumerator of the
  feature, as over an enumerator of the sources in [Types, members and statements](types-members-and-statements.md).
  .NET's enumerators have a `Dispose`, which changes nothing that is read after the loop, so the loop calls none.
- **`JsonException` is bound**, as `FormatException` is, with its constructor of a message, so a catch of it catches what
  the reader and the document throw, and an exception of the sources may be thrown as one. Its `Message` is refused, as
  that of every exception of .NET is, so the text of the feature's exceptions, which is .NET's without its line and byte
  position, is not read.
- **What stays refused.** With the rule `member` or `call`: a member the features do not declare, as
  `Utf8JsonReader.BytesConsumed`, `JsonElement.GetProperty`, a reader of a `ReadOnlySequence<byte>` or of a
  `JsonReaderState`, and `JsonSerializer`. `double.Parse` of the reader's `ValueSpan` is refused with the rule `call`, as
  [Numbers](numbers.md) gives for a span of UTF-8 bytes. LINQ over an enumerator is refused with the rule `linq`.

`Samples/JsonReading.cs` reads nested objects and arrays through a method that takes the reader by ref, as STM's
directives read theirs, reads an icon set with skips and comments as STM's `IconifyReader` does, reads each getter of a
token of the wrong type, reads invalid JSON under two sets of options, and walks a document's elements with `foreach`.
The probes `JsonReading.ProbeJsonReader`, `JsonReading.ProbeJsonInvalid` and `JsonReading.ProbeJsonDocument` give .NET's
results in every target.
