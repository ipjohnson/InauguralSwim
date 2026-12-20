using System.Text;

namespace InauguralSwim.Features;

/// <summary>
/// The text of a double with the format <c>F</c> or <c>G</c> and a count of digits, or <c>0</c> and <c>#</c> after the
/// point, as .NET writes it with the invariant culture. .NET rounds the exact value of the double to the digits the format
/// keeps, halfway to the even digit. A format of <c>0</c> and <c>#</c> rounds it so to 15 significant digits, and then
/// rounds those digits halfway up to the places it keeps. The feature reads the exact decimal digits of the double, which
/// no target's own text gives, and rounds them as .NET does. A negative value keeps its sign when it rounds to zero, as
/// <c>-0.00</c>, and so does -0.
/// </summary>
internal static class DoubleFormat
{
	/// <summary><c>value.ToString("F" + decimals)</c>: the digits to <paramref name="decimals"/> places after the point.</summary>
	public static string Fixed(double value, int decimals)
	{
		if (!double.IsFinite(value))
			return Special(value);
		var digits = ExactDigits(value, out var point);
		digits = Round(digits, point + decimals, true, ref point);
		var text = new StringBuilder();
		if (IsNegative(value))
			text.Append('-');
		AppendInteger(text, digits, point);
		if (decimals > 0)
		{
			text.Append('.');
			for (var i = 0; i < decimals; i++)
				text.Append(DigitAt(digits, point + i));
		}

		return text.ToString();
	}

	/// <summary><c>value.ToString("0.###")</c> of <paramref name="places"/> <c>#</c>, or <c>"0"</c> of none: the digits to those places, without zeros at the end.</summary>
	public static string Places(double value, int places)
	{
		if (!double.IsFinite(value))
			return Special(value);
		var digits = ExactDigits(value, out var point);
		digits = Round(digits, 15, true, ref point);
		digits = Round(digits, point + places, false, ref point);
		var text = new StringBuilder();
		if (IsNegative(value))
			text.Append('-');
		AppendInteger(text, digits, point);
		if (digits.Length > point)
		{
			text.Append('.');
			for (var i = point; i < digits.Length; i++)
				text.Append(DigitAt(digits, i));
		}

		return text.ToString();
	}

	/// <summary>
	/// <c>value.ToString("G" + precision)</c> of a precision of 1 or more: the significant digits without zeros at the end,
	/// with an exponent of at least two digits when the first digit is before the precision's place or past 4 zeros after
	/// the point.
	/// </summary>
	public static string General(double value, int precision)
	{
		if (!double.IsFinite(value))
			return Special(value);
		var digits = ExactDigits(value, out var point);
		digits = Round(digits, precision, true, ref point);
		var text = new StringBuilder();
		if (IsNegative(value))
			text.Append('-');
		if (digits.Length == 0)
			return text.Append('0').ToString();
		var exponent = point - 1;
		if (exponent > -5 && exponent < precision)
		{
			AppendInteger(text, digits, point);
			if (digits.Length > point)
			{
				text.Append('.');
				for (var i = point; i < digits.Length; i++)
					text.Append(DigitAt(digits, i));
			}

			return text.ToString();
		}

		text.Append(digits[0]);
		if (digits.Length > 1)
			text.Append('.').Append(digits.Substring(1));
		text.Append('E').Append(exponent < 0 ? '-' : '+');
		var magnitude = exponent < 0 ? -exponent : exponent;
		if (magnitude < 10)
			text.Append('0');
		return text.Append(magnitude).ToString();
	}

	private static string Special(double value) => double.IsNaN(value) ? "NaN" : value > 0.0 ? "Infinity" : "-Infinity";

	private static bool IsNegative(double value) => value < 0.0 || (value == 0.0 && 1.0 / value < 0.0);

	private static char DigitAt(string digits, int index) => index >= 0 && index < digits.Length ? digits[index] : '0';

	private static void AppendInteger(StringBuilder text, string digits, int point)
	{
		if (point <= 0)
		{
			text.Append('0');
			return;
		}

		for (var i = 0; i < point; i++)
			text.Append(DigitAt(digits, i));
	}

	/// <summary>
	/// The decimal digits of the magnitude of a finite double, exactly, without zeros at either end, and the power of ten
	/// before them, so that the magnitude is 0.digits times 10 to <paramref name="point"/>. Zero has no digits. The double
	/// is an integer below 2^53 times a power of two, which doubling and halving find exactly, and its digits are those of
	/// the integer times that power of two, or times the power of five of a negative power over the power of ten, in limbs
	/// of four digits.
	/// </summary>
	private static string ExactDigits(double value, out int point)
	{
		var mantissa = value < 0.0 ? -value : value;
		point = 0;
		if (mantissa == 0.0)
			return "";
		var exponent = 0;
		while (mantissa != Math.Floor(mantissa))
		{
			mantissa *= 2.0;
			exponent--;
		}

		while (mantissa >= 9007199254740992.0)
		{
			mantissa /= 2.0;
			exponent++;
		}

		var limbs = new int[200];
		var count = 0;
		while (mantissa > 0.0)
		{
			var low = mantissa % 10000.0;
			limbs[count] = (int)low;
			count++;
			mantissa = (mantissa - low) / 10000.0;
		}

		while (exponent > 0)
		{
			var step = exponent < 13 ? exponent : 13;
			count = Multiply(limbs, count, 1 << step);
			exponent -= step;
		}

		var fraction = -exponent;
		while (exponent < 0)
		{
			var step = -exponent < 6 ? -exponent : 6;
			var factor = 1;
			for (var i = 0; i < step; i++)
				factor *= 5;
			count = Multiply(limbs, count, factor);
			exponent += step;
		}

		var text = new StringBuilder();
		text.Append(limbs[count - 1]);
		for (var i = count - 2; i >= 0; i--)
		{
			var limb = limbs[i];
			text.Append((char)('0' + (limb / 1000))).Append((char)('0' + (limb / 100 % 10))).Append((char)('0' + (limb / 10 % 10))).Append((char)('0' + (limb % 10)));
		}

		var all = text.ToString();
		point = all.Length - fraction;
		var end = all.Length;
		while (all[end - 1] == '0')
			end--;
		return all.Substring(0, end);
	}

	/// <summary>Multiplies the limbs of four digits, least first, by a factor of at most 15625, and gives their new count.</summary>
	private static int Multiply(int[] limbs, int count, int factor)
	{
		var carry = 0;
		for (var i = 0; i < count; i++)
		{
			var product = (limbs[i] * factor) + carry;
			limbs[i] = product % 10000;
			carry = product / 10000;
		}

		while (carry > 0)
		{
			limbs[count] = carry % 10000;
			carry /= 10000;
			count++;
		}

		return count;
	}

	/// <summary>
	/// The digits rounded to the first <paramref name="keep"/> of them, without zeros at the end: halfway to the even digit
	/// when <paramref name="even"/>, as .NET rounds the exact value, and halfway up otherwise, as .NET rounds digits it
	/// holds. The point moves up one when the digits carry past the first, and is 0 when none are left.
	/// </summary>
	private static string Round(string digits, int keep, bool even, ref int point)
	{
		if (keep >= digits.Length)
			return digits;
		if (keep < 0)
		{
			point = 0;
			return "";
		}

		var next = digits[keep];
		var up = next > '5' || (next == '5' && (!even || keep + 1 < digits.Length || (keep > 0 && (digits[keep - 1] - '0') % 2 == 1)));
		var chars = new char[keep];
		for (var i = 0; i < keep; i++)
			chars[i] = digits[i];
		var at = keep - 1;
		if (up)
		{
			while (at >= 0 && chars[at] == '9')
				at--;
			if (at < 0)
			{
				point++;
				return "1";
			}

			chars[at] = (char)(chars[at] + 1);
		}
		else
		{
			while (at >= 0 && chars[at] == '0')
				at--;
		}

		if (at < 0)
			point = 0;
		return new string(chars, 0, at + 1);
	}
}
