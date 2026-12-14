namespace Quickstart;

/// <summary>The Luhn checksum of card and account numbers.</summary>
public static class Luhn
{
	/// <summary>Whether the number ends with its check digit. A character that is not a digit makes it invalid.</summary>
	public static bool IsValid(ReadOnlySpan<char> number)
	{
		var sum = Sum(number, false);
		return number.Length > 1 && sum >= 0 && sum % 10 == 0;
	}

	/// <summary>The digit that makes the payload valid when it is appended, or -1 when the payload holds a character that is not a digit.</summary>
	public static int CheckDigit(ReadOnlySpan<char> payload)
	{
		var sum = Sum(payload, true);
		return sum < 0 ? -1 : (10 - sum % 10) % 10;
	}

	private static int Sum(ReadOnlySpan<char> digits, bool doubleLast)
	{
		var sum = 0;
		var twice = doubleLast;
		for (var i = digits.Length - 1; i >= 0; i--)
		{
			var c = digits[i];
			if (c < '0' || c > '9')
				return -1;
			var digit = c - '0';
			if (twice)
			{
				digit *= 2;
				if (digit > 9)
					digit -= 9;
			}
			sum += digit;
			twice = !twice;
		}
		return sum;
	}
}
