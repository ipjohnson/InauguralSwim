using System.Globalization;
using System.Text;
using System.Text.Json;
using FeatureDocument = InauguralSwim.Features.JsonDocument;
using FeatureDocumentOptions = InauguralSwim.Features.JsonDocumentOptions;
using FeatureElement = InauguralSwim.Features.JsonElement;
using FeatureOptions = InauguralSwim.Features.JsonReaderOptions;
using FeatureReader = InauguralSwim.Features.Utf8JsonReader;

namespace InauguralSwim.Tests;

/// <summary>
/// Holds the features utf8_json_reader and json_reader_options to .NET's Utf8JsonReader and JsonReaderOptions, and the
/// features json_document, json_document_options, json_element, json_property and the enumerators to .NET's JsonDocument.
/// </summary>
public sealed partial class CSharpFeatureTests
{
	/// <summary>JSON of nested objects and arrays, escapes, numbers, comments, trailing commas and invalid input.</summary>
	private static readonly string[] JsonTexts =
	[
		"", "  ", "{}", "[]", "1", "-0", "\"\"", "true", "false", "null", "{\"a\":[1,{\"b\":null}],\"c\":{\"d\":{}}}",
		"{\"a\":[1,{\"b\":2}],\"c\":3.5,\"d\":\"x\\u0041\",\"e\":true}", "[[[]],[[]],{}]",
		"[\"a\\u0041\\n\\\"\\\\\\/\\b\\f\\r\\t\"]", "[\"\\uD83D\\uDE00\",\"\\ud83d\\ude00\",\"é😀\",\"aé😀\"]", "[\"\\uD800\"]",
		"[\"\\uDE00\\uD83D\"]", "[\"\\uD800\\u0041\"]", "[\"\\uD800x\"]", "{\"\\u0061\":\"\",\"a\":\"a\"}",
		"[1.0,1e2,1E0,10e-1,2147483647,2147483648,-2147483648,-2147483649,1.5,-1.5E+3,0.1,5e-324,1e-400,1e400,-1e400,12345678901234567890]",
		"[0,-0,0.0,-0.0e0,9007199254740993,1.7976931348623157e308,1.7976931348623159e308]",
		"[1,2,]", "{\"a\":1,}", "{\"a\":1} x", "{\"a\":1}  ", "01", "-01", "1.", ".5", "1e", "1e+", "-", "[-]", "[+1]", "[0x1]",
		"\"a\\x\"", "\"a\tb\"", "\"\\u12G4\"", "[\"\\u00\"]", "[\"\\", "\"abc", "tru", "nul", "truex", "[truex]", "nullnull", "1 2",
		"[1 2]", "{\"a\" 1}", "{\"a\":}", "{1:2}", "[}", "{]", "[", "[1", "{\"a\":1", "[true", "[\"a\"", "{\"a\"", "{\"a\":",
		"[1}", "{\"a\":1]", "[1,}", "{\"a\":1,]", "[1]]", "{\"a\":1}}", "[1,,2]", "[,]", "{,}", "1.5.2", "1e5e", "[NaN]",
		"[Infinity]", "\uFEFF[1]", "// c\n[1]", "[1 /* x */ ,2]", "/* only */", "[1]//x", "[1]/*", "{\"a\":1 //c\n}",
		"{\"a\":/*d*/1}", "{/*c*/\"a\":1}", "[/*c*/1]", "[1/*c*/]", "[1,/*c*/]", "[1,/*c*/,2]", "{\"a\"/*c*/:1}", "[1//c\r]",
		"[1//c\u2028]", "[1/*\u2029*/]", "[1]/", "/", "[1,2/", "[1]/*/", "//x", "/**/[1]/**/", "[[1]]", "[[[1]]]",
		"{\"a\":{\"b\":{\"c\":1}}}", "{\"a\":/*c*/[1,2],\"b\":2}", "[\"x\",1.5,null,true,\"\\ud800\"]",
		"[1/*c*/2]", "{\"a\":1/*c*/\"b\":2}", "[1/*c*/,,2]", "[1/*c*//*d*/{}]", "1/*c*/2",
	];

	/// <summary>The bytes of JSON that is not UTF-8, in a string and outside one.</summary>
	private static readonly byte[][] JsonBytes =
	[
		[(byte)'[', (byte)'"', 0xFF, (byte)'"', (byte)']'], [(byte)'[', (byte)'"', 0xC3, (byte)'"', (byte)']'],
		[(byte)'[', (byte)'"', 0xED, 0xA0, 0x80, (byte)'"', (byte)']'], [(byte)'[', (byte)'"', 0xC0, 0xAF, (byte)'"', (byte)']'],
		[(byte)'[', (byte)'"', 0xF4, 0x90, 0x80, 0x80, (byte)'"', (byte)']'], [(byte)'[', (byte)'"', 0xF0, 0x9F, 0x98, 0x80, (byte)'"', (byte)']'],
		[(byte)'[', 0xFF, (byte)']'], [0xEF, 0xBB, 0xBF, (byte)'1'],
	];

	/// <summary>The reader's options of the tests: .NET's default, comments skipped with trailing commas, comments allowed, and a depth of 2.</summary>
	private static readonly (JsonCommentHandling Comments, bool TrailingCommas, int Depth)[] JsonOptions =
		[(JsonCommentHandling.Disallow, false, 0), (JsonCommentHandling.Skip, true, 0), (JsonCommentHandling.Allow, true, 0), (JsonCommentHandling.Disallow, false, 2)];

	/// <summary>
	/// The feature utf8_json_reader reads each token .NET's reads, with its type, depth and ValueSpan, gives what GetString,
	/// GetBoolean, GetDouble, TryGetDouble, GetInt32, TryGetInt32 and ValueTextEquals give or the exception they throw, and
	/// throws JsonException at the token where .NET's throws, under each set of options.
	/// </summary>
	[VerifyTest]
	public void TheFeatureUtf8JsonReaderReadsWhatUtf8JsonReaderReads()
	{
		var differ = new List<string>();
		foreach (var bytes in JsonTexts.Select(Encoding.UTF8.GetBytes).Concat(JsonBytes))
		{
			foreach (var options in JsonOptions)
			{
				var expected = NetTokens(bytes, options, -1, true);
				var actual = FeatureTokens(bytes, options, -1, true);
				if (actual != expected)
					differ.Add($"{ShowJson(bytes)} with {options}: the feature reads {actual}, and .NET reads {expected}.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>Skip and TrySkip at each token of each input go where .NET's go, and the reader reads on from there as .NET's does.</summary>
	[VerifyTest]
	public void TheFeatureUtf8JsonReaderSkipsWhatUtf8JsonReaderSkips()
	{
		var differ = new List<string>();
		foreach (var bytes in JsonTexts.Select(Encoding.UTF8.GetBytes))
		{
			foreach (var options in JsonOptions)
			{
				for (var at = 0; at < 24; at++)
				{
					var expected = NetTokens(bytes, options, at, false);
					var actual = FeatureTokens(bytes, options, at, false);
					if (actual != expected)
						differ.Add($"{ShowJson(bytes)} with {options}, skipped at {at}: the feature reads {actual}, and .NET reads {expected}.");
				}
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The feature utf8_json_reader reads every text of up to four of JSON's chars, and 30,000 longer ones made at random
	/// from them and from literals, numbers and escapes, as .NET's does, under each set of options: the same tokens, and a
	/// JsonException at the same token.
	/// </summary>
	[VerifyTest]
	public void TheFeatureUtf8JsonReaderReadsShortAndRandomTextsAsUtf8JsonReader()
	{
		char[] alphabet = ['{', '}', '[', ']', '"', ':', ',', '1', '0', '-', '.', 'e', 't', '\\', '/', '*', ' ', '\n'];
		string[] pieces = ["true", "null", "false", "\\u00e9", "\\ud83d", "1e5", "\"ab\"", "-0.5", "//", "/*", "*/", "\"k\":", "é", "{", "}", "[", "]", ","];
		var texts = new List<string>();
		for (var length = 1; length <= 4; length++)
			texts.AddRange(Words(alphabet, length));
		var random = new Random(1234);
		for (var i = 0; i < 30000; i++)
		{
			var text = new StringBuilder();
			var count = random.Next(3, 12);
			for (var j = 0; j < count; j++)
				text.Append(random.Next(3) == 0 ? pieces[random.Next(pieces.Length)] : alphabet[random.Next(alphabet.Length)].ToString());
			texts.Add(text.ToString());
		}

		var differ = new List<string>();
		foreach (var text in texts)
		{
			var bytes = Encoding.UTF8.GetBytes(text);
			foreach (var options in JsonOptions)
			{
				var expected = NetTokens(bytes, options, -1, false);
				var actual = FeatureTokens(bytes, options, -1, false);
				if (actual != expected)
					differ.Add($"{ShowJson(bytes)} with {options}: the feature reads {actual}, and .NET reads {expected}.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// A copy of the feature's reader reads on from where it was made, apart from the reader it was copied from, as .NET's
	/// does, and a reader of no options, a JsonReaderOptions of each value of its setters, and the zero reader are .NET's.
	/// </summary>
	[VerifyTest]
	public void TheFeatureUtf8JsonReaderCopiesAndItsOptionsAreUtf8JsonReaders()
	{
		var bytes = Encoding.UTF8.GetBytes("{\"a\":[1,2],\"b\":3}");
		var net = new Utf8JsonReader(bytes);
		var feature = new FeatureReader(bytes, new FeatureOptions());
		net.Read();
		net.Read();
		feature.Read();
		feature.Read();
		var netCopy = net;
		var featureCopy = feature;
		netCopy.Read();
		netCopy.Skip();
		featureCopy.Read();
		featureCopy.Skip();
		$"{net.TokenType} {net.CurrentDepth} {netCopy.TokenType} {netCopy.CurrentDepth}".Should().Be($"{feature.TokenType} {feature.CurrentDepth} {featureCopy.TokenType} {featureCopy.CurrentDepth}");

		var differ = new List<string>();
		foreach (var depth in new[] { -1, 0, 1, 64, int.MaxValue })
		{
			var expected = Thrown(() => new JsonReaderOptions { MaxDepth = depth }.MaxDepth);
			var actual = Thrown(() => new FeatureOptions { MaxDepth = depth }.MaxDepth);
			if (actual != expected)
				differ.Add($"MaxDepth = {depth}: the feature gives {actual}, and .NET gives {expected}.");
			expected = Thrown(() => new JsonDocumentOptions { MaxDepth = depth }.MaxDepth);
			actual = Thrown(() => new FeatureDocumentOptions { MaxDepth = depth }.MaxDepth);
			if (actual != expected)
				differ.Add($"The document's MaxDepth = {depth}: the feature gives {actual}, and .NET gives {expected}.");
		}

		for (var comments = 0; comments <= 3; comments++)
		{
			var handling = (JsonCommentHandling)comments;
			var expected = Thrown(() => (int)new JsonReaderOptions { CommentHandling = handling }.CommentHandling);
			var actual = Thrown(() => (int)new FeatureOptions { CommentHandling = handling }.CommentHandling);
			if (actual != expected)
				differ.Add($"CommentHandling = {comments}: the feature gives {actual}, and .NET gives {expected}.");
			expected = Thrown(() => (int)new JsonDocumentOptions { CommentHandling = handling }.CommentHandling);
			actual = Thrown(() => (int)new FeatureDocumentOptions { CommentHandling = handling }.CommentHandling);
			if (actual != expected)
				differ.Add($"The document's CommentHandling = {comments}: the feature gives {actual}, and .NET gives {expected}.");
		}

		var zero = new FeatureReader();
		var none = default(Utf8JsonReader);
		$"{zero.TokenType} {zero.CurrentDepth} {zero.ValueSpan.Length}".Should().Be($"{none.TokenType} {none.CurrentDepth} {none.ValueSpan.Length}");
		differ.Should().BeEmpty(string.Join('\n', differ));
	}

	/// <summary>
	/// The feature json_document parses what JsonDocument.Parse parses, of a string and of bytes, or throws its exception,
	/// and each element gives the kind, the text, the number, the properties and the items .NET's gives, or throws where
	/// .NET's throws for an element of another kind.
	/// </summary>
	[VerifyTest]
	public void TheFeatureJsonDocumentWalksWhatJsonDocumentWalks()
	{
		(JsonCommentHandling Comments, bool TrailingCommas, int Depth)[] options =
			[(JsonCommentHandling.Disallow, false, 0), (JsonCommentHandling.Skip, true, 0), (JsonCommentHandling.Disallow, false, 2)];
		var differ = new List<string>();
		var texts = JsonTexts.Append("\ud800").Append("[\"a\",\"\ud83d\"]").Append("{\"a\":1,\"a\":2}");
		foreach (var text in texts)
		{
			foreach (var (comments, trailingCommas, depth) in options)
			{
				var expected = JsonOutcome(() =>
				{
					using var document = JsonDocument.Parse(text, new JsonDocumentOptions { CommentHandling = comments, AllowTrailingCommas = trailingCommas, MaxDepth = depth });
					return NetWalk(document.RootElement);
				});
				var actual = JsonOutcome(() =>
				{
					using var document = FeatureDocument.Parse(text, new FeatureDocumentOptions { CommentHandling = comments, AllowTrailingCommas = trailingCommas, MaxDepth = depth });
					return FeatureWalk(document.RootElement);
				});
				if (actual != expected)
					differ.Add($"{Show(text)} with {(comments, trailingCommas, depth)}: the feature walks {actual}, and .NET walks {expected}.");
			}
		}

		foreach (var bytes in JsonBytes)
		{
			var expected = JsonOutcome(() => NetWalk(JsonDocument.Parse(bytes).RootElement));
			var actual = JsonOutcome(() => FeatureWalk(FeatureDocument.Parse(bytes, new FeatureDocumentOptions()).RootElement));
			if (actual != expected)
				differ.Add($"{ShowJson(bytes)}: the feature walks {actual}, and .NET walks {expected}.");
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>
	/// The zero element, the members of a disposed document and its elements, and an enumerator walked twice, moved past its
	/// end, or read before its first MoveNext give what .NET's give or throw its exception.
	/// </summary>
	[VerifyTest]
	public void TheFeatureJsonDocumentDisposesAndEnumeratesAsJsonDocument()
	{
		const string Text = "{\"a\":1,\"b\":\"t\",\"c\":[true,[2]]}";
		using var net = JsonDocument.Parse(Text);
		using var feature = FeatureDocument.Parse(Text, new FeatureDocumentOptions());
		var netRoot = net.RootElement;
		var featureRoot = feature.RootElement;
		var differ = new List<string>();
		void Compare(string call, Func<object?> expected, Func<object?> actual)
		{
			var (want, got) = (JsonOutcome(() => System.Convert.ToString(expected(), CultureInfo.InvariantCulture) ?? "null"), JsonOutcome(() => System.Convert.ToString(actual(), CultureInfo.InvariantCulture) ?? "null"));
			if (want != got)
				differ.Add($"{call}: the feature gives {got}, and .NET gives {want}.");
		}

		Compare("the zero's ValueKind", () => default(JsonElement).ValueKind, () => (JsonValueKind)(int)default(FeatureElement).ValueKind);
		Compare("the zero's GetString", () => default(JsonElement).GetString(), () => default(FeatureElement).GetString());
		Compare("the zero's EnumerateArray", () => default(JsonElement).EnumerateArray().MoveNext(), () => default(FeatureElement).EnumerateArray().MoveNext());
		Compare("two walks", () =>
		{
			var properties = netRoot.EnumerateObject();
			var count = 0;
			foreach (var _ in properties)
				count++;
			foreach (var _ in properties)
				count++;
			return count;
		}, () =>
		{
			var properties = featureRoot.EnumerateObject();
			var count = 0;
			foreach (var _ in properties)
				count++;
			foreach (var _ in properties)
				count++;
			return count;
		});
		Compare("past the end", () =>
		{
			var items = netRoot.EnumerateObject().Last().Value.EnumerateArray();
			while (items.MoveNext())
			{
			}

			return items.MoveNext();
		}, () =>
		{
			var items = featureRoot.EnumerateObject().GetEnumerator();
			items.MoveNext();
			items.MoveNext();
			items.MoveNext();
			var array = items.Current.Value.EnumerateArray();
			while (array.MoveNext())
			{
			}

			return array.MoveNext();
		});
		Compare("Current before MoveNext", () => netRoot.EnumerateObject().Current.Name, () => featureRoot.EnumerateObject().Current.Name);
		net.Dispose();
		feature.Dispose();
		Compare("ValueKind after Dispose", () => netRoot.ValueKind, () => (JsonValueKind)(int)featureRoot.ValueKind);
		Compare("GetString after Dispose", () => netRoot.GetString(), () => featureRoot.GetString());
		Compare("RootElement after Dispose", () => net.RootElement.ValueKind, () => (JsonValueKind)(int)feature.RootElement.ValueKind);
		Compare("Dispose twice", () =>
		{
			net.Dispose();
			return 0;
		}, () =>
		{
			feature.Dispose();
			return 0;
		});
		differ.Should().BeEmpty(string.Join('\n', differ));
	}

	/// <summary>
	/// The tokens .NET's reader reads, each with what its getters give when <paramref name="getters"/>, a Skip at the token
	/// of index <paramref name="skipAt"/>, and the end or the exception it throws. NetTokens and FeatureTokens are the same
	/// code, because a ref struct is not a type argument.
	/// </summary>
	private static string NetTokens(byte[] bytes, (JsonCommentHandling Comments, bool TrailingCommas, int Depth) options, int skipAt, bool getters)
	{
		var reader = new Utf8JsonReader(bytes, new JsonReaderOptions { CommentHandling = options.Comments, AllowTrailingCommas = options.TrailingCommas, MaxDepth = options.Depth });
		var tokens = new StringBuilder();
		try
		{
			for (var index = 0; reader.Read(); index++)
			{
				tokens.Append(CultureInfo.InvariantCulture, $"{reader.TokenType}@{reader.CurrentDepth}:{System.Convert.ToHexString(reader.ValueSpan)}");
				if (getters)
					NetGetters(ref reader, tokens);

				if (index == skipAt)
				{
					reader.Skip();
					tokens.Append(CultureInfo.InvariantCulture, $" skip {reader.TokenType}@{reader.CurrentDepth}");
				}

				tokens.Append(' ');
			}

			return tokens + $"end {reader.TokenType}";
		}
		catch (Exception exception) when (exception is JsonException or InvalidOperationException)
		{
			return tokens + $"!{(exception is JsonException ? nameof(JsonException) : exception.GetType().Name)}";
		}
	}

	private static string FeatureTokens(byte[] bytes, (JsonCommentHandling Comments, bool TrailingCommas, int Depth) options, int skipAt, bool getters)
	{
		var reader = new FeatureReader(bytes, new FeatureOptions { CommentHandling = options.Comments, AllowTrailingCommas = options.TrailingCommas, MaxDepth = options.Depth });
		var tokens = new StringBuilder();
		try
		{
			for (var index = 0; reader.Read(); index++)
			{
				tokens.Append(CultureInfo.InvariantCulture, $"{reader.TokenType}@{reader.CurrentDepth}:{System.Convert.ToHexString(reader.ValueSpan)}");
				if (getters)
					FeatureGetters(ref reader, tokens);

				if (index == skipAt)
				{
					if (skipAt % 2 == 0)
						reader.Skip();
					else
						reader.TrySkip();
					tokens.Append(CultureInfo.InvariantCulture, $" skip {reader.TokenType}@{reader.CurrentDepth}");
				}

				tokens.Append(' ');
			}

			return tokens + $"end {reader.TokenType}";
		}
		catch (Exception exception) when (exception is JsonException or InvalidOperationException)
		{
			return tokens + $"!{(exception is JsonException ? nameof(JsonException) : exception.GetType().Name)}";
		}
	}

	/// <summary>What each getter of .NET's reader gives at its token, or the name of the exception it throws.</summary>
	private static void NetGetters(ref Utf8JsonReader reader, StringBuilder into)
	{
		for (var getter = 0; getter < 10; getter++)
		{
			try
			{
				into.Append(getter switch
				{
					0 => Show(reader.GetString()),
					1 => $"{reader.GetBoolean()}",
					2 => $"{BitConverter.DoubleToInt64Bits(reader.GetDouble())}",
					3 => $"{reader.GetInt32()}",
					4 => reader.TryGetDouble(out var number) ? $"{BitConverter.DoubleToInt64Bits(number)}" : "no double",
					5 => reader.TryGetInt32(out var whole) ? $"{whole}" : "no int",
					6 => $"{reader.ValueTextEquals("a")}",
					7 => $"{reader.ValueTextEquals("")}",
					8 => $"{reader.ValueTextEquals("aé😀")}",
					_ => $"{reader.ValueTextEquals((string?)null)}",
				});
			}
			catch (Exception exception) when (exception is InvalidOperationException or FormatException)
			{
				into.Append('!').Append(exception.GetType().Name);
			}

			into.Append(',');
		}
	}

	/// <summary>What each getter of the feature's reader gives at its token, or the name of the exception it throws.</summary>
	private static void FeatureGetters(ref FeatureReader reader, StringBuilder into)
	{
		for (var getter = 0; getter < 10; getter++)
		{
			try
			{
				into.Append(getter switch
				{
					0 => Show(reader.GetString()),
					1 => $"{reader.GetBoolean()}",
					2 => $"{BitConverter.DoubleToInt64Bits(reader.GetDouble())}",
					3 => $"{reader.GetInt32()}",
					4 => reader.TryGetDouble(out var number) ? $"{BitConverter.DoubleToInt64Bits(number)}" : "no double",
					5 => reader.TryGetInt32(out var whole) ? $"{whole}" : "no int",
					6 => $"{reader.ValueTextEquals("a")}",
					7 => $"{reader.ValueTextEquals("")}",
					8 => $"{reader.ValueTextEquals("aé😀")}",
					_ => $"{reader.ValueTextEquals(null)}",
				});
			}
			catch (Exception exception) when (exception is InvalidOperationException or FormatException)
			{
				into.Append('!').Append(exception.GetType().Name);
			}

			into.Append(',');
		}
	}

	private static string NetWalk(JsonElement element) => element.ValueKind switch
	{
		JsonValueKind.Object => "{" + string.Concat(element.EnumerateObject().Select(property => $"{Show(property.Name)}={NetWalk(property.Value)};")) + "}",
		JsonValueKind.Array => "[" + string.Concat(element.EnumerateArray().Select(item => NetWalk(item) + ";")) + "]",
		var kind => $"{kind} {JsonOutcome(() => Show(element.GetString()))} {JsonOutcome(() => BitConverter.DoubleToInt64Bits(element.GetDouble()))} {JsonOutcome(() => element.EnumerateObject().MoveNext())} {JsonOutcome(() => element.EnumerateArray().MoveNext())}",
	};

	private static string FeatureWalk(FeatureElement element)
	{
		switch ((JsonValueKind)(int)element.ValueKind)
		{
			case JsonValueKind.Object:
				var properties = new StringBuilder("{");
				foreach (var property in element.EnumerateObject())
					properties.Append(CultureInfo.InvariantCulture, $"{Show(property.Name)}={FeatureWalk(property.Value)};");
				return properties.Append('}').ToString();
			case JsonValueKind.Array:
				var items = new StringBuilder("[");
				foreach (var item in element.EnumerateArray())
					items.Append(FeatureWalk(item)).Append(';');
				return items.Append(']').ToString();
			default:
				return $"{(JsonValueKind)(int)element.ValueKind} {JsonOutcome(() => Show(element.GetString()))} {JsonOutcome(() => BitConverter.DoubleToInt64Bits(element.GetDouble()))} {JsonOutcome(() => element.EnumerateObject().MoveNext())} {JsonOutcome(() => element.EnumerateArray().MoveNext())}";
		}
	}

	/// <summary>What a call gives, or the name of the exception it throws, .NET's JsonReaderException as JsonException.</summary>
	private static string JsonOutcome<T>(Func<T> call)
	{
		try
		{
			return $"({System.Convert.ToString(call(), CultureInfo.InvariantCulture)})";
		}
		catch (Exception exception) when (exception is JsonException or InvalidOperationException or FormatException or ArgumentException)
		{
			return $"!{(exception is JsonException ? nameof(JsonException) : exception.GetType().Name)}";
		}
	}

	private static string ShowJson(byte[] bytes) => Show(Encoding.UTF8.GetString(bytes));
}
