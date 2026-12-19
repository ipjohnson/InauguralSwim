using System.Text.Json;

namespace InauguralSwim.Features;

/// <summary>
/// <c>System.Text.Json.JsonDocument</c> as .NET has it: the tokens of one value of JSON, which the feature
/// utf8_json_reader reads, so Parse throws JsonException where the reader throws. Each token is a row of its type, the
/// place of its bytes, and for an object or an array the row of its end, as .NET's rows are. A string's text is read when
/// it is asked for, so invalid UTF-8 throws there, as in .NET. After Dispose, each member of the document and of its
/// elements throws ObjectDisposedException.
/// </summary>
internal sealed class JsonDocument : IDisposable
{
	private const int DefaultMaxDepth = 64;

	private readonly byte[] _data;
	private readonly List<JsonTokenType> _types = [];
	private readonly List<int> _starts = [];
	private readonly List<int> _lengths = [];
	private readonly List<int> _ends = [];
	private bool _disposed;

	private JsonDocument(ReadOnlySpan<byte> utf8Json, JsonDocumentOptions options)
	{
		var readerOptions = new JsonReaderOptions();
		readerOptions.CommentHandling = options.CommentHandling;
		readerOptions.MaxDepth = options.MaxDepth == 0 ? DefaultMaxDepth : options.MaxDepth;
		readerOptions.AllowTrailingCommas = options.AllowTrailingCommas;
		var reader = new Utf8JsonReader(utf8Json, readerOptions);
		var open = new List<int>();
		while (reader.Read())
		{
			var type = reader.TokenType;
			var row = _types.Count;
			_types.Add(type);
			_starts.Add(reader.ValueStart);
			_lengths.Add(reader.ValueLength);
			_ends.Add(row);
			if (type == JsonTokenType.StartObject || type == JsonTokenType.StartArray)
				open.Add(row);
			else if (type == JsonTokenType.EndObject || type == JsonTokenType.EndArray)
			{
				_ends[open[open.Count - 1]] = row;
				open.RemoveAt(open.Count - 1);
			}
		}

		_data = reader.Data;
	}

	/// <summary>
	/// <c>JsonDocument.Parse</c> of a string, whose UTF-16 is read as UTF-8. A lone surrogate throws ArgumentException, as
	/// .NET's does.
	/// </summary>
	public static JsonDocument Parse(string json, JsonDocumentOptions options = default)
	{
		var bytes = new byte[json.Length * 3];
		var count = 0;
		for (var i = 0; i < json.Length; i++)
		{
			int unit = json[i];
			if (unit < 0x80)
			{
				bytes[count] = (byte)unit;
				count++;
			}
			else if (unit < 0x800)
			{
				bytes[count] = (byte)(0xC0 | (unit >> 6));
				bytes[count + 1] = (byte)(0x80 | (unit & 0x3F));
				count += 2;
			}
			else if (unit >= 0xD800 && unit <= 0xDFFF)
			{
				if (unit > 0xDBFF || i + 1 >= json.Length || json[i + 1] < 0xDC00 || json[i + 1] > 0xDFFF)
					throw new ArgumentException("Cannot transcode invalid UTF-16 string to UTF-8 JSON text.");
				var point = 0x10000 + ((unit - 0xD800) << 10) + (json[i + 1] - 0xDC00);
				bytes[count] = (byte)(0xF0 | (point >> 18));
				bytes[count + 1] = (byte)(0x80 | ((point >> 12) & 0x3F));
				bytes[count + 2] = (byte)(0x80 | ((point >> 6) & 0x3F));
				bytes[count + 3] = (byte)(0x80 | (point & 0x3F));
				count += 4;
				i++;
			}
			else
			{
				bytes[count] = (byte)(0xE0 | (unit >> 12));
				bytes[count + 1] = (byte)(0x80 | ((unit >> 6) & 0x3F));
				bytes[count + 2] = (byte)(0x80 | (unit & 0x3F));
				count += 3;
			}
		}

		return new JsonDocument(bytes.AsSpan(0, count), options);
	}

	/// <summary><c>JsonDocument.Parse</c> of the bytes of UTF-8 that a <c>ReadOnlyMemory&lt;byte&gt;</c> of an array holds.</summary>
	public static JsonDocument Parse(byte[] utf8Json, JsonDocumentOptions options = default) => new(utf8Json, options);

	public JsonElement RootElement
	{
		get
		{
			RefuseDisposed();
			return new JsonElement(this, 0);
		}
	}

	public void Dispose() => _disposed = true;

	/// <summary>The kind of the value of a row, which is not a property name or the end of an object or an array.</summary>
	internal JsonValueKind KindAt(int row)
	{
		RefuseDisposed();
		switch (_types[row])
		{
			case JsonTokenType.StartObject:
				return JsonValueKind.Object;
			case JsonTokenType.StartArray:
				return JsonValueKind.Array;
			case JsonTokenType.String:
				return JsonValueKind.String;
			case JsonTokenType.Number:
				return JsonValueKind.Number;
			case JsonTokenType.True:
				return JsonValueKind.True;
			case JsonTokenType.False:
				return JsonValueKind.False;
			default:
				return JsonValueKind.Null;
		}
	}

	/// <summary>The row of the end of the object or the array a row starts, or the row itself for another token.</summary>
	internal int EndOf(int row)
	{
		RefuseDisposed();
		return _ends[row];
	}

	/// <summary>The text of a string or a property name, which throws InvalidOperationException for invalid UTF-8, as .NET's does.</summary>
	internal string TextAt(int row)
	{
		RefuseDisposed();
		return Utf8JsonReader.Text(_data, _starts[row], _lengths[row], true, true)!;
	}

	internal double NumberAt(int row)
	{
		RefuseDisposed();
		return Utf8JsonReader.Number(_data, _starts[row], _lengths[row]);
	}

	private void RefuseDisposed()
	{
		if (_disposed)
			throw new ObjectDisposedException("JsonDocument");
	}
}
