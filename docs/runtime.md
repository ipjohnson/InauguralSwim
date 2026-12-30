# The runtime

The runtime is the code each target needs beside the units. It replaces the parts of .NET's base class library that the
sources use and the target's own library lacks. A feature of the runtime is C# of the subset, which every target
transpiles, or a file written by hand in each target. A written package holds only the parts of the
runtime its C# uses, because the transpiler writes the file of each feature the lowered code uses and of each feature
those need, and no other.

## Three levels

A member of .NET that the subset takes is written at one of three levels in each target. The level can differ by
target.

| Level | What the target writes | Example |
|---|---|---|
| A template | The target's own API, with nothing of the runtime. | `Math.Floor(x)` is `Math.floor(x)` in TypeScript and `x.floorToDouble()` in Dart, as the built-in binding file gives it. |
| A helper function | A function of a feature over the target's own types. | `Array.Copy` is `arrayCopy(...)` of the feature `array_copy` in TypeScript, and `setRange` and `System.arraycopy` in Dart and Java. `Math.Clamp` is `MathClamp.clamp(...)` of the feature `math_clamp` of C# in Java. |
| A runtime type | A type of a feature that the target lacks. | `stackalloc` takes a run of the `StackArena` of the feature `stack_arena` in TypeScript and Dart, and is a new array in Java. |

Prefer the first level and then the second. A template costs nothing at run time and adds no file. A helper function
is one function, which a bundler or a compiler drops when nothing calls it. A runtime type carries state, and its
feature is a file of its own so a build that does not use it does not hold it.

## Features

A feature is a named piece of the runtime. It has one file in each target that needs one, and the list of the
features it needs. A target without a file for a feature writes what uses it with its own API. A feature is named
after the .NET type or member it replaces where there is one, in lower case words joined by `_`.

`src/InauguralSwim/Runtime/features.json` is the manifest of the built-in features and their needs. A feature written
by hand has its file in `src/InauguralSwim/Runtime/<target>`. A feature of C# lists its C# files under `sources`, which
are in `src/InauguralSwim/Runtime/csharp`:

```json
{
  "math_clamp": { "needs": [], "sources": ["MathClamp.cs"] }
}
```

The table lists each built-in feature in the order of its name, and a new row goes in its sorted place.

| Feature | Replaces | TypeScript | Dart | Java |
|---|---|---|---|---|
| `array_binary_search`, C# | `Array.BinarySearch` of `int`, `short`, `ushort`, `uint` and `char`, and of `string` with `StringComparer.Ordinal`, and `MemoryExtensions.BinarySearch` of a span of `int`, of `byte` and of `char` | `array_binary_search.ts`: `ArrayBinarySearch` | `array_binary_search.dart`: `ArrayBinarySearch` | `ArrayBinarySearch.java` |
| `array_buffer_writer`, C# | `ArrayBufferWriter<byte>` and `BuffersExtensions.Write` of it, an array that grows as .NET's does | `array_buffer_writer.ts`: `ArrayBufferWriter` | `array_buffer_writer.dart`: `ArrayBufferWriter` | `ArrayBufferWriter.java` |
| `array_copy` | `Array.Copy`, `CopyTo` | `array_copy.ts`: `arrayCopy`, and `arrayCopyBytes` of bytes, which copies a run of 32 or more with `set` | none, `setRange` | none, `System.arraycopy` |
| `array_empty` | `default` of a span, and `Array.Empty`, `[]` and a `params` array of no element of `int`, `char`, `byte`, `double` and `long` | `array_empty.ts`: `emptyU16`, `emptyI32`, `emptyU8`, `emptyF64`, `emptyI64` and `emptyList` | `array_empty.dart`: `emptyU16`, `emptyI32`, `emptyU8`, `emptyF64`, `emptyI64` | `ArrayEmpty.java`: `EMPTY_U16`, `EMPTY_I32`, `EMPTY_U8`, `EMPTY_F64`, `EMPTY_I64` |
| `array_index_of`, C# | `Array.IndexOf` and `Array.LastIndexOf` of `int`, `double`, `char`, `string` and `bool`, `Array.IndexOf` of objects compared by reference, by `FindIndex`, and `MemoryExtensions.IndexOf` of a whole array of `byte` | `array_index_of.ts`: `ArrayIndexOf` | `array_index_of.dart`: `ArrayIndexOf` | `ArrayIndexOf.java` |
| `array_pool`, C# | the length of the array of `ArrayPool<T>.Shared.Rent`, which the transpiler makes a new array of | `array_pool.ts`: `ArrayPool` | `array_pool.dart`: `ArrayPool` | `ArrayPool.java` |
| `array_sort`, C# | `Array.Sort` and `Sort` of a span, of `int` and `double` | `array_sort.ts`: `ArraySort` | `array_sort.dart`: `ArraySort` | `ArraySort.java` |
| `ascii`, C# | `System.Text.Ascii`: `IsValid`, `FromUtf16`, `ToUtf16` and `EqualsIgnoreCase` | `ascii.ts`: `Ascii` | `ascii.dart`: `Ascii` | `Ascii.java` |
| `atomics` | `Volatile.Read` and `Write` and `Interlocked.Read`, `Exchange`, `CompareExchange`, `Increment`, `Decrement` and `Add` of a field or an element of an array, in a block synchronized on one lock | none, plain reads and writes | none, plain reads and writes | `Atomics.java`: `read`, `write`, `exchange`, `compareExchange` and `add`, and those of an int, a long, a bool and a double |
| `base64`, C# | `Convert.FromBase64String` | `base64.ts`: `Base64` | `base64.dart`: `Base64` | `Base64.java` |
| `big_integer_div_rem`, C# | `BigInteger.DivRem` with an out remainder | `big_integer_div_rem.ts`: `BigIntegerDivRem` | `big_integer_div_rem.dart`: `BigIntegerDivRem` | `BigIntegerDivRem.java` |
| `binary_primitives`, C# | `BinaryPrimitives.ReadInt16`, `ReadUInt16` and `ReadUInt32`, little-endian and big-endian, of a span of bytes | `binary_primitives.ts`: `BinaryPrimitives` | `binary_primitives.dart`: `BinaryPrimitives` | `BinaryPrimitives.java` |
| `bit_converter` | `BitConverter.DoubleToInt64Bits` and `Int64BitsToDouble` | `bit_converter.ts`: `doubleToInt64Bits`, `int64BitsToDouble` | `bit_converter.dart`: `doubleToInt64Bits`, `int64BitsToDouble` | none, `Double.doubleToRawLongBits` and `Double.longBitsToDouble` |
| `bit_count`, C# | `BitOperations.PopCount` of a `uint` | `bit_count.ts`: `BitCount` | `bit_count.dart`: `BitCount` | `BitCount.java` |
| `byte_list` | `List<byte>.ToArray()` and a collection expression of bytes with a spread | none, `Uint8Array.from` | none, `Uint8List.fromList` | `ByteList.java`: `ByteList.toArray`, a new `byte[]` of the list's Integers, because Java's streams make no array of bytes |
| `cancellation_token`, C# | `CancellationToken`, a readonly struct over the source that cancels it, which polls it | `cancellation_token.ts`: `CancellationToken` | `cancellation_token.dart`: `CancellationToken` | `CancellationToken.java` |
| `cancellation_token_source`, C# | `CancellationTokenSource`, its `Cancel`, `CancelAfter`, `CreateLinkedTokenSource` and `Token` | `cancellation_token_source.ts`: `CancellationTokenSource` | `cancellation_token_source.dart`: `CancellationTokenSource` | `CancellationTokenSource.java` |
| `captured_local` | the holder of a local or a parameter that a lambda or a local function captures and that changes, of a type Java makes no array of | none, a closure captures the local | none, a closure captures the local | `CapturedLocal.java`: `CapturedLocal<T>` and its field `value` |
| `char_category`, C# | `char.IsLetter`, `IsLetterOrDigit`, `IsLower`, `IsControl`, `IsPunctuation`, `IsSymbol`, `char.GetUnicodeCategory` and `CharUnicodeInfo.GetUnicodeCategory`, by a table of .NET 10's categories that `tools/GenerateCharCategories.cs` writes | `char_category.ts`: `CharCategory` | `char_category.dart`: `CharCategory` | `CharCategory.java` |
| `char_is_ascii`, C# | `char.IsAscii`, `IsAsciiDigit`, `IsAsciiHexDigit`, `IsAsciiLetter`, `IsAsciiLetterLower`, `IsAsciiLetterUpper`, `IsAsciiLetterOrDigit` | `char_is_ascii.ts`: `CharIsAscii` | `char_is_ascii.dart`: `CharIsAscii` | `CharIsAscii.java` |
| `char_is_white_space`, C# | `char.IsWhiteSpace` and `string.IsNullOrWhiteSpace` | `char_is_white_space.ts`: `CharIsWhiteSpace` | `char_is_white_space.dart`: `CharIsWhiteSpace` | `CharIsWhiteSpace.java` |
| `char_memory`, C# | `ReadOnlyMemory<char>` of a string, a readonly struct over the string and its run's start and length | `char_memory.ts`: `CharMemory` | `char_memory.dart`: `CharMemory` | `CharMemory.java` |
| `char_span`, C# | the members of `MemoryExtensions` of a span of `char`, ordinal and ignoring case, its `Trim`, `Reverse`, `TryWrite`, `Overlaps`, `Split` and `SplitAny` into ranges, and the test of a constant string pattern | `char_span.ts`: `CharSpan` | `char_span.dart`: `CharSpan` | `CharSpan.java` |
| `char_surrogate`, C# | `char.IsSurrogate`, `IsHighSurrogate`, `IsLowSurrogate`, `ConvertToUtf32` and `ConvertFromUtf32` | `char_surrogate.ts`: `CharSurrogate` | `char_surrogate.dart`: `CharSurrogate` | `CharSurrogate.java` |
| `checked_math`, C# | `+`, `-` and `*` of ints and `+` and `-` of longs in `checked(...)`, which throw `OverflowException` past the type | `checked_math.ts`: `CheckedMath` | `checked_math.dart`: `CheckedMath` | `CheckedMath.java` |
| `clock` | the monotonic clock of `TimeProvider.System` | `clock.ts`: `clockTimestamp`, which reads `performance.now()` | `clock.dart`: `clockTimestamp`, which reads a `Stopwatch` | none, `System.nanoTime()` |
| `concurrent_dictionary`, C# | `ConcurrentDictionary<TKey, TValue>` of one thread, over a map that the transpiler makes or over buckets that an `IEqualityComparer<T>` or an equality and a hash search | `concurrent_dictionary.ts`: `ConcurrentDictionary` | `concurrent_dictionary.dart`: `ConcurrentDictionary` | `ConcurrentDictionary.java` |
| `conditional_weak_table`, C# | `ConditionalWeakTable<TKey, TValue>`, a `ConcurrentDictionary` of the reference equality and the identity hash, whose entries are not weak | `conditional_weak_table.ts`: `ConditionalWeakTable` | `conditional_weak_table.dart`: `ConditionalWeakTable` | `ConditionalWeakTable.java` |
| `date_time_offset`, C# | `DateTimeOffset` of UTC, which `TimeProvider.GetUtcNow` and `FromUnixTimeMilliseconds` make | `date_time_offset.ts`: `DateTimeOffset` | `date_time_offset.dart`: `DateTimeOffset` | `DateTimeOffset.java` |
| `decimal`, C# | `decimal`, a readonly struct over the coefficient's digits in four ints of nine, its scale and its sign, with .NET's arithmetic, rounding, parse, text and exceptions | `decimal.ts`: `Decimal` | `decimal.dart`: `Decimal` | `Decimal.java` |
| `dictionary_add` | `Dictionary<TKey, TValue>.Add`, which throws for a key it holds, and `TryAdd` | `dictionary_add.ts`: `dictionaryAdd`, `dictionaryTryAdd` | `dictionary_add.dart`: `dictionaryAdd`, `dictionaryTryAdd` | `DictionaryAdd.java` |
| `dictionary_copy_to`, C# | the checks of `CopyTo` of a dictionary's `Keys` and `Values`, before the loop that copies them | `dictionary_copy_to.ts`: `DictionaryCopyTo` | `dictionary_copy_to.dart`: `DictionaryCopyTo` | `DictionaryCopyTo.java` |
| `dictionary_get` | the indexer of `Dictionary<TKey, TValue>`, which throws for a missing key | `dictionary_get.ts`: `dictionaryGet` | `dictionary_get.dart`: `dictionaryGet` | `DictionaryGet.java` |
| `dictionary_get_value_or_default` | `GetValueOrDefault` of a dictionary | `dictionary_get_value_or_default.ts`: `dictionaryGetValueOrDefault`, and `dictionaryGetOrNull` of a default of null | `dictionary_get_value_or_default.dart`: `dictionaryGetValueOrDefault`, and none, `d[k]`, of a default of null | none, `getOrDefault` and `get` |
| `dictionary_pairs` | a spread of a dictionary's pairs as `KeyValuePair`s, as `[.. d]` | none, `[...d]` | `dictionary_pairs.dart`: `dictionaryPairs` | `DictionaryPairs.java`, whose `pairs` takes the constructor of the unit's class of the pair |
| `dictionary_remove` | `Dictionary<TKey, TValue>.Remove`, which gives whether it removed | none, `delete` | `dictionary_remove.dart`: `dictionaryRemove` | none, `keySet().remove` |
| `dictionary_try_get_value` | `Dictionary<TKey, TValue>.TryGetValue` | `dictionary_try_get_value.ts`: `dictionaryTryGetValue`, and `dictionaryValueCell`, the out argument of a scratch cell | `dictionary_try_get_value.dart`: `dictionaryTryGetValue` | `DictionaryTryGetValue.java`, an overload for each out array and one that takes the zero of a struct |
| `double_format`, C# | `double.ToString` with `F` or `G` and a count of digits, or `0` and `#`s after the point, of the invariant culture | `double_format.ts`: `DoubleFormat` | `double_format.dart`: `DoubleFormat` | `DoubleFormat.java` |
| `double_matrix`, C# | `double[,]`, an array of two dimensions in one array, row after row | `double_matrix.ts`: `DoubleMatrix` | `double_matrix.dart`: `DoubleMatrix` | `DoubleMatrix.java` |
| `double_parse` | `double.Parse`, `double.TryParse` with a style of the white space, the sign, the point, the thousands and the exponent, and the invariant culture, of a string or a span of chars | `double_parse.ts`: `doubleParse`, `doubleParseSpan`, `doubleTryParse` and `doubleTryParseSpan`, which read .NET's grammar and call `Number`, and `doubleParsedCell`, the out argument of a scratch cell | `double_parse.dart`: the same names, which call `double.parse` | `DoubleParse.java`: `parse` and `tryParse`, which call `Double.parseDouble` |
| `double_tests`, C# | `double.IsInteger`, `double.IsNegative` and `Equals` of two doubles | `double_tests.ts`: `DoubleTests` | `double_tests.dart`: `DoubleTests` | `DoubleTests.java` |
| `double_to_string`, C# | `double.ToString()`, `"R"` and `"G"` of the invariant culture, a double in a string, and `double.TryFormat` into a span of chars | `double_to_string.ts`: `DoubleToString`, which reads `String` | `double_to_string.dart`: `DoubleToString`, which reads `toString` | `DoubleToString.java`, which reads `Double.toString` |
| `encoding_utf8` | `GetString`, `GetBytes` and `GetByteCount` of `Encoding.UTF8`, with .NET's U+FFFD for each maximal part of an invalid sequence and EF BF BD for a lone surrogate | `encoding_utf8.ts`: `utf8Decode`, `utf8Encode`, `utf8EncodeInto` and the others, which call `TextDecoder` and `TextEncoder`, and write [a short ASCII run in a loop](#short-runs-and-the-hosts-codec) | `encoding_utf8.dart`: the same names, which call `utf8`'s decoder and encoder, write [ASCII in a loop](#short-runs-and-the-hosts-codec) and keep a leading byte order mark | `EncodingUtf8.java`: `decode`, `encode`, `encodeInto` and `byteCount`, which call `UTF_8` and replace a lone surrogate with EF BF BD |
| `enum_text`, C# | `ToString()` of an enum of the sources with `[Flags]`, and of another enum whose value is not a name, as an enum in a string is | `enum_text.ts`: `EnumText` | `enum_text.dart`: `EnumText` | `EnumText.java` |
| `exceptions` | `ArgumentException`, `InvalidOperationException`, `IndexOutOfRangeException`, `KeyNotFoundException`, `DecoderFallbackException`, `EncoderFallbackException`, `FormatException`, `InvalidDataException`, `JsonException` | `exceptions.ts`: a class of each that extends `Error`, and of `DecoderFallbackException` and `EncoderFallbackException` that extends `ArgumentException` | `exceptions.dart`: `KeyNotFoundException`, `InvalidDataException` and `JsonException`, `DecoderFallbackException` and `EncoderFallbackException`, which extend `ArgumentError`, and `ArgumentError`, `StateError`, `RangeError`, `FormatException` for the others | `Exceptions.java`: `Exceptions.DecoderFallbackException` and `Exceptions.EncoderFallbackException`, which extend `IllegalArgumentException`, `Exceptions.FormatException`, `Exceptions.InvalidDataException` and `Exceptions.JsonException`, which extend `RuntimeException`, and `IllegalArgumentException`, `IllegalStateException`, `IndexOutOfBoundsException`, `NoSuchElementException` for the others |
| `float_round` | `(float)x` of a double that converts back to a double, which rounds it to the nearest float | none, `Math.fround` | `float_round.dart`: `floatRound`, which writes the double to a `Float32List` and reads it | none, `(double) (float) x` |
| `functions` | `Func` and `Action` of more than two parameters | none, a function type | none, a function type | `Functions.java`: `Functions.Func3` to `Func16` and `Functions.Action3` to `Action16`, whose method is `invoke`, because `java.util.function` takes two parameters at most |
| `generic_array` | an array of a type parameter or of a generic type, as of lists, and the array of one element of an out value of one | none, `new Array` | none, `List.filled` | `GenericArray.java`: `GenericArray.of`, whose unchecked cast Java's `new` cannot make |
| `hash_code`, C# | `System.HashCode` as a value, a struct that is not readonly whose `ToHashCode` gives what `HashCode.Combine` gives of the same values | `hash_code.ts`: `HashCode` | `hash_code.dart`: `HashCode` | `HashCode.java` |
| `hash_code_combine`, C# | `HashCode.Combine`, `StringComparer.Ordinal.GetHashCode` and `GetHashCode` of a string, with a hash that every target and .NET give alike | `hash_code_combine.ts`: `HashCodeCombine` | `hash_code_combine.dart`: `HashCodeCombine` | `HashCodeCombine.java` |
| `hash_set_add` | `HashSet<T>.Add`, which gives whether it added | `hash_set_add.ts`: `hashSetAdd` | none, `add` | none, `add` |
| `identity_hash` | `RuntimeHelpers.GetHashCode` of an object | `identity_hash.ts`: `identityHash`, which numbers each object in a `WeakMap` on its first call | none, `identityHashCode` | none, `System.identityHashCode` |
| `index`, C# | `System.Index` as a value, a readonly struct over an int of the index or its complement from the end | `index.ts`: `Index` | `index.dart`: `Index` | `Index.java` |
| `int_matrix`, C# | `int[,]`, an array of two dimensions in one array, row after row | `int_matrix.ts`: `IntMatrix` | `int_matrix.dart`: `IntMatrix` | `IntMatrix.java` |
| `int_parse`, C# | `Parse` and `TryParse` of an `int`, a `uint` and a `ushort`, of a string or a span of chars, with a style of the white space, the sign or the hexadecimal digits | `int_parse.ts`: `IntParse` | `int_parse.dart`: `IntParse` | `IntParse.java` |
| `invariant_case`, C# | `string.ToUpperInvariant`, `ToLowerInvariant`, `char.ToUpperInvariant` and `ToLowerInvariant`, and those of `MemoryExtensions` of spans of chars, by a table of Unicode 17.0.0 | `invariant_case.ts`: `InvariantCase` | `invariant_case.dart`: `InvariantCase` | `InvariantCase.java` |
| `java_script_encoder`, C# | `JavaScriptEncoder.Default` and `UnsafeRelaxedJsonEscaping`: which chars the JSON writer escapes | `java_script_encoder.ts`: `JavaScriptEncoder` | `java_script_encoder.dart`: `JavaScriptEncoder` | `JavaScriptEncoder.java` |
| `js_math`, C# | `JsMath` of InauguralSwim.Portable, the `Math` functions of V8: `Sin`, `Cos`, `Tan`, `Asin`, `Acos`, `Atan`, `Atan2`, `Log`, `Log2`, `Log10`, `Pow`, `Hypot` and `Round`, and Chromium's `ChromiumSin`, `ChromiumCos` and `ChromiumPow` | `js_math.ts`: `JsMath` | `js_math.dart`: `JsMath` | `JsMath.java` |
| `json_array_enumerator`, C# | `JsonElement.ArrayEnumerator`, a struct over a document and the row of the current element | `json_array_enumerator.ts`: `JsonArrayEnumerator` | `json_array_enumerator.dart`: `JsonArrayEnumerator` | `JsonArrayEnumerator.java` |
| `json_document`, C# | `JsonDocument`: `Parse`, `RootElement` and `Dispose`, a class of the rows of a value's tokens | `json_document.ts`: `JsonDocument` | `json_document.dart`: `JsonDocument` | `JsonDocument.java` |
| `json_document_options`, C# | `JsonDocumentOptions` | `json_document_options.ts`: `JsonDocumentOptions` | `json_document_options.dart`: `JsonDocumentOptions` | `JsonDocumentOptions.java` |
| `json_element`, C# | `JsonElement`: `ValueKind`, `GetString`, `GetDouble`, `EnumerateObject` and `EnumerateArray`, a readonly struct over a document and a row | `json_element.ts`: `JsonElement` | `json_element.dart`: `JsonElement` | `JsonElement.java` |
| `json_object_enumerator`, C# | `JsonElement.ObjectEnumerator`, a struct over a document and the row of the current property | `json_object_enumerator.ts`: `JsonObjectEnumerator` | `json_object_enumerator.dart`: `JsonObjectEnumerator` | `JsonObjectEnumerator.java` |
| `json_property`, C# | `JsonProperty`: `Name` and `Value` | `json_property.ts`: `JsonProperty` | `json_property.dart`: `JsonProperty` | `JsonProperty.java` |
| `json_reader_options`, C# | `JsonReaderOptions` | `json_reader_options.ts`: `JsonReaderOptions` | `json_reader_options.dart`: `JsonReaderOptions` | `JsonReaderOptions.java` |
| `json_writer_options`, C# | `JsonWriterOptions`, a readonly struct whose object initializer is a chain of its `With` methods | `json_writer_options.ts`: `JsonWriterOptions` | `json_writer_options.dart`: `JsonWriterOptions` | `JsonWriterOptions.java` |
| `key_comparer`, C# | `IEqualityComparer<T>`, an interface that a class of the sources implements | `key_comparer.ts`: `KeyComparer` | `key_comparer.dart`: `KeyComparer` | `KeyComparer.java` |
| `linked_list`, C# | `LinkedList<T>`, nodes linked both ways | `linked_list.ts`: `LinkedList` | `linked_list.dart`: `LinkedList` | `LinkedList.java` |
| `linked_list_node`, C# | `LinkedListNode<T>`, a node of a `LinkedList<T>` | `linked_list_node.ts`: `LinkedListNode` | `linked_list_node.dart`: `LinkedListNode` | `LinkedListNode.java` |
| `list_add_range` | `List<T>.AddRange` | `list_add_range.ts`: `listAddRange` | `list_add_range.dart`: `listAddRange` | none, `addAll` |
| `list_members`, C# | `List<T>.Find`, `FindLast`, `FindIndex`, `FindLastIndex`, `ForEach`, `Remove`, `RemoveAll`, `GetRange`, `RemoveRange`, `InsertRange`, `Reverse(int, int)`, the setter of `Capacity`, `Find` and `FindLast` of values, `Contains`, `IndexOf` and `Remove` of doubles, and `ToArray` of chars, bools and longs as `ToCharArray`, `ToBoolArray` and `ToLongArray` | `list_members.ts`: `ListMembers`, but `findIndex` | `list_members.dart`: `ListMembers`, but `indexWhere` and `remove` | `ListMembers.java` |
| `list_reverse` | `List<T>.Reverse` | none, `reverse` | `list_reverse.dart`: `listReverse` | none, `Collections.reverse` |
| `list_spread` | a collection expression with a spread, as `[a, .. items]` | none, `[a, ...items]` | none, `[a, ...items]` | `ListSpread.java`: `ListSpread`, whose calls add each element and copy each collection or array in order, a `byte[]` as Integers from 0 to 255, because Java has no spread |
| `list_views` | an array converted to a list type, and a list converted by variance to a list of a base type of its elements | none, the array or the list itself | none, the list itself or `cast` | `ListViews.java`: `ListViews.of`, a view of an array, whose elements of a `byte[]` are Integers from 0 to 255, and `ListViews.readOnly`, a read-only view of a list, because Java's array is not a list and its generics have no variance |
| `lock`, C# | `System.Threading.Lock`, the object of a `lock` statement | `lock.ts`: `Lock` | `lock.dart`: `Lock` | `Lock.java` |
| `math_clamp`, C# | `Math.Clamp` of `int` and `double` | `math_clamp.ts`: `MathClamp` | `math_clamp.dart`: `MathClamp`, of `double` only | `MathClamp.java` |
| `math_fused_multiply_add`, C# | `Math.FusedMultiplyAdd` | `math_fused_multiply_add.ts`: `MathFusedMultiplyAdd` | `math_fused_multiply_add.dart`: `MathFusedMultiplyAdd` | none, `Math.fma` |
| `math_min_max`, C# | `Math.Min` and `Math.Max` of `long` and `uint` | `math_min_max.ts`: `MathMinMax`, of `long` only | none, `math.min` and `math.max` | `MathMinMax.java`, of `uint` only |
| `math_round`, C# | `Math.Round` of `double`, with or without a count of digits and a `MidpointRounding` | `math_round.ts`: `MathRound` | `math_round.dart`: `MathRound` | `MathRound.java`, with digits or a mode, and none, `Math.rint`, without |
| `math_scale_b`, C# | `Math.ScaleB` | `math_scale_b.ts`: `MathScaleB` | `math_scale_b.dart`: `MathScaleB` | none, `Math.scalb` |
| `math_truncate`, C# | `Math.Truncate` of `double` | none, `Math.trunc` | none, `truncateToDouble` | `MathTruncate.java` |
| `memory_stream`, C# | `MemoryStream` and `Stream`, an array that grows as .NET's does | `memory_stream.ts`: `MemoryStream` | `memory_stream.dart`: `MemoryStream` | `MemoryStream.java` |
| `number_compare`, C# | `CompareTo` of `int`, `long` and `double` | `number_compare.ts`: `NumberCompare` | `number_compare.dart`: `NumberCompare`, of `double` only | `NumberCompare.java`, of `double` only |
| `number_format`, C# | `TryFormat` of an int, a uint and a long into a span of chars, `ToString` of an int with `D` or `X`, `N0` of a long in a hole, and the digits of an enum's value without a name | `number_format.ts`: `NumberFormat` | `number_format.dart`: `NumberFormat` | `NumberFormat.java` |
| `operation_canceled_exception`, C# | `OperationCanceledException` of a token, which `ThrowIfCancellationRequested` throws | `operation_canceled_exception.ts`: `OperationCanceledException` | `operation_canceled_exception.dart`: `OperationCanceledException` | `OperationCanceledException.java` |
| `ordered_dictionary` | `OrderedDictionary<TKey, TValue>.IndexOf` and `GetAt`, which walk the map from its first key | `ordered_dictionary.ts`: `orderedDictionaryIndexOf`, `orderedDictionaryGetAt` | `ordered_dictionary.dart`: `orderedDictionaryIndexOf`, `orderedDictionaryGetAt` | `OrderedDictionary.java`, whose `getAt` takes the constructor of the unit's class of the pair |
| `queue`, C# | `Queue<T>`, a ring buffer | `queue.ts`: `Queue` | `queue.dart`: `Queue` | `Queue.java` |
| `range`, C# | `System.Range` as a value, a readonly struct of two `Index` values, with the run of a string and its memory | `range.ts`: `Range` | `range.dart`: `Range` | `Range.java` |
| `read_only_list` | `ReadOnlyCollection<T>` as the base of a class of the sources, a view of the list it wraps | `read_only_list.ts`: `ReadOnlyList`, an `Array` whose elements a `Proxy` reads | `read_only_list.dart`: `ReadOnlyList`, a `ListBase` | `ReadOnlyList.java`, a `java.util.AbstractList` |
| `read_only_map` | `ReadOnlyDictionary<TKey, TValue>` as the base of a class of the sources, a view of the map it wraps | `read_only_map.ts`: `ReadOnlyMap`, a `Map` | `read_only_map.dart`: `ReadOnlyMap`, a `MapBase` | `ReadOnlyMap.java`, a `java.util.LinkedHashMap` |
| `rune`, C# | `System.Text.Rune`, a readonly struct over an int of a code point | `rune.ts`: `Rune` | `rune.dart`: `Rune` | `Rune.java` |
| `search_values`, C# | `SearchValues<char>`, its `Contains`, and the members of `MemoryExtensions` of a span of `char` that search for one | `search_values.ts`: `SearchValues` | `search_values.dart`: `SearchValues` | `SearchValues.java` |
| `set_members`, C# | `HashSet<T>.SetEquals` | `set_members.ts`: `SetMembers` | `set_members.dart`: `SetMembers` | `SetMembers.java` |
| `sorted_dictionary`, C# | `SortedDictionary<TKey, TValue>`, sorted lists of keys and values ordered by .NET's default comparer of the key type | `sorted_dictionary.ts`: `SortedDictionary` | `sorted_dictionary.dart`: `SortedDictionary` | `SortedDictionary.java` |
| `sorted_set`, C# | `SortedSet<T>`, a sorted list ordered by .NET's default comparer of its element type | `sorted_set.ts`: `SortedSet` | `sorted_set.dart`: `SortedSet` | `SortedSet.java` |
| `span_index_of`, C# | `MemoryExtensions.IndexOf` and `Contains` of a span of `int`, `byte`, `double`, `char` and `string`, and `IndexOfAny` of a span of `int` and of `byte` | `span_index_of.ts`: `SpanIndexOf` | `span_index_of.dart`: `SpanIndexOf` | `SpanIndexOf.java` |
| `span_sequence`, C# | `MemoryExtensions.StartsWith`, `EndsWith`, `SequenceEqual` and `IndexOf` of spans of `int` and of `byte`, and the first three of `double` | `span_sequence.ts`: `SpanSequence` | `span_sequence.dart`: `SpanSequence` | `SpanSequence.java` |
| `span_try_copy_to`, C# | `TryCopyTo` of a span of `int`, `double` and `char` | `span_try_copy_to.ts`: `SpanTryCopyTo` | `span_try_copy_to.dart`: `SpanTryCopyTo` | `SpanTryCopyTo.java` |
| `stack`, C# | `Stack<T>`, a list whose end is the top | `stack.ts`: `Stack` | `stack.dart`: `Stack` | `Stack.java` |
| `stack_arena` | `stackalloc` | `stack_arena.ts`: `stackArena` | `stack_arena.dart`: `stack` | none, a new array |
| `string_builder` | `StringBuilder` | `string_builder.ts`: `StringBuilder` | none, `StringBuffer` | none, `StringBuilder` |
| `string_builder_append`, C# | `StringBuilder.Append(char, int)` | `string_builder_append.ts`: `StringBuilderAppend` | `string_builder_append.dart`: `StringBuilderAppend` | `StringBuilderAppend.java` |
| `string_builder_members`, C# | `StringBuilder.Append(string, int, int)`, `AppendJoin`, `ToString(int, int)`, `Insert`, `Remove`, `Replace` and the set of `Length` | `string_builder_members.ts`: `StringBuilderMembers` | `string_builder_members.dart`: `StringBuilderMembers` | `StringBuilderMembers.java` |
| `string_chars` | `string.ToCharArray()`, `ToArray()` of a span over a string, and a string where a span keeps the array | `string_chars.ts`: `chars` | `string_chars.dart`: `chars` | none, `toCharArray()` |
| `string_compare_ordinal`, C# | `string.CompareOrdinal` of two strings and of a run of each | `string_compare_ordinal.ts`: `StringCompareOrdinal` | `string_compare_ordinal.dart`: `StringCompareOrdinal` | `StringCompareOrdinal.java` |
| `string_from_chars` | `new string` of a span or of chars | `string_from_chars.ts`: `stringFromChars`, which calls `String.fromCharCode` for [a short run](#short-runs-and-the-hosts-codec) and `TextDecoder` of UTF-16LE for a longer one without a lone surrogate | none, `String.fromCharCodes` | none, `new String` |
| `string_ignore_case`, C# | `Equals`, `StartsWith`, `EndsWith`, `IndexOf` and `Contains` of strings with `StringComparison.OrdinalIgnoreCase` | `string_ignore_case.ts`: `StringIgnoreCase` | `string_ignore_case.dart`: `StringIgnoreCase` | `StringIgnoreCase.java` |
| `string_info`, C# | `StringInfo.GetTextElementEnumerator` and `GetNextTextElementLength` of a string, by a table of .NET 10's grapheme-break property that `tools/GenerateGraphemeBreaks.cs` writes | `string_info.ts`: `StringInfo` | `string_info.dart`: `StringInfo` | `StringInfo.java` |
| `string_join`, C# | `string.Join` of an array, a list or strings one by one, `string.Join` of a list of builders, and `string.Concat` of an array or a list | `string_join.ts`: `StringJoin` | `string_join.dart`: `StringJoin` | `StringJoin.java` |
| `string_pad`, C# | `string.PadLeft` and `string.PadRight` | `string_pad.ts`: `StringPad` | `string_pad.dart`: `StringPad` | `StringPad.java` |
| `string_reader`, C# | `StringReader` and `TextReader` | `string_reader.ts`: `StringReader` | `string_reader.dart`: `StringReader` | `StringReader.java` |
| `string_remove`, C# | `string.Remove` | `string_remove.ts`: `StringRemove` | `string_remove.dart`: `StringRemove` | `StringRemove.java` |
| `string_repeat`, C# | `new string(char, int)` | `string_repeat.ts`: `StringRepeat` | `string_repeat.dart`: `StringRepeat` | `StringRepeat.java` |
| `string_replace`, C# | `string.Replace` of strings and of chars | `string_replace.ts`: `StringReplace` | `string_replace.dart`: `StringReplace` | `StringReplace.java` |
| `string_search`, C# | `string.IndexOfAny` | `string_search.ts`: `StringSearch` | `string_search.dart`: `StringSearch` | `StringSearch.java` |
| `string_split`, C# | `string.Split` | `string_split.ts`: `StringSplit`, and `split` of one char without options | `string_split.dart`: `StringSplit`, and `split` of one char without options | `StringSplit.java` |
| `string_trim`, C# | `string.Trim`, `TrimStart` and `TrimEnd` | `string_trim.ts`: `StringTrim` | `string_trim.dart`: `StringTrim` | `StringTrim.java` |
| `string_writer`, C# | `StringWriter` and `TextWriter`, a StringBuilder | `string_writer.ts`: `StringWriter` | `string_writer.dart`: `StringWriter` | `StringWriter.java` |
| `struct_value` | the copy of a value of a type parameter that a struct that is not readonly is the type argument of, and the mark of such a struct | `struct_value.ts`: `StructValue`, `copyValue`, `copyValues` | `struct_value.dart`: `StructValue`, `copyValue`, `copyValues` | `StructValue.java` |
| `text_element_enumerator`, C# | `TextElementEnumerator` of `StringInfo.GetTextElementEnumerator`: `MoveNext`, `ElementIndex` and `GetTextElement` | `text_element_enumerator.ts`: `TextElementEnumerator` | `text_element_enumerator.dart`: `TextElementEnumerator` | `TextElementEnumerator.java` |
| `text_or_chars` | the reads of a span of chars that may be over a string or over an array, in a body that takes either kind: an element, the array of chars, the string of a run and the copy of a run into an array | `text_or_chars.ts`: `charOf`, `charsOf`, `copyChars`, `textOf` | `text_or_chars.dart`: `charOf`, `charsOf`, `copyChars`, `textOf` | `TextOrChars.java` |
| `throw_expression` | a throw expression, as the right of `??` or a branch of a conditional | none, an arrow function that throws | none, `throw` | `ThrowExpression.java`: `ThrowExpression.raise` |
| `time_provider`, C# | `TimeProvider` and `TimeProvider.System`, which reads the feature `clock` and each target's UTC time | `time_provider.ts`: `TimeProvider` | `time_provider.dart`: `TimeProvider` | `TimeProvider.java` |
| `time_span`, C# | `System.TimeSpan`, a readonly struct over a long of ticks | `time_span.ts`: `TimeSpan` | `time_span.dart`: `TimeSpan` | `TimeSpan.java` |
| `utf8_encoding`, C# | `Encoding.UTF8` and `UTF8Encoding`: UTF-8 through `encoding_utf8`, or with .NET's exceptions, and `Encoding.ASCII`, with .NET's `?` | `utf8_encoding.ts`: `Utf8Encoding` | `utf8_encoding.dart`: `Utf8Encoding` | `Utf8Encoding.java` |
| `utf8_json_reader`, C# | `Utf8JsonReader` over bytes or a span of bytes, a struct that is not readonly over a copy of them, with .NET's tokens and exceptions | `utf8_json_reader.ts`: `Utf8JsonReader` | `utf8_json_reader.dart`: `Utf8JsonReader` | `Utf8JsonReader.java` |
| `utf8_json_writer`, C# | `Utf8JsonWriter` into an `ArrayBufferWriter<byte>` or a `MemoryStream`, with .NET's escapes, numbers, indents and checks | `utf8_json_writer.ts`: `Utf8JsonWriter` | `utf8_json_writer.dart`: `Utf8JsonWriter` | `Utf8JsonWriter.java` |
| `value_keys` | `Dictionary<TKey, TValue>` and `HashSet<T>` of keys that C# compares by value: tuples, records, readonly structs and classes that override `Equals` and `GetHashCode` | `value_keys.ts`: `ValueMap` and `ValueSet`, which extend `Map` and `Set` | none, `Map` and `Set` | none, `LinkedHashMap` and `LinkedHashSet` |

Each target's emitter names the feature of each construct it writes with the runtime. A binding names its feature
with the key `feature` of its target, and a binding whose template is the target's own API names none. A binding of a
feature of C# names the feature and no template, as [A feature of C#](#a-feature-of-c) gives.

### Short runs and the host's codec

A call of the host's codec has a cost of its own however short the run is, and it needs a string or a view of the run
first. So in TypeScript and Dart `encoding_utf8` writes the ASCII chars at the start of a short run in a loop, and
TypeScript's `string_from_chars` makes a short string with `String.fromCharCode` of 8 units at a time. The codec writes
a longer run, and what follows the first char that is not ASCII. No pair is cut there, because an ASCII char is not half
of one. The count of the bytes is checked before the loop, so a destination that is too short is not written.

Each pair is the nanoseconds of a call through the codec and then through the loop, the fastest of 41 samples over 128
ASCII texts.

| Target | What a loop makes | Up to | At 8 chars | At the threshold | Above it |
|---|---|---:|---:|---:|---:|
| TypeScript | The bytes of a run of a string | 24 | 47, 19 | 55, 56 | 50, 73 at 32 |
| TypeScript | The bytes of a run of an array of chars | 512 | 138, 17 | 1252, 906 | 2217, 1729 at 1024 |
| TypeScript | The new array of a string's bytes | 64 | 107, 31 | 117, 102 | 118, 192 at 80 |
| TypeScript | The string of a run of chars | 128 | 95, 18 | 338, 218 | 2296, 1691 at 1024 |
| Dart | The bytes of a run of a string | any | 32, 12 | none | 98820, 55794 at 65536 |
| Dart | The bytes of a run of an array of chars | any | 65, 9 | none | 308151, 50228 at 65536 |
| Dart | The new array of a string's bytes | any | 25, 8 | none | 97660, 36126 at 65536 |

- **Dart has no threshold.** `Utf8Encoder` is a loop over the chars too, and it writes into a list that the feature then
  copies, so the loop took less time at every length. Only what follows the first char that is not ASCII goes to it.
- **TypeScript keeps the codec for a long run of an array of chars** although the loop took less time there too. A
  string made of 8 units at a time is a tree in V8 until something reads it, so a long one holds more memory.
- **Java has no loop**, because SplashTheMusical's SvgWriter showed no gain from one. Timed alone, a loop took less time
  only up to about 10 chars of a string: 24 and 5 at 4 chars, 8 and 8 at 10, and 14 and 17 at 24. With a loop up to 16
  chars, SvgWriter went from a median of 1.18 ms to 1.15 ms when the build with the loop was loaded second in the JVM,
  and from 1.15 ms to 1.22 ms when it was loaded first.
- **SplashTheMusical's SvgWriter took 29% less time in TypeScript and 31% less in Dart**, the median of runs of the old
  and the new build in turn in one process: from 8.80 ms to 6.26 ms of CPU time, and from 3.91 ms to 2.68 ms.
  JsNumber.Format took 17% less in TypeScript, from 10.10 ms to 8.40 ms. In TypeScript a threshold of 16, 48 or 64 chars
  for a run of a string gave SvgWriter the same median within 2%.
- **The figures are sizes.** They are of 2026-12-29 on an Apple M3 Pro whose load average was 3 to 8, with node 22.16.0,
  `dart compile exe` of Dart 3.14.0 and the JVM of JDK 21.0.13.1.

### The zeros of a stackalloc in Dart

`fillRange` of a typed list is a loop in Dart, and `setRange` from a list of the same type copies memory. So
`StackArena` of `stack_arena.dart` zeroes a run with `setRange` from a list of zeros, one of each element type. Each
list keeps its 1024 elements, 15 KB in all, and a longer run is zeroed in pieces of 1024. So a long run adds nothing to
the zeros that stay in memory. The arena's own list of the element type grows to fit a long run and stays, as before.

Each row is the nanoseconds of zeroing a run in Dart, the fastest of 41 samples. One copy is `setRange` from a list of
zeros as long as the run.

| Elements | Form | 1 | 6 | 8 | 12 | 32 | 128 | 1024 | 1025 | 16384 |
|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| `char` | `fillRange` | 5.4 | 6.8 | 7.9 | 9.8 | 20.1 | 74.0 | 528 | 529 | 8317 |
| `char` | A loop | 2.2 | 4.4 | 5.4 | 7.3 | 16.7 | 67.7 | 492 | 492 | 7760 |
| `char` | One copy | 4.6 | 4.3 | 4.6 | 4.3 | 6.1 | 9.8 | 29 | 29 | 394 |
| `char` | Pieces of 1024 | 5.2 | 4.9 | 5.2 | 4.9 | 6.7 | 10.4 | 29 | 31 | 458 |
| `double` | `fillRange` | 5.4 | 6.8 | 7.9 | 9.8 | 20.1 | 74.0 | 528 | 529 | 8315 |
| `double` | A loop | 2.1 | 4.4 | 5.3 | 7.2 | 16.7 | 67.8 | 491 | 492 | 7760 |
| `double` | One copy | 4.0 | 5.2 | 5.5 | 6.1 | 9.1 | 24.1 | 101 | 101 | 1479 |
| `double` | Pieces of 1024 | 4.9 | 6.1 | 6.4 | 7.0 | 10.0 | 25.0 | 108 | 110 | 2067 |

- **A short run has no loop.** A loop took less time only below about 8 elements, and 12 of `double`, and it saved less
  than 4 ns there. SplashTheMusical's SvgWriter and JsNumber.Format take runs of 32 chars, and a render of its case
  `swimlanes-medium` takes 23,666 runs of 123 chars and 128 runs shorter than 32 elements. With a loop below 8, no part
  had a lower median in both of two measurements.
- **SplashTheMusical takes less time**, in 9 rounds of the old and the new build in turn, a process each:

  | What | Before, median and fastest | After | Change |
  |---|---:|---:|---:|
  | `renderSvg` of `swimlanes-medium` | 12.51, 9.97 ms | 4.33, 4.03 ms | -65%, -60% |
  | SvgWriter | 5.40, 4.80 ms | 3.93, 3.86 ms | -27%, -20% |
  | JsNumber.Format | 5.32, 5.02 ms | 4.17, 4.08 ms | -22%, -19% |

- **TypeScript keeps `fill`**, which is the host's own. A loop in its place added 1% to the time.
- **The figures are sizes.** They are of 2026-12-30 on an Apple M3 Pro whose load average was 19 to 33, with
  `dart compile exe` of Dart 3.14.0. The load adds to the times of both builds.

## A feature of C# or written by hand

A new feature is C# of the subset unless it must call a target's own API that the subset has no lowering for. One C#
source serves every target, so the targets do not drift apart, and `CSharpFeatureTests` holds it to the member of .NET
it replaces on .NET. A feature is written by hand per target when it needs what only the target has, such as the typed
arrays and the arena of `stack_arena`, the `chars` of `string_chars` or the correctly rounded parser that
`double_parse` calls, or a cost the subset cannot write. A binding calls a
feature of C# by a static method of the same name. For a member of a generic type, the method has a type parameter for
each of the type's, as `ListMembers.FindIndex<T>(List<T> list, Predicate<T> match)` replaces `List<T>.FindIndex`, and
the call passes the type's arguments, as `ListMembers.<Integer>findIndex(l, ...)` in Java. A method that is generic in
its own type parameters has no such method, so `Array.Sort` and `HashCode.Combine` are called by the transpiler, as
below. `listAddRange` of `list_add_range`, `listReverse` of `list_reverse` and the helpers of dictionaries and sets were
written by hand before a feature of C# could be generic.

A binding may choose per target. Where a target's own API gives .NET's results, its template is that API. Where it
does not, the binding calls the feature of C#. `Math.Clamp` of `int` is Dart's own `clamp`, and the feature
`math_clamp` in TypeScript and Java. Of `double`, Dart's `clamp` gives the most for NaN, so Dart takes the feature too.

### A feature of C#

- **Its sources declare one class**, named after the feature in Pascal case, as `MathClamp` of `math_clamp`, with no
  `[TargetName]` and no other type. The transpiler refuses anything else with the rule `feature`. The namespace is
  `InauguralSwim.Features`, or `InauguralSwim` for `js_math`, which a package ships, and the output writes neither.
- **It is lowered with the build's units**, in the same compilation, with the same bindings, through the same passes
  and with the same refusals as an author's code. A construct outside the subset is refused at its file and line. The
  file of `math_clamp` is named `InauguralSwim/runtime/MathClamp.cs` there. It is a unit of its own that uses no other unit, so it names no type of
  the author's.
- **A build lowers it only when one of its targets uses it**, and a target writes it only when that target uses it. A
  build that does not call `Math.Clamp` writes none of `math_clamp`, and a build that calls it of `int` writes no
  `math_clamp.dart`.
- **A binding calls its member** with the key `feature` and no `template` or `import`. The binding calls the static
  method of the feature's class of the bound member's name, the same types of parameters and the same return, as
  `MathClamp.Clamp(int, int, int)` of `Math.Clamp(int, int, int)`. The method of an instance member takes the receiver
  first, as `StringTrim.Trim(string)` of `string.Trim()`. A parameter of a `StringComparison`, an `IFormatProvider` or a
  `StringSplitOptions`, whose one value the call passes, is not one of its parameters, so `IntParse.Parse(string)`
  replaces `int.Parse(string, IFormatProvider)`. An out parameter is one, as `IntParse.TryParse(string?, out int)`. Before a target's passes, each such call is a call
  of that method, so the target names it as it names the class's method: `MathClamp.clampIntIntInt` in TypeScript and
  Dart, and `MathClamp.clamp` in Java.
- **It may use other features through their bindings**, those written by hand included. A call of a bound member or a
  `stackalloc` in it uses its feature as in a unit, and the target writes the features it uses with it. Its file
  imports them from the files beside it.
- **Each target writes it as the feature's file**: `math_clamp.ts`, which exports the class; `math_clamp.dart`, a
  library of its own that imports what it uses; and `MathClamp.java` in the package of the runtime. `swim runtime`
  transpiles every feature of C# into the runtime package.
- **A binding file's features are written by hand.** A feature of C# is a built-in feature, and a binding file's
  bindings may call it.

`CSharpFeatureTests` calls each feature of C# and the member of .NET it replaces with the same arguments and compares
the results, and holds each to transpile on every target. `Samples/Framework.cs` calls `Math.Clamp`,
`Samples/CsvText.cs` calls `Trim`, `Split`, `string.Join`, `int.Parse` and `int.TryParse`, and
`Samples/FrameworkCalls.cs` calls the member each other feature of C# replaces, `Samples/QueueWork.cs` uses a
`Queue<T>`, `Samples/StackWork.cs` a `Stack<T>`, `Samples/CollectionViews.cs` a `LinkedList<T>`, `Samples/SortedWork.cs` a `SortedSet<T>` and a
`SortedDictionary<TKey, TValue>`, `Samples/Durations.cs` a `TimeSpan`, `Samples/Utf8Text.cs` `Encoding.UTF8`, `Ascii`
and `Rune`, `Samples/DoubleText.cs` the text of a double, `Samples/SpanSearch.cs` the members of `MemoryExtensions` that
`char_span` replaces, `Samples/SpanChoices.cs` a `SearchValues<char>`, `Samples/SpanReturns.cs` the members that
`char_span`, `span_index_of` and `span_sequence` added for SplashTheMusical, `Samples/SpanRanges.cs` the `Split` of
`char_span`, a span sliced by a `Range` of `range` and the case of a span of `invariant_case`, `Samples/TextSpans.cs`
the bodies of `char_span`, `span_index_of` and `search_values` that take spans over strings, `Samples/ByteBuffers.cs` an
`ArrayBufferWriter<byte>`, `Samples/Shorts.cs` the reads of `BinaryPrimitives`, `Samples/JsonReading.cs` a
`Utf8JsonReader` and a `JsonDocument`, and `Samples/JsonWriting.cs` a `Utf8JsonWriter`, a `TextWriter`, a
`TextReader`, streams and `ArrayPool<T>`, and `Samples/PortableMath.cs` calls each function of `JsMath`. Every target
runs them and gives .NET's results.

`Array.Sort` and `Array.IndexOf` are generic, so no binding binds them. The transpiler calls the method of
`array_sort` or `array_index_of` of their parameters itself, as [subset/spans.md](subset/spans.md#sort-indexof-resize-clone-and-empty)
gives. `HashCode.Combine` is generic too, and the transpiler calls `Combine` of `hash_code_combine` with the hash of each
value, which is `Hash` of the feature for a string, a long and a double, as [subset/dictionaries-and-sets.md](subset/dictionaries-and-sets.md)
gives. .NET seeds its own `HashCode` at random, so `CSharpFeatureTests` holds the feature to hash equal doubles alike and
to the values it pins, and `TranspileTests` holds every target to the feature's values on .NET.

### JsMath of InauguralSwim.Portable

The package InauguralSwim.Portable is the files of the feature `js_math`, `JsMath*.cs` of
`src/InauguralSwim/Runtime/csharp`, as content files that compile into the author's project as the internal class
`InauguralSwim.JsMath`. Its project links those files, so the package and the feature have one source. The files need
.NET Core 3.0 or later, for `Math.FusedMultiplyAdd` and `double.IsFinite`, and C# 12, for the collection expressions of
their tables:

```xml
<ItemGroup>
  <PackageReference Include="InauguralSwim.Portable" Version="0.5.0-alpha" PrivateAssets="all" />
</ItemGroup>
```

- **The functions are V8's.** `Sin`, `Cos`, `Tan`, `Asin`, `Acos`, `Atan`, `Atan2`, `Log`, `Log2`, `Log10`, `Pow` and
  `Hypot` follow fdlibm as V8 12.4, Node 22's, has it in `src/base/ieee754.cc`, with the fused multiply-adds clang makes
  on macOS arm64, so each gives Node 22's double there. `Round` is `Math.round`, but it gives 0 from -0.5 to 0, where V8
  gives -0. `ChromiumSin`, `ChromiumCos` and `ChromiumPow` give the correctly rounded result, as Chromium 157 does on
  SplashTheMusical's arguments. Where the product of the power and the logarithm overflows, as in `ChromiumPow(10,
  1e308)`, `ChromiumPow` gives V8's infinity or 0, where SplashTheMusical's copy gives NaN. The functions come from SplashTheMusical, whose tests pin them to V8's last digits.
  .NET's `Math.Sin` and the others come from the platform's C runtime, so [subset/numbers.md](subset/numbers.md) refuses
  them, and the refusal names the function of `JsMath`.
- **A call is a call of the feature.** The transpiler compiles a unit whose sources name `JsMath` with the same files,
  under the paths of the feature's sources, so `JsMath` is the class of the feature and not a type of the unit. A call of
  it is a call of the class of `js_math` in every target, with no binding, and the target writes `js_math` in its
  runtime. A unit that declares `InauguralSwim.JsMath` is refused with the rule `csharp` at the type, as a declaration of
  an attribute of InauguralSwim.Annotations is.
- **A double-double is two doubles.** A feature of C# is one class, so the Chromium functions take the high and the low
  part of a double-double as two parameters and give them as two out values, where SplashTheMusical's copy has a struct
  and tuples. The arithmetic is the same, and each result has the same bits.
- **Nothing of it ships with the library.** The package is a development dependency, as InauguralSwim.Annotations is,
  and a pack of a project whose reference of it has no `PrivateAssets="all"` fails. `JsMath` is an internal class of the
  library's assembly, which references no assembly of InauguralSwim.
- **The cost** is an array of one element for each local passed as out in TypeScript, Dart and Java, as
  [subset/types-members-and-statements.md](subset/types-members-and-statements.md) gives. So `Sin`, `Cos` and `Tan` of
  an argument past pi/4 make two arrays a call, and the double-double arithmetic of the Chromium functions makes more.
  That was not measured.

`CSharpFeatureTests` holds `JsMath` to the bits of Node 22's results of each function on special and seeded arguments,
and to lines of SplashTheMusical's fixtures of V8 and Chromium.

### Where the features are written

Under the runtime vendored, the default, a build's units share one runtime folder. The transpiler writes the file of each feature the units use, and of each
feature that one needs, as each target names it:

| Target | Feature `array_empty` | Without a package name |
|---|---|---|
| `ts` | `src/runtime/array_empty.ts` | `runtime/array_empty.ts` |
| `dart` | `lib/src/runtime/array_empty.dart` | `runtime/array_empty.dart` |
| `java` | `src/main/java/<package>/runtime/ArrayEmpty.java`, the class `<package>.runtime.ArrayEmpty` | `<package>/runtime/ArrayEmpty.java` |

`<package>` is the root package of swim.json, so two libraries on one classpath do not share a runtime class. A unit
named `runtime` is refused, so the folder does not clash with a unit's.

A written file imports only the names of the runtime it uses. A TypeScript file imports each name from its feature's
file, as `import { chars } from '../runtime/string_chars.ts';`. A Dart unit's library imports the file of each
feature its parts use, as `import 'src/runtime/string_chars.dart';`. A Java file imports the class of each feature it
uses, as `import com.example.runtime.ArrayEmpty;`. Each emitter forms these imports in one method, `FeatureImport`.

### Writing a feature's file

- **TypeScript** exports each name where it declares it, as `export function chars(...)`. A file that a binding's
  template or a bound type names takes the names that the feature exports and that the template or the type writes,
  and a name exported as an `interface` or a `type` is imported as a type. A feature imports another feature as
  `./<feature>.ts`.
- **TypeScript** makes no state at load beside the functions of another feature. State a feature makes at load, such
  as the arena, is in a file of its own and marked `/* @__PURE__ */`.
- **Dart** is a library. A feature imports another feature as `'<feature>.dart'`, and the libraries it uses, such as
  `dart:typed_data`, itself.
- **Java** is one public final class named after the feature in Pascal case, `ArrayEmpty` for `array_empty`, in the
  package `swim.runtime`. The transpiler writes it in `<package>.runtime`.

## Vendored or published

The key `runtime` of a target in [swim.json](config.md#the-runtime) chooses where its files take the features from. A
library starts vendored and can switch to published later. The two modes write the same code. They differ only in the
specifiers of the imports of the runtime, in the manifest, and in whether the output holds the runtime's files.

| | Vendored, the default | Published |
|---|---|---|
| The runtime's files | The file of each feature the units use, in the runtime's folder of the output. | None. |
| A TypeScript file imports | `'../runtime/string_chars.ts'` | `'<runtime package>/string_chars'` |
| A Dart library imports | `'src/runtime/string_chars.dart'` | `'package:<runtime package>/string_chars.dart'` |
| A Java file imports | `<package>.runtime.StringChars` | `swim.runtime.StringChars` |
| The manifest | The dependencies of swim.json. | The dependencies of swim.json and the runtime package of `runtimePackage`. |

What each mode costs:

- **Vendored** copies the features a library uses into the library. Two libraries built separately each hold their own
  copy. In Java each copy is in its library's own package, so the classes do not clash, and a type of the runtime of one
  library is not the type of the other. A public member whose signature names a type of the runtime, such as the type of
  a bound class with a feature, therefore cannot take a value from another library's copy. `swim check` and `swim build`
  warn of each such member, with the rule `runtime`, at its line. A warning does not stop the build.
- **Published** shares one runtime package between the libraries that depend on it, and its types with it. The package
  holds every feature, not only those a library uses. In TypeScript and Dart the bundler or the compiler drops the
  features a program does not reach, as [Who trims](#who-trims) says. In Java the whole runtime jar is on the classpath
  unless a shrinker such as ProGuard or R8 runs. The runtime package is a dependency that the library's owner versions
  and publishes beside the library.

A feature of a [pack](#a-pack) is in the runtime too. Under published, a file imports it from the runtime package, so
that package is written with the binding files of the library's swim.json.

### The runtime package

`swim runtime --target <name> --out <folder>` writes a target's runtime package from the same feature files: every
feature with a file in the target, a file each, and its manifest. `--config <path>` adds the features of the binding
files of that swim.json. `--name` and `--version` name the package, and are the default name below and the version of
InauguralSwim when they are left out. The command publishes nothing to a registry.

| Target | Default name | Files |
|---|---|---|
| `ts` | `inauguralswim-runtime` | `package.json`, an ES module with `"sideEffects": false` that exports each feature as a subpath, `./<feature>`, which gives `dist/<feature>.js` and its types. `tsconfig.json` compiles `src/<feature>.ts` to `dist`. `npm install`, then `npx tsc`. |
| `dart` | `inauguralswim_runtime` | `pubspec.yaml`, `analysis_options.yaml`, and `lib/<feature>.dart`, which a library imports as `package:<name>/<feature>.dart`. |
| `java` | `inauguralswim:inauguralswim-runtime` | `pom.xml` of the group and the artifact of `--name`, given as `groupId:artifactId`, and `src/main/java/swim/runtime/<Feature>.java` in the package `swim.runtime`. `mvn install` or `mvn deploy`. |

`TranspileTests` writes each target's runtime package with `swim runtime`, depends on it by path, and runs every probe:
a `file:` dependency for npm, a `pubspec_overrides.yaml` with a path for pub, and `mvn install` into a local repository
of the test's own for Maven.

## A pack

A pack is a binding file, the features its bindings need, and the dependencies those need. The binding file lists the
features under `features`, in the form of `features.json`, and names the folder of their files under
`featureFolder`. [escape-hatches.md](escape-hatches.md#features-of-a-binding-file) gives the keys and the checks.

```json
{
  "features": {
    "round_digits": { "needs": [] }
  },
  "featureFolder": "Features",
  "M:System.Math.Round(System.Double,System.Int32)": {
    "ts": { "template": "roundDigits({0}, {1})", "feature": "round_digits" },
    "dart": { "template": "roundDigits({0}, {1})", "feature": "round_digits" },
    "java": { "template": "RoundDigits.round({0}, {1})", "feature": "round_digits" }
  }
}
```

The folder holds a folder per target: `Features/ts/round_digits.ts`, `Features/dart/round_digits.dart` and
`Features/java/RoundDigits.java`. A dependency of a pack's feature, such as an npm package it imports, goes in the
`dependencies` of the target in [swim.json](config.md#targets). The tests' `tests/InauguralSwim.Tests/bindings.json` is
this pack, and every target runs `Samples/Framework.cs`, which calls `Math.Round`.

## Who trims

Under the runtime vendored, the transpiler leaves out each feature the units do not use, in every target, and each body
of a feature's method that takes a span over a string and that no call reaches, as [Spans](subset/spans.md#a-string-as-a-span) gives. Within a written feature, and within the written types,
each target's own tools drop what a program does not reach:

| Target | Who trims | What it needs |
|---|---|---|
| TypeScript | The bundler of the program that imports the package, such as esbuild, drops unused types, functions and modules. | The written `package.json` has `"sideEffects": false`. State made at load is marked `/* @__PURE__ */`. `TranspileTests.AnEsbuildBundleOfOneMethodHoldsOnlyTheFeatureItUses` bundles one method and holds the bundle to the one feature it uses. |
| Dart | The compiler, `dart compile` or Flutter's build, drops unused members. | Nothing. |
| Java | Nothing by default. A shrinker such as ProGuard or R8 drops unused classes. | Each feature is a class of its own, so under the runtime vendored the jar holds only the classes of the features the units use. Under published the runtime jar holds every feature. |

## Adding to the runtime

A new member of the runtime goes in the file of a feature, which the binding or the emitter that needs it names. It
goes in a new feature when no feature replaces the same .NET type, or when it makes state at load. A new feature is C#
of the subset unless it must call a target's own API, as [A feature of C# or written by hand](#a-feature-of-c-or-written-by-hand)
says. A new feature has its line in `features.json`, its C# sources or its file in each target that needs one, its line
in the table above, and a sample that every target runs, with its probe in its own file. A feature of C# also has its
test against .NET in `CSharpFeatureTests`.
