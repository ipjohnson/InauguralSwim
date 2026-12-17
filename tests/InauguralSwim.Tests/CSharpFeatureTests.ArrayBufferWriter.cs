using System.Buffers;

namespace InauguralSwim.Tests;

/// <summary>Holds the feature array_buffer_writer to .NET's ArrayBufferWriter&lt;byte&gt;.</summary>
public sealed partial class CSharpFeatureTests
{
	/// <summary>
	/// The feature array_buffer_writer gives what ArrayBufferWriter&lt;byte&gt; gives for runs of random Write, GetSpan
	/// with a write to the span and Advance, Advance alone, Clear and ResetWrittenCount, from empty and from a capacity,
	/// with its written bytes, its counts and its capacity after each, and throws where ArrayBufferWriter&lt;byte&gt; does.
	/// </summary>
	[VerifyTest]
	public void TheFeatureArrayBufferWriterGivesWhatArrayBufferWriterGives()
	{
		var differ = new List<string>();
		for (var seed = 0; seed < 200 && differ.Count == 0; seed++)
		{
			var random = new Random(seed);
			var capacity = random.Next(-1, 40);
			var expected = capacity == 0 ? new ArrayBufferWriter<byte>() : null;
			var actual = capacity == 0 ? new InauguralSwim.Features.ArrayBufferWriter() : null;
			var (wantMade, gotMade) = (
				BufferOutcome(() => expected ??= new ArrayBufferWriter<byte>(capacity)),
				BufferOutcome(() => actual ??= new InauguralSwim.Features.ArrayBufferWriter(capacity)));
			if (wantMade != gotMade)
				differ.Add($"Seed {seed}, capacity {capacity}: the feature gives {gotMade}, and ArrayBufferWriter gives {wantMade}.");
			if (expected is null || actual is null)
				continue;
			for (var step = 0; step < 200 && differ.Count == 0; step++)
			{
				var size = random.Next(-2, 300);
				var bytes = new byte[Math.Max(size, 0)];
				random.NextBytes(bytes);
				var (want, got) = random.Next(10) switch
				{
					< 4 => (BufferOutcome(() => expected.Write(bytes)), BufferOutcome(() => actual.Write(bytes))),
					< 7 => (BufferOutcome(() => WriteThroughSpan(expected.GetSpan(size), size, expected.Advance)), BufferOutcome(() => WriteThroughSpan(actual.GetSpan(size), size, actual.Advance))),
					7 => (BufferOutcome(() => expected.Advance(size - 100)), BufferOutcome(() => actual.Advance(size - 100))),
					8 => (BufferOutcome(expected.Clear), BufferOutcome(actual.Clear)),
					_ => (BufferOutcome(expected.ResetWrittenCount), BufferOutcome(actual.ResetWrittenCount)),
				};
				want += $" {expected.WrittenCount} {expected.Capacity} {expected.FreeCapacity}: {System.Convert.ToHexString(expected.WrittenSpan)}";
				got += $" {actual.WrittenCount} {actual.Capacity} {actual.FreeCapacity}: {System.Convert.ToHexString(actual.WrittenSpan)}";
				if (got != want)
					differ.Add($"Seed {seed}, step {step}: the feature gives {got}, and ArrayBufferWriter gives {want}.");
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	/// <summary>Writes the size's low bytes to the start of the span, as far as it reaches, and advances by the size.</summary>
	private static void WriteThroughSpan(Span<byte> span, int size, Action<int> advance)
	{
		for (var i = 0; i < Math.Min(size, span.Length); i++)
			span[i] = unchecked((byte)(size + i));
		advance(Math.Max(size, 0));
	}

	private static string BufferOutcome(Action call)
	{
		try
		{
			call();
			return "done";
		}
		catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
		{
			return exception.GetType().Name;
		}
	}
}
