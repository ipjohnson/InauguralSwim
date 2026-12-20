using System.Globalization;

namespace InauguralSwim.Features;

/// <summary>
/// <c>System.Text.Json.Utf8JsonWriter</c> as .NET has it, into an <c>ArrayBufferWriter&lt;byte&gt;</c> or a stream of the
/// feature memory_stream. It writes UTF-8 into an array of its own, which Flush and Dispose write to its output. .NET's
/// writer does the same into a stream, and into a buffer writer it also commits when the memory it took runs out, so
/// there its BytesPending and BytesCommitted before Flush can differ from the feature's, and their sum is .NET's. Strings are escaped as the options'
/// encoder escapes them, <c>JavaScriptEncoder.Default</c> when it has none, and a lone surrogate is written as an escaped
/// U+FFFD. Doubles are written as double.ToString writes them, and indented JSON indents by two spaces and ends a line
/// with <c>"\n"</c>. It validates what it writes, as .NET's does, unless SkipValidation is set, and throws .NET's
/// exceptions with .NET's messages. A write after Dispose throws ObjectDisposedException, where .NET's throws
/// NullReferenceException.
/// </summary>
internal sealed class Utf8JsonWriter : IDisposable
{
	private const int DefaultMaxDepth = 1000;

	// The values of JsonTokenType that the writer writes.
	private const int NoneToken = 0;
	private const int StartObjectToken = 1;
	private const int EndObjectToken = 2;
	private const int StartArrayToken = 3;
	private const int EndArrayToken = 4;
	private const int PropertyNameToken = 5;
	private const int StringToken = 7;
	private const int NumberToken = 8;
	private const int TrueToken = 9;
	private const int FalseToken = 10;
	private const int NullToken = 11;

	private readonly ArrayBufferWriter? _output;
	private readonly MemoryStream? _stream;
	private readonly JavaScriptEncoder _encoder;
	private readonly bool _indented;
	private readonly bool _skipValidation;
	private readonly int _maxDepth;

	// Whether each open container is an object, from the outermost.
	private readonly List<bool> _objects = [];
	private byte[] _buffer = new byte[256];
	private int _pending;
	private long _committed;
	private int _depth;
	private int _token;

	// Whether a value or the end of a container was written since the last start or property name, so the next is after a comma.
	private bool _separate;
	private bool _disposed;

	public Utf8JsonWriter(ArrayBufferWriter bufferWriter)
		: this(bufferWriter, new JsonWriterOptions())
	{
	}

	public Utf8JsonWriter(ArrayBufferWriter bufferWriter, JsonWriterOptions options)
	{
		ArgumentNullException.ThrowIfNull(bufferWriter);
		_output = bufferWriter;
		_stream = null;
		_encoder = options.Encoder ?? JavaScriptEncoder.Default;
		_indented = options.Indented;
		_skipValidation = options.SkipValidation;
		_maxDepth = options.MaxDepth == 0 ? DefaultMaxDepth : options.MaxDepth;
	}

	public Utf8JsonWriter(MemoryStream utf8Json)
		: this(utf8Json, new JsonWriterOptions())
	{
	}

	public Utf8JsonWriter(MemoryStream utf8Json, JsonWriterOptions options)
	{
		ArgumentNullException.ThrowIfNull(utf8Json);
		if (!utf8Json.CanWrite)
			throw new ArgumentException("The stream is not writable.");
		_output = null;
		_stream = utf8Json;
		_encoder = options.Encoder ?? JavaScriptEncoder.Default;
		_indented = options.Indented;
		_skipValidation = options.SkipValidation;
		_maxDepth = options.MaxDepth == 0 ? DefaultMaxDepth : options.MaxDepth;
	}

	public int BytesPending => _pending;

	public long BytesCommitted => _committed;

	public int CurrentDepth => _depth;

	/// <summary>Writes the bytes pending to the output, and flushes a stream.</summary>
	public void Flush()
	{
		EnsureOpen();
		if (_pending > 0)
		{
			if (_output is not null)
				_output.Write(_buffer.AsSpan(0, _pending));
			else
				_stream!.Write(_buffer, 0, _pending);
		}

		_stream?.Flush();
		_committed += _pending;
		_pending = 0;
	}

	public void Dispose()
	{
		if (_disposed)
			return;
		Flush();
		_disposed = true;
	}

	public void WriteStartObject() => Start(true);

	public void WriteStartObject(string propertyName) => StartNamed(propertyName, true);

	public void WriteStartArray() => Start(false);

	public void WriteStartArray(string propertyName) => StartNamed(propertyName, false);

	public void WriteEndObject() => End(true);

	public void WriteEndArray() => End(false);

	public void WritePropertyName(string propertyName)
	{
		ArgumentNullException.ThrowIfNull(propertyName);
		EnsureOpen();
		Name(propertyName);
	}

	public void WriteString(string propertyName, string? value)
	{
		ArgumentNullException.ThrowIfNull(propertyName);
		EnsureOpen();
		Name(propertyName);
		if (value is null)
			Literal("null", NullToken);
		else
			Quoted(value, StringToken);
	}

	public void WriteStringValue(string? value)
	{
		EnsureOpen();
		BeforeValue();
		if (value is null)
			Literal("null", NullToken);
		else
			Quoted(value, StringToken);
	}

	public void WriteNumber(string propertyName, int value)
	{
		ArgumentNullException.ThrowIfNull(propertyName);
		EnsureOpen();
		Name(propertyName);
		Literal(value.ToString(CultureInfo.InvariantCulture), NumberToken);
	}

	public void WriteNumber(string propertyName, long value)
	{
		ArgumentNullException.ThrowIfNull(propertyName);
		EnsureOpen();
		Name(propertyName);
		Literal(value.ToString(CultureInfo.InvariantCulture), NumberToken);
	}

	public void WriteNumber(string propertyName, double value)
	{
		ArgumentNullException.ThrowIfNull(propertyName);
		EnsureFinite(value);
		EnsureOpen();
		Name(propertyName);
		Literal(value.ToString(CultureInfo.InvariantCulture), NumberToken);
	}

	public void WriteNumberValue(int value)
	{
		EnsureOpen();
		BeforeValue();
		Literal(value.ToString(CultureInfo.InvariantCulture), NumberToken);
	}

	public void WriteNumberValue(long value)
	{
		EnsureOpen();
		BeforeValue();
		Literal(value.ToString(CultureInfo.InvariantCulture), NumberToken);
	}

	public void WriteNumberValue(double value)
	{
		EnsureFinite(value);
		EnsureOpen();
		BeforeValue();
		Literal(value.ToString(CultureInfo.InvariantCulture), NumberToken);
	}

	public void WriteBoolean(string propertyName, bool value)
	{
		ArgumentNullException.ThrowIfNull(propertyName);
		EnsureOpen();
		Name(propertyName);
		Literal(value ? "true" : "false", value ? TrueToken : FalseToken);
	}

	public void WriteBooleanValue(bool value)
	{
		EnsureOpen();
		BeforeValue();
		Literal(value ? "true" : "false", value ? TrueToken : FalseToken);
	}

	public void WriteNull(string propertyName)
	{
		ArgumentNullException.ThrowIfNull(propertyName);
		EnsureOpen();
		Name(propertyName);
		Literal("null", NullToken);
	}

	public void WriteNullValue()
	{
		EnsureOpen();
		BeforeValue();
		Literal("null", NullToken);
	}

	private void Start(bool isObject)
	{
		EnsureOpen();
		EnsureDepth();
		if (!_skipValidation)
		{
			if (InObject && _token != PropertyNameToken)
				throw new InvalidOperationException($"Cannot write the start of an object or array without a property name. Current token type is '{TokenName(_token)}'.");
			if (!InObject && _depth == 0 && _token != NoneToken)
				throw new InvalidOperationException($"Cannot write the start of an object/array after a single JSON value or outside of an existing closed object/array. Current token type is '{TokenName(_token)}'.");
		}

		if (_separate)
			Byte(',');
		if (_indented && _token != NoneToken && _token != PropertyNameToken)
			NewLine(_depth);
		Opened(isObject);
	}

	private void StartNamed(string propertyName, bool isObject)
	{
		ArgumentNullException.ThrowIfNull(propertyName);
		EnsureOpen();
		EnsureDepth();
		Name(propertyName);
		Opened(isObject);
	}

	private void Opened(bool isObject)
	{
		Byte(isObject ? '{' : '[');
		_separate = false;
		_depth++;
		_objects.Add(isObject);
		_token = isObject ? StartObjectToken : StartArrayToken;
	}

	private void End(bool isObject)
	{
		EnsureOpen();
		var close = isObject ? '}' : ']';
		if (!_skipValidation && (_objects.Count == 0 || _token == PropertyNameToken || _objects[_objects.Count - 1] != isObject))
		{
			throw new InvalidOperationException(_token == PropertyNameToken
				? $"'{close}' is invalid following a property name."
				: $"'{close}' is invalid without a matching open.");
		}

		if (_indented && _token != StartObjectToken && _token != StartArrayToken)
			NewLine(_depth == 0 ? 0 : _depth - 1);
		Byte(close);
		_separate = true;
		if (_depth != 0)
			_depth--;
		if (_objects.Count > 0)
			_objects.RemoveAt(_objects.Count - 1);
		_token = isObject ? EndObjectToken : EndArrayToken;
	}

	/// <summary>The comma, the line and the indent before a value that no property name is written before, after .NET's checks.</summary>
	private void BeforeValue()
	{
		if (!_skipValidation)
		{
			if (InObject && _token != PropertyNameToken)
				throw new InvalidOperationException($"Cannot write a JSON value within an object without a property name. Current token type is '{TokenName(_token)}'.");
			if (!InObject && _depth == 0 && _token != NoneToken)
				throw new InvalidOperationException($"Cannot write a JSON value after a single JSON value or outside of an existing closed object/array. Current token type is '{TokenName(_token)}'.");
		}

		if (_separate)
			Byte(',');
		if (_indented && _token != PropertyNameToken && _token != NoneToken)
			NewLine(_depth);
		else if (_indented && _token == NoneToken)
			Indent(_depth);
	}

	/// <summary>A property name, after .NET's checks, with the comma, the line and the indent before it and the colon after it.</summary>
	private void Name(string propertyName)
	{
		if (!_skipValidation && (!InObject || _token == PropertyNameToken))
		{
			throw new InvalidOperationException(_token == PropertyNameToken
				? "Cannot write a JSON property name following another property name. A JSON value is missing."
				: $"Cannot write a JSON property within an array or as the first JSON token. Current token type is '{TokenName(_token)}'.");
		}

		if (_separate)
			Byte(',');
		if (_indented && _token != NoneToken)
			NewLine(_depth);
		else if (_indented)
			Indent(_depth);
		Quoted(propertyName, PropertyNameToken);
		Byte(':');
		if (_indented)
			Byte(' ');
		_separate = false;
	}

	private bool InObject => _objects.Count > 0 && _objects[_objects.Count - 1];

	private void EnsureOpen()
	{
		if (_disposed)
			throw new ObjectDisposedException("Utf8JsonWriter");
	}

	private void EnsureDepth()
	{
		if (_depth >= _maxDepth)
			throw new InvalidOperationException($"CurrentDepth ({_depth}) is equal to or larger than the maximum allowed depth of {_maxDepth}. Cannot write the next JSON object or array.");
	}

	private static void EnsureFinite(double value)
	{
		if (double.IsNaN(value) || double.IsInfinity(value))
		{
			throw new ArgumentException(
				".NET number values such as positive and negative infinity cannot be written as valid JSON. To make it work when using 'JsonSerializer', consider specifying 'JsonNumberHandling.AllowNamedFloatingPointLiterals' (see https://learn.microsoft.com/dotnet/api/system.text.json.serialization.jsonnumberhandling).");
		}
	}

	private static string TokenName(int token) => token switch
	{
		StartObjectToken => "StartObject",
		EndObjectToken => "EndObject",
		StartArrayToken => "StartArray",
		EndArrayToken => "EndArray",
		PropertyNameToken => "PropertyName",
		StringToken => "String",
		NumberToken => "Number",
		TrueToken => "True",
		FalseToken => "False",
		NullToken => "Null",
		_ => "None",
	};

	/// <summary>An ASCII literal or number, and the token it is.</summary>
	private void Literal(string text, int token)
	{
		Room(text.Length);
		for (var i = 0; i < text.Length; i++)
		{
			_buffer[_pending] = (byte)text[i];
			_pending++;
		}

		_separate = true;
		_token = token;
	}

	/// <summary>A string in quotes, escaped as the encoder escapes it, and the token it is.</summary>
	private void Quoted(string text, int token)
	{
		Byte('"');
		for (var i = 0; i < text.Length; i++)
		{
			var c = text[i];
			if (char.IsHighSurrogate(c) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
			{
				Escaped(c);
				Escaped(text[i + 1]);
				i++;
			}
			else if (char.IsSurrogate(c))
			{
				Escaped((char)0xFFFD);
			}
			else if (_encoder.Escapes(c))
			{
				Escaped(c);
			}
			else if (c < (char)0x80)
			{
				Byte(c);
			}
			else if (c < (char)0x800)
			{
				Room(2);
				_buffer[_pending] = (byte)(0xC0 | (c >> 6));
				_buffer[_pending + 1] = (byte)(0x80 | (c & 0x3F));
				_pending += 2;
			}
			else
			{
				Room(3);
				_buffer[_pending] = (byte)(0xE0 | (c >> 12));
				_buffer[_pending + 1] = (byte)(0x80 | ((c >> 6) & 0x3F));
				_buffer[_pending + 2] = (byte)(0x80 | (c & 0x3F));
				_pending += 3;
			}
		}

		Byte('"');
		_token = token;
		_separate = token != PropertyNameToken;
	}

	/// <summary>
	/// A char as JSON escapes it: <c>\b</c>, <c>\t</c>, <c>\n</c>, <c>\f</c>, <c>\r</c> and <c>\\</c> by a letter, <c>"</c>
	/// by <c>\"</c> under the relaxed encoder, and any other by its code in four upper case hex digits.
	/// </summary>
	private void Escaped(char c)
	{
		Byte('\\');
		switch (c)
		{
			case '\b':
				Byte('b');
				return;
			case '\t':
				Byte('t');
				return;
			case '\n':
				Byte('n');
				return;
			case '\f':
				Byte('f');
				return;
			case '\r':
				Byte('r');
				return;
			case '\\':
				Byte('\\');
				return;
		}

		if (c == '"' && _encoder.Relaxed)
		{
			Byte('"');
			return;
		}

		Byte('u');
		for (var shift = 12; shift >= 0; shift -= 4)
		{
			var digit = (c >> shift) & 0xF;
			Byte((char)(digit < 10 ? '0' + digit : 'A' + digit - 10));
		}
	}

	/// <summary>The end of a line and the indent of a depth.</summary>
	private void NewLine(int depth)
	{
		Byte('\n');
		Indent(depth);
	}

	private void Indent(int depth)
	{
		Room(depth * 2);
		for (var i = 0; i < depth * 2; i++)
		{
			_buffer[_pending] = (byte)' ';
			_pending++;
		}
	}

	private void Byte(char c)
	{
		Room(1);
		_buffer[_pending] = (byte)c;
		_pending++;
	}

	/// <summary>Makes room for <paramref name="count"/> more bytes, by doubling the array.</summary>
	private void Room(int count)
	{
		if (_buffer.Length - _pending >= count)
			return;
		var size = Math.Max(_buffer.Length * 2, _pending + count);
		var grown = new byte[size];
		Array.Copy(_buffer, grown, _pending);
		_buffer = grown;
	}
}
