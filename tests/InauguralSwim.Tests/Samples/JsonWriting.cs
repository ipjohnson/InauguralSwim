using System.Buffers;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// JSON, text and streams as STM writes them, through the features utf8_json_writer, json_writer_options,
/// java_script_encoder, memory_stream, string_writer, string_reader and array_pool in every target: nested JSON with
/// escaped strings and doubles through a Utf8JsonWriter into an ArrayBufferWriter&lt;byte&gt; and into a MemoryStream,
/// compact and indented, by each encoder; lines through a TextWriter and back through a TextReader; bytes through
/// streams; and arrays rented from ArrayPool&lt;T&gt;.Shared.
/// </summary>
internal static class JsonWriting
{
	private static readonly JsonWriterOptions Relaxed = new() { Indented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

	private static readonly double[] Numbers = [0.0, -0.0, 0.1, 1.5e-7, 1e21, 123456.789, -2.5, 1.7976931348623157e308, 4.9e-324];

	/// <summary>Nested objects and arrays of escaped strings, doubles, ints, longs, bools and nulls, compact into a buffer writer.</summary>
	public static int ProbeJsonCompact()
	{
		var buffer = new ArrayBufferWriter<byte>();
		using (var json = new Utf8JsonWriter(buffer, new JsonWriterOptions()))
			WriteDocument(json);
		return Mix(Text(Encoding.UTF8.GetString(buffer.WrittenSpan)), buffer.WrittenCount);
	}

	/// <summary>The same document indented under the relaxed encoder of a static field, into a stream, and its counts before and after Flush.</summary>
	public static int ProbeJsonIndented()
	{
		using var stream = new MemoryStream();
		var json = new Utf8JsonWriter(stream, Relaxed);
		WriteDocument(json);
		var sum = Mix(json.BytesPending, (int)stream.Length);
		json.Flush();
		sum = Mix(sum, json.BytesPending);
		sum = Mix(sum, (int)json.BytesCommitted);
		json.Dispose();
		return Mix(sum, Text(Encoding.UTF8.GetString(stream.ToArray())));
	}

	/// <summary>Each escape of the default encoder and of the relaxed one, a value after the root, and a NaN, which throw.</summary>
	public static int ProbeJsonEscapesAndErrors()
	{
		var sum = 0;
		var relaxed = new JsonWriterOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
		var options = new JsonWriterOptions();
		for (var pass = 0; pass < 2; pass++)
		{
			var buffer = new ArrayBufferWriter<byte>();
			using (var json = new Utf8JsonWriter(buffer, pass == 0 ? options : relaxed))
			{
				json.WriteStartArray();
				foreach (var text in Escaped())
					json.WriteStringValue(text);
				json.WriteEndArray();
				sum = Mix(sum, Throws(json, 0));
				sum = Mix(sum, Throws(json, 1));
				sum = Mix(sum, json.CurrentDepth);
			}

			sum = Mix(sum, Text(Encoding.UTF8.GetString(buffer.WrittenSpan)));
		}

		var nested = new ArrayBufferWriter<byte>();
		using (var json = new Utf8JsonWriter(nested))
		{
			json.WriteStartObject();
			sum = Mix(sum, Throws(json, 2));
			sum = Mix(sum, Throws(json, 3));
			json.WriteEndObject();
		}

		return Mix(sum, Text(Encoding.UTF8.GetString(nested.WrittenSpan)));
	}

	/// <summary>Lines through a TextWriter, read back line by line and to the end through a TextReader that a function gives.</summary>
	public static int ProbeTextWriting()
	{
		var writer = new StringWriter();
		WriteLines(writer, 3);
		writer.Write('!');
		writer.Write((string?)null);
		writer.NewLine = "\r\n";
		writer.WriteLine("crlf");
		var text = writer.ToString();
		var sum = Text(text);
		Func<TextReader> input = () => new StringReader(text);
		using (var reader = input())
		{
			sum = Mix(sum, reader.Peek());
			var line = reader.ReadLine();
			while (line is not null)
			{
				sum = Mix(sum, Text(line));
				line = reader.ReadLine();
			}

			sum = Mix(sum, reader.Read());
		}

		var rest = new StringReader("ab\ncd");
		sum = Mix(sum, rest.Read());
		sum = Mix(sum, Text(rest.ReadToEnd()));
		writer.Dispose();
		try
		{
			writer.Write("closed");
		}
		catch (InvalidOperationException)
		{
			sum = Mix(sum, 77);
		}

		return Mix(sum, Text(writer.ToString()));
	}

	/// <summary>Bytes written to a stream, read back, copied to another past its end, and the arrays it gives.</summary>
	public static int ProbeStreams()
	{
		using var stream = new MemoryStream();
		byte[] bytes = [1, 2, 3, 4, 5, 6, 7, 8];
		stream.Write(bytes, 2, 5);
		stream.WriteByte(200);
		var sum = Mix((int)stream.Length, (int)stream.Position);
		stream.Position = 1;
		var read = new byte[4];
		sum = Mix(sum, stream.Read(read, 0, 4));
		sum = Mix(sum, Bytes(read));
		sum = Mix(sum, stream.ReadByte());
		var copy = new MemoryStream();
		copy.Position = 3;
		stream.Position = 2;
		stream.CopyTo(copy);
		sum = Mix(sum, Drain(copy));
		sum = Mix(sum, Bytes(copy.ToArray()));
		sum = Mix(sum, copy.GetBuffer().Length);
		sum = Mix(sum, Bytes(copy.GetBuffer().AsSpan(0, (int)copy.Length).ToArray()));
		var fixedStream = new MemoryStream(bytes);
		try
		{
			fixedStream.Position = 8;
			fixedStream.WriteByte(9);
		}
		catch
		{
			sum = Mix(sum, 55);
		}

		return Mix(sum, (int)fixedStream.Length);
	}

	/// <summary>Arrays of ints, chars and bytes rented from the shared pools and returned, and a list over a rented array of a type parameter.</summary>
	public static int ProbeArrayPool()
	{
		var sum = 0;
		int[] lengths = [0, 1, 16, 17, 100, 1025];
		foreach (var length in lengths)
		{
			var ints = ArrayPool<int>.Shared.Rent(length);
			sum = Mix(sum, ints.Length);
			for (var i = 0; i < length; i++)
				ints[i] = i * 3;
			sum = Mix(sum, length == 0 ? 0 : ints[length - 1]);
			ArrayPool<int>.Shared.Return(ints);
			var chars = ArrayPool<char>.Shared.Rent(length + 2);
			chars[0] = 'x';
			sum = Mix(sum, chars.Length + chars[0]);
			ArrayPool<char>.Shared.Return(chars, true);
		}

		var encoded = Encoding.UTF8.GetBytes("pools");
		var bytes = ArrayPool<byte>.Shared.Rent(Encoding.UTF8.GetMaxByteCount(5));
		Array.Copy(encoded, bytes, encoded.Length);
		sum = Mix(sum, Bytes(bytes.AsSpan(0, encoded.Length).ToArray()) + bytes.Length);
		ArrayPool<byte>.Shared.Return(bytes);
		var words = new Scratch<string>(2);
		for (var i = 0; i < 40; i++)
			words.Add("w" + i);
		return Mix(Mix(sum, words.Count), Text(words.At(39)) + words.Capacity);
	}

	private static void WriteDocument(Utf8JsonWriter json)
	{
		json.WriteStartObject();
		json.WriteNumber("version", 1);
		json.WriteString("title", "Quote \" and slash \\ and <tag> & 'it' + more");
		json.WriteString("missing", (string?)null);
		json.WriteBoolean("loop", true);
		json.WriteNumber("ticks", 12345678901234L);
		json.WriteStartArray("numbers");
		foreach (var number in Numbers)
			json.WriteNumberValue(number);
		json.WriteNumberValue(-7);
		json.WriteEndArray();
		json.WriteStartObject("names");
		json.WriteString("caf" + (char)0xE9, "line\nbreak\ttab");
		json.WriteString("smile", "a" + char.ConvertFromUtf32(0x1F600) + "b");
		json.WriteNull("none");
		json.WriteEndObject();
		json.WriteStartArray("steps");
		for (var i = 0; i < 3; i++)
		{
			json.WriteStartObject();
			json.WriteNumber("begin", i * 0.25);
			json.WritePropertyName("v");
			json.WriteStartArray();
			json.WriteNumberValue(i);
			json.WriteStringValue("s" + i);
			json.WriteBooleanValue(i % 2 == 0);
			json.WriteNullValue();
			json.WriteEndArray();
			json.WriteStartObject("empty");
			json.WriteEndObject();
			json.WriteEndObject();
		}

		json.WriteEndArray();
		json.WriteStartArray("none");
		json.WriteEndArray();
		json.WriteEndObject();
	}

	/// <summary>Strings of each kind of char the encoders treat apart.</summary>
	private static List<string> Escaped()
	{
		List<string> texts = ["plain", "\"\\/", "\b\f\n\r\t", "<>&'+`", ""];
		int[] codes = [0x01, 0x1F, 0x7F, 0x85, 0xA0, 0xAD, 0xE9, 0x378, 0x2028, 0x2029, 0x3000, 0x4E2D, 0xE000, 0xFEFF, 0xFFFF];
		foreach (var code in codes)
			texts.Add("<" + (char)code + ">");
		texts.Add(char.ConvertFromUtf32(0x1F600));
		texts.Add("x" + (char)0xD800 + "y");
		texts.Add("" + (char)0xDC00);
		return texts;
	}

	/// <summary>1 when the write throws InvalidOperationException, 2 for ArgumentException, and 0 when it writes.</summary>
	private static int Throws(Utf8JsonWriter json, int write)
	{
		try
		{
			switch (write)
			{
				case 0:
					json.WriteNumberValue(1);
					break;
				case 1:
					json.WriteNumberValue(double.NaN);
					break;
				case 2:
					json.WriteStringValue("no name");
					break;
				default:
					json.WriteEndArray();
					break;
			}

			return 0;
		}
		catch (InvalidOperationException)
		{
			return 1;
		}
		catch (ArgumentException)
		{
			return 2;
		}
	}

	private static void WriteLines(TextWriter writer, int count)
	{
		for (var i = 0; i < count; i++)
			writer.WriteLine("line " + i);
		writer.WriteLine();
		writer.WriteLine('c');
	}

	/// <summary>The bytes from a stream's position to its end.</summary>
	private static int Drain(Stream stream)
	{
		stream.Position = 0;
		var sum = 0;
		var next = stream.ReadByte();
		while (next >= 0)
		{
			sum = Mix(sum, next);
			next = stream.ReadByte();
		}

		return sum;
	}

	private static int Bytes(byte[] bytes)
	{
		var sum = bytes.Length;
		foreach (var b in bytes)
			sum = Mix(sum, b);
		return sum;
	}

	private static int Text(string text)
	{
		var sum = text.Length;
		foreach (var c in text)
			sum = Mix(sum, c);
		return sum;
	}

	private static int Mix(int sum, int value) => unchecked((sum * 31) + value);

	/// <summary>A list over an array rented from the shared pool of its type parameter, which it rents again to grow.</summary>
	private sealed class Scratch<T>
	{
		private T[] _items;
		private int _count;

		public Scratch(int capacity)
		{
			_items = ArrayPool<T>.Shared.Rent(capacity);
		}

		public int Count => _count;

		public int Capacity => _items.Length;

		public void Add(T item)
		{
			if (_count == _items.Length)
			{
				var grown = ArrayPool<T>.Shared.Rent(_items.Length * 2);
				Array.Copy(_items, grown, _count);
				ArrayPool<T>.Shared.Return(_items);
				_items = grown;
			}

			_items[_count] = item;
			_count++;
		}

		public T At(int index) => _items[index];
	}
}
