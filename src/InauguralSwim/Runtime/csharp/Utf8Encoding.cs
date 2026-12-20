namespace InauguralSwim.Features;

/// <summary>
/// <c>System.Text.Encoding.UTF8</c> and <c>System.Text.UTF8Encoding</c> as .NET has them. The encoder writes a lone
/// surrogate as U+FFFD, and the decoder writes U+FFFD for each maximal part of an invalid sequence, as the Unicode
/// Standard recommends and .NET does. An encoding made to throw on invalid bytes throws EncoderFallbackException for a lone
/// surrogate and DecoderFallbackException for an invalid sequence instead. <c>Encoding.ASCII</c> is an encoding of this
/// class too, which writes each char past U+007F as the byte of '?' and reads each byte past 0x7F as '?'. Each result is
/// .NET's.
/// </summary>
internal sealed class Utf8Encoding
{
	private const char Replacement = '�';

	private readonly bool _emitsIdentifier;
	private readonly bool _throwsOnInvalid;
	private readonly bool _ascii;

	public Utf8Encoding()
		: this(false, false)
	{
	}

	public Utf8Encoding(bool encoderShouldEmitUTF8Identifier)
		: this(encoderShouldEmitUTF8Identifier, false)
	{
	}

	public Utf8Encoding(bool encoderShouldEmitUTF8Identifier, bool throwOnInvalidBytes)
		: this(encoderShouldEmitUTF8Identifier, throwOnInvalidBytes, false)
	{
	}

	private Utf8Encoding(bool encoderShouldEmitUTF8Identifier, bool throwOnInvalidBytes, bool ascii)
	{
		_emitsIdentifier = encoderShouldEmitUTF8Identifier;
		_throwsOnInvalid = throwOnInvalidBytes;
		_ascii = ascii;
	}

	/// <summary><c>Encoding.UTF8</c>, which writes the byte order mark as its preamble and replaces what is invalid.</summary>
	public static Utf8Encoding UTF8 => new(true, false);

	/// <summary><c>Encoding.ASCII</c>, which has no preamble and replaces what is not ASCII with '?'.</summary>
	public static Utf8Encoding ASCII => new(false, false, true);

	/// <summary>The byte order mark, or no bytes for an encoding made without it.</summary>
	public byte[] GetPreamble() => _emitsIdentifier ? new byte[] { 0xEF, 0xBB, 0xBF } : new byte[0];

	public int GetMaxByteCount(int charCount)
	{
		if (charCount < 0)
			throw new ArgumentOutOfRangeException(nameof(charCount));
		var count = ((long)charCount + 1) * (_ascii ? 1 : 3);
		if (count > int.MaxValue)
			throw new ArgumentOutOfRangeException(nameof(charCount));
		return (int)count;
	}

	public int GetMaxCharCount(int byteCount)
	{
		if (byteCount < 0 || (byteCount == int.MaxValue && !_ascii))
			throw new ArgumentOutOfRangeException(nameof(byteCount));
		return _ascii ? byteCount : byteCount + 1;
	}

	public int GetByteCount(string s) => ByteCount(s, int.MaxValue);

	public int GetByteCount(ReadOnlySpan<char> chars) => ByteCount(chars, int.MaxValue);

	public byte[] GetBytes(string s)
	{
		var bytes = new byte[ByteCount(s, int.MaxValue)];
		Encode(s, bytes);
		return bytes;
	}

	/// <summary>The chars' bytes at the start of the destination, which throws, and writes nothing, when it is shorter.</summary>
	public int GetBytes(ReadOnlySpan<char> chars, Span<byte> bytes)
	{
		ByteCount(chars, bytes.Length);
		return Encode(chars, bytes);
	}

	public string GetString(byte[] bytes) => Decode(bytes);

	public string GetString(ReadOnlySpan<byte> bytes) => Decode(bytes);

	/// <summary>
	/// <c>GetString(bytes, index, count)</c>, the text of a run of the bytes, which throws when the run is not in the array.
	/// A span is an array, an offset and a count in the output, so this overload has a name of its own.
	/// </summary>
	public string GetStringOfRun(byte[] bytes, int index, int count)
	{
		if (index < 0 || count < 0)
			throw new ArgumentOutOfRangeException(index < 0 ? nameof(index) : nameof(count));
		if (index > bytes.Length - count)
			throw new ArgumentOutOfRangeException(nameof(bytes));
		return Decode(bytes.AsSpan(index, count));
	}

	/// <summary>
	/// The count of the chars' bytes, which throws ArgumentException at the first char past the room, or a lone surrogate's
	/// exception first where the encoding throws, in the order .NET meets them.
	/// </summary>
	private int ByteCount(ReadOnlySpan<char> chars, int room)
	{
		if (_ascii)
		{
			if (chars.Length > room)
				throw new ArgumentException("The output byte buffer is too small to contain the encoded data.");
			return chars.Length;
		}

		var count = 0;
		var i = 0;
		while (i < chars.Length)
		{
			var c = chars[i];
			if (c <= 0x7F)
				count += 1;
			else if (c <= 0x7FF)
				count += 2;
			else if (IsHighSurrogate(c) && i + 1 < chars.Length && IsLowSurrogate(chars[i + 1]))
			{
				count += 4;
				i++;
			}
			else
			{
				if (IsSurrogate(c))
					RefuseSurrogate();
				count += 3;
			}

			if (count > room)
				throw new ArgumentException("The output byte buffer is too small to contain the encoded data.");
			i++;
		}

		return count;
	}

	private int Encode(ReadOnlySpan<char> chars, Span<byte> bytes)
	{
		if (_ascii)
		{
			for (var k = 0; k < chars.Length; k++)
				bytes[k] = chars[k] <= 0x7F ? (byte)chars[k] : (byte)'?';
			return chars.Length;
		}

		var at = 0;
		var i = 0;
		while (i < chars.Length)
		{
			int c = chars[i];
			if (IsHighSurrogate(chars[i]) && i + 1 < chars.Length && IsLowSurrogate(chars[i + 1]))
			{
				c = 0x10000 + ((c - 0xD800) << 10) + (chars[i + 1] - 0xDC00);
				i++;
			}
			else if (IsSurrogate(chars[i]))
			{
				RefuseSurrogate();
				c = Replacement;
			}

			if (c <= 0x7F)
				bytes[at++] = (byte)c;
			else if (c <= 0x7FF)
			{
				bytes[at++] = (byte)(0xC0 | (c >> 6));
				bytes[at++] = (byte)(0x80 | (c & 0x3F));
			}
			else if (c <= 0xFFFF)
			{
				bytes[at++] = (byte)(0xE0 | (c >> 12));
				bytes[at++] = (byte)(0x80 | ((c >> 6) & 0x3F));
				bytes[at++] = (byte)(0x80 | (c & 0x3F));
			}
			else
			{
				bytes[at++] = (byte)(0xF0 | (c >> 18));
				bytes[at++] = (byte)(0x80 | ((c >> 12) & 0x3F));
				bytes[at++] = (byte)(0x80 | ((c >> 6) & 0x3F));
				bytes[at++] = (byte)(0x80 | (c & 0x3F));
			}

			i++;
		}

		return at;
	}

	/// <summary>
	/// The text of the bytes. A sequence that is not UTF-8 is replaced by one U+FFFD for its maximal part: the longest run
	/// from its lead byte that starts a valid sequence, or the one byte when there is none.
	/// </summary>
	private string Decode(ReadOnlySpan<byte> bytes)
	{
		var chars = new char[bytes.Length];
		if (_ascii)
		{
			for (var k = 0; k < bytes.Length; k++)
				chars[k] = bytes[k] <= 0x7F ? (char)bytes[k] : '?';
			return new string(chars);
		}

		var written = 0;
		var i = 0;
		while (i < bytes.Length)
		{
			int lead = bytes[i];
			if (lead <= 0x7F)
			{
				chars[written++] = (char)lead;
				i++;
				continue;
			}

			// The count of continuation bytes the lead byte asks for, and the range of the first of them, which excludes
			// overlong forms, surrogates and code points past U+10FFFF.
			var needed = 0;
			var low = 0x80;
			var high = 0xBF;
			var value = 0;
			if (lead >= 0xC2 && lead <= 0xDF)
			{
				needed = 1;
				value = lead & 0x1F;
			}
			else if (lead >= 0xE0 && lead <= 0xEF)
			{
				needed = 2;
				value = lead & 0x0F;
				if (lead == 0xE0)
					low = 0xA0;
				else if (lead == 0xED)
					high = 0x9F;
			}
			else if (lead >= 0xF0 && lead <= 0xF4)
			{
				needed = 3;
				value = lead & 0x07;
				if (lead == 0xF0)
					low = 0x90;
				else if (lead == 0xF4)
					high = 0x8F;
			}

			var next = i + 1;
			var valid = needed > 0;
			for (var k = 0; k < needed; k++)
			{
				if (next >= bytes.Length || bytes[next] < low || bytes[next] > high)
				{
					valid = false;
					break;
				}

				value = (value << 6) | (bytes[next] & 0x3F);
				low = 0x80;
				high = 0xBF;
				next++;
			}

			if (!valid)
			{
				if (_throwsOnInvalid)
					throw new System.Text.DecoderFallbackException("Unable to translate bytes from specified code page to Unicode.");
				chars[written++] = Replacement;
			}
			else if (value <= 0xFFFF)
				chars[written++] = (char)value;
			else
			{
				chars[written++] = (char)(0xD800 + ((value - 0x10000) >> 10));
				chars[written++] = (char)(0xDC00 + ((value - 0x10000) & 0x3FF));
			}

			i = next;
		}

		return new string(chars, 0, written);
	}

	private void RefuseSurrogate()
	{
		if (_throwsOnInvalid)
			throw new System.Text.EncoderFallbackException("Unable to translate a Unicode character to specified code page.");
	}

	private static bool IsHighSurrogate(char c) => c >= 0xD800 && c <= 0xDBFF;

	private static bool IsLowSurrogate(char c) => c >= 0xDC00 && c <= 0xDFFF;

	private static bool IsSurrogate(char c) => c >= 0xD800 && c <= 0xDFFF;
}
