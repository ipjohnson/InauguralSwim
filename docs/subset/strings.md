# Strings

A string is a string in every target, of UTF-16 units, so an index and a length are .NET's. Its members are bindings of
the built-in binding file, `src/InauguralSwim/bindings.json`, and the table below is its templates. A member marked C#
is a feature of C# of [runtime.md](../runtime.md), which that target transpiles. Every comparison and search is ordinal.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `a + b`, `$"{a}:{b}"`, `s += x` | a template literal: `` `${a}:${b}` `` | an interpolated string: `"${a}:${b}"` | `a + ":" + b` |
| `$"{builder}"` of a `StringBuilder`, `$"{x}"` of an object whose type of the sources declares `ToString()`, `$"{n}"` of one that may be null | `` `${builder.toString()}` ``, `` `${x.toString()}` ``, `` `${(n === null) ? "" : n!.toString()}` `` | the same, with `==` | `builder.toString()`, `x.toString()`, `((n == null) ? "" : n.toString())` |
| a char in a string | `${String.fromCharCode(c)}` | `${String.fromCharCode(c)}` | `c` |
| a bool in a string | `${b ? "True" : "False"}` | the same | `(b ? "True" : "False")` |
| a long in a string | `${l}` | `${l}` | `l` |
| `$"{i:x2}"`, `$"{i:D3}"` of an int, a byte or a ushort, `$"{l:N0}"` of a long, `$"{d:R}"`, `$"{d:G}"` of a double | `NumberFormat.ToHex(i, 2, false)`, `NumberFormat.ToDecimal(i, 3)`, `NumberFormat.ToGrouped(l)` of the feature `number_format`, C#, and `DoubleToString.format(d)` | the same | the same |
| a string that may be null in a string | `${s ?? ""}` | the same | `java.util.Objects.toString(s, "")` |
| `i.ToString()`, `i.ToString(CultureInfo.InvariantCulture)` | `String(i)` | `i.toString()` | `Integer.toString(i)` |
| `l.ToString()`, `u.ToString()` of a long and a uint, with or without `CultureInfo.InvariantCulture` | `String(l)` | `l.toString()` | `Long.toString(l)`, `Integer.toUnsignedString(u)` |
| a double in a string, `d.ToString()`, `d.ToString(CultureInfo.InvariantCulture)`, `d.ToString("R", CultureInfo.InvariantCulture)`, `d.ToString("G")` | `DoubleToString.format(d)` of the feature `double_to_string`, C# | the same | the same |
| `d.ToString("F2", CultureInfo.InvariantCulture)`, `d.ToString("F" + n.ToString(CultureInfo.InvariantCulture), ...)`, `d.ToString("G6", ...)`, `d.ToString("0.###", ...)` | `DoubleFormat.Fixed(d, 2)`, `DoubleFormat.Fixed(d, n)`, `DoubleFormat.General(d, 6)`, `DoubleFormat.Places(d, 3)` of the feature `double_format`, C# | the same | the same |
| `d.TryFormat(span, out n)`, `d.TryFormat(span, out n, "R", CultureInfo.InvariantCulture)` | `DoubleToString.tryFormat(d, span_a, span_o, span_n, n)` of the feature `double_to_string`, C# | the same | the same |
| `c.ToString()` | `String.fromCharCode(c)` | the same | `String.valueOf(c)` |
| `int.Parse(s)`, `int.TryParse(s, out v)`, with or without `CultureInfo.InvariantCulture` | `IntParse` of the feature `int_parse`, C# | the same | the same |
| `int.Parse(s, style, CultureInfo.InvariantCulture)`, `int.TryParse(span, style, CultureInfo.InvariantCulture, out v)` and the other overloads of a string or a span of chars, with or without a style, and those of `uint` | `IntParse.Parse(s, bits)`, `IntParse.TryParse(span, bits, v)`, `IntParse.ParseUInt` and `IntParse.TryParseUInt` of the feature `int_parse`, C#, with the bits of a constant `NumberStyles` | the same | the same |
| `i.TryFormat(span, out n, default, CultureInfo.InvariantCulture)` of an int, a uint or a long | `NumberFormat.TryFormat(i, span, n)` of the feature `number_format`, C#, and `NumberFormat.TryFormatUInt` of a uint, which Java holds as an int | the same | the same |
| `i.ToString("x2", CultureInfo.InvariantCulture)`, `i.ToString("D5")` of an int | `NumberFormat.ToHex(i, 2, false)`, `NumberFormat.ToDecimal(i, 5)` of the feature `number_format`, C# | the same | the same |
| `e.ToString()`, `e.GetHashCode()` of an enum of the sources, of a name `e` | `e === 100 ? "Thin" : e === 400 ? "Normal" : NumberFormat.ToDecimal(e, 0)`, `e` | the same, with `==` | the same, with `==` |
| `$"got {t.Kind}"`, `t.Kind.ToString()` of an enum of the sources, of a value that is not a name | `` `got ${EnumText.name(t.kind, new Int32Array([0, 1, 7]), ["Id", "Arrow", "Number"])}` `` of the feature `enum_text`, C# | the same, with `Int32List.fromList` | the same, with `new int[] {...}` and `new String[] {...}` |
| `f.ToString()`, `$"{f}"` of an enum with `[Flags]` | `EnumText.flags(f, new Int32Array([0, 1, 2, 4]), ["None", "Top", "Right", "Bottom"])` of the feature `enum_text`, C# | the same | the same |
| `Convert.FromBase64String(s)` | `Base64.FromBase64String(s)` of the feature `base64`, C# | the same | the same |
| `double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture)`, `double.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out v)`, of a string or a span of chars, without a style or with a style of the white space, the leading sign, the point, the thousands and the exponent | `doubleParse(s, 167)`, `doubleTryParse(s, 32, v)`, `doubleParse(s.substring(o, o + n), 167)` of a span over a string, and `doubleParseSpan(s_a, s_o, s_n, 167)` of one over an array, of the feature `double_parse`, with the bits of the style | the same | `DoubleParse.parse(s, 167)`, `DoubleParse.tryParse(s, 32, v)` |
| `s.Substring(i)`, `s.Substring(i, n)` | `s.substring(i)`, `s.substring(i, i + n)` | the same | the same |
| `s.IndexOf(c)`, `s.IndexOf(c, i)`, `s.IndexOf(c, StringComparison.Ordinal)` | `s.indexOf(String.fromCharCode(c), i)` | the same | `s.indexOf(c, i)` |
| `s.IndexOf(t, StringComparison.Ordinal)`, `s.IndexOf(t, i, StringComparison.Ordinal)` | `s.indexOf(t, i)` | the same | the same |
| `s.LastIndexOf(c)`, `s.LastIndexOf(c, i)` | `s.lastIndexOf(String.fromCharCode(c), i)` | the same | `s.lastIndexOf(c, i)` |
| `s.IndexOfAny(chars)`, `s.IndexOfAny(['#', '<'])` | `StringSearch.IndexOfAny(s, chars)` of the feature `string_search`, C# | the same | the same |
| `s.Remove(i)`, `s.Remove(i, n)` | `StringRemove.Remove(s, i, n)` of the feature `string_remove`, C# | the same | the same |
| `s.StartsWith(t, StringComparison.Ordinal)`, `s.EndsWith(...)` | `s.startsWith(t)`, `s.endsWith(t)` | the same | the same |
| `s.StartsWith(c)`, `s.EndsWith(c)` | `s.startsWith(String.fromCharCode(c))` | the same | `s.startsWith(String.valueOf(c))` |
| `s.Contains(t)`, `s.Contains(t, StringComparison.Ordinal)`, `s.Contains(c)`, `s.Contains(c, StringComparison.Ordinal)` | `s.includes(t)` | `s.contains(t)` | `s.contains(t)`, `s.indexOf(c) >= 0` |
| `s.Equals(t, StringComparison.OrdinalIgnoreCase)`, `string.Equals(a, b, ...)`, and `StartsWith`, `EndsWith`, `IndexOf(t)`, `IndexOf(t, i)` and `Contains(t)` with it | `StringIgnoreCase` of the feature `string_ignore_case`, C# | the same | the same |
| `s.Trim()`, `s.Trim(c)`, `s.Trim(c1, c2)`, `s.Trim([c1, c2])`, `s.Trim(chars)`, and `TrimStart` and `TrimEnd` of each | `StringTrim` of the feature `string_trim`, C# | the same | the same |
| `s.Split(c)` | `s.split(String.fromCharCode(c))` | the same | `StringSplit` of the feature `string_split`, C# |
| `s.Split(c, options)`, `s.Split([c1, c2], options)`, `s.Split((char[]?)null, options)`, `s.Split(t, options)` | `StringSplit` of the feature `string_split`, C#, with whether the options remove empty parts and trim them | the same | the same |
| `s.Split(c1, c2)`, `s.Split(chars)`, `s.Split()` | `StringSplit.Split(s, [c1, c2], false, false)` of the feature `string_split`, C# | the same | the same |
| `s.ToCharArray()` | `chars(s)` of the feature `string_chars` | the same | `s.toCharArray()` |
| `s.PadLeft(n)`, `s.PadLeft(n, c)`, `s.PadRight(n)`, `s.PadRight(n, c)` | `StringPad` of the feature `string_pad`, C# | the same | the same |
| `string.Join(t, parts)`, `string.Join(c, parts)`, of an array or a list, `string.Join(c, a, b, c)`, `string.Join(c, builders)` of a list of `StringBuilder` | `StringJoin.Join(t, parts)`, `StringJoin.Join(c, [a, b, c])` and `StringJoin.JoinBuilders(c, builders)` of the feature `string_join`, C# | the same | the same |
| `s.Replace(a, b)`, `s.Replace(a, b, StringComparison.Ordinal)`, `s.Replace(c, d)` | `StringReplace` of the feature `string_replace`, C# | the same | the same |
| `string.CompareOrdinal(a, b)`, `string.CompareOrdinal(a, i, b, j, n)` | `StringCompareOrdinal` of the feature `string_compare_ordinal`, C# | the same | the same |
| `StringInfo.GetTextElementEnumerator(s)`, and `MoveNext()`, `ElementIndex` and `GetTextElement()` of its `TextElementEnumerator`, `StringInfo.GetNextTextElementLength(s)` | `StringInfo.GetTextElementEnumerator(s)` and `StringInfo.GetNextTextElementLength(s)` of the feature `string_info`, and `TextElementEnumerator` of the feature `text_element_enumerator`, C# | the same | the same |
| `s.ToUpperInvariant()`, `s.ToLowerInvariant()`, `char.ToUpperInvariant(c)`, `char.ToLowerInvariant(c)`, `span.ToLowerInvariant(destination)` of spans of chars | `InvariantCase` of the feature `invariant_case`, C# | the same | the same |
| `string.IsNullOrEmpty(s)` | `!s` | `(s ?? "").isEmpty` | `java.util.Objects.requireNonNullElse(s, "").isEmpty()` |
| `string.IsNullOrWhiteSpace(s)` | `CharIsWhiteSpace.isNullOrWhiteSpace(s)` of the feature `char_is_white_space`, C# | the same | the same |
| `string.Equals(a, b)`, `string.Equals(a, b, StringComparison.Ordinal)` | `a === b` | `a == b` | `java.util.Objects.equals(a, b)` |
| `s.Equals(t, StringComparison.Ordinal)` | `s === t` | `s == t` | `s.equals(t)` |
| `string.Empty` | `""` | `""` | `""` |
| `string.Create(CultureInfo.InvariantCulture, $"...")` | the interpolated string | the same | the same |
| `StringComparer.Ordinal.GetHashCode(s)` | `HashCodeCombine` of the feature `hash_code_combine`, C# | the same | the same |
| `string.Concat(a, b, c, d, e)`, `string.Concat(s.AsSpan(0, i), " ", s.AsSpan(j))`, `string.Concat(c1, c2)` of chars | `` `${a ?? ""}${b ?? ""}...` ``, `` `${s.substring(0, 0 + i)} ${s.substring(j)}` ``, `` `${String.fromCharCode(c1)}${String.fromCharCode(c2)}` `` | an interpolated string, the same | `a + b + ...`, `s.substring(0, 0 + i) + " " + s.substring(j)`, `"" + c1 + c2` |
| `string.Concat(parts)` of an array or a list of strings | `StringJoin.Join("", parts)` of the feature `string_join`, C# | the same | the same |
| `new string(span)`, `new string(chars)`, `new string(chars, i, n)`, `span.ToString()` | `stringFromChars(a, o, n)` of the feature `string_from_chars` | `String.fromCharCodes(a, o, o + n)` | `new String(a, o, n)` |
| `new string(text.AsSpan(i, n))`, `text.AsSpan(i, n).ToString()` of a span over a string | `text.substring(i, i + n)` | the same | the same |
| `new string(text)`, `text.ToString()` of a span parameter or local that holds only spans over strings | `text_a.substring(text_o, text_o + text_n)` | the same | the same |
| `new string(c, n)` | `StringRepeat.Repeat(c, n)` of the feature `string_repeat`, C# | the same | the same |
| `s[i..j]`, `s[..j]`, `s[i..]`, `s[1..^1]` | `s.substring(i, j)`, `s.substring(0, j)`, `s.substring(i, s.length)`, `s.substring(1, s.length - 1)` | the same | `s.substring(i, j)` and so on, with `s.length()` |
| `new StringBuilder()`, `new StringBuilder(capacity)` | `new StringBuilder()` of the feature `string_builder` | `StringBuffer()` | `new StringBuilder()` |
| `new StringBuilder(text)`, `new StringBuilder(text, capacity)` | `new StringBuilder().append(text)` | `StringBuffer(text ?? "")` | `new StringBuilder(java.util.Objects.toString(text, ""))` |
| `b.Append(s)`, `b.Append(c)`, `b.Append(i)` | `b.append(s)` | `(b..write(s ?? ""))`, `(b..writeCharCode(c))`, `(b..write(i))` | `b.append(java.util.Objects.toString(s, ""))`, `b.append(c)`, `b.append(i)` |
| `b.Append(span)` | `b.append(text)` of the span's text, as `b.Append(s)` | the same | the same |
| `b.Append(c, n)` | `StringBuilderAppend` of the feature `string_builder_append`, C# | the same | the same |
| `b.Append(other)` of a `StringBuilder` | `b.append(other?.toString() ?? null)` | `(b..write(other ?? ""))` | `b.append(java.util.Objects.<CharSequence>requireNonNullElse(other, ""))` |
| `b.Clear()` | `b.clear()` | `(b..clear())` | `b.delete(0, Integer.MAX_VALUE)` |
| `b.Append(CultureInfo.InvariantCulture, $"{n}")`, `FormattableString.Invariant($"{n}")` | `` b.append(`${n}`) ``, `` `${n}` `` | `(b..write("${n}"))`, `"${n}"` | `b.append("" + n)`, `"" + n` |
| `b.Append(s, i, n)`, `b.AppendJoin(c, list)`, `b.AppendJoin(t, list)`, `b.Insert(i, c)`, `b.Insert(i, s)`, `b.Remove(i, n)`, `b.Replace(t, u)`, `b.Replace(c, d)` | `StringBuilderMembers.Append(b, s, i, n)` and so on, of the feature `string_builder_members`, C# | the same | the same |
| `b.ToString(i, n)` | `StringBuilderMembers.Substring(b, i, n)` of the feature `string_builder_members`, C# | the same | the same |
| `b[i]`, `b[^1]` | `b.charCodeAt(i)`, `b.charCodeAt(b.length - 1)` | `b.toString().codeUnitAt(i)` | `b.charAt(i)` |
| `b.Length`, `b.ToString()` | `b.length`, `b.toString()` | the same | `b.length()`, `b.toString()` |
| `b.Length = n`, `b.Length--`, `b.Length -= n` | `StringBuilderMembers.setLength(b, n)`, `StringBuilderMembers.setLength(b, b.length - 1)` of the feature `string_builder_members`, C# | the same | the same, with `b.length()` |
| `string[]`, `new string[n]` | `(string \| null)[]`, `new Array<string \| null>(n).fill(null)` | `List<String?>`, `List<String?>.filled(n, null)` | `String[]`, `new String[n]` |
| `switch (s)`, `s switch { "a" => ... }` | an `if` chain of `===` | an `if` chain of `==` | an `if` chain of `java.util.Objects.equals` |
| `a?.b` | `a === null ? null : a!.b` | `a == null ? null : a!.b` | `(a == null) ? null : a.b` |
| `a?[i]` of an array, a list, a string or an indexer of the sources, `d?[k]` of a dictionary | `a === null ? null : a![i]`, `a![a!.length - 1]` of `a?[^1]`, `a!.charCodeAt(i)`, `a!.getItem(i)`, `dictionaryGet(d!, k)` | `a == null ? null : a![i]`, the same | `(a == null) ? null : a[i]`, `a.get(i)` of a list, `a.charAt(i)`, `a.getItem(i)`, `DictionaryGet.get(d, k)` |
| `a?.b ?? c` of a `b` that may be null, as a `double?` | `((a === null) ? null : a!.b) ?? c` | the same, with `==` | `(((a == null) ? null : a.b) != null) ? ((a == null) ? null : a.b).doubleValue() : c` |
| `a?[i]?.b ?? c`, `a?.b?.c ?? d` | `a === null ? c : a![i] === null ? c : a![i]!.b` | the same, with `==` | the same, with `==` |
| `a ?? b` | `a ?? b` | `a ?? b` | as [Nullable values](nullable-values.md) gives it |

- **A part of a string is a string, a char, an int, a long, a bool, a double or a span of chars**, of `+`, `+=` and an
  interpolation. A char is its UTF-16 unit, a bool is `True` or `False` as .NET writes it, a long is its digits, a double
  is its text as the next item gives it, a span of chars is a new string of its units, as its `ToString` gives, and a
  string that is null is empty. A span over a string is its substring, with no copy into chars, and so is a span parameter, a span local or another place of the sources that holds a span over a string, as [Spans](spans.md#a-string-as-a-span) gives. `1 + 2 + s` adds before it
  joins, as C# does. A hole of an interpolation has no alignment. Its format is `D` or `X` of an int, a byte or a ushort,
  as `ToString` of an int takes them below, `N0` of a long, which writes its digits in groups of three with `,` and a
  `-` before a negative one, or `R` or `G` of a double, which is the double's text. Another format, as `{d:F2}` or
  `{i:N0}` of an int, and a format of a short or an sbyte, whose `X` writes 16 or 8 bits, are refused with the rule
  `format`. An enum of the sources in a string is its text, as `ToString()` gives it below. An enum of .NET, whose
  names the output does not hold, is refused with the rule `expression`. A `StringBuilder` is the text its `ToString()`
  gives. An object of a class, a struct or a record of the sources is the text of the `ToString()` its type or a base
  of the sources declares, and C# writes no text for one that is null, so a part that may be null is
  `x == null ? "" : x.ToString()`. That reads it twice, so it has no side effect, or it is refused with the rule
  `expression`. A record whose `ToString()` C# writes, which prints its members, an interface and another object are
  refused with the rule `expression`.
  `StringBuilder.Append($"...")` takes the string the interpolation makes. **The cost**: each target joins as its own
  strings do, and Java adds `""` in front when the first part is a char or an int, so it is not added as a number.
- **An interpolated string that C# converts to a handler of the sources is the handler's calls**, as C# compiles it.
  The handler is a type of the sources with `[InterpolatedStringHandler]`, as SplashTheMusical's `SvgValueHandler` is,
  and a parameter of its type takes the interpolated string: `svg.WriteAttribute("transform", $"translate({x},{y})")`.
  The output makes the handler in a local before the statement, `new SvgValueHandler(10, 2, svg)`, with the length of
  the literal parts, the number of holes and what `[InterpolatedStringHandlerArgument]` names, the call's object or
  its arguments. Each literal part is a call of `AppendLiteral` and each hole a call of the `AppendFormatted` that C#
  chose by the hole's type, so a double is written as the handler writes it and not as .NET's `ToString` does. The call
  takes the local. Refused with the rule `call`: a hole with an alignment or a format, a generic `AppendFormatted`, an
  `Append` that returns `bool`, a constructor with an `out` parameter, a span as the constructor's argument, and a
  call whose object or other arguments have a side effect, or that cannot be read into a local before its statement.
  A handler of .NET, as that of `StringBuilder.Append($"...")`, is its member's to lower, as above. **The cost** is that
  of the handler's own calls.
- **A double's text is .NET's in the invariant culture**: `ToString()`, with `CultureInfo.InvariantCulture`, with the
  format `"R"`, `"G"` or an empty one, a double in a string, and `TryFormat` into a span of chars. .NET Core 3.0 and
  later write the shortest digits that read back as the double, and of those the closest to it. The text has no
  exponent when the decimal point falls from 3 zeros before the first digit to the 17th digit or the last digit,
  whichever is further, as `0.0001`, `10000000000000000` and `99999999999999980`, and is `1E-05`, `1E+17` and
  `1.2345678901234568E+19` otherwise. A zero is `0` or `-0`, and the others are `NaN`, `Infinity` and `-Infinity`.
  The feature `double_to_string`, C#, takes the shortest digits from the target's own text, `String(d)` in TypeScript,
  `d.toString()` in Dart and `Double.toString(d)` in Java. Where neither .NET nor the target writes an exponent, that
  text without the final `.0` of a whole number in Dart and Java is .NET's text, and the feature returns it. The
  magnitude is then from 1e-4 to below 1e17 in TypeScript and Dart, and from 1e-3 to below 1e7 in Java. Outside that
  range each target writes a layout of its own, such as `1e+21`, `1e+21` and `1.0E21`, and the feature writes .NET's
  layout from its digits. Java writes the shortest digits from JDK 19 on,
  and of a subnormal it may write two digits where one reads back, as `4.9E-324` of `double.Epsilon`. The feature
  then takes the one digit that reads back, as .NET does, which it checks with `double_parse`. `TryFormat` writes
  nothing and gives false and 0 when the span is too short, as .NET's does. `ToString()` and a double in a string read
  the current culture in .NET, which writes `∞` for an infinity in many cultures and `,` as the decimal separator in
  some, and the output writes the invariant culture's text. A format of the next item is the feature `double_format`'s.
  Another format, as `"N2"` or `"0.00"`, and a hole of another format, as `{d:F2}`, are refused with the rule
  `format`, a culture other than the invariant one with the rule `culture`, and `TryFormat` into a span of UTF-8 bytes
  and `StringBuilder.Append(d)` with the rule `call`. A `float` and a `decimal` in a string are refused with the rule
  `format`. **The cost** of a text is the target's own text of the double. Outside the range above it is also a
  scan of that text and two arrays of chars, and the parse of one digit for a subnormal of two.
- **`ToString` of a double with `F` or `G` and a count of digits, or with `0` and `#`s after the point, is .NET's**
  with the invariant culture. `F` and up to two digits, and `F` alone, which is `F2`, write the digits to that many places
  after the point, padded with zeros. `"F" + n.ToString(CultureInfo.InvariantCulture)` of an int `n` is `F` and `n`, and
  the output does not check that `n` is from 0 to 99, where .NET reads another text as a custom format. `G` and one or two
  digits other than 0 write that many significant digits without zeros at the end, with an exponent of `E`, a sign and
  at least two digits, as `1.23457E+15`, when the first digit is at or past the precision's place or more than 4 zeros
  after the point. `"0"`, and `"0."` and `#`s, as `"0.###"`, write the digits to as many places as `#`s, without zeros at
  the end and without the point when none are left. .NET rounds the exact value of the double halfway to the even digit
  for `F` and `G`, so `2.5` is `2` with `F0` and `0.125` is `0.12` with `F2`. For `0` and `#`s, it rounds the exact value
  so to 15 significant digits, and then rounds those digits halfway up, so `0.125` is `0.13` with `"0.##"` and
  `1234567890123455` is `1234567890123460` with `"0"`. A negative value keeps its sign when it rounds to zero, as
  `-0.00` and `-0`, and so does -0. NaN and the infinities are `NaN`, `Infinity` and `-Infinity`. The feature
  `double_format`, C#, reads the exact decimal digits of the double, an integer below 2^53 times a power of two, which no
  target's own text gives, and rounds them as .NET does. `CSharpFeatureTests` holds it to .NET for each format over
  doubles at the halfway points, at the bounds of the layouts and of random bits and magnitudes. Another custom format,
  as `"0.00"`, `G0` and `g` with a count, a format that is not a constant of these, and a format of a hole, are refused
  with the rule `format`. **The cost:** the digits of a double are up to 767, which the feature computes in limbs of four
  digits, a multiplication of each limb for each 6 powers of five or 13 powers of two of its exponent, and the doubling
  or halving that finds the exponent. A double near 1 takes a few dozen steps, and the least subnormal about 40,000. That
  was not timed.
- **An int's text is its invariant text**: `-` and the digits 0 to 9. .NET writes the current culture's negative sign
  for `ToString()` and in a string, which is `-` in the invariant culture and in most cultures.
- **`int.Parse` and `int.TryParse` are .NET's with `NumberStyles.Integer` and the invariant culture**: white space of
  .NET's at either end, one sign, the digits 0 to 9, and trailing `'\0'`. Every target's own parse differs: Java's
  takes other digits, Dart's takes `0x`, white space of its own and 64 bits, and TypeScript's stops at the first char that
  is not a digit. `int.Parse` throws where .NET throws: `ArgumentException` for null, and the target's error of `throw`
  for a text it does not parse, which only a catch of every exception catches, as [Exceptions](exceptions.md) gives.
- **`int.Parse`, `int.TryParse`, `uint.Parse` and `uint.TryParse` of a style and of a span are .NET's** with the
  invariant culture. The style is a constant of `AllowLeadingWhite`, `AllowTrailingWhite` and `AllowLeadingSign`, as
  `None` and `Integer` are, or of the white space and `AllowHexSpecifier`, as `HexNumber` is, and the feature
  `int_parse` reads the text as .NET does for those bits. A conditional of two such constants, as
  `hex ? NumberStyles.AllowHexSpecifier : NumberStyles.None`, is a conditional of their bits. The feature reads the
  white space of .NET where the style allows it, one sign where it allows it, the digits, or at most 8 hexadecimal
  digits after leading zeros, which are the bits of an int, and trailing `'\0'`. A uint takes `-0` and overflows for any other negative value, as .NET's does. Another style, as
  `AllowThousands`, `Float` or `AllowParentheses`, a style that is not a constant, and a span of UTF-8 bytes are
  refused with the rule `call`, and a culture other than the invariant one with the rule `culture`. A string and a
  span over one are read where they are, by the body of the feature over a string, with no copy. `CSharpFeatureTests` holds the feature to .NET for each style and each text of up to four chars of an
  alphabet of signs, digits, letters and white space.
- **`TryFormat` of an int, a uint or a long writes its invariant text** into a span of chars and gives true and the
  count of chars, or writes nothing and gives false and 0 when the span is too short, as .NET does. Its format is
  `default` or empty, and its provider is `CultureInfo.InvariantCulture`, `default` or left out. A format is refused
  with the rule `format`, and a span of UTF-8 bytes with the rule `call`. `TryFormat` of a double is the feature
  `double_to_string`, as the table above gives. In TypeScript the feature writes a long whose magnitude is below 2^53
  from a number, in one int or two, and only another long with a bigint's `/` and `%` for each digit.
  SplashTheMusical's `JsNumber.Format` takes 14% less time with it in Node 22, measured on 2026-12-29. Through a number
  it took 6% more in Dart 3.14 and 7% more in Java 21, so those write each long from itself.
- **`ToString` of an int takes the format `D` or `X`**, in either case, with a count of digits up to 99, and null or an
  empty format, as .NET writes them with the invariant culture: `D` pads the digits after the sign with zeros, and `X`
  writes the hexadecimal digits of the value's bits, so -1 is `ffffffff`. Another format, as `N0` or `F2`, and a format
  that is not a constant are refused with the rule `format`.
- **`ToString()` and `GetHashCode()` of an enum of the sources are .NET's** for an enum of int, byte or ushort. Its hash
  is its value. Its text is the name of its value, and the digits of a value without a name. Of a local, a parameter
  or a field, it is a conditional of each name in the order the enum declares them, and a constant is its name or its
  digits. Of another value, as a property or a call, it calls `EnumText.Name` of the feature `enum_text`
  with the value, which is read once, and an array of the enum's values and one of its names, which the output writes
  at the call. An enum with `[Flags]` calls `EnumText.Flags`, which gives the name of a value that has one, and
  otherwise joins with `", "` the names whose bits the value holds, taken from the largest value down where their bits
  are not yet taken and written from the smallest, or gives the digits when bits are left, as .NET 10 does. 0 is the
  name of 0 or `"0"`. The values are in their order as unsigned numbers, as .NET orders them. An enum with two names of
  one value, which .NET may give either of, is refused with the rule `call`, and in a string with the rule
  `expression`, and so is an enum of another type. `e?.ToString()` of a nullable enum is the text of the value that
  `?.` read, or null. `CSharpFeatureTests` holds the feature to .NET's `ToString` of an enum with `[Flags]` and of one
  without. **The cost** is a comparison for each name before the one that matches, and the two arrays the output makes
  at each call of the feature.
- **`GetHashCode` of a string is the hash `StringComparer.Ordinal.GetHashCode` gives it**, the feature
  `hash_code_combine`'s hash of its UTF-16 units: `text.GetHashCode()`, `string.GetHashCode(text)` and
  `string.GetHashCode(span)` of a span of chars, which is hashed as a string of its chars. .NET's hash of a string
  differs from one process to the next, so a result of .NET's does not depend on its value, and equal text has equal
  hashes in every target. A comparison is refused with the rule `call`. **The cost** for a span that is not a whole
  string is its substring, or the string made of its chars where it is over an array. The sample `SmallMembers.Probe` holds it.
- **`Convert.FromBase64String` is .NET's**: the feature `base64` skips space, tab, carriage return and line feed
  anywhere, reads groups of four chars of the base64 alphabet, the last of which may end with one or two `'='`, and
  throws `FormatException` for any other text and `ArgumentNullException` for null. The result is a `byte[]`, as
  [Numbers](numbers.md) gives. `CSharpFeatureTests` holds it to .NET for each text of up to six chars of an alphabet of
  letters, digits, padding, white space and others.
- **`double.Parse` and `double.TryParse` are .NET's with a constant style and the invariant culture**, as .NET 10
  reads a text. `NumberStyles.Float` takes white space of .NET's at either end, one sign, the digits 0 to 9 with one
  decimal point, an exponent of `e` or `E` with one sign, and trailing `'\0'`. A style of some of `AllowLeadingWhite`,
  `AllowTrailingWhite`, `AllowLeadingSign`, `AllowDecimalPoint`, `AllowThousands` and `AllowExponent` takes only the
  parts it names, so `NumberStyles.None` takes digits and trailing `'\0'` only, and `AllowDecimalPoint` takes `1.5` and
  not `-1.5`. Where the style does not read a number, .NET reads `Infinity`, `-Infinity`
  and `NaN` in either case of each ASCII letter, `+` before any of them and `-` before `NaN`, between any of Unicode's
  White_Space and without `'\0'`, with any style. A value that rounds past the greatest double is an infinity, and one of at most half
  of the least is a zero of its sign. An overload without a style takes `NumberStyles.Float | NumberStyles.AllowThousands`, which skips
  `,` after a digit and before the point, and so does a style with `AllowThousands`. The feature takes the style's bits.
  A style that is not a constant, or that has another bit, as `AllowTrailingSign`, `AllowParentheses`, `AllowCurrencySymbol` or
  `AllowHexSpecifier`, is refused with the rule `call`, and an overload without a culture with the rule `culture`. `double.Parse` throws where .NET throws, as `int.Parse`
  does, and `double.TryParse` writes 0 for a text it does not parse. Each target's own parser takes another grammar, as
  measured on Node 22, Dart 3.14 and JDK 21: TypeScript's `Number` takes `0x10`, Unicode's white space and an empty
  text as 0, Dart's `double.parse` takes Unicode's white space, and Java's `Double.parseDouble` takes `0x1p4`, a
  trailing `d` or `f` and every char up to space as white space. None takes `infinity` in lower case.
- **The value is the correctly rounded double.** The feature `double_parse`, which each target writes by hand, reads
  .NET's grammar itself and gives the significant digits with an exponent, as `12345e-7`, to the target's own parser,
  which rounds them once. It gives at most 800 significant digits and a nonzero digit after them for any it drops, which
  rounds as the digits it drops do, because a halfway point between two doubles has at most 768 significant digits.
  Java specifies `Double.parseDouble` to round correctly. ECMAScript lets `Number` round a text of more than 20
  significant digits otherwise, and Dart's documentation of `double.parse` does not say how it rounds. V8 and the Dart VM round
  correctly, and the probe holds them to .NET's bits. `NaN` is the target's own NaN, whose bits differ from .NET's, as
  [Numbers](numbers.md) gives for `BitConverter`. A span of chars is its array, its offset and its length, as
  [Spans](spans.md) gives, and a span over a string is that string or its `Substring`, because each target's parser takes
  a string. [What copies a string](spans.md#what-copies-a-string) gives the time of the substring.
  **The cost:** a parse reads its text twice, once in the feature and once in the target's parser, and makes a string
  of the significant digits. A span over an array is copied into a string first, and Java's `double.Parse`
  makes the array of one element it reads the value from. That was not measured.
- **A culture other than the invariant one and a comparison other than the ordinal ones are refused with the rule
  `culture`.** Where a member of .NET takes a `StringComparison`, the call passes `StringComparison.Ordinal`, or
  `OrdinalIgnoreCase` to a member of `string` below, and where it takes an `IFormatProvider`,
  `CultureInfo.InvariantCulture`. The output leaves both out. An overload that reads the
  current culture, as `StartsWith(string)` and `IndexOf(string)` do, is refused with a text that names the ordinal one.
  `ToUpper`, `ToLower`, `CompareTo` and `string.Compare` have no binding and are refused with the rule `call`.
- **`string.Concat` joins strings, spans of chars and objects given one by one** as `+` joins them, so a string that is
  null is empty. Five or more strings are the params span of .NET's overload, which the output does not make. A span
  over a string is that string or its `Substring`, so nothing is copied into chars. Another span of chars is
  `new string(span)`. An object is the text of
  its value, which is one of the parts of a string above, as `string.Concat(c1, c2)` of chars. `Concat` of an array or a
  list of strings is `string.Join` of them with an empty separator. `Concat` of an array of objects, of a span given
  whole and of a list of another type is refused with the rule `call`.
- **`OrdinalIgnoreCase` compares as the feature char_span does for spans**: a char by `char.ToUpperInvariant`, except
  U+017F, which .NET keeps, and a surrogate pair by its code point's upper case, so `"\U00010428"` equals
  `"\U00010400"`. `Equals`, `StartsWith`, `EndsWith`, `IndexOf` of a string, from the start or from an index, and
  `Contains` of a string call the method of the feature `string_ignore_case` of their name and `IgnoreCase`, which
  `CSharpFeatureTests` holds to .NET's. Two strings that are null are equal, and null equals no string. A member that
  the feature has no method for, as `LastIndexOf` and `IndexOf` of a char with `OrdinalIgnoreCase`, is refused with the
  rule `call`. **The cost:** each char that differs is mapped by the table of the feature `invariant_case`, and a
  surrogate pair makes two strings of two chars. That was not timed.
- **`Split` of one char with `StringSplitOptions.None`** keeps every empty part, as .NET does. Java's own split takes a
  regular expression and drops the empty parts at the end, so Java writes the feature `string_split`.
- **`Split` of chars one by one or of an array of them, without options,** calls the feature `string_split` with
  neither option, so `text.Split(',', ';')` keeps every empty part, and `text.Split()` of no chars splits on .NET's white
  space. .NET 10 takes chars one by one as a span of params, which the output makes an array. A span of chars given
  whole is refused with the rule `call`.
- **`Split` with `RemoveEmptyEntries`, `TrimEntries` or both, or of chars or of a string,** calls the feature
  `string_split` in every target. `TrimEntries` trims each part of .NET's white space, and `RemoveEmptyEntries` then
  leaves out each part that is empty. Chars that are null or none, as `Split((char[]?)null, options)`, split on .NET's
  white space, and a string that is null or empty is no separator. The options are a constant. An overload with a count,
  and options that are not a constant, are refused with the rule `call`.
- **`Trim` takes .NET's white space**, the chars of Unicode's White_Space, which no target's own trim takes: TypeScript's
  and Dart's take U+FEFF, TypeScript's leaves U+0085, and Java's takes each char up to U+0020. So every target writes the
  feature `string_trim`. `Trim`, `TrimStart` and `TrimEnd` of a char or of chars take those chars, and of chars that
  are null or none, .NET's white space. `text.Trim(' ', '\t')` and `text.Trim([' ', '\t'])` call .NET's overload of a
  span of chars, which the feature takes as the span's string or array, offset and length. A text that loses no char is itself,
  as in .NET.
- **`string.CompareOrdinal` gives .NET's number**, not only its sign: null before every string, the difference of the
  first UTF-16 units that differ, and otherwise the difference of the lengths. .NET compares the units in pairs, reading
  0 past the shorter string's end, so `""` against `"\0a"` gives -97, and the feature does the same.
  `string.CompareOrdinal(a, i, b, j, n)` compares a run of at most `n` units of each from its index, and gives the
  difference of the first units that differ or of the runs' lengths. A negative index or length, or an index past the
  end of its string, throws `ArgumentOutOfRangeException`, as .NET does.
- **`ToCharArray()` is a new array of the string's UTF-16 units**, as in .NET. `AsSpan` of a string, its implicit
  conversion to a span and its slices copy nothing in every target: the span is the string, its offset and its length, as
  [Spans](spans.md#a-string-as-a-span) gives with [what copies a string](spans.md#what-copies-a-string). An overload of a
  run is refused as a member of .NET.
- **`PadLeft` and `PadRight` call the feature `string_pad`**: the text with the char, or a space, before or after it
  until it is the total width long. A text that long or longer is itself, and a negative width throws.
- **`ToUpperInvariant` and `ToLowerInvariant` map by a table of Unicode 17.0.0**, the simple case mappings of its
  UnicodeData.txt, which the feature `invariant_case` holds. U+0131 stays itself in upper case and U+0130 in lower case,
  as in .NET. A string's mapping maps a surrogate pair as its code point, as U+10428 to U+10400, and keeps a lone
  surrogate. A char's mapping maps one UTF-16 unit. `ToLowerInvariant` and `ToUpperInvariant` of a span of chars write
  the span's mapping into a destination span and give its length, or write nothing and give -1 when the destination is
  shorter, as `MemoryExtensions` does. Each target's own `toUpperCase` is a full mapping, which turns U+00DF
  into `SS` and may change a string's length, so every target writes the feature. .NET takes its mappings from the
  machine's ICU, so its results follow that ICU's Unicode version. ICU 74 of Ubuntu 24.04 follows Unicode 15.1, and .NET
  there leaves unchanged the letters of the case pairs that Unicode 16.0 and 17.0 added, 110 mappings such as U+A7CB to
  U+0264 and Garay's letters, which the feature maps. The ICU of macOS 27 follows Unicode 17.0, and .NET there gives
  each mapping of the table. `CSharpFeatureTests` holds the feature to .NET for every UTF-16 unit and every
  supplementary code point, and takes .NET's unchanged letter only for those pairs. **The cost:** the two tables are 388
  runs of four ints, about 6 KB, made once when the class is loaded. A char of ASCII maps by one test, and another char
  by a binary search of about 8 steps. A string's mapping makes an array of its length, and a new string when a unit
  changes. That was not timed.
- **A text element is .NET 10's extended grapheme cluster**, as `StringInfo.GetTextElementEnumerator(s)` and
  `StringInfo.GetNextTextElementLength(s)` give it, by the rules of Unicode's UAX #29 that .NET 10 takes and the
  grapheme-break property of Unicode 16.0, which .NET 10 holds. A run of Prepend joins what follows it unless that is a
  control, CR LF is one element, a control is one alone, Hangul's jamo join into syllables, pictographs join over ZWJ
  after their Extend, regional indicators join in pairs, and Extend, ZWJ and SpacingMark join what is before them.
  .NET 10 has no rule GB9c of Indic conjuncts, so `क्षि` is two elements, and it reads a surrogate that is not in a pair
  as U+FFFD, whose property is Other. No target's own segmentation is .NET's: TypeScript's `Intl.Segmenter` follows the
  engine's ICU, which takes GB9c, Java's `BreakIterator.getCharacterInstance` follows the JDK's version of Unicode, and
  Dart's core libraries have none. So every target writes the features `string_info` and `text_element_enumerator`, whose table `tools/GenerateGraphemeBreaks.cs` writes
  from the property .NET reads. `ElementIndex` and `GetTextElement()` throw `InvalidOperationException` before the
  first `MoveNext()` and after the last, as .NET's do. Another member, as `GetNextTextElement`,
  `ParseCombiningCharacters`, an overload from an index, and `Current` and `Reset` of the enumerator, is refused with
  the rule `call`, or `member` for a property, and `new StringInfo(s)` with the rule `expression`. `CSharpFeatureTests` holds the features to
  .NET for every code point beside a code point of each property and between pictographs and ZWJ, and for random
  strings of combining marks, emoji ZWJ sequences, regional indicators and Hangul. The sample `TextElements` holds them
  in every target. **The cost:** the table is 2123 runs of an int each, about 8 KB, made once when the class is loaded.
  A char of Latin-1 reads its property from an array, and another char by a binary search of about 11 steps, a few
  times for each code point of an element. `GetTextElement()` makes a new string at each call, where .NET keeps the
  one it made. That was not timed.
- **`string.Join` writes a separator or an element that is null as empty**, which TypeScript's, Dart's and Java's own
  joins do not all do, so every target writes the feature `string_join`. Its array or its list of strings is passed
  whole. Strings given one by one, which C# passes as a span of params, are an array of them. A list of `StringBuilder`
  is the text of each, and a builder that is null is empty, which the feature's `JoinBuilders` writes, because Java
  erases its list to the list of strings' type. Objects given one by one, a span given whole, and a list of another type
  are refused with the rule `call`.
- **`new string(c, n)` is the char `c` `n` times**, of the feature `string_repeat`, and an empty string for 0. A
  negative `n` throws `ArgumentException`, of which .NET's `ArgumentOutOfRangeException` is a kind.
- **`LastIndexOf` of a char, from the end or from an index, is the target's own `lastIndexOf`**, which searches back
  from the index, as .NET's does. **`IndexOfAny` of chars** gives the index of the first char of the string that is one
  of them, of the feature `string_search`, which no target's string has. **`Remove(i)` and `Remove(i, n)`** give the
  string without its chars from `i`, or without the run of `n` from `i`, of the feature `string_remove`, which throws
  `ArgumentException` for an index or a count out of the string, as .NET's does, and gives the string itself for 0.
  `LastIndexOf` of a string, `IndexOfAny` from an index and `LastIndexOfAny` are refused, with the rule `culture` where
  the overload reads the current culture and `call` otherwise.
- **`Replace` replaces each run of the old value that does not overlap one before it**, from the start, and a new value
  that is null is empty, as in .NET. An empty old value throws `ArgumentException`. TypeScript's `replace` of a string
  replaces the first run only and writes null as `null`, and Java's `replaceAll` takes a regular expression, so every
  target writes the feature `string_replace`. `Replace` with `StringComparison.Ordinal` is the same. With
  `OrdinalIgnoreCase` it is refused with the rule `call`, and with another comparison with the rule `culture`.
- **`string.Empty` is `""`.**
- **`string.Create(CultureInfo.InvariantCulture, $"...")` is its interpolated string**, whose holes are those of any
  interpolation, so a hole with a format, as `{r:x2}`, is refused with the rule `format`. **`string.Create` of a
  `SpanAction` is refused by design with the rule `call`**: its lambda writes the chars through a span it is given,
  which no target has a form of. A string is built with a `StringBuilder`, `new string` of an array of chars, or an
  interpolation.
- **`StringComparer.Ordinal.GetHashCode(s)` is the hash of `s`'s UTF-16 units of the feature `hash_code_combine`**,
  which `HashCode.Combine` gives a string. .NET seeds a string's hash at random in each process, so no program depends
  on its value. The hash of another comparer, as `StringComparer.OrdinalIgnoreCase`, is refused with the rule `call`.
- **A template that writes a value twice reads it into a local first**, as [escape-hatches.md](../escape-hatches.md) gives:
  `s.Substring(i, n)` writes `i` twice, so an `i` that is not a name is a local of its own, and in a loop's condition
  it is refused with the rule `binding`.
- **The output does not check an index or a length**, where .NET throws: `Substring` past the end and `IndexOf` from
  past the end. TypeScript clamps them, Dart and Java throw. .NET's tests hold them.
- **An array of strings holds null until it is written**, as an array of objects does, and a read is asserted with `!`
  where C# knows it is not null. `Split` gives Dart a `List<String>`, which a `List<String?>` holds. `foreach` over an
  array that is not a name, as `text.Split(',')`, reads it into a local once.
- **`StringBuilder` is the target's own**, `StringBuffer` and `StringBuilder`, and in TypeScript the class of the
  feature `string_builder` over a string, which appends with `+=`. `Append` of null, a string or a builder, appends nothing. An `Append` gives the
  builder, so calls chain: Dart writes a cascade. An assignment to `Length`, a compound assignment of it, and `++` and
  `--` of it call `SetLength` of the feature `string_builder_members` with the new length, which cuts the text or pads
  it with `'\0'` as .NET does, throws `ArgumentException` for a negative length, and gives the new length. A compound
  assignment and a step read the builder twice, so the builder has no side effect, and a postfix step gives the new
  length, so its value is not read: it is a statement or a part of a for statement's header. Either is refused with the
  rule `binding` otherwise. **The cost** of a cut is a copy of the text, as of `Remove`. `Append` of a span of chars appends the span's text: a span over a string is that
  string or its `Substring`, and another span is `new string(span)`. `Append(c, n)` appends `c` `n` times with the
  feature `string_builder_append`, which throws `ArgumentException` for a negative `n` in every target, where Dart's
  own repeat is empty. `Clear` empties the builder and gives it. `b[i]` reads a char, and `b[^1]` reads `Length`, so `b`
  has no side effect. An element of a builder that is written is refused with the rule `binding`. `new
  StringBuilder(capacity)` is a new builder, and the output does not keep the capacity or check that it is not
  negative. `new StringBuilder(s)` starts with `s`, which is empty when it is null. `Append(CultureInfo.InvariantCulture,
  $"...")` appends the interpolated string, as `FormattableString.Invariant($"...")` is it. `Append(s, i, n)` appends
  the run of `n` chars of `s` from `i`, `AppendJoin` of a char or a string and a list of strings appends them with the
  separator between, `ToString(i, n)` gives a run of the text, `Remove(i, n)` removes a run, and `Replace` of strings or
  chars replaces each run of the old value that does not overlap one before it, from the start, as `string.Replace`
  does. Each calls the feature `string_builder_members`, which throws `ArgumentException` for a run out of the text,
  an empty old value and an `Append` of a run of null, where .NET throws `ArgumentOutOfRangeException`,
  `ArgumentException` or `ArgumentNullException`, which are kinds of it. `AppendJoin` of strings one by one or of an
  array is refused with the rule `call`. **The cost:** `ToString(i, n)` makes the builder's whole string, and `Remove`
  and `Replace` make it and append it again, as no target's builder removes or replaces in place. **`Capacity` is refused by design with the rule `member`**, because it is .NET's allocation, which no target
  has. **The cost:** Dart's `StringBuffer` has no index, so Dart's `b[i]` makes the builder's string, of its whole
  length, at each read. That was not timed.
- **`new string` of chars copies the run once**, as .NET does. TypeScript reads it 4096 units at a time with
  `String.fromCharCode`, and a lone surrogate stays as it is in every target.
- **A switch over a string compares ordinally**, and a case may be `null`.
- **`a?.b` is `a == null ? null : a.b`** in every target, so `a` is written twice. An `a` with a side effect, as a call,
  is read into a local before the statement, where what the statement evaluates before it has no side effect, and
  refused with the rule `expression` elsewhere. `?.` reads a field, a property, a method's value or the
  `Length` of a string or an array. A `?.` that gives a struct, as `text?.Length`, is the left of `??`, and then the two
  are one conditional, `text == null ? 0 : text.length`. So is a `?.` whose member C# knows is not null, as
  `text?.Trim() ?? ""`. A `?.` whose member may be null, as `parent?.PaddingLeft` of a `double?`, may stand alone, and
  on the left of `??` it is the left of the `??`, `(parent == null ? null : parent.PaddingLeft) ?? 15`, so the right is
  taken when `parent` is null and when `PaddingLeft` is null, as in C#. A `?.` that calls a method that returns nothing is a statement of its own, `if (a != null)
  a.M();`, or the body of a member that returns nothing, as `void Add(string s) => _lines?.Add(s);`.
- **`a?[i]` is `a == null ? null : a[i]`**, with the element access that `a[i]` has: an element of an array or a list,
  a char of a string, the value of a dictionary's key, which throws for a missing key as `d[k]` does, and a call of the
  getter of an indexer of the sources, of one index or more. An index from the end, `a?[^1]`, reads the length of `a`.
  `a?[i]` follows the rules of `?.`: `a` has no side effect, and an `a?[i]` that gives a struct, as an int or a char, is
  the left of `??`. A range in `?[]` of an array or a string is a new array or string, as `a[i..j]` is, and of a list
  or another collection is refused with the rule `expression`.
- **A chain of `?.` and `?[]` on the left of `??` is one conditional for each link**, as `a?[i]?.b ?? c` is `a == null ?
  c : a[i] == null ? c : a[i].b`, when the last member gives a struct that is not nullable or C# knows it is not null.
  A chain whose last member may be null is the left of the `??`, as the item above gives. The output writes `c`
  once for each link, so it has no side effect, and one that may is refused with the rule `expression`. The links
  before the last are written again in each test, so their indexes have no side effect either.
- **`a ?? b` and `a ??= b` of a string or an object are written as [Nullable values](nullable-values.md) gives them.**
- **Dart's analyzer is told to ignore** `unnecessary_null_comparison`, `dead_null_aware_expression` and
  `invalid_null_aware_operator` in every file, because a test or a `??` that C# writes of a value it knows is not null is
  dead code in Dart. It ignores `equal_elements_in_set` too, because a set's collection expression may repeat an
  element, which the set holds once, as in C#.

`tests/InauguralSwim.Tests/Samples/CsvText.cs` builds, searches, splits, joins and parses text with every other row above,
and the probe `TranspileProbe.ProbeTexts` gives .NET's results in every target.
`Samples/Casing.cs` upper-cases and lower-cases strings and chars of ASCII, Latin-1, Greek, the Turkish i, a surrogate
pair and a lone surrogate, and the probe `TranspileProbe.ProbeCasings` gives .NET's results in every target. `Samples/ParsedDoubles.cs`
parses doubles from strings and spans with each overload of `double.Parse` and `double.TryParse`, over texts of each
part of the grammar: past 17 significant digits, at and around the halfway points between two doubles, past 800
digits, subnormal, overflowing, symbols and every malformed form. The probes `TranspileProbe.ProbeParsedNumbers`,
`TranspileProbe.ProbeParsedDigits`, `TranspileProbe.ProbeParsedExtremes`, `TranspileProbe.ProbeParsedSymbols`,
`TranspileProbe.ProbeParsedMalformed`, `TranspileProbe.ProbeParsedGrouped` and `TranspileProbe.ProbeParsedHalves` give
.NET's results for them in every target, and `TranspileProbe.ProbeParsedWhiteSpace` for each UTF-16 unit before and
after a number and around `NaN`.
`Samples/StringMembers.cs` compares strings with `Ordinal` and `OrdinalIgnoreCase` over cases, a surrogate pair, U+017F,
the dotless i and null, hashes them with `StringComparer.Ordinal`, makes strings with `string.Empty` and
`string.Create`, splits them with each option and separator, trims chars from them, joins lists, replaces runs and
chars, and appends slices, repeats and spans to a `StringBuilder` that it reads by index and clears. The probes
`StringMembers.ProbeStringComparisons`, `ProbeStringCreates`, `ProbeStringSplits`, `ProbeStringTrims`,
`ProbeStringJoins`, `ProbeStringReplaces` and `ProbeStringBuilders` give .NET's results in every target.
`Samples/LayoutCalls.cs` cuts and pads the `Length` of a `StringBuilder` with `=`, `-=`, `--` and `++`, and its probe
`LayoutCalls.Probe` gives .NET's result in every target.
`Samples/DoubleText.cs` writes the text of doubles at each bound of the layout without an exponent, of powers of ten,
of subnormals, of integers above 2^53, of zeros of each sign, of NaN and of the infinities, in each form above, and its
probes `DoubleText.ProbeDoubleTextBounds`, `DoubleText.ProbeDoubleTextPowers`, `DoubleText.ProbeDoubleTextSubnormals`,
`DoubleText.ProbeDoubleTextIntegers`, `DoubleText.ProbeDoubleTextForms` and `DoubleText.ProbeDoubleTextLimits`, which
writes the doubles at and beside each limit of the range where the target's own text is .NET's, give .NET's results in
every target.
`Samples/LongText.cs` writes longs of each sign with `TryFormat` at and beside 2^53, the bounds of an int and each power
of ten, and the least and the most long, into spans that the text fits and into spans a char short. Its probe
`LongText.ProbeLongTextLimits` gives .NET's result in every target.
`Samples/StringBuilding.cs` makes strings of a char and a count, searches and cuts them with `LastIndexOf`, `IndexOfAny`
and `Remove`, maps spans with `ToLowerInvariant` and `ToUpperInvariant`, joins strings with `Concat` and `Join` of each
form above, writes longs and formatted holes, uses the `StringBuilder` members above with their throws, reads `char?`
and `uint?`, parses doubles with each style SplashTheMusical's parsers pass, and writes doubles with each format above
at the halfway points, and its probes `StringBuilding.ProbeRepeatedStrings`, `ProbeStringSearches`,
`ProbeConcatsAndJoins`, `ProbeFormattedHoles`, `ProbeBuilderMembers`, `ProbeNullableCharsAndUInts`,
`ProbeParsedStyles` and `ProbeDoubleFormats` give .NET's results in every target.
`Samples/AppText.cs` calls the members SplashTheMusical's app uses: `ToCharArray`, `Split` of chars one by one and of
none, `PadLeft` and `PadRight`, `CompareOrdinal` of runs, `StringBuilder.Insert`, and a `StringBuilder`, an object with
a `ToString()` of its own or of its base, a record struct with one and null as parts of a string. The probes
`AppText.ProbeAppStringMembers` and `AppText.ProbeAppTextParts` give .NET's results in every target.
`Samples/ConditionalIndexes.cs` reads `?[]` of arrays, lists, strings, dictionaries and indexers of the sources of one
and two indexes, of null and of values: alone, from the end, as an argument, on the left of `??`, and in chains with
`?.`, another `?[]` and an index. The probe `ConditionalIndexes.Probe` gives .NET's results in every target.
`Samples/ConditionalCoalescing.cs` reads `a?.B ?? c` of a `double?` property and an `int?` field, alone and in a chain
of `?.`, where `a` is null, `B` is null and `B` has a value, with an `a` and a `c` that count their calls, and the probe
`ConditionalCoalescing.Probe` gives .NET's results in every target.
`Samples/TextHandlers.cs` writes attributes through a handler of the sources whose `AppendFormatted` of an int, a
double, a char, a string and a span of chars each write their hole differently, from a method's object and from a
static method's argument, and its probe `TextHandlers.Probe` gives .NET's results in every target.

`Samples/TokenKinds.cs` writes the kind of a token in an error message, as SplashTheMusical's parsers do, through a
property that counts its reads, and writes values of an enum that are names, that are not, and that are negative, in
holes and with `ToString`. It writes each combination of the flags of an enum with `[Flags]`, with names of several
flags, of 0 and of the sign bit. The probe `TokenKinds.ProbeEnumText` gives .NET's results in every target.
