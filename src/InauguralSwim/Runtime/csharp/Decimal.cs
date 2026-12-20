using System.Text;

namespace InauguralSwim.Features;

/// <summary>
/// <c>System.Decimal</c> as .NET has it: a coefficient of up to 96 bits, a scale of 0 to 28 decimal places and a sign,
/// so 1.50 keeps its two places and -0 is a value of its own. The coefficient is held in parts of nine decimal digits,
/// the lowest first, and each operation works on an array of its decimal digits, the lowest first. Each operator of
/// .NET's is a static method named after it, as <c>Addition</c> of <c>op_Addition</c>, which the transpiler calls. A
/// result past 96 bits loses places with .NET's rounding of each operation, and each result, text and exception is
/// .NET's. <c>Equals</c> and <c>GetHashCode</c> compare the value, so 1.5 equals 1.50, as .NET's do.
/// </summary>
internal readonly struct Decimal
{
	private const int MaxScale = 28;
	private const string MaxCoefficient = "79228162514264337593543950335";
	private const string MaxInt64 = "9223372036854775807";
	private const string MinInt64 = "9223372036854775808";
	private const string MaxInt32 = "2147483647";
	private const string MinInt32 = "2147483648";
	private const string MaxUInt32 = "4294967295";
	private const string OverflowMessage = "Value was either too large or too small for a Decimal.";
	private const int PartDigits = 9;
	private const int Part = 1_000_000_000;
	private const int Parts = 4;

	private const int ToEven = 0;
	private const int AwayFromZero = 1;
	private const int ToZero = 2;
	private const int ToNegativeInfinity = 3;
	private const int ToPositiveInfinity = 4;

	private const int LeadingWhite = 1;
	private const int TrailingWhite = 2;
	private const int LeadingSign = 4;
	private const int DecimalPoint = 32;

	private readonly int _part0;
	private readonly int _part1;
	private readonly int _part2;
	private readonly int _part3;
	private readonly int _scale;
	private readonly bool _negative;

	internal Decimal(int part0, int part1, int part2, int part3, int scale, bool negative)
	{
		_part0 = part0;
		_part1 = part1;
		_part2 = part2;
		_part3 = part3;
		_scale = scale;
		_negative = negative;
	}

	public Decimal(int value)
	{
		var magnitude = value < 0 ? -(long)value : value;
		_part0 = (int)(magnitude % Part);
		_part1 = (int)(magnitude / Part);
		_part2 = 0;
		_part3 = 0;
		_scale = 0;
		_negative = value < 0;
	}

	/// <summary>Reads the parts as negative remainders, which hold those of long.MinValue.</summary>
	public Decimal(long value)
	{
		var rest = value < 0 ? value : -value;
		_part0 = (int)-(rest % Part);
		rest /= Part;
		_part1 = (int)-(rest % Part);
		rest /= Part;
		_part2 = (int)-rest;
		_part3 = 0;
		_scale = 0;
		_negative = value < 0;
	}

	/// <summary>The decimal of the 96 bits of a coefficient in three ints, the lowest first, as <c>decimal.GetBits</c> gives them.</summary>
	public Decimal(int lo, int mid, int hi, bool isNegative, byte scale)
	{
		if (scale > MaxScale)
			throw new ArgumentOutOfRangeException(nameof(scale), "scale ('" + scale + "') must be less than or equal to '28'.");
		var high = hi & 0xFFFFFFFFL;
		var middle = mid & 0xFFFFFFFFL;
		var low = lo & 0xFFFFFFFFL;
		var parts = new int[Parts];
		for (var i = 0; i < Parts; i++)
		{
			var rest = high % Part;
			high /= Part;
			var next = (rest << 32) + middle;
			middle = next / Part;
			rest = next % Part;
			next = (rest << 32) + low;
			low = next / Part;
			parts[i] = (int)(next % Part);
		}

		_part0 = parts[0];
		_part1 = parts[1];
		_part2 = parts[2];
		_part3 = parts[3];
		_scale = scale;
		_negative = isNegative;
	}

	public static Decimal Zero => new(0, 0, 0, 0, 0, false);

	public static Decimal One => new(1, 0, 0, 0, 0, false);

	public static Decimal MinusOne => new(1, 0, 0, 0, 0, true);

	public static Decimal MaxValue => new(543950335, 264337593, 228162514, 79, 0, false);

	public static Decimal MinValue => new(543950335, 264337593, 228162514, 79, 0, true);

	public byte Scale => (byte)_scale;

	/// <summary><c>decimal.GetBits</c>: the 96 bits of the coefficient in three ints, the lowest first, and the scale and the sign in a fourth.</summary>
	public static int[] GetBits(Decimal d)
	{
		var words = new long[3];
		int[] parts = [d._part3, d._part2, d._part1, d._part0];
		foreach (var part in parts)
		{
			long carry = part;
			for (var i = 0; i < 3; i++)
			{
				var next = words[i] * Part + carry;
				words[i] = next & 0xFFFFFFFFL;
				carry = next >> 32;
			}
		}

		return [unchecked((int)words[0]), unchecked((int)words[1]), unchecked((int)words[2]), (d._scale << 16) | (d._negative ? int.MinValue : 0)];
	}

	public static bool IsNegative(Decimal d) => d._negative;

	public bool Equals(Decimal other) => Compare(this, other) == 0;

	/// <summary>A hash of the value without its trailing zeros, so values that are equal have the same hash.</summary>
	public override int GetHashCode()
	{
		var digits = Digits(this, 0);
		if (Length(digits) == 0)
			return 0;
		var scale = _scale;
		var from = 0;
		while (from < scale && digits[from] == 0)
			from++;
		long hash = _negative ? 7 : 3;
		for (var i = Length(digits) - 1; i >= from; i--)
			hash = (hash * 31 + digits[i]) % 1_000_000_007;
		return (int)((hash * 31 + scale - from) % 1_000_000_007);
	}

	public int CompareTo(Decimal value) => Compare(this, value);

	public static int Compare(Decimal d1, Decimal d2)
	{
		var zero1 = IsZero(d1);
		var zero2 = IsZero(d2);
		if (zero2)
			return zero1 ? 0 : d1._negative ? -1 : 1;
		if (zero1)
			return d2._negative ? 1 : -1;
		if (d1._negative != d2._negative)
			return d1._negative ? -1 : 1;
		var scale = d1._scale > d2._scale ? d1._scale : d2._scale;
		var order = CompareDigits(Digits(d1, scale - d1._scale), Digits(d2, scale - d2._scale));
		return d1._negative ? -order : order;
	}

	public static Decimal Addition(Decimal d1, Decimal d2) => Sum(d1, d2, false);

	public static Decimal Subtraction(Decimal d1, Decimal d2) => Sum(d1, d2, true);

	public static Decimal Add(Decimal d1, Decimal d2) => Sum(d1, d2, false);

	public static Decimal Subtract(Decimal d1, Decimal d2) => Sum(d1, d2, true);

	/// <summary>
	/// The product, exact when it fits. .NET gives a zero of scale 0 and no sign when the coefficients fit in 32 bits each
	/// and the scales add past 47, where the product rounds to zero, and when one is zero and the other does not fit in 32 bits.
	/// </summary>
	public static Decimal Multiply(Decimal d1, Decimal d2)
	{
		var scale = d1._scale + d2._scale;
		var first = Digits(d1, 0);
		var second = Digits(d2, 0);
		var small = FitsIn(first, 0, MaxUInt32) && FitsIn(second, 0, MaxUInt32);
		if ((scale > MaxScale + 19 && small) || (!small && (Length(first) == 0 || Length(second) == 0)))
			return Zero;
		var product = new int[first.Length + second.Length];
		for (var i = 0; i < first.Length; i++)
		{
			if (first[i] == 0)
				continue;
			var carry = 0;
			for (var j = 0; j < second.Length; j++)
			{
				var next = product[i + j] + first[i] * second[j] + carry;
				product[i + j] = next % 10;
				carry = next / 10;
			}

			for (var k = i + second.Length; carry != 0; k++)
			{
				var next = product[k] + carry;
				product[k] = next % 10;
				carry = next / 10;
			}
		}

		return Rounded(product, scale, d1._negative != d2._negative);
	}

	public static Decimal Division(Decimal d1, Decimal d2) => Divide(d1, d2);

	/// <summary>
	/// The quotient as .NET's <c>VarDecDiv</c> computes it: at the dividend's scale less the divisor's, then, while a
	/// remainder is left, at up to nine more places at a time that keep the quotient in 96 bits, up to 28 places. A
	/// remainder left at the end rounds the quotient to even, and the trailing zeros of a quotient that had a remainder
	/// are taken off down to scale 0.
	/// </summary>
	public static Decimal Divide(Decimal d1, Decimal d2)
	{
		var divisor = Digits(d2, 0);
		if (Length(divisor) == 0)
			throw new DivideByZeroException("Attempted to divide by zero.");
		var scale = d1._scale - d2._scale;
		var negative = d1._negative != d2._negative;
		var quotient = DivideDigits(Digits(d1, 0), divisor, out var remainder);
		var unscale = false;
		while (true)
		{
			int power;
			if (Length(remainder) == 0)
			{
				if (scale >= 0)
					break;
				power = -scale < 9 ? -scale : 9;
			}
			else
			{
				unscale = true;
				power = scale == MaxScale ? 0 : SearchScale(quotient, scale);
				if (power == 0)
				{
					var twice = SumDigits(remainder, remainder);
					var order = CompareDigits(twice, divisor);
					if (order > 0 || (order == 0 && quotient[0] % 2 == 1))
					{
						quotient = Incremented(quotient, 0);
						if (!FitsIn(quotient, 0, MaxCoefficient))
						{
							quotient = OverflowUnscale(quotient, scale, true);
							scale--;
						}
					}

					break;
				}

				if (power < 0)
					throw new OverflowException(OverflowMessage);
			}

			scale += power;
			quotient = Scaled(quotient, power);
			if (!FitsIn(quotient, 0, MaxCoefficient))
				throw new OverflowException(OverflowMessage);
			var more = DivideDigits(Scaled(remainder, power), divisor, out var rest);
			remainder = rest;
			quotient = SumDigits(quotient, more);
			if (!FitsIn(quotient, 0, MaxCoefficient))
			{
				quotient = OverflowUnscale(quotient, scale, Length(remainder) != 0);
				scale--;
				break;
			}
		}

		var from = 0;
		if (unscale)
		{
			while (scale > 0 && DigitAt(quotient, from) == 0)
			{
				from++;
				scale--;
			}
		}

		return Make(quotient, from, scale, negative);
	}

	public static Decimal UnaryNegation(Decimal d) => new(d._part0, d._part1, d._part2, d._part3, d._scale, !d._negative);

	public static Decimal UnaryPlus(Decimal d) => d;

	public static Decimal Negate(Decimal d) => UnaryNegation(d);

	public static bool Equality(Decimal d1, Decimal d2) => Compare(d1, d2) == 0;

	public static bool Inequality(Decimal d1, Decimal d2) => Compare(d1, d2) != 0;

	public static bool LessThan(Decimal d1, Decimal d2) => Compare(d1, d2) < 0;

	public static bool LessThanOrEqual(Decimal d1, Decimal d2) => Compare(d1, d2) <= 0;

	public static bool GreaterThan(Decimal d1, Decimal d2) => Compare(d1, d2) > 0;

	public static bool GreaterThanOrEqual(Decimal d1, Decimal d2) => Compare(d1, d2) >= 0;

	public static Decimal Round(Decimal d) => RoundIn(d, 0, ToEven);

	public static Decimal Round(Decimal d, int decimals) => RoundIn(d, decimals, ToEven);

	/// <summary><c>decimal.Round</c> with the value of a <c>MidpointRounding</c>, which keeps the sign of a value that rounds to zero.</summary>
	public static Decimal RoundIn(Decimal d, int decimals, int mode)
	{
		if (decimals < 0 || decimals > MaxScale)
			throw new ArgumentOutOfRangeException(nameof(decimals), "Decimal can only round to between 0 and 28 digits of precision.");
		if (mode < ToEven || mode > ToPositiveInfinity)
			throw new ArgumentException("The value '" + mode + "' is not valid for this usage of the type MidpointRounding.");
		var drop = d._scale - decimals;
		if (drop <= 0)
			return d;
		var digits = Digits(d, 0);
		if (RoundsUp(digits, drop, mode, d._negative))
			digits = Incremented(digits, drop);
		return Make(digits, drop, decimals, d._negative);
	}

	public static Decimal Truncate(Decimal d) => RoundIn(d, 0, ToZero);

	public static Decimal Floor(Decimal d) => RoundIn(d, 0, ToNegativeInfinity);

	public static Decimal Ceiling(Decimal d) => RoundIn(d, 0, ToPositiveInfinity);

	public static long ToInt64(Decimal d)
	{
		var digits = Digits(d, 0);
		if (!FitsIn(digits, d._scale, d._negative ? MinInt64 : MaxInt64))
			throw new OverflowException("Value was either too large or too small for an Int64.");
		long value = 0;
		for (var i = digits.Length - 1; i >= d._scale; i--)
			value = value * 10 - digits[i];
		return d._negative ? value : -value;
	}

	public static int ToInt32(Decimal d)
	{
		var digits = Digits(d, 0);
		if (!FitsIn(digits, d._scale, d._negative ? MinInt32 : MaxInt32))
			throw new OverflowException("Value was either too large or too small for an Int32.");
		var value = 0;
		for (var i = digits.Length - 1; i >= d._scale; i--)
			value = value * 10 - digits[i];
		return d._negative ? value : -value;
	}

	/// <summary><c>ToString()</c> of the invariant culture: every digit of the coefficient, its places after a point, and a sign of a negative value that is not zero.</summary>
	public string ToUtf16String()
	{
		var digits = Digits(this, 0);
		var length = Length(digits);
		var count = length > _scale ? length : _scale + 1;
		var text = new StringBuilder();
		if (_negative && length > 0)
			text.Append('-');
		for (var i = count - 1; i >= 0; i--)
		{
			text.Append((char)('0' + DigitAt(digits, i)));
			if (i == _scale && i > 0)
				text.Append('.');
		}

		return text.ToString();
	}

	/// <summary>
	/// <c>ToString</c> of the invariant culture with the format <c>0</c>, or <c>0.</c> then <paramref name="least"/> zeros
	/// and the rest of <paramref name="most"/> places as <c>#</c>: the value rounded half away from zero to the most
	/// places, with the places past the least that end in zeros left out. A value that rounds to zero has no sign.
	/// </summary>
	public string ToStringPlaces(int least, int most)
	{
		var digits = Digits(this, 0);
		var scale = _scale;
		var from = 0;
		if (scale > most)
		{
			from = scale - most;
			if (digits[from - 1] >= 5)
				digits = Incremented(digits, from);
			scale = most;
		}

		var places = scale > least ? scale : least;
		while (places > least && Place(digits, from, scale, places) == 0)
			places--;
		var length = Length(digits);
		var text = new StringBuilder();
		if (_negative && length > from)
			text.Append('-');
		var units = from + scale;
		for (var i = length - 1 > units ? length - 1 : units; i >= units; i--)
			text.Append((char)('0' + DigitAt(digits, i)));
		if (places > 0)
			text.Append('.');
		for (var place = 1; place <= places; place++)
			text.Append((char)('0' + Place(digits, from, scale, place)));
		return text.ToString();
	}

	public static Decimal Parse(string s, int styles)
	{
		if (s is null)
			throw new ArgumentNullException(nameof(s));
		return Parse(s.AsSpan(), styles);
	}

	public static Decimal Parse(ReadOnlySpan<char> s, int styles)
	{
		var parsed = new Decimal[1];
		var outcome = Scan(s, styles, parsed);
		if (outcome == 1)
			throw new FormatException("The input string '" + s.ToString() + "' was not in a correct format.");
		if (outcome == 2)
			throw new OverflowException(OverflowMessage);
		return parsed[0];
	}

	public static bool TryParse(string? s, int styles, out Decimal result)
	{
		if (s is null)
		{
			result = Zero;
			return false;
		}

		return TryParse(s.AsSpan(), styles, out result);
	}

	public static bool TryParse(ReadOnlySpan<char> s, int styles, out Decimal result)
	{
		var parsed = new Decimal[1];
		if (Scan(s, styles, parsed) != 0)
		{
			result = Zero;
			return false;
		}

		result = parsed[0];
		return true;
	}

	/// <summary><c>new decimal[count]</c>, whose elements are the zero, where an array of a readonly struct holds null.</summary>
	public static Decimal[] NewArray(int count)
	{
		var made = new Decimal[count];
		for (var i = 0; i < count; i++)
			made[i] = Zero;
		return made;
	}

	private static bool IsZero(Decimal d) => (d._part0 | d._part1 | d._part2 | d._part3) == 0;

	/// <summary>The digits of the coefficient, the lowest first, after <paramref name="shift"/> zeros, as the coefficient times 10^shift.</summary>
	private static int[] Digits(Decimal d, int shift)
	{
		var digits = new int[shift + Parts * PartDigits];
		int[] parts = [d._part0, d._part1, d._part2, d._part3];
		for (var p = 0; p < Parts; p++)
		{
			var part = parts[p];
			for (var i = 0; i < PartDigits; i++)
			{
				digits[shift + p * PartDigits + i] = part % 10;
				part /= 10;
			}
		}

		return digits;
	}

	/// <summary>The decimal of the digits from <paramref name="from"/> on, which fit, at the scale and of the sign.</summary>
	private static Decimal Make(int[] digits, int from, int scale, bool negative)
	{
		var parts = new int[Parts];
		for (var p = 0; p < Parts; p++)
		{
			var part = 0;
			for (var i = PartDigits - 1; i >= 0; i--)
				part = part * 10 + DigitAt(digits, from + p * PartDigits + i);
			parts[p] = part;
		}

		return new Decimal(parts[0], parts[1], parts[2], parts[3], scale, negative);
	}

	/// <summary>The digit at a place after the point of the digits from <paramref name="from"/> on at a scale, or 0 past the scale.</summary>
	private static int Place(int[] digits, int from, int scale, int place) => place <= scale ? DigitAt(digits, from + scale - place) : 0;

	private static int DigitAt(int[] digits, int at) => at >= 0 && at < digits.Length ? digits[at] : 0;

	/// <summary>The count of digits up to the highest that is not zero.</summary>
	private static int Length(int[] digits)
	{
		var length = digits.Length;
		while (length > 0 && digits[length - 1] == 0)
			length--;
		return length;
	}

	/// <summary>Whether the digits from <paramref name="from"/> on are a number up to the bound's digits.</summary>
	private static bool FitsIn(int[] digits, int from, string bound)
	{
		var count = Length(digits) - from;
		if (count != bound.Length)
			return count < bound.Length;
		for (var i = 0; i < count; i++)
		{
			var digit = digits[from + count - 1 - i];
			var limit = bound[i] - '0';
			if (digit != limit)
				return digit < limit;
		}

		return true;
	}

	private static int CompareDigits(int[] a, int[] b)
	{
		var length = a.Length > b.Length ? a.Length : b.Length;
		for (var i = length - 1; i >= 0; i--)
		{
			var x = DigitAt(a, i);
			var y = DigitAt(b, i);
			if (x != y)
				return x < y ? -1 : 1;
		}

		return 0;
	}

	/// <summary>The digits times 10^count.</summary>
	private static int[] Scaled(int[] digits, int count)
	{
		var scaled = new int[digits.Length + count];
		for (var i = 0; i < digits.Length; i++)
			scaled[i + count] = digits[i];
		return scaled;
	}

	private static int[] SumDigits(int[] a, int[] b)
	{
		var length = a.Length > b.Length ? a.Length : b.Length;
		var sum = new int[length + 1];
		var carry = 0;
		for (var i = 0; i < length; i++)
		{
			var next = DigitAt(a, i) + DigitAt(b, i) + carry;
			sum[i] = next % 10;
			carry = next / 10;
		}

		sum[length] = carry;
		return sum;
	}

	/// <summary>a - b of a that is not less than b.</summary>
	private static int[] DifferenceDigits(int[] a, int[] b)
	{
		var difference = new int[a.Length];
		var borrow = 0;
		for (var i = 0; i < a.Length; i++)
		{
			var next = a[i] - DigitAt(b, i) - borrow;
			borrow = next < 0 ? 1 : 0;
			difference[i] = next + borrow * 10;
		}

		return difference;
	}

	/// <summary>The digits plus one at the place <paramref name="at"/>, with room for a carry past the highest.</summary>
	private static int[] Incremented(int[] digits, int at)
	{
		var made = new int[(digits.Length > at ? digits.Length : at) + 1];
		for (var i = 0; i < digits.Length; i++)
			made[i] = digits[i];
		var place = at;
		while (made[place] == 9)
		{
			made[place] = 0;
			place++;
		}

		made[place]++;
		return made;
	}

	/// <summary>The quotient and the remainder of long division.</summary>
	private static int[] DivideDigits(int[] dividend, int[] divisor, out int[] remainder)
	{
		var quotient = new int[dividend.Length];
		var rest = new int[Length(divisor) + 1];
		for (var i = Length(dividend) - 1; i >= 0; i--)
		{
			for (var j = rest.Length - 1; j > 0; j--)
				rest[j] = rest[j - 1];
			rest[0] = dividend[i];
			var digit = 0;
			while (CompareDigits(rest, divisor) >= 0)
			{
				rest = DifferenceDigits(rest, divisor);
				digit++;
			}

			quotient[i] = digit;
		}

		remainder = rest;
		return quotient;
	}

	/// <summary>
	/// Whether dropping the lowest <paramref name="drop"/> digits rounds the rest up in the mode: by the first digit
	/// dropped, whether any other dropped digit is not zero, and whether the rest is odd.
	/// </summary>
	private static bool RoundsUp(int[] digits, int drop, int mode, bool negative)
	{
		var first = DigitAt(digits, drop - 1);
		var sticky = false;
		for (var i = 0; i < drop - 1; i++)
		{
			if (DigitAt(digits, i) != 0)
				sticky = true;
		}

		var inexact = first != 0 || sticky;
		return mode switch
		{
			ToEven => first > 5 || (first == 5 && (sticky || DigitAt(digits, drop) % 2 == 1)),
			AwayFromZero => first >= 5,
			ToNegativeInfinity => negative && inexact,
			ToPositiveInfinity => !negative && inexact,
			_ => false,
		};
	}

	/// <summary>
	/// The decimal of a coefficient at a scale, as .NET's <c>ScaleResult</c> fits it: the fewest places dropped that bring
	/// the scale to 28 or less and the coefficient into 96 bits, rounded to even. A rounding that carries past 96 bits
	/// drops one more place. A coefficient that does not fit at scale 0 overflows.
	/// </summary>
	private static Decimal Rounded(int[] digits, int scale, bool negative)
	{
		var drop = scale > MaxScale ? scale - MaxScale : 0;
		while (!FitsIn(digits, drop, MaxCoefficient))
			drop++;
		if (drop > scale)
			throw new OverflowException(OverflowMessage);
		if (drop == 0)
			return Make(digits, 0, scale, negative);
		if (RoundsUp(digits, drop, ToEven, negative))
		{
			digits = Incremented(digits, drop);
			if (!FitsIn(digits, drop, MaxCoefficient))
			{
				if (drop == scale)
					throw new OverflowException(OverflowMessage);
				var first = digits[drop];
				drop++;
				if (first > 5 || (first == 5 && DigitAt(digits, drop) % 2 == 1))
					digits = Incremented(digits, drop);
			}
		}

		return Make(digits, drop, scale - drop, negative);
	}

	/// <summary>
	/// The sum or the difference of two decimals at the larger scale, as .NET's <c>DecAddSub</c> gives it. Values that
	/// cancel give a zero of the sign of the one of the smaller scale, or of the first at one scale, and a zero of the
	/// smaller scale gives the other value as it is.
	/// </summary>
	private static Decimal Sum(Decimal d1, Decimal d2, bool subtract)
	{
		var negative2 = d2._negative != subtract;
		if (d1._scale != d2._scale)
		{
			var firstSmaller = d1._scale < d2._scale;
			if (IsZero(firstSmaller ? d1 : d2))
				return firstSmaller ? new Decimal(d2._part0, d2._part1, d2._part2, d2._part3, d2._scale, negative2) : d1;
		}

		var scale = d1._scale > d2._scale ? d1._scale : d2._scale;
		var first = Digits(d1, scale - d1._scale);
		var second = Digits(d2, scale - d2._scale);
		if (d1._negative == negative2)
			return Rounded(SumDigits(first, second), scale, d1._negative);
		var order = CompareDigits(first, second);
		if (order > 0 || (order == 0 && d1._scale <= d2._scale))
			return Rounded(DifferenceDigits(first, second), scale, d1._negative);
		return Rounded(DifferenceDigits(second, first), scale, negative2);
	}

	/// <summary>
	/// The most places up to nine, and up to scale 28, by which the quotient may be scaled and still fit in 96 bits, as
	/// .NET's <c>SearchScale</c> gives it: nine whenever nine fit below scale 20, and otherwise -1 when the most that fit
	/// leave the scale below 0.
	/// </summary>
	private static int SearchScale(int[] quotient, int scale)
	{
		if (scale <= MaxScale - 9 && FitsIn(Scaled(quotient, 9), 0, MaxCoefficient))
			return 9;
		var power = MaxScale - scale < 9 ? MaxScale - scale : 8;
		while (power > 0 && !FitsIn(Scaled(quotient, power), 0, MaxCoefficient))
			power--;
		return power + scale < 0 ? -1 : power;
	}

	/// <summary>
	/// A quotient past 96 bits divided by 10 and rounded to even, as .NET's <c>OverflowUnscale</c> does, which leaves its
	/// scale one less.
	/// </summary>
	private static int[] OverflowUnscale(int[] quotient, int scale, bool sticky)
	{
		if (scale == 0)
			throw new OverflowException(OverflowMessage);
		var first = quotient[0];
		var rest = new int[quotient.Length - 1];
		for (var i = 0; i < rest.Length; i++)
			rest[i] = quotient[i + 1];
		if (first > 5 || (first == 5 && (sticky || rest[0] % 2 == 1)))
			rest = Incremented(rest, 0);
		return rest;
	}

	private static bool IsWhite(char c) => c == ' ' || (c >= '\t' && c <= '\r');

	/// <summary>
	/// Reads a text as .NET's <c>TryParseNumber</c> and <c>NumberToDecimal</c> read it with the invariant culture: white
	/// space before a sign where the style allows it, one sign, the digits with one point, white space after
	/// them, and only <c>'\0'</c> past that. Gives 0 and the value, 1 for a malformed text and 2 for an overflow.
	/// </summary>
	private static int Scan(ReadOnlySpan<char> s, int styles, Decimal[] parsed)
	{
		var at = 0;
		var end = s.Length;
		var signed = false;
		var negative = false;
		while (at < end)
		{
			var c = s[at];
			if (IsWhite(c) && (styles & LeadingWhite) != 0 && !signed)
			{
				at++;
			}
			else if ((styles & LeadingSign) != 0 && !signed && (c == '+' || c == '-'))
			{
				signed = true;
				negative = c == '-';
				at++;
			}
			else
			{
				break;
			}
		}

		var digits = new StringBuilder();
		var count = 0;
		var exponent = 0;
		var anyDigit = false;
		var point = false;
		while (at < end)
		{
			var c = s[at];
			if (c >= '0' && c <= '9')
			{
				anyDigit = true;
				if (c != '0' || count > 0)
				{
					digits.Append(c);
					count++;
					if (!point)
						exponent++;
				}
				else if (point)
				{
					exponent--;
				}
			}
			else if ((styles & DecimalPoint) != 0 && !point && c == '.')
			{
				point = true;
			}
			else
			{
				break;
			}

			at++;
		}

		if (!anyDigit)
			return 1;
		if ((styles & TrailingWhite) != 0)
		{
			while (at < end && IsWhite(s[at]))
				at++;
		}

		while (at < end && s[at] == '\0')
			at++;
		if (at < end)
			return 1;
		return ToDecimal(digits.ToString(), exponent, negative, parsed);
	}

	/// <summary>
	/// The decimal of the significant digits of a text, where <paramref name="exponent"/> of them are before the point, as
	/// .NET's <c>NumberToDecimal</c> makes it: each digit while it fits in 96 bits and up to 28 places, and the first one
	/// left rounds to even by the digits after it.
	/// </summary>
	private static int ToDecimal(string digits, int exponent, bool negative, Decimal[] parsed)
	{
		if (digits.Length == 0)
		{
			var places = -exponent < 0 ? 0 : -exponent > MaxScale ? MaxScale : -exponent;
			parsed[0] = new Decimal(0, 0, 0, 0, places, negative);
			return 0;
		}

		var e = exponent;
		var value = new int[MaxCoefficient.Length + 1];
		var at = 0;
		while (e > 0 || (at < digits.Length && e > -MaxScale))
		{
			var next = at < digits.Length ? digits[at] - '0' : 0;
			var appended = Scaled(value, 1);
			appended[0] = next;
			if (!FitsIn(appended, 0, MaxCoefficient))
				break;
			value = appended;
			if (at < digits.Length)
				at++;
			e--;
		}

		var c = at < digits.Length ? digits[at] - '0' : 0;
		if (c >= 5)
		{
			var tie = c == 5 && value[0] % 2 == 0;
			for (var i = at + 1; tie && i < digits.Length; i++)
			{
				if (digits[i] != '0')
					tie = false;
			}

			if (!tie)
			{
				value = Incremented(value, 0);
				if (!FitsIn(value, 0, MaxCoefficient))
				{
					value = [4, 3, 0, 5, 9, 3, 4, 5, 3, 9, 5, 7, 3, 3, 4, 6, 2, 4, 1, 5, 2, 6, 1, 8, 2, 2, 9, 7];
					e++;
				}
			}
		}

		if (e > 0)
			return 2;
		parsed[0] = e <= -(MaxScale + 1) ? new Decimal(0, 0, 0, 0, MaxScale, negative) : Make(value, 0, -e, negative);
		return 0;
	}
}
