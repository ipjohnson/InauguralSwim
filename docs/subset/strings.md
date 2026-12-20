# Strings

A string is a string in every target, of UTF-16 units, so an index and a length are .NET's. Its members are bindings of
the built-in binding file, `src/InauguralSwim/bindings.json`, and the table below is its templates. A member marked C#
is a feature of C# of [runtime.md](../runtime.md), which that target transpiles. Every comparison and search is ordinal.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `a + b`, `$"{a}:{b}"`, `s += x` | a template literal: `` `${a}:${b}` `` | an interpolated string: `"${a}:${b}"` | `a + ":" + b` |
| a char in a string | `${String.fromCharCode(c)}` | `${String.fromCharCode(c)}` | `c` |
| a bool in a string | `${b ? "True" : "False"}` | the same | `(b ? "True" : "False")` |
| a string that may be null in a string | `${s ?? ""}` | the same | `java.util.Objects.toString(s, "")` |
| `i.ToString()`, `i.ToString(CultureInfo.InvariantCulture)` | `String(i)` | `i.toString()` | `Integer.toString(i)` |
| `l.ToString()`, `u.ToString()` of a long and a uint, with or without `CultureInfo.InvariantCulture` | `String(l)` | `l.toString()` | `Long.toString(l)`, `Integer.toUnsignedString(u)` |
| a double in a string, `d.ToString()`, `d.ToString(CultureInfo.InvariantCulture)`, `d.ToString("R", CultureInfo.InvariantCulture)`, `d.ToString("G")` | `DoubleToString.format(d)` of the feature `double_to_string`, C# | the same | the same |
| `d.TryFormat(span, out n)`, `d.TryFormat(span, out n, "R", CultureInfo.InvariantCulture)` | `DoubleToString.tryFormat(d, span_a, span_o, span_n, n)` of the feature `double_to_string`, C# | the same | the same |
| `c.ToString()` | `String.fromCharCode(c)` | the same | `String.valueOf(c)` |
| `int.Parse(s)`, `int.TryParse(s, out v)`, with or without `CultureInfo.InvariantCulture` | `IntParse` of the feature `int_parse`, C# | the same | the same |
| `int.Parse(s, style, CultureInfo.InvariantCulture)`, `int.TryParse(span, style, CultureInfo.InvariantCulture, out v)` and the other overloads of a string or a span of chars, with or without a style, and those of `uint` | `IntParse.Parse(s, bits)`, `IntParse.TryParse(span, bits, v)`, `IntParse.ParseUInt` and `IntParse.TryParseUInt` of the feature `int_parse`, C#, with the bits of a constant `NumberStyles` | the same | the same |
| `i.TryFormat(span, out n, default, CultureInfo.InvariantCulture)` of an int, a uint or a long | `NumberFormat.TryFormat(i, span, n)` of the feature `number_format`, C#, and `NumberFormat.TryFormatUInt` of a uint, which Java holds as an int | the same | the same |
| `i.ToString("x2", CultureInfo.InvariantCulture)`, `i.ToString("D5")` of an int | `NumberFormat.ToHex(i, 2, false)`, `NumberFormat.ToDecimal(i, 5)` of the feature `number_format`, C# | the same | the same |
| `e.ToString()`, `e.GetHashCode()` of an enum of the sources | `e === 100 ? "Thin" : e === 400 ? "Normal" : NumberFormat.ToDecimal(e, 0)`, `e` | the same, with `==` | the same, with `==` |
| `Convert.FromBase64String(s)` | `Base64.FromBase64String(s)` of the feature `base64`, C# | the same | the same |
| `double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture)`, `double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v)`, of a string or a span of chars, without a style or with `AllowThousands` too | `doubleParse(s, false)`, `doubleTryParse(s, false, v)`, and `doubleParseSpan(s_a, s_o, s_n, false)` of a span, of the feature `double_parse` | the same | `DoubleParse.parse(s, false)`, `DoubleParse.tryParse(s, false, v)` |
| `s.Substring(i)`, `s.Substring(i, n)` | `s.substring(i)`, `s.substring(i, i + n)` | the same | the same |
| `s.IndexOf(c)`, `s.IndexOf(c, i)`, `s.IndexOf(c, StringComparison.Ordinal)` | `s.indexOf(String.fromCharCode(c), i)` | the same | `s.indexOf(c, i)` |
| `s.IndexOf(t, StringComparison.Ordinal)`, `s.IndexOf(t, i, StringComparison.Ordinal)` | `s.indexOf(t, i)` | the same | the same |
| `s.StartsWith(t, StringComparison.Ordinal)`, `s.EndsWith(...)` | `s.startsWith(t)`, `s.endsWith(t)` | the same | the same |
| `s.StartsWith(c)`, `s.EndsWith(c)` | `s.startsWith(String.fromCharCode(c))` | the same | `s.startsWith(String.valueOf(c))` |
| `s.Contains(t)`, `s.Contains(t, StringComparison.Ordinal)`, `s.Contains(c)`, `s.Contains(c, StringComparison.Ordinal)` | `s.includes(t)` | `s.contains(t)` | `s.contains(t)`, `s.indexOf(c) >= 0` |
| `s.Equals(t, StringComparison.OrdinalIgnoreCase)`, `string.Equals(a, b, ...)`, and `StartsWith`, `EndsWith`, `IndexOf(t)`, `IndexOf(t, i)` and `Contains(t)` with it | `StringIgnoreCase` of the feature `string_ignore_case`, C# | the same | the same |
| `s.Trim()`, `s.Trim(c)`, `s.Trim(c1, c2)`, `s.Trim([c1, c2])`, `s.Trim(chars)`, and `TrimStart` and `TrimEnd` of each | `StringTrim` of the feature `string_trim`, C# | the same | the same |
| `s.Split(c)` | `s.split(String.fromCharCode(c))` | the same | `StringSplit` of the feature `string_split`, C# |
| `s.Split(c, options)`, `s.Split([c1, c2], options)`, `s.Split((char[]?)null, options)`, `s.Split(t, options)` | `StringSplit` of the feature `string_split`, C#, with whether the options remove empty parts and trim them | the same | the same |
| `string.Join(t, parts)`, `string.Join(c, parts)`, of an array or a list | `StringJoin` of the feature `string_join`, C# | the same | the same |
| `s.Replace(a, b)`, `s.Replace(a, b, StringComparison.Ordinal)`, `s.Replace(c, d)` | `StringReplace` of the feature `string_replace`, C# | the same | the same |
| `string.CompareOrdinal(a, b)` | `StringCompareOrdinal` of the feature `string_compare_ordinal`, C# | the same | the same |
| `s.ToUpperInvariant()`, `s.ToLowerInvariant()`, `char.ToUpperInvariant(c)`, `char.ToLowerInvariant(c)` | `InvariantCase` of the feature `invariant_case`, C# | the same | the same |
| `string.IsNullOrEmpty(s)` | `!s` | `(s ?? "").isEmpty` | `java.util.Objects.requireNonNullElse(s, "").isEmpty()` |
| `string.IsNullOrWhiteSpace(s)` | `CharIsWhiteSpace.isNullOrWhiteSpace(s)` of the feature `char_is_white_space`, C# | the same | the same |
| `string.Equals(a, b)`, `string.Equals(a, b, StringComparison.Ordinal)` | `a === b` | `a == b` | `java.util.Objects.equals(a, b)` |
| `s.Equals(t, StringComparison.Ordinal)` | `s === t` | `s == t` | `s.equals(t)` |
| `string.Empty` | `""` | `""` | `""` |
| `string.Create(CultureInfo.InvariantCulture, $"...")` | the interpolated string | the same | the same |
| `StringComparer.Ordinal.GetHashCode(s)` | `HashCodeCombine` of the feature `hash_code_combine`, C# | the same | the same |
| `string.Concat(a, b)`, `string.Concat(s.AsSpan(0, i), " ", s.AsSpan(j))` | `` `${a ?? ""}${b ?? ""}` ``, `` `${s.substring(0, 0 + i)} ${s.substring(j)}` `` | an interpolated string, the same | `a + b`, `s.substring(0, 0 + i) + " " + s.substring(j)` |
| `new string(span)`, `new string(chars)`, `new string(chars, i, n)`, `span.ToString()` | `stringFromChars(a, o, n)` of the feature `string_from_chars` | `String.fromCharCodes(a, o, o + n)` | `new String(a, o, n)` |
| `s[i..j]`, `s[..j]`, `s[i..]`, `s[1..^1]` | `s.substring(i, j)`, `s.substring(0, j)`, `s.substring(i, s.length)`, `s.substring(1, s.length - 1)` | the same | `s.substring(i, j)` and so on, with `s.length()` |
| `new StringBuilder()`, `new StringBuilder(capacity)` | `new StringBuilder()` of the feature `string_builder` | `StringBuffer()` | `new StringBuilder()` |
| `new StringBuilder(text)`, `new StringBuilder(text, capacity)` | `new StringBuilder().append(text)` | `(StringBuffer()..write(text ?? ""))` | `new StringBuilder(java.util.Objects.toString(text, ""))` |
| `b.Append(s)`, `b.Append(c)`, `b.Append(i)` | `b.append(s)` | `(b..write(s ?? ""))`, `(b..writeCharCode(c))`, `(b..write(i))` | `b.append(java.util.Objects.toString(s, ""))`, `b.append(c)`, `b.append(i)` |
| `b.Append(span)` | `b.append(text)` of the span's text, as `b.Append(s)` | the same | the same |
| `b.Append(c, n)` | `StringBuilderAppend` of the feature `string_builder_append`, C# | the same | the same |
| `b.Append(other)` of a `StringBuilder` | `b.append(other?.toString() ?? null)` | `(b..write(other ?? ""))` | `b.append(java.util.Objects.<CharSequence>requireNonNullElse(other, ""))` |
| `b.Clear()` | `b.clear()` | `(b..clear())` | `b.delete(0, Integer.MAX_VALUE)` |
| `b[i]`, `b[^1]` | `b.charCodeAt(i)`, `b.charCodeAt(b.length - 1)` | `b.toString().codeUnitAt(i)` | `b.charAt(i)` |
| `b.Length`, `b.ToString()` | `b.length`, `b.toString()` | the same | `b.length()`, `b.toString()` |
| `string[]`, `new string[n]` | `(string \| null)[]`, `new Array<string \| null>(n).fill(null)` | `List<String?>`, `List<String?>.filled(n, null)` | `String[]`, `new String[n]` |
| `switch (s)`, `s switch { "a" => ... }` | an `if` chain of `===` | an `if` chain of `==` | an `if` chain of `java.util.Objects.equals` |
| `a?.b` | `a === null ? null : a!.b` | `a == null ? null : a!.b` | `(a == null) ? null : a.b` |
| `a?[i]` of an array, a list, a string or an indexer of the sources, `d?[k]` of a dictionary | `a === null ? null : a![i]`, `a![a!.length - 1]` of `a?[^1]`, `a!.charCodeAt(i)`, `a!.getItem(i)`, `dictionaryGet(d!, k)` | `a == null ? null : a![i]`, the same | `(a == null) ? null : a[i]`, `a.get(i)` of a list, `a.charAt(i)`, `a.getItem(i)`, `DictionaryGet.get(d, k)` |
| `a?[i]?.b ?? c`, `a?.b?.c ?? d` | `a === null ? c : a![i] === null ? c : a![i]!.b` | the same, with `==` | the same, with `==` |
| `a ?? b` | `a ?? b` | `a ?? b` | as [Nullable values](nullable-values.md) gives it |

- **A part of a string is a string, a char, an int, a bool, a double or a span of chars**, of `+`, `+=` and an
  interpolation. A char is its UTF-16 unit, a bool is `True` or `False` as .NET writes it, a double is its text as the
  next item gives it, a span of chars is a new string of its units, as its `ToString` gives, and a string that is null is
  empty. `1 + 2 + s` adds before it
  joins, as C# does. A hole of an interpolation has no alignment and no format. An enum's text is the name of its value,
  which the targets do not keep, so an enum in a string is refused with the rule `expression`, and so is an object.
  `StringBuilder.Append($"...")` takes the string the interpolation makes. **The cost**: each target joins as its own
  strings do, and Java adds `""` in front when the first part is a char or an int, so it is not added as a number.
- **A double's text is .NET's in the invariant culture**: `ToString()`, with `CultureInfo.InvariantCulture`, with the
  format `"R"`, `"G"` or an empty one, a double in a string, and `TryFormat` into a span of chars. .NET Core 3.0 and
  later write the shortest digits that read back as the double, and of those the closest to it. The text has no
  exponent when the decimal point falls from 3 zeros before the first digit to the 17th digit or the last digit,
  whichever is further, as `0.0001`, `10000000000000000` and `99999999999999980`, and is `1E-05`, `1E+17` and
  `1.2345678901234568E+19` otherwise. A zero is `0` or `-0`, and the others are `NaN`, `Infinity` and `-Infinity`.
  The feature `double_to_string`, C#, takes the shortest digits from the target's own text, `String(d)` in TypeScript,
  `d.toString()` in Dart and `Double.toString(d)` in Java, which each write them in a layout of their own, such as
  `1e+21`, `1e+21` and `1.0E21`, and writes .NET's layout from them. Java writes the shortest digits from JDK 19 on,
  and of a subnormal it may write two digits where one reads back, as `4.9E-324` of `double.Epsilon`. The feature
  then takes the one digit that reads back, as .NET does, which it checks with `double_parse`. `TryFormat` writes
  nothing and gives false and 0 when the span is too short, as .NET's does. `ToString()` and a double in a string read
  the current culture in .NET, which writes `∞` for an infinity in many cultures and `,` as the decimal separator in
  some, and the output writes the invariant culture's text. Another format, as `"F2"` or `"0.##"`, and a format of a hole, as `{d:R}`, are refused with the rule
  `format`, a culture other than the invariant one with the rule `culture`, and `TryFormat` into a span of UTF-8 bytes
  and `StringBuilder.Append(d)` with the rule `call`. A `float` and a `decimal` in a string are refused with the rule
  `format`. **The cost** of a text is the target's own text of the double, a scan of it and an array of 32 chars, and
  the parse of one digit for a subnormal of two.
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
  refused with the rule `call`, and a culture other than the invariant one with the rule `culture`. **The cost** of a
  string with a style, or of a uint, is the copy of its chars that the feature's span makes. A span of a string is that
  copy too. `CSharpFeatureTests` holds the feature to .NET for each style and each text of up to four chars of an
  alphabet of signs, digits, letters and white space.
- **`TryFormat` of an int, a uint or a long writes its invariant text** into a span of chars and gives true and the
  count of chars, or writes nothing and gives false and 0 when the span is too short, as .NET does. Its format is
  `default` or empty, and its provider is `CultureInfo.InvariantCulture`, `default` or left out. A format is refused
  with the rule `format`, and a span of UTF-8 bytes with the rule `call`. `TryFormat` of a double is the feature
  `double_to_string`, as the table above gives.
- **`ToString` of an int takes the format `D` or `X`**, in either case, with a count of digits up to 99, and null or an
  empty format, as .NET writes them with the invariant culture: `D` pads the digits after the sign with zeros, and `X`
  writes the hexadecimal digits of the value's bits, so -1 is `ffffffff`. Another format, as `N0` or `F2`, and a format
  that is not a constant are refused with the rule `format`.
- **`ToString()` and `GetHashCode()` of an enum of the sources are .NET's** for an enum of int, byte or ushort. Its hash
  is its value. Its text is the name of its value, a conditional of each name in the order the enum declares them, and
  the digits of a value without a name. The value is read once, into a local before the statement when it is not a
  name. An enum with `[Flags]`, whose text joins the names of its set flags, an enum with two names of one value, which
  .NET may give either of, and an enum of another type are refused with the rule `call`. An enum in a string is still
  refused with the rule `expression`. `e?.ToString()` of a nullable enum is the text of the value that `?.` read, or
  null. **The cost** is a comparison for each name before the one that matches.
- **`GetHashCode` of a string is the hash `StringComparer.Ordinal.GetHashCode` gives it**, the feature
  `hash_code_combine`'s hash of its UTF-16 units: `text.GetHashCode()`, `string.GetHashCode(text)` and
  `string.GetHashCode(span)` of a span of chars, which is hashed as a string of its chars. .NET's hash of a string
  differs from one process to the next, so a result of .NET's does not depend on its value, and equal text has equal
  hashes in every target. A comparison is refused with the rule `call`. **The cost** for a span that is not a whole
  string is the string made of its chars. The sample `SmallMembers.Probe` holds it.
- **`Convert.FromBase64String` is .NET's**: the feature `base64` skips space, tab, carriage return and line feed
  anywhere, reads groups of four chars of the base64 alphabet, the last of which may end with one or two `'='`, and
  throws `FormatException` for any other text and `ArgumentNullException` for null. The result is a `byte[]`, as
  [Numbers](numbers.md) gives. `CSharpFeatureTests` holds it to .NET for each text of up to six chars of an alphabet of
  letters, digits, padding, white space and others.
- **`double.Parse` and `double.TryParse` are .NET's with `NumberStyles.Float` and the invariant culture**, as .NET 10
  reads a text: white space of .NET's at either end, one sign, the digits 0 to 9 with one decimal point, an exponent of
  `e` or `E` with one sign, and trailing `'\0'`. Where that does not read a number, .NET reads `Infinity`, `-Infinity`
  and `NaN` in either case of each ASCII letter, `+` before any of them and `-` before `NaN`, between any of Unicode's
  White_Space and without `'\0'`. A value that rounds past the greatest double is an infinity, and one of at most half
  of the least is a zero of its sign. An overload without a style takes `NumberStyles.Float | NumberStyles.AllowThousands`, which skips
  `,` after a digit and before the point, and so does that style given. Another style is refused with the rule `call`,
  and an overload without a culture with the rule `culture`. `double.Parse` throws where .NET throws, as `int.Parse`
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
  [Spans](spans.md) gives, and a span that is a string or `AsSpan` of a string is that string or its `Substring`.
  **The cost:** a parse reads its text twice, once in the feature and once in the target's parser, and makes a string
  of the significant digits. A span that is not a string's is copied into a string first, and Java's `double.Parse`
  makes the array of one element it reads the value from. That was not measured.
- **A culture other than the invariant one and a comparison other than the ordinal ones are refused with the rule
  `culture`.** Where a member of .NET takes a `StringComparison`, the call passes `StringComparison.Ordinal`, or
  `OrdinalIgnoreCase` to a member of `string` below, and where it takes an `IFormatProvider`,
  `CultureInfo.InvariantCulture`. The output leaves both out. An overload that reads the
  current culture, as `StartsWith(string)` and `IndexOf(string)` do, is refused with a text that names the ordinal one.
  `ToUpper`, `ToLower`, `CompareTo` and `string.Compare` have no binding and are refused with the rule `call`.
- **`string.Concat` joins two to four strings or spans of chars** as `+` joins them, so a string that is null is empty.
  A span that is a string, or `AsSpan` of a string with a start and a length, is that string or its `Substring`, so
  nothing is copied into chars, and the string is not null. Another span of chars is `new string(span)`. `Concat` of
  objects, of an array or of more than four parts is refused with the rule `call`.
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
- **`Split` with `RemoveEmptyEntries`, `TrimEntries` or both, or of chars or of a string,** calls the feature
  `string_split` in every target. `TrimEntries` trims each part of .NET's white space, and `RemoveEmptyEntries` then
  leaves out each part that is empty. Chars that are null or none, as `Split((char[]?)null, options)`, split on .NET's
  white space, and a string that is null or empty is no separator. The options are a constant. An overload with a count,
  and options that are not a constant, are refused with the rule `call`.
- **`Trim` takes .NET's white space**, the chars of Unicode's White_Space, which no target's own trim takes: TypeScript's
  and Dart's take U+FEFF, TypeScript's leaves U+0085, and Java's takes each char up to U+0020. So every target writes the
  feature `string_trim`. `Trim`, `TrimStart` and `TrimEnd` of a char or of chars take those chars, and of chars that
  are null or none, .NET's white space. `text.Trim(' ', '\t')` and `text.Trim([' ', '\t'])` call .NET's overload of a
  span of chars, which the feature takes as the span's array, offset and length. A text that loses no char is itself,
  as in .NET.
- **`string.CompareOrdinal` gives .NET's number**, not only its sign: null before every string, the difference of the
  first UTF-16 units that differ, and otherwise the difference of the lengths. .NET compares the units in pairs, reading
  0 past the shorter string's end, so `""` against `"\0a"` gives -97, and the feature does the same.
- **`ToUpperInvariant` and `ToLowerInvariant` map by a table of Unicode 17.0.0**, the simple case mappings of its
  UnicodeData.txt, which the feature `invariant_case` holds. U+0131 stays itself in upper case and U+0130 in lower case,
  as in .NET. A string's mapping maps a surrogate pair as its code point, as U+10428 to U+10400, and keeps a lone
  surrogate. A char's mapping maps one UTF-16 unit. Each target's own `toUpperCase` is a full mapping, which turns U+00DF
  into `SS` and may change a string's length, so every target writes the feature. .NET takes its mappings from the
  machine's ICU, so its results follow that ICU's Unicode version. ICU 74 of Ubuntu 24.04 follows Unicode 15.1, and .NET
  there leaves unchanged the letters of the case pairs that Unicode 16.0 and 17.0 added, 110 mappings such as U+A7CB to
  U+0264 and Garay's letters, which the feature maps. The ICU of macOS 27 follows Unicode 17.0, and .NET there gives
  each mapping of the table. `CSharpFeatureTests` holds the feature to .NET for every UTF-16 unit and every
  supplementary code point, and takes .NET's unchanged letter only for those pairs. **The cost:** the two tables are 388
  runs of four ints, about 6 KB, made once when the class is loaded. A char of ASCII maps by one test, and another char
  by a binary search of about 8 steps. A string's mapping makes an array of its length, and a new string when a unit
  changes. That was not timed.
- **`string.Join` writes a separator or an element that is null as empty**, which TypeScript's, Dart's and Java's own
  joins do not all do, so every target writes the feature `string_join`. Its array or its list of strings is passed
  whole. Elements given one by one, and a list of another type, are refused with the rule `call`.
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
  builder, so calls chain: Dart writes a cascade. `Length` is read and not assigned, and an assignment to it is refused
  with the rule `binding`. `Append` of a span of chars appends the span's text: a string or `AsSpan` of a string is that
  string or its `Substring`, and another span is `new string(span)`. `Append(c, n)` appends `c` `n` times with the
  feature `string_builder_append`, which throws `ArgumentException` for a negative `n` in every target, where Dart's
  own repeat is empty. `Clear` empties the builder and gives it. `b[i]` reads a char, and `b[^1]` reads `Length`, so `b`
  has no side effect. An element of a builder that is written is refused with the rule `binding`. `new
  StringBuilder(capacity)` is a new builder, and the output does not keep the capacity or check that it is not
  negative. **`Capacity` is refused by design with the rule `member`**, because it is .NET's allocation, which no target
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
  `text?.Trim() ?? ""`. A `?.` that calls a method that returns nothing is a statement of its own, `if (a != null)
  a.M();`, or the body of a member that returns nothing, as `void Add(string s) => _lines?.Add(s);`.
- **`a?[i]` is `a == null ? null : a[i]`**, with the element access that `a[i]` has: an element of an array or a list,
  a char of a string, the value of a dictionary's key, which throws for a missing key as `d[k]` does, and a call of the
  getter of an indexer of the sources, of one index or more. An index from the end, `a?[^1]`, reads the length of `a`.
  `a?[i]` follows the rules of `?.`: `a` has no side effect, and an `a?[i]` that gives a struct, as an int or a char, is
  the left of `??`. A range in `?[]` of an array or a string is a new array or string, as `a[i..j]` is, and of a list
  or another collection is refused with the rule `expression`.
- **A chain of `?.` and `?[]` on the left of `??` is one conditional for each link**, as `a?[i]?.b ?? c` is `a == null ?
  c : a[i] == null ? c : a[i].b`, when the last member gives a struct or C# knows it is not null. The output writes `c`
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
`Samples/DoubleText.cs` writes the text of doubles at each bound of the layout without an exponent, of powers of ten,
of subnormals, of integers above 2^53, of zeros of each sign, of NaN and of the infinities, in each form above, and its
probes `DoubleText.ProbeDoubleTextBounds`, `DoubleText.ProbeDoubleTextPowers`, `DoubleText.ProbeDoubleTextSubnormals`,
`DoubleText.ProbeDoubleTextIntegers` and `DoubleText.ProbeDoubleTextForms` give .NET's results in every target.
`Samples/ConditionalIndexes.cs` reads `?[]` of arrays, lists, strings, dictionaries and indexers of the sources of one
and two indexes, of null and of values: alone, from the end, as an argument, on the left of `??`, and in chains with
`?.`, another `?[]` and an index. The probe `ConditionalIndexes.Probe` gives .NET's results in every target.
