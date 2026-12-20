using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using F = InauguralSwim.Features;

namespace InauguralSwim.Tests;

/// <summary>
/// Holds the features utf8_json_writer, json_writer_options, java_script_encoder, memory_stream, string_writer,
/// string_reader and array_pool to the members of .NET they replace.
/// </summary>
public sealed partial class CSharpFeatureTests
{
	private static readonly string?[] JsonWriterTexts =
	[
		null, "", "a", "plain text", "quote\"back\\slash/", "<tag>&'+`", "\b\f\n\r\t", Chars(0x01, 0x1F, 0x7F, 0x80, 0xA0, 0xE9),
		Chars(0x2028, 0x2029, 0xFEFF, 0xAD, 0x378, 0xE000, 0xFFFF, 0x3000, 0x20AC), Chars('x', 0xD83D, 0xDE00, 'y'), Chars(0xD800), Chars('a', 0xDC00, 0xD800, 'b'),
		new string('w', 300) + Chars(0x4E2D, 0x6587),
	];

	private static readonly double[] JsonDoubles =
	[
		0.0, -0.0, 0.1, 1.5e-7, 1e21, 123456.789, -2.5, double.MaxValue, double.Epsilon, 1e15, double.NaN, double.PositiveInfinity, double.NegativeInfinity,
	];

	/// <summary>
	/// The feature utf8_json_writer writes what Utf8JsonWriter writes for runs of random calls of each member, under
	/// options of each encoder, indented or not, without validation and of a max depth, into an ArrayBufferWriter&lt;byte&gt;
	/// and into a stream, with the bytes it wrote and its CurrentDepth after each, its BytesPending, BytesCommitted and
	/// output after each into a stream and after each Flush, and throws .NET's exceptions with .NET's messages.
	/// </summary>
	[VerifyTest]
	public void TheFeatureUtf8JsonWriterWritesWhatUtf8JsonWriterWrites()
	{
		var differ = new List<string>();
		for (var seed = 0; seed < 400 && differ.Count == 0; seed++)
		{
			var random = new Random(seed);
			var (expectedOptions, actualOptions) = WriterOptions(seed % 8);
			var expectedBuffer = new ArrayBufferWriter<byte>();
			var actualBuffer = new F.ArrayBufferWriter();
			var expectedStream = new System.IO.MemoryStream();
			var actualStream = new F.MemoryStream();
			var toStream = seed % 3 == 0;
			var expected = toStream ? new Utf8JsonWriter(expectedStream, expectedOptions) : new Utf8JsonWriter(expectedBuffer, expectedOptions);
			var actual = toStream ? new F.Utf8JsonWriter(actualStream, actualOptions) : new F.Utf8JsonWriter(actualBuffer, actualOptions);
			string Written() => toStream ? Encoding.UTF8.GetString(expectedStream.ToArray()) : Encoding.UTF8.GetString(expectedBuffer.WrittenSpan);
			string WrittenByFeature() => toStream ? Encoding.UTF8.GetString(actualStream.ToArray()) : Encoding.UTF8.GetString(actualBuffer.WrittenSpan);
			for (var step = 0; step < 60 && differ.Count == 0; step++)
			{
				var call = random.Next(20);
				var name = random.Next(30) == 0 ? null : JsonWriterTexts[1 + random.Next(JsonWriterTexts.Length - 1)];
				var text = JsonWriterTexts[random.Next(JsonWriterTexts.Length)];
				var number = random.Next(-1000, 1000);
				var wide = (long)number * 10_000_000_000L;
				var real = JsonDoubles[random.Next(JsonDoubles.Length)];
				var flag = random.Next(2) == 0;
				var want = WriterOutcome(() => JsonCall(expected, call, name!, text, number, wide, real, flag));
				var got = WriterOutcome(() => JsonCall(actual, call, name!, text, number, wide, real, flag));
				// .NET's writer commits to a buffer writer whenever the memory it took runs out, and the feature's at Flush, so
				// their counts and output are held equal for a buffer writer after Flush and at the end.
				var compared = toStream || call == 19;
				want += $" {expected.BytesPending + expected.BytesCommitted} {expected.CurrentDepth}" + (compared ? $" {expected.BytesPending} {expected.BytesCommitted}: {Written()}" : "");
				got += $" {actual.BytesPending + actual.BytesCommitted} {actual.CurrentDepth}" + (compared ? $" {actual.BytesPending} {actual.BytesCommitted}: {WrittenByFeature()}" : "");
				if (got != want)
					differ.Add($"Seed {seed}, step {step}, call {call}: the feature gives {got}\nand Utf8JsonWriter gives {want}");
			}

			expected.Dispose();
			actual.Dispose();
			if (differ.Count == 0 && WrittenByFeature() != Written())
				differ.Add($"Seed {seed}: after Dispose the feature gives {WrittenByFeature()}\nand Utf8JsonWriter gives {Written()}");
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(5)));
	}

	/// <summary>
	/// The feature utf8_json_writer escapes each UTF-16 unit that is not a surrogate as Utf8JsonWriter does, in a string
	/// and in a property name, with no encoder, with JavaScriptEncoder.Default and with UnsafeRelaxedJsonEscaping.
	/// </summary>
	[VerifyTest]
	public void TheFeatureUtf8JsonWriterEscapesEachCharAsUtf8JsonWriterDoes()
	{
		var differ = new List<string>();
		for (var options = 0; options < 3; options++)
		{
			var (expectedOptions, actualOptions) = WriterOptions(options);
			for (var unit = 0; unit <= char.MaxValue && differ.Count < 20; unit++)
			{
				if (char.IsSurrogate((char)unit))
					continue;
				var text = ((char)unit).ToString();
				var expectedBuffer = new ArrayBufferWriter<byte>();
				var actualBuffer = new F.ArrayBufferWriter();
				using (var expected = new Utf8JsonWriter(expectedBuffer, expectedOptions))
				{
					expected.WriteStartObject();
					expected.WriteString(text, text);
					expected.WriteEndObject();
				}

				using (var actual = new F.Utf8JsonWriter(actualBuffer, actualOptions))
				{
					actual.WriteStartObject();
					actual.WriteString(text, text);
					actual.WriteEndObject();
				}

				var want = Encoding.UTF8.GetString(expectedBuffer.WrittenSpan);
				var got = Encoding.UTF8.GetString(actualBuffer.WrittenSpan);
				if (got != want)
					differ.Add($"Options {options}, U+{unit:X4}: the feature writes {got}, and Utf8JsonWriter writes {want}.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ));
	}

	/// <summary>The feature json_writer_options gives the members of JsonWriterOptions, and throws where its MaxDepth does.</summary>
	[VerifyTest]
	public void TheFeatureJsonWriterOptionsGivesTheMembersOfJsonWriterOptions()
	{
		var zero = new F.JsonWriterOptions();
		var made = zero.WithIndented(true).WithSkipValidation(true).WithMaxDepth(7).WithEncoder(F.JavaScriptEncoder.UnsafeRelaxedJsonEscaping);
		var net = new JsonWriterOptions { Indented = true, SkipValidation = true, MaxDepth = 7 };
		zero.Indented.Should().BeFalse();
		zero.SkipValidation.Should().BeFalse();
		zero.MaxDepth.Should().Be(new JsonWriterOptions().MaxDepth);
		zero.Encoder.Should().BeNull();
		made.Indented.Should().Be(net.Indented);
		made.SkipValidation.Should().Be(net.SkipValidation);
		made.MaxDepth.Should().Be(net.MaxDepth);
		made.Encoder!.Relaxed.Should().BeTrue();
		F.JavaScriptEncoder.Default.Relaxed.Should().BeFalse();
		WriterOutcome(() => zero.WithMaxDepth(-1)).Split(':')[0].Should().Be(WriterOutcome(() => new JsonWriterOptions { MaxDepth = -1 }).Split(':')[0]);
	}

	/// <summary>
	/// The feature memory_stream gives what MemoryStream gives for runs of random writes, reads, moves of the position past
	/// the end and back, copies and Dispose, from empty, from a capacity and over an array, with its length, position,
	/// capacity and bytes after each, and throws the exception MemoryStream throws.
	/// </summary>
	[VerifyTest]
	public void TheFeatureMemoryStreamGivesWhatMemoryStreamGives()
	{
		var differ = new List<string>();
		for (var seed = 0; seed < 300 && differ.Count == 0; seed++)
		{
			var random = new Random(seed);
			var start = new byte[random.Next(0, 20)];
			random.NextBytes(start);
			var capacity = random.Next(-1, 600);
			var made = seed % 3;
			var expectedMade = StreamOutcome(() => made switch
			{
				0 => new System.IO.MemoryStream(),
				1 => new System.IO.MemoryStream(capacity),
				_ => new System.IO.MemoryStream((byte[])start.Clone()),
			});
			var actualMade = StreamOutcome(() => made switch
			{
				0 => new F.MemoryStream(),
				1 => new F.MemoryStream(capacity),
				_ => new F.MemoryStream((byte[])start.Clone()),
			});
			var (wantMade, gotMade) = (expectedMade.Value is null ? expectedMade.Text : "made", actualMade.Value is null ? actualMade.Text : "made");
			if (gotMade != wantMade)
				differ.Add($"Seed {seed}: the feature's constructor gives {gotMade}, and MemoryStream's gives {wantMade}.");
			if (expectedMade.Value is not System.IO.MemoryStream expected || actualMade.Value is not F.MemoryStream actual)
				continue;
			var expectedOther = new System.IO.MemoryStream();
			var actualOther = new F.MemoryStream();
			for (var step = 0; step < 80 && differ.Count == 0; step++)
			{
				var bytes = new byte[random.Next(0, 300)];
				random.NextBytes(bytes);
				var offset = random.Next(-1, bytes.Length + 2);
				var count = random.Next(-1, bytes.Length + 2);
				var position = random.Next(-1, 700);
				var into = new byte[random.Next(0, 40)];
				var actualInto = new byte[into.Length];
				var (want, got) = random.Next(40) switch
				{
					< 10 => (StreamOutcome(() => { expected.Write(bytes, offset, count); return 0; }).Text, StreamOutcome(() => { actual.Write(bytes, offset, count); return 0; }).Text),
					< 15 => (StreamOutcome(() => { expected.WriteByte(bytes.Length == 0 ? (byte)7 : bytes[0]); return 0; }).Text, StreamOutcome(() => { actual.WriteByte(bytes.Length == 0 ? (byte)7 : bytes[0]); return 0; }).Text),
					< 21 => (StreamOutcome(() => expected.Read(into, offset % (into.Length + 1), count % 50)).Text + System.Convert.ToHexString(into), StreamOutcome(() => actual.Read(actualInto, offset % (into.Length + 1), count % 50)).Text + System.Convert.ToHexString(actualInto)),
					< 25 => (StreamOutcome(expected.ReadByte).Text, StreamOutcome(actual.ReadByte).Text),
					< 32 => (StreamOutcome(() => { expected.Position = position; return 0; }).Text, StreamOutcome(() => { actual.Position = position; return 0; }).Text),
					// A position near the largest is moved back, because a write there makes .NET allocate the largest array.
					< 34 => (StreamOutcome(() => FarPosition(expected.CanSeek, value => expected.Position = value, () => expected.Position, position)).Text,
						StreamOutcome(() => FarPosition(actual.CanSeek, value => actual.Position = value, () => actual.Position, position)).Text),
					< 37 => (StreamOutcome(() => { expected.CopyTo(expectedOther); return expectedOther.Length; }).Text + System.Convert.ToHexString(expectedOther.ToArray()), StreamOutcome(() => { actual.CopyTo(actualOther); return actualOther.Length; }).Text + System.Convert.ToHexString(actualOther.ToArray())),
					37 => (StreamOutcome(() => System.Convert.ToHexString(expected.GetBuffer())).Text, StreamOutcome(() => System.Convert.ToHexString(actual.GetBuffer())).Text),
					38 => (StreamOutcome(() => { expected.Flush(); return 0; }).Text, StreamOutcome(() => { actual.Flush(); return 0; }).Text),
					_ => (StreamOutcome(() => { expected.Dispose(); return 0; }).Text, StreamOutcome(() => { actual.Dispose(); return 0; }).Text),
				};
				want += $" {StreamOutcome(() => expected.Length).Text} {StreamOutcome(() => expected.Position).Text} {StreamOutcome(() => expected.Capacity).Text} {expected.CanRead} {expected.CanWrite} {expected.CanSeek}: {System.Convert.ToHexString(expected.ToArray())}";
				got += $" {StreamOutcome(() => actual.Length).Text} {StreamOutcome(() => actual.Position).Text} {StreamOutcome(() => actual.Capacity).Text} {actual.CanRead} {actual.CanWrite} {actual.CanSeek}: {System.Convert.ToHexString(actual.ToArray())}";
				if (got != want)
					differ.Add($"Seed {seed}, step {step}: the feature gives {got}\nand MemoryStream gives {want}");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(5)));
	}

	/// <summary>
	/// The feature string_writer gives the text StringWriter gives for runs of random writes of chars, strings and null,
	/// lines, new lines that are set, and Dispose, and throws where StringWriter does.
	/// </summary>
	[VerifyTest]
	public void TheFeatureStringWriterGivesWhatStringWriterGives()
	{
		string?[] texts = [null, "", "a", "line\r\n", "tab\tz", Chars(0xD83D, 0xDE00)];
		string[] newLines = ["\r\n", "\n", "|"];
		var differ = new List<string>();
		for (var seed = 0; seed < 200 && differ.Count == 0; seed++)
		{
			var random = new Random(seed);
			var expected = new System.IO.StringWriter(CultureInfo.InvariantCulture);
			var actual = new F.StringWriter();
			for (var step = 0; step < 40 && differ.Count == 0; step++)
			{
				var text = texts[random.Next(texts.Length)];
				var c = (char)random.Next('a', 'z');
				var newLine = newLines[random.Next(newLines.Length)];
				var (want, got) = random.Next(30) switch
				{
					< 6 => (StreamOutcome(() => { expected.Write(c); return 0; }).Text, StreamOutcome(() => { actual.Write(c); return 0; }).Text),
					< 14 => (StreamOutcome(() => { expected.Write(text); return 0; }).Text, StreamOutcome(() => { actual.Write(text); return 0; }).Text),
					< 18 => (StreamOutcome(() => { expected.WriteLine(); return 0; }).Text, StreamOutcome(() => { actual.WriteLine(); return 0; }).Text),
					< 21 => (StreamOutcome(() => { expected.WriteLine(c); return 0; }).Text, StreamOutcome(() => { actual.WriteLine(c); return 0; }).Text),
					< 26 => (StreamOutcome(() => { expected.WriteLine(text); return 0; }).Text, StreamOutcome(() => { actual.WriteLine(text); return 0; }).Text),
					< 28 => (StreamOutcome(() => { expected.NewLine = newLine; return 0; }).Text, StreamOutcome(() => { actual.NewLine = newLine; return 0; }).Text),
					28 => (StreamOutcome(() => { expected.Flush(); return 0; }).Text, StreamOutcome(() => { actual.Flush(); return 0; }).Text),
					_ => (StreamOutcome(() => { expected.Dispose(); return 0; }).Text, StreamOutcome(() => { actual.Dispose(); return 0; }).Text),
				};
				want += $" {Show(expected.NewLine)}: {Show(expected.ToString())} {Show(expected.GetStringBuilder().ToString())}";
				got += $" {Show(actual.NewLine)}: {Show(actual.ToString())} {Show(actual.GetStringBuilder().ToString())}";
				if (got != want)
					differ.Add($"Seed {seed}, step {step}: the feature gives {got}, and StringWriter gives {want}.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(10)));
	}

	/// <summary>
	/// The feature string_reader gives what StringReader gives for runs of random Peek, Read, ReadLine, ReadToEnd and
	/// Dispose over texts of lines that end in each way, and throws where StringReader does.
	/// </summary>
	[VerifyTest]
	public void TheFeatureStringReaderGivesWhatStringReaderGives()
	{
		var differ = new List<string>();
		foreach (var text in Words(['a', '\r', '\n'], 5).Concat(["", "one\r\ntwo\nthree\rfour", "\r\r\n\n"]))
		{
			for (var seed = 0; seed < 6 && differ.Count == 0; seed++)
			{
				var random = new Random(seed);
				var expected = new System.IO.StringReader(text);
				var actual = new F.StringReader(text);
				for (var step = 0; step < 12 && differ.Count == 0; step++)
				{
					var (want, got) = random.Next(20) switch
					{
						< 4 => (StreamOutcome(expected.Peek).Text, StreamOutcome(actual.Peek).Text),
						< 9 => (StreamOutcome(expected.Read).Text, StreamOutcome(actual.Read).Text),
						< 16 => (StreamOutcome(() => Show(expected.ReadLine())).Text, StreamOutcome(() => Show(actual.ReadLine())).Text),
						< 19 => (StreamOutcome(() => Show(expected.ReadToEnd())).Text, StreamOutcome(() => Show(actual.ReadToEnd())).Text),
						_ => (StreamOutcome(() => { expected.Dispose(); return 0; }).Text, StreamOutcome(() => { actual.Dispose(); return 0; }).Text),
					};
					if (got != want)
						differ.Add($"{Show(text)}, seed {seed}, step {step}: the feature gives {got}, and StringReader gives {want}.");
				}
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(10)));
		WriterOutcome(() => new F.StringReader(null!)).Should().StartWith("ArgumentNullException");
	}

	/// <summary>
	/// RentLength of the feature array_pool is the length of the array that ArrayPool&lt;T&gt;.Shared.Rent gives, for each
	/// length to 5000 and each power of two to 2^22 and the lengths beside it, and the length asked past 2^30. A negative
	/// length throws ArgumentOutOfRangeException, as Rent does.
	/// </summary>
	[VerifyTest]
	public void TheFeatureArrayPoolGivesTheLengthOfRent()
	{
		var lengths = Enumerable.Range(0, 5001).ToList();
		for (var power = 1 << 12; power <= 1 << 22; power <<= 1)
			lengths.AddRange([power - 1, power, power + 1]);
		var differ = new List<string>();
		foreach (var length in lengths)
		{
			var rented = ArrayPool<byte>.Shared.Rent(length);
			if (F.ArrayPool.RentLength(length) != rented.Length)
				differ.Add($"RentLength({length}) is {F.ArrayPool.RentLength(length)}, and Rent gives {rented.Length}.");
			ArrayPool<byte>.Shared.Return(rented);
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
		F.ArrayPool.RentLength(1 << 30).Should().Be(1 << 30);
		F.ArrayPool.RentLength((1 << 30) + 1).Should().Be((1 << 30) + 1);
		WriterOutcome(() => F.ArrayPool.RentLength(-1)).Should().StartWith(WriterOutcome(() => ArrayPool<byte>.Shared.Rent(-1)).Split(':')[0]);
	}

	/// <summary>The options of .NET's writer and the feature's for each of the eight kinds the tests write with.</summary>
	private static (JsonWriterOptions Expected, F.JsonWriterOptions Actual) WriterOptions(int kind) => kind switch
	{
		0 => (new JsonWriterOptions(), new F.JsonWriterOptions()),
		1 => (new JsonWriterOptions { Encoder = JavaScriptEncoder.Default }, new F.JsonWriterOptions().WithEncoder(F.JavaScriptEncoder.Default)),
		2 => (new JsonWriterOptions { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping }, new F.JsonWriterOptions().WithEncoder(F.JavaScriptEncoder.UnsafeRelaxedJsonEscaping)),
		3 => (new JsonWriterOptions { Indented = true }, new F.JsonWriterOptions().WithIndented(true)),
		4 => (new JsonWriterOptions { Indented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping },
			new F.JsonWriterOptions().WithIndented(true).WithEncoder(F.JavaScriptEncoder.UnsafeRelaxedJsonEscaping)),
		5 => (new JsonWriterOptions { SkipValidation = true }, new F.JsonWriterOptions().WithSkipValidation(true)),
		6 => (new JsonWriterOptions { SkipValidation = true, Indented = true }, new F.JsonWriterOptions().WithSkipValidation(true).WithIndented(true)),
		_ => (new JsonWriterOptions { MaxDepth = 3, Indented = true }, new F.JsonWriterOptions().WithMaxDepth(3).WithIndented(true)),
	};

	/// <summary>Calls the member of a writer that <paramref name="call"/> names, of .NET's writer or the feature's.</summary>
	private static void JsonCall(dynamic writer, int call, string name, string? text, int number, long wide, double real, bool flag)
	{
		switch (call)
		{
			case 0: writer.WriteStartObject(); break;
			case 1: writer.WriteStartObject(name); break;
			case 2: writer.WriteStartArray(); break;
			case 3: writer.WriteStartArray(name); break;
			case 4: writer.WriteEndObject(); break;
			case 5: writer.WriteEndArray(); break;
			case 6: writer.WritePropertyName(name); break;
			case 7: writer.WriteString(name, text); break;
			case 8: writer.WriteStringValue(text); break;
			case 9: writer.WriteNumber(name, number); break;
			case 10: writer.WriteNumber(name, wide); break;
			case 11: writer.WriteNumber(name, real); break;
			case 12: writer.WriteNumberValue(number); break;
			case 13: writer.WriteNumberValue(wide); break;
			case 14: writer.WriteNumberValue(real); break;
			case 15: writer.WriteBoolean(name, flag); break;
			case 16: writer.WriteBooleanValue(flag); break;
			case 17: writer.WriteNull(name); break;
			case 18: writer.WriteNullValue(); break;
			default: writer.Flush(); break;
		}
	}

	/// <summary>Sets a stream's position to <paramref name="past"/> less one past int.MaxValue, reads it, and sets it back to 0.</summary>
	private static long FarPosition(bool open, Action<long> set, Func<long> get, int past)
	{
		try
		{
			set((long)int.MaxValue + past - 1);
			return get();
		}
		finally
		{
			if (open)
				set(0);
		}
	}

	/// <summary>"done", or the type and the message of the exception the call throws.</summary>
	private static string WriterOutcome(Action call)
	{
		try
		{
			call();
			return "done";
		}
		catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
		{
			return $"{exception.GetType().Name}: {exception.Message}";
		}
	}

	/// <summary>The value a call gives as text, and the value, or the type of the exception it throws.</summary>
	private static (string Text, object? Value) StreamOutcome<T>(Func<T> call)
	{
		try
		{
			var value = call();
			return (System.Convert.ToString(value, CultureInfo.InvariantCulture) ?? "null", value);
		}
		catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or NotSupportedException or UnauthorizedAccessException or System.IO.IOException)
		{
			return (exception.GetType().Name, null);
		}
	}

	/// <summary>A string of the UTF-16 units given.</summary>
	private static string Chars(params int[] units) => new([.. units.Select(unit => (char)unit)]);
}
