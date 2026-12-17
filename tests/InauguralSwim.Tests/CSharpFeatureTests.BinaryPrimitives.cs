using System.Globalization;
using Read = InauguralSwim.Features.BinaryPrimitives;

namespace InauguralSwim.Tests;

/// <summary>Holds the feature binary_primitives to the reads of System.Buffers.Binary.BinaryPrimitives it replaces.</summary>
public sealed partial class CSharpFeatureTests
{
	/// <summary>
	/// The feature binary_primitives reads what BinaryPrimitives reads of 16 and 32 bits, in both byte orders, from each
	/// offset of bytes that hold every sign and the edges of each value, and throws the exception BinaryPrimitives throws
	/// for a span too short.
	/// </summary>
	[VerifyTest]
	public void TheFeatureBinaryPrimitivesReadsWhatBinaryPrimitivesReads()
	{
		var differ = new List<string>();
		var random = new Random(9);
		var bytes = new byte[64];
		random.NextBytes(bytes);
		byte[] edges = [0x00, 0x00, 0xFF, 0xFF, 0x7F, 0xFF, 0x80, 0x00, 0x00, 0x80, 0xFF, 0x7F, 0x01, 0x00, 0x00, 0x01, 0x80, 0x00, 0x00, 0x00, 0x7F];
		foreach (var data in new[] { bytes, edges })
		{
			for (var start = 0; start <= data.Length; start++)
			{
				var at = start;
				var where = $"[{at}..] of {data.Length}";
				CompareRead(differ, $"ReadInt16LittleEndian({where})", () => System.Buffers.Binary.BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(at)), () => Read.ReadInt16LittleEndian(data.AsSpan(at)));
				CompareRead(differ, $"ReadInt16BigEndian({where})", () => System.Buffers.Binary.BinaryPrimitives.ReadInt16BigEndian(data.AsSpan(at)), () => Read.ReadInt16BigEndian(data.AsSpan(at)));
				CompareRead(differ, $"ReadUInt16LittleEndian({where})", () => System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(at)), () => Read.ReadUInt16LittleEndian(data.AsSpan(at)));
				CompareRead(differ, $"ReadUInt16BigEndian({where})", () => System.Buffers.Binary.BinaryPrimitives.ReadUInt16BigEndian(data.AsSpan(at)), () => Read.ReadUInt16BigEndian(data.AsSpan(at)));
				CompareRead(differ, $"ReadUInt32LittleEndian({where})", () => System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(at)), () => Read.ReadUInt32LittleEndian(data.AsSpan(at)));
				CompareRead(differ, $"ReadUInt32BigEndian({where})", () => System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(at)), () => Read.ReadUInt32BigEndian(data.AsSpan(at)));
			}
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	private static void CompareRead<T>(List<string> differ, string call, Func<T> expected, Func<T> actual)
	{
		var (want, got) = (ReadOutcome(expected), ReadOutcome(actual));
		if (want != got)
			differ.Add($"{call}: the feature gives {got}, and BinaryPrimitives gives {want}.");
	}

	private static string ReadOutcome<T>(Func<T> call)
	{
		try
		{
			return string.Format(CultureInfo.InvariantCulture, "{0}", call());
		}
		catch (ArgumentException exception)
		{
			return exception.GetType().Name;
		}
	}
}
