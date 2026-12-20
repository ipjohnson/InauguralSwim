using System.Text;
using System.Text.Json;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// JSON as STM reads it, the features utf8_json_reader, json_reader_options, json_document and the element's features in
/// every target: nested objects and arrays read by a method that takes the reader by ref, properties skipped, numbers,
/// escapes, comments and trailing commas, invalid JSON caught as JsonException, and a document walked by its elements.
/// </summary>
internal static class JsonReading
{
	private const string Nested = """
		{"name":"a\u00e9\"\\\/\b\f\n\r\t\ud83d\ude00","n":[1,-0,2.5e3,-1E-2,12345678901234567890,1e400,0.1],
		 "flags":[true,false,null],"deep":{"x":{"y":[[],{}]}},"empty":"","rotate":90,"big":2147483648}
		""";

	public static int ProbeJsonReader()
	{
		var sum = 0;
		var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(Nested));
		reader.Read();
		sum = Mix(sum, ReadValue(ref reader, 0));
		sum = Mix(sum, reader.Read() ? 1 : 2);
		sum = Mix(sum, (int)reader.TokenType);
		sum = Mix(sum, Icons("{\"prefix\":\"mdi\",\"width\":24,\"icons\":{\"home\":{\"body\":\"<p/>\",\"rotate\":1,\"hFlip\":true,\"skip\":[1,{\"a\":2}]},\"bad\":3},\"other\":{\"q\":[1]}}"));
		sum = Mix(sum, Icons("// a comment\n{\"width\":1.5,/* another */\"icons\":{},}"));
		sum = Mix(sum, Members("{\"key\":\"value\",\"n\":-7,\"f\":0.5,\"t\":true}"));
		return sum;
	}

	public static int ProbeJsonInvalid()
	{
		var sum = 0;
		string[] texts =
		[
			"", "  ", "[1,2,]", "{\"a\":1,}", "{\"a\":1} x", "01", "1.", "-", "\"a\\x\"", "\"a\tb\"", "tru", "[1 2]", "{\"a\" 1}", "[}", "[",
			"[1", "[1}", "\"abc", "// c\n[1]", "[NaN]", "[[[1]]]", "{\"a\":{\"b\":{}}}", "[\"\\u12G4\"]", "[1]]",
		];
		foreach (var text in texts)
		{
			sum = Mix(sum, Tokens(text, new JsonReaderOptions()));
			sum = Mix(sum, Tokens(text, new JsonReaderOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true, MaxDepth = 2 }));
		}

		var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes("[\"x\",1.5,null,\"\\ud800\"]"));
		reader.Read();
		reader.Read();
		sum = Mix(sum, Failure(ref reader, 0));
		sum = Mix(sum, Failure(ref reader, 1));
		reader.Read();
		sum = Mix(sum, Failure(ref reader, 2));
		sum = Mix(sum, Failure(ref reader, 3));
		reader.Read();
		sum = Mix(sum, reader.GetString() == null ? 1 : 2);
		sum = Mix(sum, Failure(ref reader, 4));
		reader.Read();
		return Mix(sum, Failure(ref reader, 0));
	}

	public static int ProbeJsonDocument()
	{
		var sum = 0;
		using (var document = JsonDocument.Parse(Nested))
			sum = Mix(sum, Walk(document.RootElement));
		using var skipped = JsonDocument.Parse("/* a */{\"b\":[1,2,],\"c\":{\"d\":\"e\"}}// end", new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
		sum = Mix(sum, Walk(skipped.RootElement));
		foreach (var property in skipped.RootElement.EnumerateObject())
		{
			sum = Mix(sum, Text(property.Name));
			sum = Mix(sum, (int)property.Value.ValueKind);
		}

		try
		{
			JsonDocument.Parse("[1,2,]");
			sum = Mix(sum, 1);
		}
		catch (JsonException)
		{
			sum = Mix(sum, 2);
		}

		try
		{
			skipped.RootElement.GetDouble();
			sum = Mix(sum, 3);
		}
		catch (InvalidOperationException)
		{
			sum = Mix(sum, 4);
		}

		return sum;
	}

	/// <summary>A value and its children, by a method that takes the reader by ref, as STM's directives read theirs.</summary>
	private static int ReadValue(ref Utf8JsonReader reader, int depth)
	{
		var sum = Mix(depth, reader.CurrentDepth);
		switch (reader.TokenType)
		{
			case JsonTokenType.StartObject:
				while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
				{
					sum = Mix(sum, Text(reader.GetString()!));
					sum = Mix(sum, reader.ValueTextEquals("rotate") ? 3 : 4);
					reader.Read();
					sum = Mix(sum, ReadValue(ref reader, depth + 1));
				}

				return sum;
			case JsonTokenType.StartArray:
				var count = 0;
				while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
				{
					sum = Mix(sum, ReadValue(ref reader, depth + 1));
					count++;
				}

				return Mix(sum, count);
			case JsonTokenType.String:
				return Mix(sum, Text(reader.GetString()!));
			case JsonTokenType.Number:
				sum = Mix(sum, reader.TryGetDouble(out var number) ? 5 : 6);
				sum = Mix(sum, double.IsFinite(number) ? (int)(number * 1000 % 1000003) : number > 0 ? 7 : 8);
				sum = Mix(sum, reader.TryGetInt32(out var whole) ? whole : -1);
				return Mix(sum, reader.ValueSpan.Length);
			case JsonTokenType.True:
			case JsonTokenType.False:
				return Mix(sum, reader.GetBoolean() ? 9 : 10);
			default:
				return Mix(sum, 11);
		}
	}

	/// <summary>An icon set as STM's IconifyReader reads one: the properties it knows, and the rest skipped.</summary>
	private static int Icons(string json)
	{
		var bytes = Encoding.UTF8.GetBytes(json);
		var reader = new Utf8JsonReader(bytes, new JsonReaderOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true, MaxDepth = 16 });
		var sum = 0;
		Expect(ref reader, JsonTokenType.StartObject);
		while (Next(ref reader) == JsonTokenType.PropertyName)
		{
			var property = reader.GetString();
			reader.Read();
			switch (property)
			{
				case "prefix":
					sum = Mix(sum, Text(reader.GetString()!));
					break;
				case "width":
					sum = Mix(sum, (int)(reader.GetDouble() * 10));
					break;
				case "icons":
					sum = Mix(sum, ReadIcons(ref reader));
					break;
				default:
					reader.Skip();
					sum = Mix(sum, reader.CurrentDepth);
					break;
			}
		}

		return Mix(sum, reader.TokenType == JsonTokenType.EndObject ? 12 : 13);
	}

	private static int ReadIcons(ref Utf8JsonReader reader)
	{
		var sum = 0;
		while (Next(ref reader) == JsonTokenType.PropertyName)
		{
			sum = Mix(sum, Text(reader.GetString()!));
			reader.Read();
			if (reader.TokenType != JsonTokenType.StartObject)
			{
				reader.Skip();
				continue;
			}

			while (Next(ref reader) == JsonTokenType.PropertyName)
			{
				var property = reader.GetString();
				var token = Next(ref reader);
				if (property == "rotate" && token == JsonTokenType.Number && reader.TryGetInt32(out var rotate))
					sum = Mix(sum, rotate);
				else if (property == "hFlip" && token == JsonTokenType.True)
					sum = Mix(sum, reader.GetBoolean() ? 14 : 15);
				else if (property == "body")
					sum = Mix(sum, Text(reader.GetString()!));
				else
					sum = Mix(sum, reader.TrySkip() ? reader.CurrentDepth : -2);
			}
		}

		return sum;
	}

	private static JsonTokenType Next(ref Utf8JsonReader reader) => reader.Read() ? reader.TokenType : throw new JsonException("The JSON ends early.");

	private static void Expect(ref Utf8JsonReader reader, JsonTokenType type)
	{
		if (Next(ref reader) != type)
			throw new JsonException("The icon set is not an object.");
	}

	/// <summary>Each member of a property's value, and GetInt32 of a number that is not an int.</summary>
	private static int Members(string json)
	{
		var sum = 0;
		var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(json));
		while (reader.Read())
		{
			sum = Mix(sum, (int)reader.TokenType);
			if (reader.TokenType == JsonTokenType.Number)
			{
				sum = Mix(sum, (int)(reader.GetDouble() * 100));
				try
				{
					sum = Mix(sum, reader.GetInt32());
				}
				catch (FormatException)
				{
					sum = Mix(sum, 16);
				}
			}
		}

		return sum;
	}

	/// <summary>The tokens of a text up to its end or the JsonException it throws.</summary>
	private static int Tokens(string text, JsonReaderOptions options)
	{
		var sum = 0;
		var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(text), options);
		try
		{
			while (reader.Read())
				sum = Mix(sum, (int)reader.TokenType * 10 + reader.CurrentDepth);
			return Mix(sum, 17);
		}
		catch (JsonException)
		{
			return Mix(sum, 18);
		}
	}

	/// <summary>Which exception a getter of the wrong token throws: GetString, GetBoolean, GetDouble, GetInt32 or ValueTextEquals.</summary>
	private static int Failure(ref Utf8JsonReader reader, int getter)
	{
		try
		{
			switch (getter)
			{
				case 0:
					return Text(reader.GetString() ?? "null");
				case 1:
					return reader.GetBoolean() ? 19 : 20;
				case 2:
					return (int)reader.GetDouble();
				case 3:
					return reader.GetInt32();
				default:
					return reader.ValueTextEquals("x") ? 21 : 22;
			}
		}
		catch (InvalidOperationException)
		{
			return 23;
		}
		catch (FormatException)
		{
			return 24;
		}
	}

	/// <summary>An element and its children, as STM's cli reads its config file.</summary>
	private static int Walk(JsonElement element)
	{
		switch (element.ValueKind)
		{
			case JsonValueKind.Object:
				var sum = 25;
				foreach (var property in element.EnumerateObject())
				{
					sum = Mix(sum, Text(property.Name));
					sum = Mix(sum, Walk(property.Value));
				}

				return sum;
			case JsonValueKind.Array:
				var items = 26;
				foreach (var item in element.EnumerateArray())
					items = Mix(items, Walk(item));
				return items;
			case JsonValueKind.String:
				return Text(element.GetString()!);
			case JsonValueKind.Number:
				var number = element.GetDouble();
				return double.IsFinite(number) ? (int)(number * 1000 % 1000003) : 27;
			default:
				return (int)element.ValueKind;
		}
	}

	private static int Text(string text)
	{
		var sum = text.Length;
		foreach (var c in text)
			sum = Mix(sum, c);
		return sum;
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
