using CharMemoryFeature = InauguralSwim.Features.CharMemory;

namespace InauguralSwim.Tests;

/// <summary>Holds the feature char_memory to the ReadOnlyMemory&lt;char&gt; that AsMemory of a string makes.</summary>
public sealed partial class CSharpFeatureTests
{
	/// <summary>
	/// The feature char_memory gives what AsMemory of a string gives for each start and length in and around the string, of
	/// null and of the empty string: Length, IsEmpty, Span and ToString as ToUtf16String, and throws where AsMemory throws.
	/// Empty and an element of NewArray are .NET's Empty and default.
	/// </summary>
	[VerifyTest]
	public void TheFeatureCharMemoryGivesWhatAsMemoryGives()
	{
		var differ = new List<string>();
		foreach (var text in new[] { null, "", "a", "root", "a-b-cé😀" })
		{
			var length = text?.Length ?? 0;
			CompareText(differ, $"\"{text}\".AsMemory()", () => MemoryText(text.AsMemory()), () => MemoryText(new CharMemoryFeature(text)));
			for (var start = -1; start <= length + 1; start++)
			{
				var at = start;
				CompareText(differ, $"\"{text}\".AsMemory({at})", () => MemoryText(text.AsMemory(at)), () => MemoryText(new CharMemoryFeature(text, at)));
				for (var count = -1; count <= length + 1; count++)
				{
					var taken = count;
					CompareText(differ, $"\"{text}\".AsMemory({at}, {taken})", () => MemoryText(text.AsMemory(at, taken)), () => MemoryText(new CharMemoryFeature(text, at, taken)));
				}
			}
		}

		CompareText(differ, "Empty", () => MemoryText(ReadOnlyMemory<char>.Empty), () => MemoryText(CharMemoryFeature.Empty));
		CompareText(differ, "default", () => MemoryText(default(ReadOnlyMemory<char>)), () => MemoryText(CharMemoryFeature.NewArray(1)[0]));
		CompareText(differ, "the zero", () => MemoryText(default(ReadOnlyMemory<char>)), () => MemoryText(default(CharMemoryFeature)));
		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	private static string MemoryText(ReadOnlyMemory<char> memory) => $"{memory.Length} {memory.IsEmpty} {Shown(new string(memory.Span))} {Shown(memory.ToString())}";

	private static string MemoryText(CharMemoryFeature memory) => $"{memory.Length} {memory.IsEmpty} {Shown(new string(memory.Span))} {Shown(memory.ToUtf16String())}";
}
