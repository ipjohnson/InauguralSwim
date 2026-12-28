# Numbers

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `int` | `number` | `int` | `int` |
| `double` | `number` | `double` | `double` |
| `char` | `number`, a UTF-16 unit | `int` | `char` |
| `a / b` of ints | `Math.trunc(a / b)` | `a ~/ b` | `a / b` |
| `a % b` | `a % b` | `a.remainder(b)` | `a % b` |
| `unchecked(a + b)`, `unchecked(a * b)` | `(a + b) \| 0`, `Math.imul(a, b)` | `(a + b).toSigned(32)` | `a + b` |
| `(int)d` | `Math.trunc(d)` | `d.toInt()` | `(int) d` |
| `(char)i` | `i & 0xFFFF` | `i & 0xFFFF` | `(char) i` |
| `(char)l` of a long, `(char)u` of a uint | `Number(BigInt.asIntN(32, l)) & 0xFFFF`, `u & 0xFFFF` | `l.toSigned(32) & 0xFFFF`, `u & 0xFFFF` | `(char) (int) l`, `(char) u` |
| `checked(a + b * c)` of ints, `checked(l + m)` of longs | `CheckedMath.addIntInt(a, CheckedMath.multiply(b, c))`, `CheckedMath.addLongLong(l, m)` of the feature `checked_math`, C# | the same | `CheckedMath.add(a, CheckedMath.multiply(b, c))`, `CheckedMath.add(l, m)` |
| `(double)(float)d`, `(float)d` as a double | `Math.fround(d)` | `floatRound(d)` of the feature `float_round` | `(double) (float) d` |
| `Math.Floor`, `Ceiling`, `Sqrt`, `Abs`, `Min`, `Max` | `Math.floor`, `Math.ceil` and so on | `floorToDouble`, `ceilToDouble`, `math.sqrt` and so on | `Math.floor`, `Math.ceil` and so on |
| `Math.Min(a, b)`, `Math.Max(a, b)` of a short, a ushort, a byte, an sbyte or a uint | `Math.min(a, b)`, `Math.max(a, b)` | `math.min(a, b)`, `math.max(a, b)` | `Math.min(a, b)` of a short to an sbyte, and `MathMinMax.min` of the feature `math_min_max`, C#, of a uint |
| `Math.Min(a, b)`, `Math.Max(a, b)` of longs | `MathMinMax.minLongLong` of the feature `math_min_max`, C# | `math.min(a, b)` | `Math.min(a, b)` |
| `Math.Sign(i)`, `Math.Sign(d)` | `Math.sign` | `i.sign`, `d.sign.toInt()` | `Integer.signum(i)`, `(int) Math.signum(d)` |
| `Math.Clamp(i, lo, hi)`, `Math.Clamp(d, lo, hi)` | `MathClamp.clampIntIntInt`, `MathClamp.clampDoubleDoubleDouble` of the feature `math_clamp` | `i.clamp(lo, hi)`, `MathClamp.clampDoubleDoubleDouble` | `MathClamp.clamp` of the feature `math_clamp` |
| `double.PositiveInfinity`, `NegativeInfinity`, `NaN` | `Infinity`, `-Infinity`, `NaN` | `double.infinity`, `double.negativeInfinity`, `double.nan` | `Double.POSITIVE_INFINITY`, `Double.NEGATIVE_INFINITY`, `Double.NaN` |
| `double.IsNaN(d)` | `Number.isNaN(d)` | `d.isNaN` | `Double.isNaN(d)` |
| `double.IsFinite(d)`, `IsInfinity(d)` | `Number.isFinite(d)`, `Math.abs(d) === Infinity` | `d.isFinite`, `d.isInfinite` | `Double.isFinite(d)`, `Double.isInfinite(d)` |
| `double.IsPositiveInfinity(d)`, `IsNegativeInfinity(d)` | `d === Infinity`, `d === -Infinity` | `d == double.infinity`, `d == double.negativeInfinity` | `d == Double.POSITIVE_INFINITY`, `d == Double.NEGATIVE_INFINITY` |
| `Math.Round(d)` | `MathRound.round` of the feature `math_round`, C# | the same | `Math.rint(d)` |
| `Math.Round(d, n)`, `Math.Round(d, mode)`, `Math.Round(d, n, mode)` | `MathRound` of the feature `math_round`, C#: `Round(d, n)`, `RoundIn(d, 0, 1)` and `RoundIn(d, n, 1)` of `MidpointRounding.AwayFromZero`, whose value is 1 | the same | the same |
| `BitOperations.PopCount(u)` | `BitCount.PopCount` of the feature `bit_count`, C# | the same | the same |
| `double.IsInteger(d)`, `d.Equals(e)` | `DoubleTests.IsInteger(d)`, `DoubleTests.Equals(d, e)` of the feature `double_tests`, C# | the same | the same |
| `double.IsNegative(d)` | `DoubleTests.isNegative(d)` of the feature `double_tests`, C# | the same | the same |
| `Math.Truncate(d)` | `Math.trunc(d)` | `d.truncateToDouble()` | `MathTruncate.truncate` of the feature `math_truncate`, C# |
| `Math.ScaleB(d, n)` | `MathScaleB.scaleB` of the feature `math_scale_b`, C# | the same | `Math.scalb(d, n)` |
| `Math.FusedMultiplyAdd(x, y, z)` | `MathFusedMultiplyAdd.fusedMultiplyAdd` of the feature `math_fused_multiply_add`, C# | the same | `Math.fma(x, y, z)` |
| `i.CompareTo(j)` of ints | `NumberCompare.compareToIntInt` of the feature `number_compare`, C# | `i.compareTo(j)` | `Integer.compare(i, j)` |
| `l.CompareTo(m)` of longs | `NumberCompare.compareToLongLong` of the feature `number_compare`, C# | `l.compareTo(m)` | `Long.compare(l, m)` |
| `d.CompareTo(e)` of doubles | `NumberCompare.compareToDoubleDouble` of the feature `number_compare`, C# | the same | `NumberCompare.compareTo` |
| `s.CompareTo(t)` of shorts or of ushorts | `s - t` | the same | the same |
| `u.CompareTo(v)` of uints | `Math.sign(u - v)` | `u.compareTo(v)` | `Integer.compareUnsigned(u, v)` |
| `a.CompareTo(b)` of bools | `Number(a) - Number(b)` | `(a ? 1 : 0) - (b ? 1 : 0)` | `Boolean.compare(a, b)` |
| `ushort.Parse(s, style, CultureInfo.InvariantCulture)`, `ushort.TryParse` | `IntParse.parseUShort…` of the feature `int_parse`, C# | the same | `IntParse.parseUShort` |
| `char.IsAscii(c)`, `IsAsciiDigit(c)`, `IsAsciiHexDigit(c)`, `IsAsciiLetter(c)`, `IsAsciiLetterLower(c)`, `IsAsciiLetterUpper(c)`, `IsAsciiLetterOrDigit(c)` | `CharIsAscii` of the feature `char_is_ascii`, C# | the same | the same |
| `char.IsWhiteSpace(c)` | `CharIsWhiteSpace` of the feature `char_is_white_space`, C# | the same | the same |
| `char.IsLetter(c)`, `IsLetterOrDigit(c)`, `IsLower(c)`, `IsControl(c)`, `IsPunctuation(c)`, `IsSymbol(c)` | `CharCategory` of the feature `char_category`, C# | the same | the same |
| `char.GetUnicodeCategory(c)`, `CharUnicodeInfo.GetUnicodeCategory(c)`, `CharUnicodeInfo.GetUnicodeCategory(codePoint)` | `CharCategory.getUnicodeCategoryChar`, `getUnicodeCategoryInt` of the feature `char_category`, an int | the same | `CharCategory.getUnicodeCategory`, an int |
| `char.IsSurrogate(c)`, `IsHighSurrogate(c)`, `IsLowSurrogate(c)`, `ConvertToUtf32(high, low)`, `ConvertFromUtf32(codePoint)` | `CharSurrogate` of the feature `char_surrogate`, C# | the same | the same |
| `BitConverter.DoubleToInt64Bits(d)`, `Int64BitsToDouble(l)` | `doubleToInt64Bits(d)`, `int64BitsToDouble(l)` of the feature `bit_converter` | the same | `Double.doubleToRawLongBits(d)`, `Double.longBitsToDouble(l)` |
| `long`, `5L` | `bigint`, `5n` | `int`, `5` | `long`, `5L` |
| `uint`, `5u` | `number`, `5` | `int`, `5` | `int` of the same bits, `5` |
| `unchecked(a * b)` of longs | `BigInt.asIntN(64, a * b)` | `a * b` | `a * b` |
| `a << n`, `a >> n` of a long | `BigInt.asIntN(64, a << BigInt(n & 63))`, `a >> BigInt(n & 63)` | `a << (n & 63)`, `a >> (n & 63)` | `a << n`, `a >> n` |
| `a / b`, `a % b` of longs | `a / b`, `a % b` | `a ~/ b`, `a.remainder(b)` | `a / b`, `a % b` |
| `unchecked(a * b)`, `unchecked(a + b)` of uints | `Math.imul(a, b) >>> 0`, `(a + b) >>> 0` | `(a * b).toUnsigned(32)` | `a * b`, `a + b` |
| `a & b`, `a << n`, `a >> n`, `~a` of uints | `(a & b) >>> 0`, `(a << n) >>> 0`, `a >>> n`, `~a >>> 0` | `a & b`, `(a << (n & 31)).toUnsigned(32)`, `a >> (n & 31)`, `(~a).toUnsigned(32)` | `a & b`, `a << n`, `a >>> n`, `~a` |
| `a >>> n` of an int, of a uint | `((a >>> 0) >>> n) \| 0`, `a >>> n` | `((a.toUnsigned(32)) >> n).toSigned(32)`, `a >> (n & 31)` | `a >>> n` |
| `a / b`, `a % b`, `a < b` of uints | `Math.trunc(a / b)`, `a % b`, `a < b` | `a ~/ b`, `a.remainder(b)`, `a < b` | `Integer.divideUnsigned(a, b)`, `Integer.remainderUnsigned(a, b)`, `Integer.compareUnsigned(a, b) < 0` |
| an int as a long, `(int)l` | `BigInt(i)`, `Number(BigInt.asIntN(32, l))` | `i`, `l.toSigned(32)` | `(long) i`, `(int) l` |
| a uint as a long, `(uint)i`, `(int)u` | `BigInt(u)`, `i >>> 0`, `u \| 0` | `u`, `i.toUnsigned(32)`, `u.toSigned(32)` | `Integer.toUnsignedLong(u)`, `i`, `u` |
| `uint[]`, `new uint[n]`, a span of uints | `Uint32Array` | `Uint32List` | `int[]` of the same bits |
| `Array.BinarySearch` of a `uint[]` | `ArrayBinarySearch.binarySearchUInt` of the feature `array_binary_search`, C# | the same | `ArrayBinarySearch.binarySearchUInt`, which compares unsigned |
| `ulong`, `5UL` | `bigint` from 0 to 2^64, `5n` | `int` of the same bits, `5` | `long` of the same bits, `5L` |
| `unchecked(a * b)`, `unchecked(a + b)`, `a << n` of ulongs | `BigInt.asUintN(64, a * b)` | `a * b` | `a * b` |
| `a / b`, `a % b` of ulongs | `a / b`, `a % b` | `(BigInt.from(a).toUnsigned(64) ~/ BigInt.from(b).toUnsigned(64)).toSigned(64).toInt()`, and `remainder` | `Long.divideUnsigned(a, b)`, `Long.remainderUnsigned(a, b)` |
| `a < b`, `a >> n` of ulongs | `a < b`, `a >> BigInt(n & 63)` | `(a ^ MIN) < (b ^ MIN)` of the least long, `a >>> (n & 63)` | `Long.compareUnsigned(a, b) < 0`, `a >>> n` |
| a uint or a constant int as a ulong, `(ulong)i`, `(ulong)l` | `BigInt(u)`, `BigInt.asUintN(64, BigInt(i))`, `BigInt.asUintN(64, l)` | `u`, `i`, `l` | `Integer.toUnsignedLong(u)`, `(long) i`, `l` |
| `(int)u`, `(uint)u`, `(long)u` of a ulong | `Number(BigInt.asIntN(32, u))`, `Number(BigInt.asUintN(32, u))`, `BigInt.asIntN(64, u)` | `u.toSigned(32)`, `u.toUnsigned(32)`, `u` | `(int) u`, `(int) u`, `u` |
| a ulong as a double | `Number(u)` | `BigInt.from(u).toUnsigned(64).toDouble()` | `new java.math.BigInteger(Long.toUnsignedString(u)).doubleValue()` |
| `u.ToString()` of a ulong | `String(u)` | `BigInt.from(u).toUnsigned(64).toString()` | `Long.toUnsignedString(u)` |
| `BigInteger` | `bigint` | `BigInt` | `java.math.BigInteger` |
| an int, a long or a uint as a BigInteger, `new BigInteger(l)` | `BigInt(i)`, `5n` of a constant | `BigInt.from(i)` | `java.math.BigInteger.valueOf(i)` |
| a ulong as a BigInteger | `u` | `BigInt.from(u).toUnsigned(64)` | `new java.math.BigInteger(Long.toUnsignedString(u))` |
| `(int)b`, `(long)b` of a BigInteger | `Number(BigInt.asIntN(32, b))`, `b` | `b.toInt()` | `b.intValue()`, `b.longValue()` |
| `a + b`, `a - b`, `a * b`, `-a` of BigIntegers | `a + b` and so on | the same | `a.add(b)`, `a.subtract(b)`, `a.multiply(b)`, `a.negate()` |
| `a / b`, `a % b` of BigIntegers | `a / b`, `a % b` | `a ~/ b`, `a.remainder(b)` | `a.divide(b)`, `a.remainder(b)` |
| `a << n`, `a >> n`, `&`, `\|`, `^`, `~` of BigIntegers | `a << BigInt(n)`, `a >> BigInt(n)`, `a & b` and so on | `a << n`, `a >> n`, `a & b` and so on | `a.shiftLeft(n)`, `a.shiftRight(n)`, `a.and(b)`, `a.or(b)`, `a.xor(b)`, `a.not()` |
| `a == b`, `a < b` of BigIntegers, or of a BigInteger and a number | `a === b`, `a < b` | `a == b`, `a < b` | `a.equals(b)`, `a.compareTo(b) < 0` |
| `BigInteger.Zero`, `One`, `MinusOne`, `b.IsZero` | `0n`, `1n`, `-1n`, `b === 0n` | `BigInt.zero`, `BigInt.one`, `-BigInt.one`, `b.sign == 0` | `java.math.BigInteger.ZERO`, `ONE`, `ONE.negate()`, `b.signum() == 0` |
| `BigInteger.Pow(b, n)` | `b ** BigInt(n)` | `b.pow(n)` | `b.pow(n)` |
| `BigInteger.DivRem(a, b, out r)` | `BigIntegerDivRem.divRem` of the feature `big_integer_div_rem`, C# | the same | the same |
| `b.ToString()`, `b.ToString(CultureInfo.InvariantCulture)` | `String(b)` | `b.toString()` | `b.toString()` |
| `sbyte`, `new sbyte[n]` | `number`, `new Int32Array(n)` | `int`, `Int32List(n)` | `int`, `new int[n]` |
| `(sbyte)i`, `(sbyte)l`, `(sbyte)u` | `i << 24 >> 24` | `i.toSigned(8)` | `(int) (byte) i` |
| `s++`, `s += i` of an sbyte | `s = (s + 1) << 24 >> 24` | `s = (s + 1).toSigned(8)` | `s = (int) (byte) (s + 1)` |
| `byte`, `new byte[n]` | `number`, `new Uint8Array(n)` | `int`, `Int32List(n)` | `int`, `new byte[n]` |
| `a[i]`, `a[i] = v`, `a[i] = 200`, `a[i] = b[j]` of a `byte[]` | `a[i]`, `a[i] = v`, the same | the same | `a[i] & 0xFF`, `a[i] = (byte) v`, `a[i] = (byte) 200`, `a[i] = b[j]` |
| `int n = a[i] = v;`, `a[i] += 3` of a `byte[]` | `let n = a[i] = v;`, `a[i] = (a[i] + 3) & 0xFF` | the same | `int n = (a[i] = (byte) v) & 0xFF;`, `a[i] = (byte) ((a[i] & 0xFF) + 3)` |
| `(byte)i`, `(byte)l`, `(byte)u`, `(byte)c` | `i & 0xFF` | `i & 0xFF` | `i & 0xFF` |
| `(byte)d` of a double from 0 to 255 | `Math.trunc(d)` | `d.toInt()` | `(int) d` |
| `b++`, `b += i` of a byte | `b = (b + 1) & 0xFF` | the same | the same |
| `e++`, `e += i` of an enum of byte | `e = (e + 1) & 0xFF` | the same | the same |
| `short`, `ushort`, `new short[n]`, `new ushort[n]` | `number`, `new Int32Array(n)` | `int`, `Int32List(n)` | `int`, `new int[n]` |
| `(short)i`, `(short)l`, `(short)u`, `(short)c` | `i << 16 >> 16` | `i.toSigned(16)` | `(int) (short) i` |
| `(ushort)i`, `(ushort)l`, `(ushort)u`, `(ushort)c` | `i & 0xFFFF` | the same | the same |
| `(short)d`, `(ushort)d` of a double in range | `Math.trunc(d)` | `d.toInt()` | `(int) d` |
| `(short)b`, `(ushort)b`, `(int)s` of a value the type holds | `b` | the same | the same |
| `s++`, `s += i` of a short, `u++`, `u += i` of a ushort | `s = (s + 1) << 16 >> 16`, `u = (u + 1) & 0xFFFF` | `s = (s + 1).toSigned(16)`, `u = (u + 1) & 0xFFFF` | `s = (int) (short) (s + 1)`, `u = (u + 1) & 0xFFFF` |
| a long as a double, `(long)d` | `Number(l)`, `BigInt(Math.trunc(d))` | `l.toDouble()`, `d.toInt()` | `(double) l`, `(long) d` |

- **Int arithmetic wraps to 32 bits only inside `unchecked`.** Outside it the C# does not overflow, and the output is
  plain arithmetic, which is what keeps TypeScript and Dart fast. A library builds with `CheckForOverflowUnderflow`
  outside Release, so an overflow outside `unchecked` throws in its tests. `++` and `--` are not wrapped and stay
  outside `unchecked`.
- **An `sbyte` is an int that every conversion to sbyte wraps to 8 bits**, as C# does outside `checked`: a cast from an
  int, a char, a uint or a long, `++`, `--` and a compound assignment. An `sbyte[]` is an array of ints. Every value an
  sbyte holds is in -128 to 127, so a value read of one needs nothing more. `++` and `--` of an sbyte are an assignment
  of the wrapped value, so a postfix one whose value is read, a cast from a double, and a target with a side effect are
  refused with the rule `expression`. A checked cast throws in .NET where the targets wrap, as int arithmetic outside
  `unchecked` does not overflow. **The cost** is a shift pair or a call of `toSigned` at each conversion, and an
  `sbyte[]` takes four bytes for each element, where .NET takes one.
- **A `byte` is an int that every conversion to byte wraps to 0 to 255** with `& 0xFF`, as an sbyte is wrapped: a cast
  from an int, a char, a uint or a long, `++`, `--` and a compound assignment, of a local, a field or an element. A
  `byte[]` and a span of bytes are TypeScript's `Uint8Array` and Java's `byte[]`, of one byte for each element, as the
  profile's capability `ByteArrays` gives, and an array of ints in Dart, which the pass `BytesAsInts` writes. A read of
  an element of a `Uint8Array` or of an array of ints is a number from 0 to 255 and needs nothing more. Java's byte is
  signed, as the capability `SignedBytes` says, so the pass `BytesAsSigned` masks each read of an element with `& 0xFF`
  and casts each write with `(byte)`, which keeps the low 8 bits, as C#'s wrap does. A write drops a wrap to a byte, which
  the cast makes. A constant from -128 to 127 in an assignment or an array's initializer, and an element copied from
  another array of bytes, are written without the cast, because Java narrows them there. An assignment of an element
  whose value is read is masked, because Java gives the byte it wrote. A byte read from an array is an int everywhere
  else, so a list, a dictionary's key and a type argument of bytes hold an `Integer` from 0 to 255 in Java, as they hold
  an int in the other targets. Arithmetic of bytes is int arithmetic, as C# computes it. A default value of a byte parameter and
  a constant of byte are folded. A byte is a key of a dictionary and a part of a string, as an int is. The rules of an
  sbyte's steps above hold for a byte. A cast from a double is of a value in range, as a cast from a double to an int
  is, and truncates it without a wrap. `Samples/ByteArrays.cs` reads and writes bytes above 127, and its probe
  `ByteArrays.ProbeHighBytes` gives .NET's result in every target. Its probe `ByteArrays.ProbeWrites` writes bytes
  above 127 where the write's value is read, by steps, compound assignments and a loop's incrementor, through a list
  view, and reads them into spreads, a dictionary's key, a generic method and switches, and gives .NET's result in every
  target. **The cost** is an `& 0xFF` at each conversion, and in Java at each read of an element, and in Dart a `byte[]`
  takes four bytes for each element, where .NET takes one. In Java on JDK 21, 20 rounds of
  `Encoding.UTF8.GetBytes` and `GetString` of a text of 260,000 bytes and a loop that sums its bytes took a median of
  13.2 ms with `byte[]` and 13.8 ms with an array of ints, the same within the noise of the host, so the mask costs no
  time there and the array is a quarter of the size.
- **A `short` and a `ushort` are ints that every conversion to them wraps to 16 bits**, a short with a shift pair, a
  call of `toSigned(16)` or Java's `(short)`, and a ushort with `& 0xFFFF`, as a byte is wrapped: a cast from an int, a
  char, a uint or a long, `++`, `--` and a compound assignment, of a local, a field or an element. A cast from a type
  whose values the cast's type holds, as a byte to a short, writes nothing. Their arrays, spans, lists, tuples, keys,
  parts of a string, constants and default values are an int's, and the rules of a byte's steps and casts from a double
  above hold for them. Java's own `short` is not used. `CompareTo` of two shorts or two ushorts is their difference, as
  .NET gives it, and not -1, 0 or 1. **The cost** is a wrap at each conversion, and an array takes four bytes for each
  element, where .NET takes two. That was not measured.
- **A cast from `double` to `int` is of a value in range.** Out of range and NaN differ between the targets.
- **A cast of a long or a uint to `char` keeps its low 16 bits**, as C# does outside `checked`: the long is cut to an
  int first, and the uint is masked as an int is.
- **`checked(...)` of `+`, `-` and `*` of ints and of `+` and `-` of longs throws `OverflowException`** where the
  result is past its type, as .NET does, through the feature `checked_math`. It computes ints in doubles, where each
  sum, difference and product of two ints that fits an int is exact, and tests a long's sum and difference by the
  signs of the operands and the result. Nested arithmetic calls the feature at each step, and `unchecked(...)` inside
  `checked(...)` wraps as it does outside. `*` of longs, arithmetic of another integer type, `-` of an int, `++`, `--`, a compound
  assignment and a cast to an integer type inside `checked(...)`, which .NET also checks, and a lambda inside it are
  refused with the rule `expression`. A `checked` block is refused with the rule `statement`. **The cost** is a call
  and two compares for each operator.
- **`(float)x` of a double or an int whose value C# converts back to a double is the double rounded to the nearest
  float**, as `(double)(float)x`, an argument of a double parameter or an element of a tuple of doubles is.
  TypeScript writes `Math.fround`, Java `(double) (float) x`, and Dart, which has no such function, the feature
  `float_round`, which writes the double to a `Float32List` of one element and reads it back. Each rounds a tie to
  even, as .NET does, and gives infinity past a float's range. A float that stays one is refused with the rule
  `expression`, because `float` is refused as a type.
- **`Math` is the functions whose results IEEE 754 fixes**: `Floor`, `Ceiling`, `Sqrt`, `Abs`, `Min`, `Max` and
  `Sign`, of `int` and `double`, `Min` and `Max` of the other integers but `ulong`, which only compare, `Clamp`, and
  `Round`, `Truncate`, `ScaleB` and `FusedMultiplyAdd` of `double`, each rounded once. `Sin`, `Cos`, `Tan`, `Asin`,
  `Acos`, `Atan`, `Atan2`, their hyperbolic forms, `Exp`, `Log`, `Log2`, `Log10`, `Pow` and `Cbrt` give results that
  differ between engines, because .NET's come from the platform's C runtime. They are refused with the rule `call`.
  The text of `Sin`, `Cos`, `Tan`, `Asin`, `Acos`, `Atan`, `Atan2`, `Log`, `Log2`, `Log10` and `Pow` points to the
  function of the same name of `JsMath` of the package InauguralSwim.Portable, which gives V8's result in .NET and in
  every target, as [runtime.md](../runtime.md#jsmath-of-inauguralswimportable) gives. `Samples/PortableMath.cs` calls
  each function of `JsMath`, and its probes `PortableMath.ProbeTrigonometry`, `ProbeInverseTrigonometry`,
  `ProbeLogarithms`, `ProbePowers` and `ProbeChromium` give .NET's lines in every target. The text of the others points
  to a port of the function written in the subset. An author who takes each engine's bits binds one in a binding file.
- **`Math.Round` of a double rounds a tie to even** and keeps the sign of a zero, as .NET does. TypeScript's
  `Math.round` and Dart's `roundToDouble` round a tie away from even, so they write the feature `math_round` of C#. Java's
  `Math.rint` is .NET's.
- **`Math.Round` with a number of digits or a `MidpointRounding` is .NET's**: a value under 10^16 is multiplied by
  10^digits, rounded in the mode and divided again, each step rounded once, and `AwayFromZero` truncates the sum of the
  value and the double below 0.5 of its sign, as .NET computes it. So `Math.Round(2.675, 2, MidpointRounding.AwayFromZero)`
  is 2.67, as in .NET, because the product is below 267.5. A count of digits outside 0 to 15 throws
  `ArgumentOutOfRangeException`, which a catch of `ArgumentException` catches. Every target writes the feature
  `math_round`, Java too. The mode is a constant, and a mode that is not is refused with the rule `call`, as
  `Math.Round` of a decimal is. `CSharpFeatureTests` holds the feature to .NET's bits for each count of digits and each
  mode.
- **`BitOperations.PopCount` of a uint, `double.IsInteger`, `double.IsNegative` and `Equals` of two doubles are
  features of C#**, bindings of the built-in binding file. A double equals another as `==` gives, and NaN equals NaN,
  as .NET's `Equals` gives. TypeScript's `Object.is` and Java's `Double.equals` tell -0.0 from 0.0, so they are not
  used. `double.IsNegative` is true of a value below 0, of -0.0 and of NaN, because .NET's `double.NaN` has its sign
  bit set. A NaN that an operation makes on Arm64 has no sign bit in .NET, whose `IsNegative` of it is false, and no
  target keeps a NaN's sign, so the targets give true there.
- **`CompareTo` of two uints and of two bools gives -1, 0 or 1**, as .NET's does: uints compare unsigned, and false is
  less than true.
- **`ushort.Parse` and `ushort.TryParse` are `uint.Parse`'s** with the same styles and cultures, and a value past 65535
  is an overflow, as .NET's is.
- **`Math.Truncate` is each target's own**, and Java, which has none, writes the feature `math_truncate`.
- **`Math.ScaleB` multiplies by 2^n and rounds once**, also below the least normal double. The feature `math_scale_b` is a
  port of musl's `scalbn`, which .NET's is, and Java's `Math.scalb` is specified to give the same.
- **`Math.FusedMultiplyAdd` rounds x times y plus z once.** Java has `Math.fma`. TypeScript and Dart have none, so the
  feature `math_fused_multiply_add` computes it. Where each step is exact in doubles, it makes the product two doubles by
  Veltkamp's split and Dekker's product, adds z by exact two-sums, and moves the one result that rounds twice, a tie
  that the bits below it break, to the next double. That holds when x, y and z are normal, x and y are below 1e299, z
  is below 1e307 and the product is from 1e-270 to below 1e307. Elsewhere it computes the sum exactly in longs, after
  musl's `fma`, and rounds it once.
  **The cost:** a call in doubles does about forty operations on doubles. A call in longs does about fifty operations on
  longs, which are bigints in TypeScript. On 2026-12-28, `JsMath.Sin` of 20,000 arguments took a median of 90.5 ms in
  Node 22 and 21.4 ms in Dart compiled ahead of time with every call in longs, and 6.5 ms and 3.0 ms with the path in
  doubles. `CSharpFeatureTests` holds it to .NET's bits over more than two million
  triples, ties and triples at each bound of the path in doubles among them.
- **`CompareTo` of an int, a long or a double gives -1, 0 or 1**, as .NET does. Of a double it orders NaN first, equal to NaN,
  and -0.0 equal to 0.0, where Java's and Dart's compares of doubles put NaN last and -0.0 before 0.0, so every target
  writes the feature `number_compare`. Of an int and of a long, Dart's and Java's own give -1, 0 or 1. `Samples/LayoutCalls.cs`
  compares longs past an int's range and sorts a list of tuples by one, and its probe `LayoutCalls.Probe` gives .NET's
  result in every target.
- **`double.IsFinite`, `IsInfinity`, `IsPositiveInfinity` and `IsNegativeInfinity` are each target's own.** The
  ASCII tests of a char are the feature `char_is_ascii` in every target, whose own tests take a string or more than
  ASCII.
- **`Math.Clamp` of `int` and `double` is the feature `math_clamp` of C#**, `src/InauguralSwim/Runtime/csharp/MathClamp.cs`,
  which keeps .NET's results: a NaN value gives NaN, a NaN bound clamps nothing on its side, -0.0 stays -0.0 against a
  bound of 0.0, and a least past the most throws. Dart writes its own `clamp` of `int`, which throws `ArgumentError`
  there. Dart's `clamp` of `double` gives the most for NaN, throws for a NaN least and gives 0.0 for -0.0, so Dart
  writes the feature for `double`. The throw is `ArgumentException` as [Exceptions](exceptions.md) gives it, Dart's
  `ArgumentError` included, so a catch of `ArgumentException` catches it in every target, as the probe holds.
  `CSharpFeatureTests` holds the feature's throw to .NET's.
- **These members of `Math`, `double` and `char`, and `CompareTo`, are bindings of the built-in binding file**,
  `src/InauguralSwim/bindings.json`, which ships with the transpiler. The table above is its templates. They are written as any binding is, so a call is in
  brackets inside another expression only when its template is more than one term, as Java's `(int) Math.signum(d)`
  is. An author's binding file replaces the entry of an id, and binds other members of `Math`, as
  [escape-hatches.md](../escape-hatches.md#binding-files) gives it.
- **`char.IsWhiteSpace` is .NET's**, the chars of Unicode's White_Space, which no target's own test is: TypeScript's
  and Dart's take U+FEFF, and Java's `Character.isWhitespace` leaves U+00A0 and takes U+001C to U+001F. So every target
  writes the feature `char_is_white_space`. `CSharpFeatureTests` holds it to .NET's for each UTF-16 unit.
- **The tests of a char's Unicode category are .NET's**, by a table of the category of each code point of .NET 10's
  `CharUnicodeInfo`, which follows Unicode 16.0. `IsLetter` is a category of letter, `IsLetterOrDigit` one of letter
  or `DecimalDigitNumber`, `IsLower` `LowercaseLetter`, `IsControl` `Control`, `IsPunctuation` one of punctuation and
  `IsSymbol` one of symbol, as .NET gives them for every UTF-16 unit. No target's own test is .NET's: Java's
  `Character.getType` follows the Unicode of its JDK and has other numbers, and TypeScript's `\p{L}` follows the
  Unicode of the engine's ICU, so every target writes the feature `char_category`. A `UnicodeCategory` is an int, as
  any enum is, and its values are folded, so `switch`, `is` and `==` of one are of ints.
  `CharUnicodeInfo.GetUnicodeCategory` of an int that is not a code point throws `ArgumentOutOfRangeException`, which
  is thrown as `ArgumentException`. `tools/GenerateCharCategories.cs` writes the table,
  `src/InauguralSwim/Runtime/csharp/CharCategory.Table.cs`, from the .NET it runs on, and `CSharpFeatureTests` holds the
  feature to .NET for every UTF-16 unit and every code point. **The cost:** the table is a string of 4,605 UTF-16
  units, each a run of one category, written as about 26 KB of escapes in each target's file. The class reads it once
  when it is loaded into an array of 4,605 ints and one of 256 for Latin-1. A char of Latin-1 is one read of an array,
  and another char or code point is a binary search of 13 steps. That was not timed. A later .NET whose Unicode adds letters gives
  them where the table, written from .NET 10, does not, until the generator is run again.
- **The surrogate tests and conversions of a char are .NET's**, the feature `char_surrogate`. `ConvertToUtf32` of a
  unit that is not a high surrogate, or of one that is not a low surrogate, and `ConvertFromUtf32` of a surrogate or of
  an int that is not a code point throw `ArgumentOutOfRangeException` with .NET's parameter names, which is thrown as
  `ArgumentException`. TypeScript's `String.fromCodePoint` and Dart's `String.fromCharCode` take a surrogate, so no
  target's own is used.
- **`BitConverter` gives a double's bits as a long and back**, as .NET does, without making a NaN canonical. TypeScript
  and Dart write them through one `DataView` and one `ByteData` of 8 bytes, which the feature `bit_converter` makes
  when it is loaded, and Java writes its own. **The cost** is a write and a read of 8 bytes in TypeScript and Dart,
  and the long is a bigint in TypeScript. That was not measured. The bits of `double.NaN` are .NET's constant, a NaN
  with its sign set, where each target's own NaN has it clear, so code that tests the bits of a NaN it did not make from
  bits differs. Dart on the web has no 64-bit int, and the feature does not run there.
- **`Math.Sign` is of a number that is not NaN.** .NET and Dart throw on NaN, TypeScript gives NaN and Java gives 0.
  TypeScript gives -0 for -0.0, which is 0 as an int.
- **A long is a bigint in TypeScript**, whose arithmetic is exact. A sum that C# does not overflow needs no wrapping,
  and a result that C# wraps, inside `unchecked` or by a left shift, is cut back with `BigInt.asIntN(64, ...)`. A bigint
  and a number do not mix, so an int is widened with `BigInt` wherever C# widens it, and a shift's count is a bigint.
  **The cost:** V8 may allocate a bigint for an operation whose value passes what it holds inline. That was not
  measured. The probe's sum of cubes passes 2^53 and gives .NET's results.
- **Dart writes a long as its int**, which has 64 bits on the VM and in ahead-of-time compilation and wraps as C#'s long
  does, so it costs nothing there. **On the web** Dart's int is a double. A long past 2^53 loses its low bits there, a
  literal past 2^53 does not compile, and the bit operators work on 32 bits. A library whose longs pass 2^53 does not
  run in Dart on the web. That was not measured.
- **Java's long is C#'s**, and it costs nothing.
- **A uint is a number from 0 to 2^32 in TypeScript and Dart.** A result that C# wraps, and a bit operator, which gives
  a signed int in TypeScript, are cut back with `>>> 0` and `toUnsigned(32)`. Java holds a uint as an int of the same
  bits, so addition, subtraction, multiplication and the bit operators are its own. Its division, remainder, order and
  widening are Java's unsigned methods, a call each, which the JIT inlines. A uint stays under 2^32, so Dart on the web
  holds it exactly.
- **A shift's count is masked as C# masks it**, to 6 bits for a long and 5 for a uint, where a target does not mask it:
  TypeScript's bigint and Dart.
- **A ulong is the bits of a long in Dart and Java, and a bigint from 0 to 2^64 in TypeScript.** Its addition,
  subtraction, multiplication and bit operators are each target's own on those bits. A result that C# wraps, inside
  `unchecked` or by a left shift, is cut back with `BigInt.asUintN(64, ...)` in TypeScript, and Dart's and Java's
  longs wrap as C#'s ulong does. Its order, division, remainder, right shift and text are unsigned: TypeScript's own,
  Java's unsigned methods of `Long` and `>>>`, and in Dart a flip of the sign bit for the order, `>>>`, and a `BigInt`
  for division, remainder, text and a double. A ulong as a double rounds to the nearest double, ties to even, as .NET
  does. **The cost** in Dart is a `BigInt` for each division, remainder, text and double of a ulong, and in Java a
  `java.math.BigInteger` for each double of one. That was not measured. Dart on the web does not hold a ulong past 2^53,
  as it does not hold such a long. An array of ulongs is refused with the rule `type`.
- **A uint[] is an array of unsigned 32-bit ints**: TypeScript's `Uint32Array`, Dart's `Uint32List` and Java's `int[]`
  of the same bits, whose element is read and written as a uint is. `Array.BinarySearch` of one is
  `BinarySearchUInt` of the feature `array_binary_search`, which compares as uints, so Java's `int[]` is searched in
  .NET's order.
- **A BigInteger is each target's own integer of any size**: TypeScript's `bigint`, Dart's `BigInt` and Java's
  `java.math.BigInteger`. Each divides toward zero and gives a remainder with the sign of the dividend, as .NET does,
  and each writes its text in decimal with a leading `-`, as .NET's invariant culture does. A shift's count is not
  masked. A right shift of a negative BigInteger rounds toward negative infinity in every target, as .NET's does. A
  count below 0 shifts the other way in TypeScript, Java and .NET, and throws in Dart, so a count is not negative. `Pow`
  of an exponent below 0 throws in every target. A cast to `int` or `long` is of a value in range, as a cast from a
  double is. An operator of a BigInteger and a long or a ulong, as .NET has for `==` and the order, converts the number
  to a BigInteger first. Java's BigInteger has no operators, so a compound assignment of one is written in full and its
  target has no side effect, and `++` and `--` of one are refused with the rule `expression`. A field of one that the
  constructor does not assign starts at `java.math.BigInteger.ZERO` in Java, as .NET's starts at 0. `DivRem` with an
  out remainder is the feature `big_integer_div_rem`, C#, whose out value is an array of one element. An array of
  BigIntegers, a BigInteger in a string's interpolation, its text with a format, and its other members are refused.
  **The cost** of a BigInteger is each target's own. It was not measured.
- **`float`, `nint` and `nuint` are refused** with the rule `type`, and so is a `long?`. A `decimal` is the struct of
  the feature `decimal`, as [decimal](#decimal) gives, and a ulong as a decimal is refused with the rule `expression`. `nint.Size` and
  `nuint.Size` are 8, as .NET gives them on the 64-bit hosts it and the targets run on, which the sample
  `SmallMembers.Probe` holds.
- **An array of longs is a `BigInt64Array` in TypeScript, a `List<int>` in Dart and a `long[]` in Java.** Dart has
  `Int64List`, which Dart on the web does not have, so it holds longs in a list of its int. **The cost** in Dart is a
  list of boxed ints where the VM may not unbox them. That was not measured.
- **A constant is folded** by Roslyn and written as a literal. `long.MinValue` is `(-9223372036854775807 - 1)` in Dart,
  which has no literal for it. An infinity and NaN have no literal, so each target
  writes its own name for them. A value of an enum is a constant, so it is folded too. A private constant is not
  written, because nothing reads it.

`Samples/Bytes.cs` steps and compound-assigns byte locals, fields and elements past 255 and below 0, casts an int, a
negative int, a long, a uint, a char, an sbyte and a double to byte and a byte to sbyte, computes with bytes as ints,
steps an enum of byte past 255 and below 0, holds one in a record with a default byte, and reads a table of constant
bytes, an array of bytes as a span, a slice and a UTF-8 string literal, with a list and a dictionary of bytes. The probe
`Bytes.Probe` gives .NET's results in every target.

`Samples/Shorts.cs` casts an int, a negative int, a long, a uint, a char and a double to short and to ushort, each to
the other and to sbyte, byte, char and uint, and widens them to a long, a double and a uint. It steps and
compound-assigns short and ushort locals, fields and elements past their bounds, computes with them as ints and
compares them with `CompareTo`. It holds them in arrays, a span, a table of constant ushorts, lists, a list of tuples
sorted by `CompareTo` and spread into arrays, a record struct and a dictionary, and writes them in a string. The probe
`Shorts.Probe` gives .NET's results in every target.

`Samples/NumberMembers.cs` parses ints and uints of strings and of spans with `None`, `Integer`, `AllowLeadingSign`,
`HexNumber`, `AllowHexSpecifier` and a conditional of two styles, into an out uint too, and catches an overflow. It
formats ints, uints and longs into spans long enough and too short, ints with `x2`, `X8`, `D5` and `x`, and a
double with `TryFormat` and `"R"`, as SplashTheMusical's `JsNumber` does. It rounds ties and near ties with digits and
each `MidpointRounding`, and takes `Math.Min` and `Math.Max` of ints, longs, uints, shorts, ushorts and bytes and
`BitOperations.PopCount` of uints. It passes a uint by ref as a local, a field and a ref parameter. It tests doubles with `double.IsInteger` and
`Equals`, writes the text of longs and uints and the text and hash of enums of int and byte, and decodes base64. The
probe `NumberMembers.Probe` gives .NET's results in every target.

`Samples/TokenKinds.cs` tests doubles with `double.IsNegative`, NaN and -0.0 among them, rounds doubles and an int to
floats in a cast back to a double, an argument and a tuple, as SplashTheMusical's layouts do, and writes the digits of
a long through casts to char. It adds lengths in `checked`, as ints and as longs, catches the overflow of a sum and of a product of ints and of a
sum of longs, parses
hexadecimal escapes and decimal text with `ushort.Parse`, catches its overflow, and compares uints past 2^31 and bools
with `CompareTo`. The probes `TokenKinds.ProbeCasts` and `TokenKinds.ProbeNumberMembers` give .NET's results in every
target.

`Samples/BigNumbers.cs` writes doubles as JavaScript's `toFixed` does with BigInteger fractions of their exact values,
as SplashTheMusical's `D3Format` does, with `Pow`, `DivRem`, shifts of either way and `One`. It divides, takes the
remainder of, shifts, compares and writes BigIntegers of either sign past 2^64, and writes them in other radixes. It
hashes text with 64-bit FNV-1a in ulongs whose product wraps, reads digits into a ulong while they are exact, as
SplashTheMusical's `JsNumberParse` does, and orders, divides, shifts, converts, rounds to doubles and writes ulongs
past 2^63. It searches a sorted `uint[]` of glyph pairs, as SplashTheMusical's `GlyphPairs` does, whole and a run of
it, reads a span of it, and searches uints past 2^31. The probe `BigNumbers.Probe` gives .NET's results in every
target.

`Samples/CharClasses.cs` classifies the chars of Latin, Greek, Cyrillic, Arabic, Devanagari, CJK, Hangul and Thai text,
controls, marks, format chars, punctuation, symbols, surrogate pairs, lone surrogates, private use and unassigned chars
with each test of a char above, and reads their categories by char and by code point in a `switch`, an `is` of `or`
patterns and `==`. It reads code points from surrogate pairs with `ConvertToUtf32`, writes them back with
`ConvertFromUtf32`, and catches the exceptions of a surrogate, of ints that are not code points and of pairs that are
not surrogates. The probes `CharClasses.ProbeCharTests` and `CharClasses.ProbeCodePoints` give .NET's results in every
target.

## decimal

`decimal` is the readonly struct `Decimal` of the feature `decimal`, C# of the subset in
`src/InauguralSwim/Runtime/csharp/Decimal.cs`, which every target writes as `decimal.ts`, `decimal.dart` and
`Decimal.java` in its runtime. It holds .NET's value: a coefficient of up to 96 bits, a scale of 0 to 28 places and a
sign, so `1.50m` keeps its two places and `-0m` is a value of its own. Each member is the struct's member of its name
and parameters, and each operator, which C# calls built in, is the struct's static method named after the operator's
name in .NET, as for [TimeSpan](timespan.md).

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `decimal`, `decimal?` | `Decimal`, `Decimal \| null` | `Decimal`, `Decimal?` | `Decimal` |
| `1.50m`, `decimal.MaxValue`, a `const decimal` | `new Decimal().ofIntIntIntIntIntBool(150, 0, 0, 0, 2, false)`, the coefficient in parts of nine digits, the scale and the sign | `Decimal.ofIntIntIntIntIntBool(150, 0, 0, 0, 2, false)` | `new Decimal(150, 0, 0, 0, 2, false)` |
| an int or a char as a decimal, a long as a decimal, `(decimal)i` | `new Decimal().ofInt(i)`, `new Decimal().ofLong(l)`, and a constant as above | `Decimal.ofInt(i)`, `Decimal.ofLong(l)` | `new Decimal(i)`, `new Decimal(l)` |
| `(long)d`, `(int)d` | `Decimal.toInt64(d)`, `Decimal.toInt32(d)` | the same | the same |
| `a + b`, `a - b`, `a * b`, `a / b`, `-a`, `a += b` | `Decimal.addition(a, b)`, `subtraction`, `multiply`, `division`, `Decimal.unaryNegation(a)`, `a = Decimal.addition(a, b)` | the same | the same |
| `a < b`, `a <= b`, `a > b`, `a >= b`, `a == b`, `a != b`, `a.Equals(b)` | `Decimal.lessThan(a, b)` and so on, `Decimal.equality(a, b)`, `Decimal.inequality(a, b)` | the same | the same |
| `d is 1.5m`, `d is > 0m`, `case 0m:` | `Decimal.equality(d, ...)`, `Decimal.greaterThan(d, ...)` | the same | the same |
| `decimal.Round(d)`, `decimal.Round(d, n)` | `Decimal.roundDecimal(d)`, `Decimal.roundDecimalInt(d, n)` | the same | `Decimal.round(d)`, `Decimal.round(d, n)` |
| `decimal.Round(d, mode)`, `decimal.Round(d, n, mode)` | `Decimal.roundIn(d, 0, 1)`, `Decimal.roundIn(d, n, 1)` of `MidpointRounding.AwayFromZero`, whose value is 1 | the same | the same |
| `decimal.Floor(d)`, `Ceiling(d)`, `Truncate(d)`, `Negate(d)`, `Compare(a, b)`, `a.CompareTo(b)` | `Decimal.floor(d)` and so on, `a.compareTo(b)` | the same | the same |
| `decimal.TryParse(s, style, CultureInfo.InvariantCulture, out var d)`, of a string or a span | `Decimal.tryParseStringIntOutDecimal(s, 32, d)`, `Decimal.tryParseCharSpanIntOutDecimal(a, o, n, 32, d)`, an out value as an array of one | the same | `Decimal.tryParse(...)` |
| `decimal.Parse(s, style, CultureInfo.InvariantCulture)` | `Decimal.parseStringInt(s, 32)` | the same | `Decimal.parse(s, 32)` |
| `d.ToString()`, `d.ToString(CultureInfo.InvariantCulture)`, `d.ToString("G", ...)` | `d.toUtf16String()` | the same | the same |
| `d.ToString("0.#######", CultureInfo.InvariantCulture)`, `"0"`, `"0.00##"` | `d.toStringPlaces(0, 7)`, the least and the most places | the same | the same |
| `default`, `new decimal[n]` | `new Decimal()`, `Decimal.newArray(n)` | `Decimal()`, the same | `new Decimal()`, the same |

- **Each result, text and exception is .NET's.** `+`, `-` and `*` are exact while the coefficient fits in 96 bits and
  the scale in 28, and drop the fewest places past that with a tie rounded to even, as .NET's `ScaleResult` does. `/`
  divides at the dividend's scale less the divisor's, then at up to nine more places at a time while a remainder is
  left, rounds a last remainder to even and takes off the trailing zeros of a quotient that had one, as .NET's
  `VarDecDiv` does, so `1m / 4m` is `0.25` and `1m / 3m * 3m` is `0.9999999999999999999999999999`. A value that
  cancels has the sign .NET gives it, and a product of zero or one past 47 places of coefficients of 32 bits is `0`,
  as .NET's is. A result past 96 bits at scale 0 throws `OverflowException`, and a division by zero throws
  `DivideByZeroException`, which are thrown as [Exceptions](exceptions.md) gives another exception of .NET. `Round`
  drops places in each `MidpointRounding` and keeps the sign of a value that rounds to zero, and a count of places
  outside 0 to 28 throws `ArgumentOutOfRangeException`. `(long)d` and `(int)d` truncate and throw `OverflowException`
  out of range. `CSharpFeatureTests` holds each to `System.Decimal`'s bits over edges and random values.
- **`Parse` and `TryParse` are .NET's with the invariant culture and a constant style** of `AllowLeadingWhite`,
  `AllowTrailingWhite`, `AllowLeadingSign` and `AllowDecimalPoint`: white space before a sign, one sign, the digits with
  one point, white space after them and `'\0'` past that. Each digit is taken while it fits in 96 bits and 28 places,
  and the first one left rounds to even by the digits after it, as .NET's `NumberToDecimal` does. A malformed text
  throws `FormatException` with .NET's message, and a value past 96 bits `OverflowException`.
- **`ToString` writes the invariant culture's text**: every digit of the coefficient with its places, and `-` before a
  value that is not zero, also without a culture, as a double's `ToString()` does. The custom format `0`, or `0.` then
  zeros then `#`s, rounds half away from zero to the most places and leaves out the places past the zeros that end in
  zeros, with no sign before a value that rounds to zero, as .NET's does.
- **A decimal is a readonly struct of the sources**, as [Records and structs](records-and-structs.md) gives, whose own
  `Equals` and `GetHashCode` compare the value, so `1.5m` and `1.50m` are one key of a dictionary or a set and a record
  of either is equal, as in .NET. Its zero is `0m` of scale 0, which `default`, a field without a value and each element
  of `new decimal[n]` hold.
- **The cost**: each decimal is an object, each operation makes arrays of the decimal digits of its operands and
  works digit by digit, and a constant is a constructor call where it is read. That was not timed. The struct holds no
  long, so a decimal costs no bigint in TypeScript and runs in Dart on the web, but for the conversion from a long and
  `decimal.GetBits`.
- **What stays refused.** With the rule `call`: a member the struct does not declare, as `decimal.Max`, `Parse` with
  `NumberStyles.Number`, the default, or another style, a `MidpointRounding` that is not a constant, and `GetHashCode`,
  whose value is not .NET's. With the rule `culture`: `Parse` without a culture or with another one. With the rule
  `format`: `ToString` with another format, as `"F2"`, and a decimal in a string. With the rule `expression`: `%`, `++`,
  `--`, and a cast between a decimal and a double or another integer. With the rule `nullable`: an operator of a
  `decimal?`.

`Samples/Decimals.cs` reads durations as SplashTheMusical's `AnimationGrammar.TryDuration` does, parsing a span with
`AllowDecimalPoint`, multiplying by a constant of ticks, rounding away from zero, comparing with a long and casting to
one, and writes them back as its `ExactSeconds` does, dividing a long by a constant and writing `0.#######`. It adds,
subtracts, multiplies, divides, negates and compound-assigns decimals with ints and longs, orders and compares them by
operators, `Equals`, `CompareTo` and patterns of constants, and rounds them with each mode and count of places. It
writes their text with and without a format, parses texts it takes and refuses, holds them in a record, a list, an
array, a nullable local and a dictionary, and catches the overflows of a sum, a product, a quotient and casts, and a
division by zero. The probe `Decimals.Probe` gives .NET's results in every target.
