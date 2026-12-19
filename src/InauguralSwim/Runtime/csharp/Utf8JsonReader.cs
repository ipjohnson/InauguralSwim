using System.Globalization;
using System.Text.Json;

namespace InauguralSwim.Features;

/// <summary>
/// <c>System.Text.Json.Utf8JsonReader</c> over a whole input, as .NET reads one made over bytes with isFinalBlock true:
/// each Read gives the next token, or throws JsonException where .NET's throws for invalid JSON, a depth past MaxDepth, a
/// comment or a trailing comma that the options do not take. Read does not check the UTF-8 of a string. GetString does,
/// and throws InvalidOperationException for invalid UTF-8 or a lone surrogate, as .NET's does. A struct that is not
/// readonly, as .NET's is, so a copy reads on from where it was made. The stack of the open objects and arrays is a string,
/// which a copy shares without a change of one reaching the other. The text of each exception is .NET's without the line
/// and the byte position it ends with.
/// </summary>
internal struct Utf8JsonReader
{
	private const int DefaultMaxDepth = 64;
	private const string HexDigits = "0123456789ABCDEF";
	private const string InvalidUtf8 = "Cannot transcode invalid UTF-8 JSON text to UTF-16 string.";

	// What the reader takes next: the first value, a property name or '}', a value or ']', the value of a property, ',' or
	// the end of the open object or array, what follows a ',', nothing after the first value, and after a comment token
	// that follows a value in an object or an array, ',', the end, or what follows a ',', as .NET's reader takes.
	private const int ExpectRoot = 0;
	private const int ExpectObjectStart = 1;
	private const int ExpectArrayStart = 2;
	private const int ExpectPropertyValue = 3;
	private const int AfterValue = 4;
	private const int AfterComma = 5;
	private const int Done = 6;
	private const int AfterValueComment = 7;

	/// <summary>
	/// The input, which a caller reads to rebuild the span that ValueSpan returns, so its name has no underscore, which would
	/// make it private to its library in Dart.
	/// </summary>
	internal readonly byte[] Data;
	private readonly int _maxDepth;
	private readonly JsonCommentHandling _commentHandling;
	private readonly bool _allowTrailingCommas;
	private int _position;
	private int _state;
	private string _containers;
	private JsonTokenType _tokenType;
	private int _valueStart;
	private int _valueLength;
	private bool _escaped;

	/// <summary>A reader of no input, which the output makes for the zero, because Dart reads no array field that is not set.</summary>
	public Utf8JsonReader()
	{
		Data = [];
		_maxDepth = DefaultMaxDepth;
		_containers = "";
	}

	public Utf8JsonReader(ReadOnlySpan<byte> jsonData, JsonReaderOptions options = default)
	{
		Data = jsonData.ToArray();
		_maxDepth = options.MaxDepth == 0 ? DefaultMaxDepth : options.MaxDepth;
		_commentHandling = options.CommentHandling;
		_allowTrailingCommas = options.AllowTrailingCommas;
		_containers = "";
	}

	public JsonTokenType TokenType => _tokenType;

	/// <summary>The depth of the token, which is the number of objects and arrays open around it.</summary>
	public int CurrentDepth => _tokenType == JsonTokenType.StartObject || _tokenType == JsonTokenType.StartArray ? _containers.Length - 1 : _containers.Length;

	/// <summary>The bytes of the token, a string's and a property name's without their quotes and with their escapes.</summary>
	public ReadOnlySpan<byte> ValueSpan => Data.AsSpan(_valueStart, _valueLength);

	/// <summary>The index in Data of the token's first byte of ValueSpan, which the feature json_document reads.</summary>
	internal int ValueStart => _valueStart;

	/// <summary>The length of ValueSpan, which the feature json_document reads.</summary>
	internal int ValueLength => _valueLength;

	public bool Read()
	{
		while (true)
		{
			while (_position < Data.Length && IsWhiteSpace(Data[_position]))
				_position++;
			if (_position >= Data.Length)
			{
				if (_containers.Length > 0)
					throw new JsonException("Expected depth to be zero at the end of the JSON payload. There is an open JSON object or array that should be closed.");
				if (_tokenType == JsonTokenType.None)
					throw new JsonException("The input does not contain any JSON tokens. Expected the input to start with a valid JSON token, when isFinalBlock is true.");
				return false;
			}

			int next = Data[_position];
			if (next == '/' && _commentHandling != JsonCommentHandling.Disallow)
			{
				ReadComment();
				if (_commentHandling == JsonCommentHandling.Allow)
				{
					if (_state == AfterValue)
						_state = AfterValueComment;
					return true;
				}

				continue;
			}

			switch (_state)
			{
				case ExpectRoot:
				case ExpectPropertyValue:
					ReadValue(next);
					return true;
				case ExpectObjectStart:
					if (next == '}')
						Close(next);
					else
						ReadPropertyName(next);
					return true;
				case ExpectArrayStart:
					if (next == ']')
						Close(next);
					else
						ReadValue(next);
					return true;
				case AfterValue:
				case AfterValueComment:
					if (next == ',')
					{
						_position++;
						_state = AfterComma;
						continue;
					}

					if (next == '}' || next == ']')
					{
						Close(next);
						return true;
					}

					if (_state == AfterValue)
						throw new JsonException($"'{Shown(next)}' is invalid after a value. Expected either ',', '}}', or ']'.");
					if (_containers[_containers.Length - 1] == '{')
						ReadPropertyName(next);
					else
						ReadValue(next);
					return true;
				case AfterComma:
					var inObject = _containers[_containers.Length - 1] == '{';
					if ((inObject && next == '}') || (!inObject && next == ']'))
					{
						if (!_allowTrailingCommas)
							throw new JsonException($"The JSON {(inObject ? "object" : "array")} contains a trailing comma at the end which is not supported in this mode. Change the reader options.");
						Close(next);
					}
					else if (inObject)
						ReadPropertyName(next);
					else
						ReadValue(next);
					return true;
				default:
					throw new JsonException($"'{Shown(next)}' is invalid after a single JSON value. Expected end of data.");
			}
		}
	}

	/// <summary>Reads past the children of the object or array that the token starts, or of the value that a property name names.</summary>
	public void Skip()
	{
		if (_tokenType == JsonTokenType.PropertyName)
			Read();
		if (_tokenType == JsonTokenType.StartObject || _tokenType == JsonTokenType.StartArray)
		{
			var depth = CurrentDepth;
			do
				Read();
			while (depth < CurrentDepth);
		}
	}

	/// <summary>Skip, which always has the whole input, so it always skips.</summary>
	public bool TrySkip()
	{
		Skip();
		return true;
	}

	public string? GetString()
	{
		if (_tokenType == JsonTokenType.Null)
			return null;
		if (_tokenType != JsonTokenType.String && _tokenType != JsonTokenType.PropertyName)
			throw new InvalidOperationException($"Cannot get the value of a token type '{TokenName(_tokenType)}' as a string.");
		return Text(Data, _valueStart, _valueLength, true, true)!;
	}

	/// <summary>
	/// Whether the text of a string or a property name is the text given, which is empty for null. As .NET's, it is false
	/// without reading the value when the lengths of the bytes cannot match, and for a text with a lone surrogate. Otherwise
	/// a value with escapes is read, so an escape of a lone surrogate throws InvalidOperationException, and invalid UTF-8
	/// matches no text.
	/// </summary>
	public bool ValueTextEquals(string? text)
	{
		if (_tokenType != JsonTokenType.String && _tokenType != JsonTokenType.PropertyName)
			throw new InvalidOperationException($"Cannot compare the value of a token type '{TokenName(_tokenType)}' to text.");
		var other = text ?? "";
		if (_valueLength < other.Length || _valueLength / (_escaped ? 6 : 3) > other.Length)
			return false;
		var bytes = Utf8Length(other);
		if (bytes < 0 || (_escaped && (_valueLength < bytes || _valueLength / 6 > bytes)))
			return false;
		var value = Text(Data, _valueStart, _valueLength, false, true);
		return value != null && value == other;
	}

	public bool GetBoolean()
	{
		if (_tokenType == JsonTokenType.True)
			return true;
		if (_tokenType == JsonTokenType.False)
			return false;
		throw new InvalidOperationException($"Cannot get the value of a token type '{TokenName(_tokenType)}' as a boolean.");
	}

	public double GetDouble()
	{
		RequireNumber();
		return Number(Data, _valueStart, _valueLength);
	}

	/// <summary>The number as a double, which every number of JSON has, an infinity past a double's range, so it is always true.</summary>
	public bool TryGetDouble(out double value)
	{
		RequireNumber();
		value = Number(Data, _valueStart, _valueLength);
		return true;
	}

	public int GetInt32()
	{
		if (!TryGetInt32(out var value))
			throw new FormatException("Either the JSON value is not in a supported format, or is out of bounds for an Int32.");
		return value;
	}

	/// <summary>The number as an int when it is digits with an optional '-', no fraction or exponent, in an int's range.</summary>
	public bool TryGetInt32(out int value)
	{
		RequireNumber();
		value = 0;
		var i = _valueStart;
		var end = _valueStart + _valueLength;
		var negative = Data[i] == '-';
		if (negative)
			i++;
		var read = 0;
		for (; i < end; i++)
		{
			int c = Data[i];
			if (c < '0' || c > '9')
				return false;
			var digit = c - '0';
			if (read < -214748364 || (read == -214748364 && digit > 8))
				return false;
			read = read * 10 - digit;
		}

		if (!negative && read == int.MinValue)
			return false;
		value = negative ? read : -read;
		return true;
	}

	/// <summary>The type's name, as .NET's text of an exception gives it.</summary>
	internal static string TokenName(JsonTokenType type)
	{
		switch (type)
		{
			case JsonTokenType.StartObject:
				return "StartObject";
			case JsonTokenType.EndObject:
				return "EndObject";
			case JsonTokenType.StartArray:
				return "StartArray";
			case JsonTokenType.EndArray:
				return "EndArray";
			case JsonTokenType.PropertyName:
				return "PropertyName";
			case JsonTokenType.Comment:
				return "Comment";
			case JsonTokenType.String:
				return "String";
			case JsonTokenType.Number:
				return "Number";
			case JsonTokenType.True:
				return "True";
			case JsonTokenType.False:
				return "False";
			case JsonTokenType.Null:
				return "Null";
			default:
				return "None";
		}
	}

	/// <summary>The value of the bytes of a number of JSON, as .NET parses it.</summary>
	internal static double Number(byte[] data, int start, int length)
	{
		var chars = new char[length];
		for (var i = 0; i < length; i++)
			chars[i] = (char)data[start + i];
		return double.Parse(new string(chars, 0, length), NumberStyles.Float, CultureInfo.InvariantCulture);
	}

	/// <summary>
	/// The text of the bytes of a string of JSON, with its escapes read. Invalid UTF-8 and an escape of a lone surrogate throw
	/// InvalidOperationException, as .NET's GetString does, or give null when <paramref name="strictUtf8"/> or
	/// <paramref name="strictSurrogates"/> is false.
	/// </summary>
	internal static string? Text(byte[] data, int start, int length, bool strictUtf8, bool strictSurrogates)
	{
		var chars = new char[length];
		var count = 0;
		var i = start;
		var end = start + length;
		while (i < end)
		{
			int b = data[i];
			if (b == '\\')
			{
				int escape = data[i + 1];
				if (escape != 'u')
				{
					chars[count] = Escaped(escape);
					count++;
					i += 2;
					continue;
				}

				var unit = Hex(data, i + 2);
				i += 6;
				if (unit >= 0xDC00 && unit <= 0xDFFF)
					return Invalid(strictSurrogates, $"Cannot read invalid UTF-16 JSON text as string. Invalid surrogate value: '0x{HexOf(unit)}'.");
				if (unit >= 0xD800 && unit <= 0xDBFF)
				{
					if (i + 6 > end || data[i] != '\\' || data[i + 1] != 'u')
						return Invalid(strictSurrogates, "Cannot read incomplete UTF-16 JSON text as string with missing low surrogate.");
					var low = Hex(data, i + 2);
					if (low < 0xDC00 || low > 0xDFFF)
						return Invalid(strictSurrogates, $"Cannot read invalid UTF-16 JSON text as string. Invalid surrogate value: '0x{HexOf(low)}'.");
					chars[count] = (char)unit;
					chars[count + 1] = (char)low;
					count += 2;
					i += 6;
					continue;
				}

				chars[count] = (char)unit;
				count++;
				continue;
			}

			if (b < 0x80)
			{
				chars[count] = (char)b;
				count++;
				i++;
				continue;
			}

			int following;
			int point;
			if (b >= 0xC2 && b <= 0xDF)
			{
				following = 1;
				point = b & 0x1F;
			}
			else if (b >= 0xE0 && b <= 0xEF)
			{
				following = 2;
				point = b & 0x0F;
			}
			else if (b >= 0xF0 && b <= 0xF4)
			{
				following = 3;
				point = b & 0x07;
			}
			else
				return Invalid(strictUtf8, InvalidUtf8);

			for (var k = 1; k <= following; k++)
			{
				if (i + k >= end || (data[i + k] & 0xC0) != 0x80)
					return Invalid(strictUtf8, InvalidUtf8);
				point = (point << 6) | (data[i + k] & 0x3F);
			}

			if ((following == 2 && (point < 0x800 || (point >= 0xD800 && point <= 0xDFFF))) || (following == 3 && (point < 0x10000 || point > 0x10FFFF)))
				return Invalid(strictUtf8, InvalidUtf8);
			if (point >= 0x10000)
			{
				chars[count] = (char)(0xD800 + ((point - 0x10000) >> 10));
				chars[count + 1] = (char)(0xDC00 + ((point - 0x10000) & 0x3FF));
				count += 2;
			}
			else
			{
				chars[count] = (char)point;
				count++;
			}

			i += following + 1;
		}

		return new string(chars, 0, count);
	}

	private static string? Invalid(bool strict, string message)
	{
		if (strict)
			throw new InvalidOperationException(message);
		return null;
	}

	/// <summary>The length of a text's UTF-8, or -1 for a text with a lone surrogate, which has none.</summary>
	private static int Utf8Length(string text)
	{
		var length = 0;
		for (var i = 0; i < text.Length; i++)
		{
			int unit = text[i];
			if (unit < 0x80)
				length++;
			else if (unit < 0x800)
				length += 2;
			else if (unit < 0xD800 || unit > 0xDFFF)
				length += 3;
			else if (unit <= 0xDBFF && i + 1 < text.Length && text[i + 1] >= 0xDC00 && text[i + 1] <= 0xDFFF)
			{
				length += 4;
				i++;
			}
			else
				return -1;
		}

		return length;
	}

	private static char Escaped(int escape)
	{
		switch (escape)
		{
			case 'b':
				return '\b';
			case 'f':
				return '\f';
			case 'n':
				return '\n';
			case 'r':
				return '\r';
			case 't':
				return '\t';
			default:
				return (char)escape;
		}
	}

	private static int Hex(byte[] data, int at)
	{
		var value = 0;
		for (var k = 0; k < 4; k++)
			value = (value << 4) | HexDigit(data[at + k]);
		return value;
	}

	/// <summary>The value of a hex digit in either case, or -1 for another byte.</summary>
	private static int HexDigit(int b)
	{
		if (b >= '0' && b <= '9')
			return b - '0';
		if (b >= 'a' && b <= 'f')
			return b - 'a' + 10;
		if (b >= 'A' && b <= 'F')
			return b - 'A' + 10;
		return -1;
	}

	private static string HexOf(int unit) => $"{HexDigits[(unit >> 12) & 0xF]}{HexDigits[(unit >> 8) & 0xF]}{HexDigits[(unit >> 4) & 0xF]}{HexDigits[unit & 0xF]}";

	/// <summary>A byte as .NET's text of an exception shows it: a printable ASCII char as itself, and another as 0x and two hex digits.</summary>
	private static string Shown(int b) => b >= 0x20 && b < 0x7F ? $"{(char)b}" : $"0x{HexDigits[b >> 4]}{HexDigits[b & 0xF]}";

	private static bool IsWhiteSpace(int b) => b == ' ' || b == '\t' || b == '\n' || b == '\r';

	private static bool IsDigit(int b) => b >= '0' && b <= '9';

	private void RequireNumber()
	{
		if (_tokenType != JsonTokenType.Number)
			throw new InvalidOperationException($"Cannot get the value of a token type '{TokenName(_tokenType)}' as a number.");
	}

	private void ReadValue(int next)
	{
		switch (next)
		{
			case '{':
				Open(next, JsonTokenType.StartObject, ExpectObjectStart);
				return;
			case '[':
				Open(next, JsonTokenType.StartArray, ExpectArrayStart);
				return;
			case '"':
				var start = _position + 1;
				var end = ScanString(start);
				Token(JsonTokenType.String, start, end - start);
				_position = end + 1;
				Ended();
				return;
			case 't':
				ReadLiteral("true", JsonTokenType.True);
				return;
			case 'f':
				ReadLiteral("false", JsonTokenType.False);
				return;
			case 'n':
				ReadLiteral("null", JsonTokenType.Null);
				return;
		}

		if (next == '-' || IsDigit(next))
		{
			ReadNumber();
			return;
		}

		throw new JsonException($"'{Shown(next)}' is an invalid start of a value.");
	}

	private void Open(int bracket, JsonTokenType type, int state)
	{
		if (_containers.Length >= _maxDepth)
			throw new JsonException($"The maximum configured depth of {_maxDepth} has been exceeded. Cannot read next JSON {(bracket == '{' ? "object" : "array")}.");
		_containers += bracket == '{' ? "{" : "[";
		Token(type, _position, 1);
		_position++;
		_state = state;
	}

	private void Close(int bracket)
	{
		var open = _containers[_containers.Length - 1];
		if ((bracket == '}') != (open == '{'))
			throw new JsonException($"'{Shown(bracket)}' is invalid without a matching open.");
		_containers = _containers.Substring(0, _containers.Length - 1);
		Token(bracket == '}' ? JsonTokenType.EndObject : JsonTokenType.EndArray, _position, 1);
		_position++;
		Ended();
	}

	/// <summary>A value has ended: the first one ends the input, and another is followed by ',' or the end of its object or array.</summary>
	private void Ended() => _state = _containers.Length == 0 ? Done : AfterValue;

	private void Token(JsonTokenType type, int start, int length)
	{
		_tokenType = type;
		_valueStart = start;
		_valueLength = length;
	}

	private void ReadPropertyName(int next)
	{
		if (next != '"')
			throw new JsonException($"'{Shown(next)}' is an invalid start of a property name. Expected a '\"'.");
		var start = _position + 1;
		var end = ScanString(start);
		var after = end + 1;
		while (after < Data.Length && IsWhiteSpace(Data[after]))
			after++;
		if (after >= Data.Length)
			throw new JsonException("Expected a value, but instead reached end of data.");
		if (Data[after] != ':')
			throw new JsonException($"'{Shown(Data[after])}' is invalid after a property name. Expected a ':'.");
		Token(JsonTokenType.PropertyName, start, end - start);
		_position = after + 1;
		_state = ExpectPropertyValue;
	}

	/// <summary>The index of the quote that ends a string whose text starts at <paramref name="start"/>, and whether it has an escape.</summary>
	private int ScanString(int start)
	{
		var escaped = false;
		var i = start;
		while (true)
		{
			if (i >= Data.Length)
				throw new JsonException("Expected end of string, but instead reached end of data.");
			int c = Data[i];
			if (c == '"')
				break;
			if (c < 0x20)
				throw new JsonException($"'{Shown(c)}' is invalid within a JSON string. The string should be correctly escaped.");
			if (c == '\\')
			{
				escaped = true;
				i++;
				if (i >= Data.Length)
					throw new JsonException("Expected end of string, but instead reached end of data.");
				int escape = Data[i];
				if (escape == 'u')
				{
					for (var k = 1; k <= 4; k++)
					{
						if (i + k >= Data.Length)
							throw new JsonException("Expected end of string, but instead reached end of data.");
						if (HexDigit(Data[i + k]) < 0)
							throw new JsonException($"'{Shown(Data[i + k])}' is not a hex digit following '\\u' within a JSON string. The string should be correctly escaped.");
					}

					i += 4;
				}
				else if (escape != '"' && escape != '\\' && escape != '/' && escape != 'b' && escape != 'f' && escape != 'n' && escape != 'r' && escape != 't')
					throw new JsonException($"'{Shown(escape)}' is an invalid escapable character within a JSON string. The string should be correctly escaped.");
			}

			i++;
		}

		_escaped = escaped;
		return i;
	}

	private void ReadLiteral(string literal, JsonTokenType type)
	{
		for (var k = 0; k < literal.Length; k++)
		{
			if (_position + k >= Data.Length || Data[_position + k] != literal[k])
				throw new JsonException($"The literal is not '{literal}', an invalid JSON literal.");
		}

		Token(type, _position, literal.Length);
		_position += literal.Length;
		Ended();
	}

	/// <summary>
	/// A number of JSON's grammar, followed by white space, ',', '}', ']' or '/'. One that ends the input inside an object or
	/// an array throws, as .NET's does.
	/// </summary>
	private void ReadNumber()
	{
		var start = _position;
		var i = start;
		if (Data[i] == '-')
			i++;
		i = Digits(i, true);
		if (i < Data.Length && Data[i] == '.')
			i = Digits(i + 1, false);
		if (i < Data.Length && (Data[i] == 'e' || Data[i] == 'E'))
		{
			i++;
			if (i < Data.Length && (Data[i] == '+' || Data[i] == '-'))
				i++;
			i = Digits(i, false);
		}

		if (i < Data.Length)
		{
			int c = Data[i];
			if (!(IsWhiteSpace(c) || c == ',' || c == '}' || c == ']' || c == '/'))
				throw new JsonException($"'{Shown(c)}' is an invalid end of a number. Expected a delimiter.");
		}
		else if (_containers.Length > 0)
			throw new JsonException($"'{Shown(Data[i - 1])}' is an invalid end of a number. Expected a delimiter.");

		Token(JsonTokenType.Number, start, i - start);
		_position = i;
		Ended();
	}

	/// <summary>The index past a run of one or more digits at <paramref name="i"/>, which is one '0' alone for the integer part.</summary>
	private int Digits(int i, bool integer)
	{
		if (i >= Data.Length)
			throw new JsonException("Expected a digit ('0'-'9'), but instead reached end of data.");
		if (!IsDigit(Data[i]))
			throw new JsonException($"'{Shown(Data[i])}' is invalid within a number. Expected a digit ('0'-'9').");
		if (integer && Data[i] == '0')
		{
			if (i + 1 < Data.Length && IsDigit(Data[i + 1]))
				throw new JsonException($"Invalid leading zero before '{Shown(Data[i + 1])}'.");
			return i + 1;
		}

		while (i < Data.Length && IsDigit(Data[i]))
			i++;
		return i;
	}

	/// <summary>
	/// A comment at the position, which is a token of its own when the options allow comments, and skipped when they skip
	/// them. A line or paragraph separator in a comment of one line throws, as .NET's does.
	/// </summary>
	private void ReadComment()
	{
		var start = _position;
		if (start + 1 >= Data.Length || (Data[start + 1] != '/' && Data[start + 1] != '*'))
			throw new JsonException("'/' is an invalid start of a value.");
		var i = start + 2;
		int end;
		if (Data[start + 1] == '/')
		{
			while (i < Data.Length && Data[i] != '\n' && Data[i] != '\r')
			{
				RefuseSeparator(i);
				i++;
			}

			end = i;
			_position = i;
		}
		else
		{
			while (true)
			{
				if (i + 1 >= Data.Length)
					throw new JsonException("Expected end of comment, but instead reached end of data.");
				if (Data[i] == '*' && Data[i + 1] == '/')
					break;
				i++;
			}

			end = i;
			_position = i + 2;
		}

		if (_commentHandling == JsonCommentHandling.Allow)
			Token(JsonTokenType.Comment, start + 2, end - start - 2);
	}

	private void RefuseSeparator(int i)
	{
		if (Data[i] == 0xE2 && i + 2 < Data.Length && Data[i + 1] == 0x80 && (Data[i + 2] == 0xA8 || Data[i + 2] == 0xA9))
			throw new JsonException("Found invalid line or paragraph separator character while reading a comment.");
	}
}
