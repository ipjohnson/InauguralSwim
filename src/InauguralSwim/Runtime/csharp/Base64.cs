namespace InauguralSwim.Features;

/// <summary>
/// <c>Convert.FromBase64String</c>: the bytes of a text of the base64 alphabet, in groups of four chars, of which the
/// last may end with one or two <c>'='</c>. Space, tab, carriage return and line feed are skipped anywhere. Any other
/// char, a count of chars that is not a multiple of four and a <c>'='</c> before the end throw
/// <c>FormatException</c>, and null throws <c>ArgumentNullException</c>.
/// </summary>
internal static class Base64
{
	public static byte[] FromBase64String(string s)
	{
		if (s is null)
			throw new ArgumentNullException(nameof(s));
		var chars = new char[s.Length];
		var count = 0;
		foreach (var c in s)
		{
			if (c != ' ' && c != '\t' && c != '\r' && c != '\n')
				chars[count++] = c;
		}

		if (count % 4 != 0)
			throw new FormatException("The input is not a valid Base-64 string as it contains a non-base 64 character, more than two padding characters, or an illegal character among the padding characters.");
		var padding = 0;
		if (count > 0 && chars[count - 1] == '=')
			padding = chars[count - 2] == '=' ? 2 : 1;
		var bytes = new byte[count / 4 * 3 - padding];
		var at = 0;
		for (var i = 0; i < count; i += 4)
		{
			var last = i + 4 == count;
			var a = Sextet(chars[i]);
			var b = Sextet(chars[i + 1]);
			var c = last && padding == 2 ? 0 : Sextet(chars[i + 2]);
			var d = last && padding >= 1 ? 0 : Sextet(chars[i + 3]);
			bytes[at++] = (byte)((a << 2) | (b >> 4));
			if (!last || padding < 2)
				bytes[at++] = (byte)(((b << 4) | (c >> 2)) & 0xFF);
			if (!last || padding < 1)
				bytes[at++] = (byte)(((c << 6) | d) & 0xFF);
		}

		return bytes;
	}

	/// <summary>The six bits of a char of the base64 alphabet. Any other char, <c>'='</c> included, throws.</summary>
	private static int Sextet(char c)
	{
		if (c >= 'A' && c <= 'Z')
			return c - 'A';
		if (c >= 'a' && c <= 'z')
			return c - 'a' + 26;
		if (c >= '0' && c <= '9')
			return c - '0' + 52;
		if (c == '+')
			return 62;
		if (c == '/')
			return 63;
		throw new FormatException("The input is not a valid Base-64 string as it contains a non-base 64 character, more than two padding characters, or an illegal character among the padding characters.");
	}
}
