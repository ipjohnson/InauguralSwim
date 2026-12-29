# UTF-8, Ascii and Rune

`System.Text.Encoding` and `UTF8Encoding` are the class `Utf8Encoding` of the feature `utf8_encoding`, `System.Text.Ascii`
is the class `Ascii` of the feature `ascii`, and `System.Text.Rune` is the readonly struct `Rune` of the feature `rune`,
C# of the subset in `src/InauguralSwim/Runtime/csharp`, which every target writes in its runtime, as `CSharpFeatureTests`
holds each to .NET's. A member is the feature's member of its name, and of its parameters where the feature declares
more than one of the name. `GetString`, `GetBytes` and `GetByteCount` of `Encoding.UTF8` convert through each target's
own UTF-8 codec, the functions of the feature `encoding_utf8` written by hand in each target, and so does every encoding
of `utf8_encoding` that replaces what is invalid. An encoding made to throw and `Encoding.ASCII` convert in the C# of
`utf8_encoding`.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `Encoding`, `UTF8Encoding` | `Utf8Encoding` | the same | the same |
| `Encoding.UTF8`, `new UTF8Encoding(false, true)` | `Utf8Encoding.uTF8`, `new Utf8Encoding().ofBoolBool(false, true)` | `Utf8Encoding.uTF8`, `Utf8Encoding.ofBoolBool(false, true)` | `Utf8Encoding.uTF8()`, `new Utf8Encoding(false, true)` |
| `Encoding.ASCII` | `Utf8Encoding.aSCII` | the same | `Utf8Encoding.aSCII()` |
| `Encoding.UTF8.GetString(bytes)`, `Encoding.UTF8.GetString(span)`, `Encoding.UTF8.GetString(bytes, i, n)` | `utf8Decode(bytes, 0, bytes.length)`, `utf8Decode(a, o, n)`, `utf8Decode(bytes, i, n)` | the same | `EncodingUtf8.decode(...)` of the same arguments |
| `Encoding.UTF8.GetBytes(text)`, `Encoding.UTF8.GetBytes(text.AsSpan(1), bytes)`, `Encoding.UTF8.GetBytes(chars, bytes)` | `utf8Encode(text)`, `utf8EncodeInto(text, 1, text.length - 1, bytes, 0, bytes.length)`, `utf8EncodeCharsInto(c_a, c_o, c_n, b_a, b_o, b_n)` | the same | `EncodingUtf8.encode(text)`, `EncodingUtf8.encodeInto(...)` of either |
| `Encoding.UTF8.GetByteCount(text)`, `Encoding.UTF8.GetByteCount(text.AsSpan(1))`, `Encoding.UTF8.GetByteCount(chars)` | `utf8ByteCount(text)`, `utf8ByteCountOf(text, 1, text.length - 1)`, `utf8ByteCountOfChars(a, o, n)` | the same | `EncodingUtf8.byteCount(...)` of each |
| `e.GetBytes(text)`, `e.GetBytes(chars, bytes)` | `e.getBytesString(text)`, `e.getBytesCharSpanByteSpan(c_a, c_o, c_n, b_a, b_o, b_n)` | the same | `e.getBytes(text)`, `e.getBytes(c_a, c_o, c_n, b_a, b_o, b_n)` |
| `e.GetString(bytes)`, `e.GetString(span)` | `e.getStringByteArray(bytes)`, `e.getStringByteSpan(a, o, n)` | the same | `e.getString(bytes)`, `e.getString(a, o, n)` |
| `e.GetString(bytes, i, n)` | `e.getStringOfRun(bytes, i, n)` | the same | the same |
| `e.GetByteCount(text)`, `e.GetMaxByteCount(n)`, `e.GetMaxCharCount(n)`, `e.GetPreamble()` | `e.getByteCountString(text)`, `e.getMaxByteCount(n)`, `e.getMaxCharCount(n)`, `e.getPreamble()` | the same | `e.getByteCount(text)` and so on |
| `catch (DecoderFallbackException)`, `catch (EncoderFallbackException)` | `DecoderFallbackException`, `EncoderFallbackException` of the feature `exceptions` | the same | `Exceptions.DecoderFallbackException`, `Exceptions.EncoderFallbackException` of the feature `exceptions` |
| `Ascii.IsValid(text)`, `Ascii.IsValid(bytes)`, `Ascii.IsValid(c)` | `Ascii.isValidOnText(text, 0, text.length)`, `Ascii.isValidByteSpan(a, o, n)`, `Ascii.isValidChar(c)` | the same | `Ascii.isValid(...)` |
| `Ascii.FromUtf16(text, bytes, out n)`, `Ascii.ToUtf16(bytes, chars, out n)`, `Ascii.EqualsIgnoreCase(a, b)` | `Ascii.fromUtf16(...)`, `Ascii.toUtf16(...)`, `Ascii.equalsIgnoreCase(...)`, whose status is an int | the same | the same |
| `Rune`, `new Rune(i)`, `new Rune(c)`, `new Rune(high, low)` | `Rune`, `new Rune().ofInt(i)`, `new Rune().ofChar(c)`, `new Rune().ofCharChar(high, low)` | `Rune.ofInt(i)` and so on | `new Rune(i)` and so on |
| `Rune.IsValid(i)`, `Rune.ReplacementChar`, `r.Value`, `r.EncodeToUtf16(chars)`, `r.EncodeToUtf8(bytes)` | `Rune.isValid(i)`, `Rune.replacementChar`, `r.value`, `r.encodeToUtf16(a, o, n)`, `r.encodeToUtf8(a, o, n)` | the same | `Rune.isValid(i)`, `Rune.replacementChar()`, `r.value()` and so on |
| `r.ToString()`, `r < s`, `r == s`, `default`, `new Rune[n]` | `r.toUtf16String()`, `Rune.lessThan(r, s)`, `r.equals(s)`, `new Rune()`, `Rune.newArray(n)` | the same, with `r == s` | the same |

- **A call of `Encoding.UTF8` is a call of `encoding_utf8`**, where the receiver is `Encoding.UTF8` itself and the call
  names no argument. A span over a string is the string, its offset and its length, as in [Spans](spans.md#a-string-as-a-span),
  so `GetBytes(text, span)` copies no char. Another receiver, as an `Encoding` local or a `new UTF8Encoding()`, calls
  the method of `utf8_encoding`, which calls the same function when the encoding replaces what is invalid.
- **Each target's codec gives .NET's results.** TypeScript decodes with one `TextDecoder` of `utf-8` with `ignoreBOM`,
  over a `subarray` of the bytes with no copy, and encodes with `TextEncoder`'s `encode` and `encodeInto`. Their WHATWG
  codec writes one U+FFFD for each maximal part of an invalid sequence and EF BF BD for a lone surrogate, as .NET does.
  Dart decodes with `Utf8Decoder(allowMalformed: true)` over the run and encodes with `Utf8Encoder`. Dart's decoder
  skips a leading byte order mark, so the feature puts U+FEFF back where the run starts with EF BB BF. Java decodes with
  `new String(bytes, offset, length, UTF_8)`. Java reads ED A0 to ED BF, the start of a surrogate's bytes, and what
  follows as one U+FFFD, where .NET writes one for each byte, so where its text holds a U+FFFD the feature decodes the
  run apart after each such ED. Java encodes with `getBytes(UTF_8)`, which writes `?` for a lone surrogate, so a text
  with a lone surrogate takes an encoder of `UTF_8` whose replacement is EF BF BD. `GetByteCount` counts the chars in a loop
  in every target, because no codec counts without writing. No case keeps the C# path for want of a match.
- **A loop writes the ASCII chars at the start of a short run in TypeScript, and of any run in Dart**, because a call of
  the codec costs more than a few char reads. The codec writes a long run and what follows the first char that is not
  ASCII, so the bytes are the same. [The runtime](../runtime.md#short-runs-and-the-hosts-codec) gives the length of a
  short run, the times, and why Java has no loop. `Samples/Utf8Lengths.cs` encodes runs on both sides of each length,
  with a char of each size, a pair and a lone surrogate at the start, in the middle and at the end, and its probes give
  .NET's results in every target.
- **The encoder writes .NET's bytes.** A surrogate pair is four bytes, and a lone surrogate is U+FFFD, `EF BF BD`, as
  .NET's replacement fallback writes it. `GetMaxByteCount(n)` is `(n + 1) * 3` and `GetMaxCharCount(n)` is `n + 1`, as
  .NET's are, and each throws where its result passes an int. `GetMaxByteCount` computes in ints, which TypeScript
  holds in a number. `GetBytes` into a span shorter than the text's bytes throws `ArgumentException` and writes
  nothing, where .NET may write a part first.
- **The decoder writes .NET's text.** Each maximal part of an invalid sequence is one U+FFFD, as the Unicode Standard
  recommends and .NET does: a lead byte and the continuation bytes that could still begin a valid sequence, or the one
  byte when there are none. An overlong form, a surrogate's bytes and a code point past U+10FFFF are invalid.
- **A UTF8Encoding made with `throwOnInvalidBytes: true` throws** `DecoderFallbackException` for invalid bytes and
  `EncoderFallbackException` for a lone surrogate. Each is bound in the built-in binding file to a class of the feature
  `exceptions` that extends the target's `ArgumentException`, as .NET's do, so a catch of either catches it and so does a
  catch of `ArgumentException`. Java nests them in the class `Exceptions`, because a Java file holds one public class.
- **`Encoding.ASCII` is an object of the same class** made to write each char past U+007F as the byte of `?` and to
  read each byte past 0x7F as `?`, as .NET's replacement fallback for ASCII does, a surrogate pair as two `?`. It has no
  preamble, `GetByteCount` is the text's length, `GetMaxByteCount(n)` is `n + 1` and `GetMaxCharCount(n)` is `n`.
- **`GetString(bytes, i, n)` is the method `GetStringOfRun`**, because a span is an array, an offset and a count in the
  output, so `GetString` of a span and of a run of an array take the same types. It throws
  `ArgumentOutOfRangeException` for a run out of the array, as .NET does.
- **`Encoding.UTF8` as a value, `Encoding.ASCII` and `new UTF8Encoding(...)` make an object each time**, which holds whether it throws and whether its
  preamble is the byte order mark, so the feature makes no state at load. **The cost** is an allocation for each, where
  .NET shares `Encoding.UTF8`.
- **`Ascii`'s results are .NET's**: `FromUtf16` and `ToUtf16` copy up to the first char that is not ASCII or the end
  of the destination, and give `Done`, `InvalidData` or `DestinationTooSmall` as .NET does. `OperationStatus` is an
  enum, an int in the output, as [Types, members and statements](types-members-and-statements.md) gives enums.
  `EqualsIgnoreCase` gives false for a pair with a char that is not ASCII, as .NET does.
- **A Rune is a readonly struct of the sources** as TimeSpan is: one object, compared by its value, a key, an element
  and a field as [Records and structs](records-and-structs.md) gives. Its constructors throw `ArgumentOutOfRangeException`
  for a surrogate or a value past U+10FFFF, which is thrown as `ArgumentException`. A readonly struct of the subset
  declares no `ToString`, so .NET's `ToString` is the struct's `ToUtf16String`. Its zero is U+0000, which `default`, a
  field without a value and each element of `new Rune[n]` hold. **The cost** is an allocation for each Rune made.
- **`foreach` over `EnumerateRunes` of a string is a `while` over its indexes**, as
  `let t1_t: string = text; let t2_i: number = 0; while (t2_i < t1_t.length) { let r: Rune = Rune.enumeratedAt(t1_t, t2_i); t2_i = t2_i + r.utf16SequenceLength; ... }`.
  `EnumeratedAt` of the feature `rune` gives the rune of a surrogate pair, `Rune.ReplacementChar` for a surrogate that
  is not in a pair and the rune of any other char, as .NET's enumerator does, and the index moves past the rune before
  the body, so a `continue` moves on. **The cost** is an allocation for each rune, as above.
- **What stays refused.** With the rule `member` or `call`: a member the features do not declare, as
  `Encoding.Unicode`, `Encoding.Latin1`, `GetChars`, `GetDecoder`, `Rune.DecodeFromUtf16` and the overloads
  of `Ascii` of bytes and chars together, as `Ascii.Equals(bytes, chars)`. With the rule `type`: `string.EnumerateRunes`
  outside a `foreach`, whose enumerator has no lowering. With the rule `static-state`: a static field of an encoding. With the rule
  `expression`: a conversion to a Rune, as `(Rune)c`, and a Rune in a string, as `$"{rune}"`, which is written
  `rune.ToString()`.

`tests/InauguralSwim.Tests/Samples/Utf8Text.cs` encodes text with lone surrogates and astral chars with
`Encoding.UTF8` into arrays and spans, decodes it and invalid sequences again, with a UTF8Encoding that throws and a
catch of each exception and of `ArgumentException`, copies ASCII into bytes with `Ascii.FromUtf16`, compares keywords
with `Ascii.EqualsIgnoreCase`, and reads code points and YAML escapes as runes. Its probes `Utf8Text.ProbeEncodes`,
`ProbeMaxByteCounts`, which calls `GetMaxByteCount` at the most count that an int holds the bytes of,
`ProbeDecodes`, `ProbeAscii` and `ProbeRunes` give .NET's results in every target. `Samples/Enumerables.cs` loops over
`EnumerateRunes` of a string with a surrogate pair and a lone surrogate, and its probe `Enumerables.ProbeEnumerables`
gives .NET's result in every target. `CSharpFeatureTests` holds `EnumeratedAt` to `EnumerateRunes`.
`Samples/AppText.cs` encodes a text with an accent and an astral char with `Encoding.ASCII`, decodes it, decodes a
slice of a span of bytes with `Encoding.ASCII` and a run of an array with `Encoding.UTF8`, and its probe
`AppText.ProbeAsciiEncoding` gives .NET's results in every target. `Samples/Utf8Malformed.cs` decodes the malformed
sequences of .NET's tests of `UTF8Encoding`, truncated sequences, overlong forms, surrogates encoded in UTF-8, code
points past U+10FFFF and the bytes F5 to FF, through each overload of `GetString`, an `Encoding` local and a
`new UTF8Encoding()`, decodes byte order marks, and encodes texts with lone high and low surrogates into arrays and into
spans over strings and over chars. Its probes `Utf8Malformed.ProbeMalformedDecodes`,
`Utf8Malformed.ProbeLoneSurrogateEncodes` and `Utf8Malformed.ProbeByteOrderMarks` give .NET's results in every target.
