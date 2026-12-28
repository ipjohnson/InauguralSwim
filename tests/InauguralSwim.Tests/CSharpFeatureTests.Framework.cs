using InauguralSwim.Features;

namespace InauguralSwim.Tests;

/// <summary>
/// Holds the features of C# that replace members of .NET whose targets' own members give other results to those members,
/// bit for bit: Math's Round, Truncate, ScaleB and FusedMultiplyAdd, CompareTo, string.CompareOrdinal, the tests of an
/// ASCII char, Array.Sort and Array.IndexOf, and the hash of HashCode.Combine, which .NET seeds at random.
/// </summary>
public sealed partial class CSharpFeatureTests
{
	/// <summary>Doubles of every kind: the zeros, the subnormals, the bounds of the normals, ties of a half and the non-finite.</summary>
	private static readonly double[] Edges =
	[
		0.0, -0.0, double.Epsilon, -double.Epsilon, 2.2250738585072009E-308, 2.2250738585072014E-308, 1e-310, 0.49999999999999994, 0.5, -0.5, 1.5, 2.5,
		-2.5, 3.5, 0.1, 1.0, -1.0, 1.0000000000000002, 0.9999999999999999, 3.0, 7.0, 4503599627370495.5, -4503599627370495.5, 4503599627370496.0,
		9007199254740993.0, 1e300, -1e300, double.MaxValue, -double.MaxValue, double.PositiveInfinity, double.NegativeInfinity, double.NaN,
	];

	/// <summary>The feature math_round gives Math.Round's bits of a double: ties to even, the sign of a zero, and what is already whole.</summary>
	[VerifyTest]
	public void TheFeatureMathRoundGivesTheBitsOfMathRound()
	{
		var differ = new List<string>();
		foreach (var value in Edges.Concat(Doubles).Concat(RandomDoubles(1, 20000)).Concat(Enumerable.Range(-50, 101).Select(half => half + 0.5)))
		{
			if (Bits(MathRound.Round(value)) != Bits(Math.Round(value)))
				differ.Add($"Round({value:R}) is {MathRound.Round(value):R}, and Math.Round gives {Math.Round(value):R}.");
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>The feature math_truncate gives Math.Truncate's bits of a double.</summary>
	[VerifyTest]
	public void TheFeatureMathTruncateGivesTheBitsOfMathTruncate()
	{
		var differ = new List<string>();
		foreach (var value in Edges.Concat(Doubles).Concat(RandomDoubles(2, 20000)))
		{
			if (Bits(MathTruncate.Truncate(value)) != Bits(Math.Truncate(value)))
				differ.Add($"Truncate({value:R}) is {MathTruncate.Truncate(value):R}, and Math.Truncate gives {Math.Truncate(value):R}.");
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>The feature math_scale_b gives Math.ScaleB's bits for each value and each exponent, into the subnormals and past the largest double.</summary>
	[VerifyTest]
	public void TheFeatureMathScaleBGivesTheBitsOfMathScaleB()
	{
		var differ = new List<string>();
		var exponents = Enumerable.Range(-2200, 4401).Where(n => n % 7 == 0 || Math.Abs(n) < 60 || Math.Abs(Math.Abs(n) - 1074) < 60 || Math.Abs(Math.Abs(n) - 2098) < 8).ToList();
		foreach (var value in Edges.Concat(RandomDoubles(3, 200)))
		{
			foreach (var n in exponents)
			{
				if (Bits(MathScaleB.ScaleB(value, n)) != Bits(Math.ScaleB(value, n)))
					differ.Add($"ScaleB({value:R}, {n}) is {MathScaleB.ScaleB(value, n):R}, and Math.ScaleB gives {Math.ScaleB(value, n):R}.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The feature math_fused_multiply_add gives Math.FusedMultiplyAdd's bits, rounded once: of each triple of the edge
	/// values, of products that cancel a sum, of ties that only the bits below the product's double break, and of random
	/// values of every exponent, into the subnormals and past the largest double. A NaN is NaN.
	/// </summary>
	[VerifyTest]
	public void TheFeatureMathFusedMultiplyAddGivesTheBitsOfMathFusedMultiplyAdd()
	{
		var differ = new List<string>();
		void Check(double x, double y, double z) => CheckFused(differ, x, y, z);

		foreach (var x in Edges)
		{
			foreach (var y in Edges)
			{
				foreach (var z in Edges)
					Check(x, y, z);
				Check(x, y, -(x * y));
			}
		}

		var random = new Random(4);
		for (var i = 0; i < 300000; i++)
		{
			var x = Spread(random, i % 3 == 0 ? 1100 : 60);
			var y = Spread(random, i % 3 == 0 ? 1100 : 60);
			var product = x * y;
			var z = (i % 5) switch
			{
				0 => -product,
				1 => -product * (1.0 + (random.NextDouble() - 0.5) * 1e-14),
				2 => Spread(random, 1100),
				3 => product * Math.ScaleB(random.NextDouble() - 0.5, -random.Next(0, 120)),
				_ => Math.ScaleB(product, random.Next(-60, 60)) * (random.Next(2) == 0 ? 1.0 : -1.0),
			};
			Check(x, y, z);
		}

		for (var i = 0; i < 100000; i++)
		{
			// Products of two 27-bit halves are exact ties of the product's double, which only z breaks.
			var x = (double)((random.Next(1 << 26) << 1) | 1 | (1 << 27));
			var y = (double)((random.Next(1 << 25) << 1) | 1 | (1 << 26));
			var scale = random.Next(-1100, 900);
			Check(Math.ScaleB(x, scale), Math.ScaleB(y, -60), Math.ScaleB(random.NextDouble() - 0.5, scale - 120 - random.Next(0, 40)));
			Check(Math.ScaleB(x, -540), Math.ScaleB(y, -540 + random.Next(-40, 40)), random.Next(3) == 0 ? 0.0 : Math.ScaleB(random.NextDouble() - 0.5, -1074 + random.Next(0, 60)));
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The feature math_fused_multiply_add rounds a tie of x times y plus z to even, and past a tie when the bits below the
	/// product's double break it, in the normals and the subnormals. It gives Math.FusedMultiplyAdd's bits on both sides of
	/// each bound where its sum in doubles hands over to its sum in longs: x and y at the least normal and at 1e299, a
	/// product at 1e-270 and 1e307, and z at the least normal and at 1e307.
	/// </summary>
	[VerifyTest]
	public void TheFeatureMathFusedMultiplyAddRoundsTiesAndCrossesTheBoundsOfItsSumInDoubles()
	{
		var differ = new List<string>();
		var random = new Random(5);
		for (var i = 0; i < 200000; i++)
		{
			// z's half step to the next double, times an odd number, is an exact tie, and near it a product of x and y that
			// is only close to it is a tie of its double that the product's last bits break.
			var z = Math.Abs(Spread(random, i % 4 == 0 ? 1100 : 60));
			if (z == 0.0 || z >= double.MaxValue / 2)
				continue;
			var half = (Math.BitIncrement(z) - z) / 2.0;
			var sign = random.Next(2) == 0 ? 1.0 : -1.0;
			var odd = 2 * random.Next(1, 1 << 20) + 1;
			if (half >= double.Epsilon)
				CheckFused(differ, odd * sign, half, z * sign);
			CheckFused(differ, odd * sign, Math.ScaleB(half, random.Next(-3, 1)), -z * sign);
			var x = 1.0 + random.NextDouble();
			var y = half / x * (1.0 + random.Next(-3, 4) * 2.220446049250313E-16);
			CheckFused(differ, x * sign, y, z * sign);
			CheckFused(differ, x * sign, y, -z * sign);
			CheckFused(differ, x, -y, z * sign);
		}

		double[] bounds = [2.2250738585072014E-308, 1e299, 1e-270, 1e307];
		for (var i = 0; i < 200000; i++)
		{
			var bound = bounds[i % 4] * (1.0 + (random.NextDouble() - 0.5) * Math.ScaleB(1.0, -random.Next(0, 52))) * (random.Next(2) == 0 ? 1.0 : -1.0);
			var other = Spread(random, 60);
			var z = Spread(random, i % 3 == 0 ? 1100 : 60);
			switch (i % 4)
			{
				case 0:
					// x or z at the least normal, and a product at the least normal.
					CheckFused(differ, bound, other, z);
					CheckFused(differ, other, z, bound);
					CheckFused(differ, bound / other, other, -bound * (1.0 + random.NextDouble() * 1e-10));
					break;
				case 1:
					// x at 1e299 times a y below 2, and its product cancelled.
					var small = random.NextDouble() + 0.5;
					CheckFused(differ, bound, small, z);
					CheckFused(differ, small, bound, -(bound * small) * (1.0 + (random.NextDouble() - 0.5) * 1e-12));
					break;
				default:
					// A product at 1e-270 or 1e307, with z near it, below it or of any size, and z itself at 1e307.
					var x = Math.Sqrt(Math.Abs(bound)) * (random.NextDouble() + 0.5);
					var y = bound / x;
					var product = x * y;
					CheckFused(differ, x, y, z);
					CheckFused(differ, x, y, -product * (1.0 + (random.NextDouble() - 0.5) * 1e-14));
					CheckFused(differ, x, y, product * Math.ScaleB(random.NextDouble() - 0.5, -random.Next(0, 120)));
					CheckFused(differ, other, z, bound);
					break;
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	private static void CheckFused(List<string> differ, double x, double y, double z)
	{
		var actual = MathFusedMultiplyAdd.FusedMultiplyAdd(x, y, z);
		var expected = Math.FusedMultiplyAdd(x, y, z);
		if (double.IsNaN(actual) ? !double.IsNaN(expected) : Bits(actual) != Bits(expected))
			differ.Add($"FusedMultiplyAdd({x:R}, {y:R}, {z:R}) is {actual:R}, and Math.FusedMultiplyAdd gives {expected:R}.");
	}

	/// <summary>The feature number_compare gives CompareTo of int, of long and of double: -1, 0 or 1, with NaN first.</summary>
	[VerifyTest]
	public void TheFeatureNumberCompareGivesCompareTo()
	{
		var differ = new List<string>();
		foreach (var value in Ints)
		{
			foreach (var other in Ints)
			{
				if (NumberCompare.CompareTo(value, other) != value.CompareTo(other))
					differ.Add($"CompareTo({value}, {other}) differs from int.CompareTo.");
			}
		}

		long[] longs = [long.MinValue, -5_000_000_001L, -5_000_000_000L, -1, 0, 1, 5_000_000_000L, long.MaxValue];
		foreach (var value in longs)
		{
			foreach (var other in longs)
			{
				if (NumberCompare.CompareTo(value, other) != value.CompareTo(other))
					differ.Add($"CompareTo({value}L, {other}L) differs from long.CompareTo.");
			}
		}

		foreach (var value in Edges.Concat(Doubles))
		{
			foreach (var other in Edges.Concat(Doubles))
			{
				if (NumberCompare.CompareTo(value, other) != value.CompareTo(other))
					differ.Add($"CompareTo({value:R}, {other:R}) differs from double.CompareTo.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>The feature string_compare_ordinal gives string.CompareOrdinal's number, of null, of empty strings and of other instances of equal strings.</summary>
	[VerifyTest]
	public void TheFeatureStringCompareOrdinalGivesCompareOrdinal()
	{
		var texts = new List<string?> { null };
		for (var length = 0; length <= 3; length++)
			texts.AddRange(Words(['\0', 'a', 'b', '\uFFFF'], length));
		for (var length = 4; length <= 7; length++)
			texts.AddRange(Words(['\0', 'a'], length));
		var differ = new List<string>();
		foreach (var first in texts)
		{
			foreach (var second in texts)
			{
				var copy = second is null ? null : new string(second.AsSpan());
				if (StringCompareOrdinal.CompareOrdinal(first, copy) != string.CompareOrdinal(first, copy))
					differ.Add($"CompareOrdinal({Show(first)}, {Show(copy)}) is {StringCompareOrdinal.CompareOrdinal(first, copy)}, and string.CompareOrdinal gives {string.CompareOrdinal(first, copy)}.");
			}
		}

		StringCompareOrdinal.CompareOrdinal("", "").Should().Be(string.CompareOrdinal("", ""));
		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The feature string_compare_ordinal gives string.CompareOrdinal of a run of each string, for null, for each index in and
	/// out of the strings and each length, and throws ArgumentOutOfRangeException where it throws.
	/// </summary>
	[VerifyTest]
	public void TheFeatureStringCompareOrdinalGivesCompareOrdinalOfRuns()
	{
		string?[] texts = [null, "", "a", "ab", "abc", "b\uFFFF", "a\0b", "\0a"];
		var differ = new List<string>();
		foreach (var first in texts)
		{
			foreach (var second in texts)
			{
				for (var indexA = -1; indexA <= 4; indexA++)
				{
					for (var indexB = -1; indexB <= 4; indexB++)
					{
						for (var length = -1; length <= 4; length++)
						{
							var (want, got) = (Compared(() => string.CompareOrdinal(first, indexA, second, indexB, length)), Compared(() => StringCompareOrdinal.CompareOrdinal(first, indexA, second, indexB, length)));
							if (want != got)
								differ.Add($"CompareOrdinal({Show(first)}, {indexA}, {Show(second)}, {indexB}, {length}) is {got}, and string.CompareOrdinal gives {want}.");
						}
					}
				}
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));

		static string Compared(Func<int> compare)
		{
			try
			{
				return compare().ToString(System.Globalization.CultureInfo.InvariantCulture);
			}
			catch (ArgumentOutOfRangeException)
			{
				return "ArgumentOutOfRangeException";
			}
		}
	}

	/// <summary>
	/// The feature char_is_ascii gives IsAscii, IsAsciiDigit, IsAsciiHexDigit, IsAsciiLetter, IsAsciiLetterLower,
	/// IsAsciiLetterUpper and IsAsciiLetterOrDigit for each UTF-16 unit.
	/// </summary>
	[VerifyTest]
	public void TheFeatureCharIsAsciiGivesTheTestsOfChar()
	{
		var differ = new List<string>();
		for (var unit = 0; unit <= char.MaxValue; unit++)
		{
			var c = (char)unit;
			if (CharIsAscii.IsAscii(c) != char.IsAscii(c) || CharIsAscii.IsAsciiDigit(c) != char.IsAsciiDigit(c) || CharIsAscii.IsAsciiHexDigit(c) != char.IsAsciiHexDigit(c)
				|| CharIsAscii.IsAsciiLetter(c) != char.IsAsciiLetter(c) || CharIsAscii.IsAsciiLetterLower(c) != char.IsAsciiLetterLower(c)
				|| CharIsAscii.IsAsciiLetterUpper(c) != char.IsAsciiLetterUpper(c) || CharIsAscii.IsAsciiLetterOrDigit(c) != char.IsAsciiLetterOrDigit(c))
				differ.Add($"U+{unit:X4} differs from char's tests.");
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The feature span_index_of gives MemoryExtensions.IndexOf of an int, a double, a char and a string in each run of an
	/// array, NaN, the zeros and the empty string included, and IndexOfAny of two and three ints.
	/// </summary>
	[VerifyTest]
	public void TheFeatureSpanIndexOfGivesTheIndexOfMemoryExtensions()
	{
		int[] ints = [3, -1, 7, 3, 0, int.MinValue];
		double[] doubles = [1.5, double.NaN, -0.0, 0.0, double.NegativeInfinity, 1.5];
		char[] chars = ['a', 'b', '\0', 'b', '\uFFFF'];
		string[] strings = ["a", "", "b", "a", "B", "\u00E9"];
		var differ = new List<string>();
		for (var start = 0; start <= ints.Length; start++)
		{
			for (var count = 0; start + count <= ints.Length; count++)
			{
				foreach (var value in ints.Append(42))
				{
					if (SpanIndexOf.IndexOf(ints.AsSpan(start, count), value) != ints.AsSpan(start, count).IndexOf(value))
						differ.Add($"int {value} in {start}, {count}");
					foreach (var second in ints.Append(42))
					{
						if (SpanIndexOf.IndexOfAny(ints.AsSpan(start, count), value, second) != ints.AsSpan(start, count).IndexOfAny(value, second))
							differ.Add($"any of {value}, {second} in {start}, {count}");
						if (SpanIndexOf.IndexOfAny(ints.AsSpan(start, count), value, second, 0) != ints.AsSpan(start, count).IndexOfAny(value, second, 0))
							differ.Add($"any of {value}, {second}, 0 in {start}, {count}");
					}
				}

				foreach (var value in doubles.Append(2.0))
				{
					if (SpanIndexOf.IndexOf(doubles.AsSpan(start, count), value) != doubles.AsSpan(start, count).IndexOf(value))
						differ.Add($"double {value} in {start}, {count}");
				}

				if (start + count > chars.Length)
					continue;
				foreach (var value in chars.Append('z'))
				{
					if (SpanIndexOf.IndexOf(chars.AsSpan(start, count), value) != chars.AsSpan(start, count).IndexOf(value))
						differ.Add($"char {(int)value} in {start}, {count}");
				}

				foreach (var value in strings.Append("x").Append(new string('a', 1)))
				{
					if (SpanIndexOf.IndexOf(strings.AsSpan(start, count), value) != strings.AsSpan(start, count).IndexOf(value))
						differ.Add($"string {value} in {start}, {count}");
				}
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The feature span_sequence gives MemoryExtensions.StartsWith, EndsWith, SequenceEqual and IndexOf of each pair of
	/// runs of an array of ints, and StartsWith, EndsWith and SequenceEqual of an array of doubles with NaN and both zeros.
	/// </summary>
	[VerifyTest]
	public void TheFeatureSpanSequenceComparesAsMemoryExtensions()
	{
		int[] ints = [3, -1, 3, -1, 0, int.MinValue];
		double[] doubles = [double.NaN, -0.0, 0.0, double.NaN, 1.5, -0.0];
		var differ = new List<string>();
		for (var start = 0; start <= ints.Length; start++)
		{
			for (var count = 0; start + count <= ints.Length; count++)
			{
				for (var otherStart = 0; otherStart <= ints.Length; otherStart++)
				{
					for (var otherCount = 0; otherStart + otherCount <= ints.Length; otherCount++)
					{
						var span = ints.AsSpan(start, count);
						var other = ints.AsSpan(otherStart, otherCount);
						if (SpanSequence.StartsWith(span, other) != span.StartsWith(other)
							|| SpanSequence.EndsWith(span, other) != span.EndsWith(other)
							|| SpanSequence.SequenceEqual(span, other) != span.SequenceEqual(other)
							|| SpanSequence.IndexOf(span, other) != span.IndexOf(other))
							differ.Add($"{start}, {count} and {otherStart}, {otherCount}");
						var reals = doubles.AsSpan(start, count);
						var others = doubles.AsSpan(otherStart, otherCount);
						if (SpanSequence.StartsWith(reals, others) != reals.StartsWith(others)
							|| SpanSequence.EndsWith(reals, others) != reals.EndsWith(others)
							|| SpanSequence.SequenceEqual(reals, others) != reals.SequenceEqual(others))
							differ.Add($"doubles {start}, {count} and {otherStart}, {otherCount}");
					}
				}
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The methods of bytes of the features span_index_of, array_index_of, span_sequence and array_binary_search give
	/// MemoryExtensions' IndexOf, IndexOfAny, StartsWith, EndsWith, SequenceEqual and BinarySearch of each run of an array
	/// of bytes above and below 128.
	/// </summary>
	[VerifyTest]
	public void TheMethodsOfBytesOfTheSpanFeaturesGiveMemoryExtensions()
	{
		byte[] bytes = [200, 0, 200, 0, 127, 255];
		byte[] sorted = [0, 3, 127, 128, 200, 255];
		byte[] values = [0, 3, 127, 128, 200, 201, 255];
		var differ = new List<string>();
		foreach (var value in values)
		{
			if (ArrayIndexOf.IndexOfByte(bytes, value) != bytes.AsSpan().IndexOf(value))
				differ.Add($"array index of {value}");
		}

		for (var start = 0; start <= bytes.Length; start++)
		{
			for (var count = 0; start + count <= bytes.Length; count++)
			{
				var span = bytes.AsSpan(start, count);
				foreach (var value in values)
				{
					if (SpanIndexOf.IndexOfByte(span, value) != span.IndexOf(value))
						differ.Add($"index of {value} in {start}, {count}");
					if (ArrayBinarySearch.SearchByteSpan(sorted.AsSpan(start, count), value) != sorted.AsSpan(start, count).BinarySearch(value))
						differ.Add($"binary search of {value} in {start}, {count}");
					foreach (var second in values)
					{
						if (SpanIndexOf.IndexOfAnyByte(span, value, second) != span.IndexOfAny(value, second))
							differ.Add($"any of {value}, {second} in {start}, {count}");
						if (SpanIndexOf.IndexOfAnyByte(span, value, second, 127) != span.IndexOfAny(value, second, (byte)127))
							differ.Add($"any of {value}, {second}, 127 in {start}, {count}");
					}
				}

				for (var otherStart = 0; otherStart <= bytes.Length; otherStart++)
				{
					for (var otherCount = 0; otherStart + otherCount <= bytes.Length; otherCount++)
					{
						var other = bytes.AsSpan(otherStart, otherCount);
						if (SpanSequence.StartsWithBytes(span, other) != span.StartsWith(other)
							|| SpanSequence.EndsWithBytes(span, other) != span.EndsWith(other)
							|| SpanSequence.SequenceEqualBytes(span, other) != span.SequenceEqual(other)
							|| SpanSequence.IndexOfBytes(span, other) != span.IndexOf(other))
							differ.Add($"{start}, {count} and {otherStart}, {otherCount}");
					}
				}
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>The feature span_try_copy_to copies as TryCopyTo does, into a destination longer, as long and shorter.</summary>
	[VerifyTest]
	public void TheFeatureSpanTryCopyToCopiesAsTryCopyTo()
	{
		for (var room = 0; room <= 4; room++)
		{
			var expected = new char[room];
			var actual = new char[room];
			Array.Fill(expected, '-');
			Array.Fill(actual, '-');
			var copied = SpanTryCopyTo.TryCopyTo("abc".AsSpan(), actual);

			copied.Should().Be("abc".AsSpan().TryCopyTo(expected), $"room {room}");
			actual.Should().Equal(expected);
			var ints = new int[room];
			var doubles = new double[room];
			SpanTryCopyTo.TryCopyTo(new[] { 1, 2, 3 }, ints).Should().Be(room >= 3);
			SpanTryCopyTo.TryCopyTo(new[] { 1.5, 2.5, 3.5 }, doubles).Should().Be(room >= 3);
			ints.Should().Equal(room >= 3 ? [1, 2, 3, .. new int[room - 3]] : new int[room]);
			doubles.Should().Equal(room >= 3 ? [1.5, 2.5, 3.5, .. new double[room - 3]] : new double[room]);
		}
	}

	/// <summary>The feature char_is_white_space gives IsWhiteSpace for each UTF-16 unit.</summary>
	[VerifyTest]
	public void TheFeatureCharIsWhiteSpaceGivesIsWhiteSpace()
	{
		var differ = new List<string>();
		for (var unit = 0; unit <= char.MaxValue; unit++)
		{
			if (CharIsWhiteSpace.IsWhiteSpace((char)unit) != char.IsWhiteSpace((char)unit))
				differ.Add($"U+{unit:X4} differs from char.IsWhiteSpace.");
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The feature array_sort gives Array.Sort's order of ints, and of doubles bit for bit: where -0.0 and 0.0 fall, and the
	/// order of NaNs of other payloads. The arrays are random, sorted, reversed, of few values and of one value, of every
	/// length to 70 and of some to 3000.
	/// </summary>
	[VerifyTest]
	public void TheFeatureArraySortGivesTheOrderOfArraySort()
	{
		var random = new Random(5);
		var differ = new List<string>();
		var lengths = Enumerable.Range(0, 70).Concat([100, 257, 1000, 3000]).ToList();
		foreach (var length in lengths)
		{
			for (var shape = 0; shape < 6; shape++)
			{
				var ints = new int[length];
				var doubles = new double[length];
				for (var i = 0; i < length; i++)
				{
					ints[i] = shape switch
					{
						0 => random.Next(),
						1 => i,
						2 => length - i,
						3 => random.Next(4),
						4 => 7,
						_ => i % 2 == 0 ? i : length - i,
					};
					doubles[i] = random.Next(8) switch
					{
						0 => 0.0,
						1 => -0.0,
						2 => BitConverter.Int64BitsToDouble(0x7FF8000000000000 + random.Next(1, 100)),
						3 => double.NegativeInfinity,
						_ => ints[i] % 5 * 0.5,
					};
				}

				var expectedInts = (int[])ints.Clone();
				Array.Sort(expectedInts);
				ArraySort.Sort(ints);
				if (!ints.SequenceEqual(expectedInts))
					differ.Add($"Sort of {length} ints of shape {shape} differs from Array.Sort.");
				var expectedDoubles = (double[])doubles.Clone();
				Array.Sort(expectedDoubles);
				ArraySort.Sort(doubles);
				if (!doubles.Select(Bits).SequenceEqual(expectedDoubles.Select(Bits)))
					differ.Add($"Sort of {length} doubles of shape {shape} differs from Array.Sort.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The feature array_index_of gives Array.IndexOf's index of an int, a double, a char and a string, and its exception
	/// of a start or a count outside the array. A double is found by Equals, so NaN finds NaN and 0.0 finds -0.0.
	/// </summary>
	[VerifyTest]
	public void TheFeatureArrayIndexOfGivesTheIndexOfArrayIndexOf()
	{
		int[] ints = [3, 1, 3, 7];
		double[] doubles = [1.0, double.NaN, -0.0, 0.0, double.NaN];
		char[] chars = ['a', 'b', 'a'];
		string?[] texts = ["x", null, "y", "x"];
		var differ = new List<string>();

		void Check(string name, object? value, Func<int> feature, Func<int> net)
		{
			var actual = Outcome(feature);
			var expected = Outcome(net);
			if (actual != expected)
				differ.Add($"IndexOf of {name} {value} is {actual}, and Array.IndexOf gives {expected}.");
		}

		for (var start = -1; start <= 6; start++)
		{
			for (var count = -1; count <= 6; count++)
			{
				foreach (var value in new[] { 3, 7, 9 })
					Check($"ints from {start} for {count}", value, () => ArrayIndexOf.IndexOf(ints, value, start, count), () => Array.IndexOf(ints, value, start, count));
				foreach (var value in new[] { double.NaN, 0.0, -0.0, 1.0 })
					Check($"doubles from {start} for {count}", value, () => ArrayIndexOf.IndexOf(doubles, value, start, count), () => Array.IndexOf(doubles, value, start, count));
				Check($"chars from {start} for {count}", 'a', () => ArrayIndexOf.IndexOf(chars, 'a', start, count), () => Array.IndexOf(chars, 'a', start, count));
				foreach (var value in new[] { "x", null, "z" })
					Check($"texts from {start} for {count}", value, () => ArrayIndexOf.IndexOf(texts, value, start, count), () => Array.IndexOf(texts, value, start, count));
			}

			Check($"ints from {start}", 3, () => ArrayIndexOf.IndexOf(ints, 3, start), () => Array.IndexOf(ints, 3, start));
			Check($"texts from {start}", null, () => ArrayIndexOf.IndexOf(texts, null, start), () => Array.IndexOf(texts, null, start));
		}

		Check("doubles", double.NaN, () => ArrayIndexOf.IndexOf(doubles, double.NaN), () => Array.IndexOf(doubles, double.NaN));
		Check("chars", 'b', () => ArrayIndexOf.IndexOf(chars, 'b'), () => Array.IndexOf(chars, 'b'));
		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The feature array_index_of gives Array.LastIndexOf's index of an int, a double, a char, a string and a bool, and
	/// Array.IndexOf's of a bool, with the exception of a start or a count outside the array, of an empty array too.
	/// </summary>
	[VerifyTest]
	public void TheFeatureArrayIndexOfGivesTheIndexOfArrayLastIndexOf()
	{
		int[][] intArrays = [[3, 1, 3, 7], []];
		double[] doubles = [1.0, double.NaN, -0.0, 0.0, double.NaN];
		char[] chars = ['a', 'b', 'a'];
		string?[] texts = ["x", null, "y", "x"];
		bool[] flags = [true, false, true];
		var differ = new List<string>();

		void Check(string name, object? value, Func<int> feature, Func<int> net)
		{
			var actual = Outcome(feature);
			var expected = Outcome(net);
			if (actual != expected)
				differ.Add($"{name} {value} is {actual}, and Array gives {expected}.");
		}

		for (var start = -2; start <= 6; start++)
		{
			for (var count = -1; count <= 6; count++)
			{
				foreach (var ints in intArrays)
				{
					foreach (var value in new[] { 3, 7, 9 })
						Check($"LastIndexOf of {ints.Length} ints from {start} for {count}", value, () => ArrayIndexOf.LastIndexOf(ints, value, start, count), () => Array.LastIndexOf(ints, value, start, count));
				}

				foreach (var value in new[] { double.NaN, 0.0, -0.0, 1.0 })
					Check($"LastIndexOf of doubles from {start} for {count}", value, () => ArrayIndexOf.LastIndexOf(doubles, value, start, count), () => Array.LastIndexOf(doubles, value, start, count));
				Check($"LastIndexOf of chars from {start} for {count}", 'a', () => ArrayIndexOf.LastIndexOf(chars, 'a', start, count), () => Array.LastIndexOf(chars, 'a', start, count));
				foreach (var value in new[] { "x", null, "z" })
					Check($"LastIndexOf of texts from {start} for {count}", value, () => ArrayIndexOf.LastIndexOf(texts, value, start, count), () => Array.LastIndexOf(texts, value, start, count));
				foreach (var value in new[] { true, false })
				{
					Check($"LastIndexOf of flags from {start} for {count}", value, () => ArrayIndexOf.LastIndexOf(flags, value, start, count), () => Array.LastIndexOf(flags, value, start, count));
					Check($"IndexOf of flags from {start} for {count}", value, () => ArrayIndexOf.IndexOf(flags, value, start, count), () => Array.IndexOf(flags, value, start, count));
				}
			}

			foreach (var ints in intArrays)
				Check($"LastIndexOf of {ints.Length} ints from {start}", 3, () => ArrayIndexOf.LastIndexOf(ints, 3, start), () => Array.LastIndexOf(ints, 3, start));
			Check($"LastIndexOf of texts from {start}", null, () => ArrayIndexOf.LastIndexOf(texts, null, start), () => Array.LastIndexOf(texts, null, start));
			Check($"LastIndexOf of flags from {start}", false, () => ArrayIndexOf.LastIndexOf(flags, false, start), () => Array.LastIndexOf(flags, false, start));
			Check($"IndexOf of flags from {start}", true, () => ArrayIndexOf.IndexOf(flags, true, start), () => Array.IndexOf(flags, true, start));
		}

		foreach (var ints in intArrays)
			Check($"LastIndexOf of {ints.Length} ints", 3, () => ArrayIndexOf.LastIndexOf(ints, 3), () => Array.LastIndexOf(ints, 3));
		Check("LastIndexOf of doubles", double.NaN, () => ArrayIndexOf.LastIndexOf(doubles, double.NaN), () => Array.LastIndexOf(doubles, double.NaN));
		Check("LastIndexOf of chars", 'b', () => ArrayIndexOf.LastIndexOf(chars, 'b'), () => Array.LastIndexOf(chars, 'b'));
		Check("LastIndexOf of texts", "x", () => ArrayIndexOf.LastIndexOf(texts, "x"), () => Array.LastIndexOf(texts, "x"));
		Check("LastIndexOf of flags", true, () => ArrayIndexOf.LastIndexOf(flags, true), () => Array.LastIndexOf(flags, true));
		Check("IndexOf of flags", false, () => ArrayIndexOf.IndexOf(flags, false), () => Array.IndexOf(flags, false));
		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// FindIndex of the feature array_index_of, with the test of the same object, gives Array.IndexOf's index of an object
	/// that does not override Equals, of null and of another object, and its exception of a start or a count outside the array.
	/// </summary>
	[VerifyTest]
	public void TheFeatureArrayIndexOfFindsAnObjectAsArrayIndexOfDoes()
	{
		object a = new();
		object b = new();
		object?[] objects = [a, null, b, a];
		var differ = new List<string>();
		foreach (var (name, value) in new (string, object?)[] { ("a", a), ("b", b), ("null", null), ("another", new object()) })
		{
			Predicate<object?> same = element => ReferenceEquals(element, value);
			for (var start = -1; start <= 5; start++)
			{
				for (var count = -1; count <= 5; count++)
				{
					if (Outcome(() => ArrayIndexOf.FindIndex(objects, start, count, same)) != Outcome(() => Array.IndexOf(objects, value, start, count)))
						differ.Add($"IndexOf of {name} from {start} for {count}");
				}

				if (Outcome(() => ArrayIndexOf.FindIndex(objects, start, same)) != Outcome(() => Array.IndexOf(objects, value, start)))
					differ.Add($"IndexOf of {name} from {start}");
			}

			if (ArrayIndexOf.FindIndex(objects, same) != Array.IndexOf(objects, value))
				differ.Add($"IndexOf of {name}");
		}

		differ.Should().BeEmpty(string.Join('\n', differ));
	}

	private static long Bits(double value) => BitConverter.DoubleToInt64Bits(value);

	private static IEnumerable<double> RandomDoubles(int seed, int count)
	{
		var random = new Random(seed);
		for (var i = 0; i < count; i++)
			yield return Spread(random, i % 2 == 0 ? 60 : 1100);
	}

	/// <summary>A random double with a random sign and an exponent within <paramref name="exponents"/> of 0, a subnormal among them.</summary>
	private static double Spread(Random random, int exponents) =>
		Math.ScaleB(random.NextDouble() + 0.5, random.Next(-exponents, exponents)) * (random.Next(2) == 0 ? 1.0 : -1.0);

	/// <summary>
	/// The feature hash_code_combine hashes two doubles alike when Equals finds them equal, -0.0 and 0.0 and every NaN
	/// included, hashes the other edges apart, and gives the same values in every run, where .NET's HashCode takes a seed
	/// at random. The values pinned here are what every target gives, as TranspileTests holds them.
	/// </summary>
	[VerifyTest]
	public void TheFeatureHashCodeCombineHashesEqualValuesAlikeAndIsTheSameInEveryRun()
	{
		double[] values = [.. Edges, BitConverter.Int64BitsToDouble(0x7FF8000000000001), BitConverter.Int64BitsToDouble(unchecked((long)0xFFF8000000000000))];
		var differ = new List<string>();
		foreach (var a in values)
		{
			foreach (var b in values)
			{
				var alike = HashCodeCombine.Hash(a) == HashCodeCombine.Hash(b);
				if (alike != a.Equals(b))
					differ.Add($"Hash({a:R}) and Hash({b:R}) are {(alike ? "alike" : "apart")}, and Equals gives {a.Equals(b)}.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
		HashCodeCombine.Hash("ab").Should().NotBe(HashCodeCombine.Hash("ba"));
		HashCodeCombine.Hash((string?)null).Should().Be(0);
		HashCodeCombine.Hash(-1L).Should().Be(0);
		HashCodeCombine.Hash(1L << 32).Should().Be(1);
		HashCodeCombine.Combine(1, 2).Should().NotBe(HashCodeCombine.Combine(2, 1));
		int[] pinned =
		[
			HashCodeCombine.Combine(7), HashCodeCombine.Combine(1, 2), HashCodeCombine.Combine(1, 2, 3, 4, 5, 6, 7, 8), HashCodeCombine.Hash("ab"),
			HashCodeCombine.Hash(1.5), HashCodeCombine.Hash(0.1),
		];
		pinned.Should().Equal([-1862744796, 2082214386, -1117843320, 708872801, -539229455, -1140182858]);
	}
}
