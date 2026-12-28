using System.Buffers;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Spans over strings passed to the members of MemoryExtensions that the features char_span, span_index_of and
/// search_values replace, beside spans over arrays and both in one call, their reads and slices, and the strings made of
/// them, as a sample the transpiler's tests run in every target.
/// </summary>
internal static class TextSpans
{
	private static readonly SearchValues<char> Arrows = SearchValues.Create("-<>");

	public static int Mix(int sum, int value) => unchecked((sum * 31) + value);

	public static int Bit(bool value) => value ? 1 : 0;

	public static string Made(int count) => "made" + count;

	/// <summary>Comparisons of a span over a string with a string, with a span over an array, and of two arrays.</summary>
	public static int ProbeTextSpanCompares()
	{
		var text = "A-->B; click B";
		char[] array = ['A', '-', '-', '>', 'B'];
		var sum = Bit(text.AsSpan().StartsWith("A-->"));
		sum = Mix(sum, Bit(array.AsSpan().StartsWith("A-->")));
		sum = Mix(sum, Bit(text.AsSpan(1).StartsWith(array.AsSpan(1, 3))));
		sum = Mix(sum, Bit(array.AsSpan().StartsWith(array.AsSpan(0, 2))));
		sum = Mix(sum, Bit(text.AsSpan().EndsWith("B")));
		sum = Mix(sum, Bit(text.AsSpan(0, 5).SequenceEqual(array)));
		sum = Mix(sum, Bit(text.AsSpan()[..5].SequenceEqual("A-->B")));
		sum = Mix(sum, Bit(text.AsSpan(7).SequenceEqual("click B")));
		sum = Mix(sum, Bit(text.AsSpan().StartsWith("a-->b", StringComparison.OrdinalIgnoreCase)));
		sum = Mix(sum, Bit(text.AsSpan()[^7..].Equals("CLICK B", StringComparison.OrdinalIgnoreCase)));
		sum = Mix(sum, Bit(Made(3).AsSpan().EndsWith("3")));
		sum = Mix(sum, Bit(((ReadOnlySpan<char>)text).StartsWith("A-")));
		return Mix(sum, Bit(text.AsSpan(1, 2) is "--"));
	}

	/// <summary>Searches in a span over a string and over an array, by chars, by a span and by SearchValues.</summary>
	public static int ProbeTextSpanSearches()
	{
		var text = "A-->B; click B";
		char[] array = ['x', 'B', '-', '>'];
		var sum = text.AsSpan().IndexOf("click");
		sum = Mix(sum, text.AsSpan().IndexOf(array.AsSpan(1, 1)));
		sum = Mix(sum, array.AsSpan().IndexOf("->"));
		sum = Mix(sum, text.AsSpan().IndexOf('B'));
		sum = Mix(sum, array.AsSpan().IndexOf('B'));
		sum = Mix(sum, text.AsSpan(5).IndexOf('B'));
		sum = Mix(sum, text.AsSpan().LastIndexOf('B'));
		sum = Mix(sum, text.AsSpan().IndexOfAny(';', ' '));
		sum = Mix(sum, text.AsSpan().IndexOfAny("; "));
		sum = Mix(sum, Bit(text.AsSpan().Contains("B;", StringComparison.Ordinal)));
		sum = Mix(sum, text.AsSpan().IndexOfAny(Arrows));
		sum = Mix(sum, array.AsSpan().IndexOfAny(Arrows));
		sum = Mix(sum, text.AsSpan(4).LastIndexOfAny(Arrows));
		sum = Mix(sum, Bit(text.AsSpan(6).ContainsAny(Arrows)));
		return Mix(sum, text.AsSpan().Count('B'));
	}

	/// <summary>Reads, slices and strings of a span over a string: substrings, as new string and ToString give them.</summary>
	public static int ProbeTextSpanStrings()
	{
		var text = "A-->B; click B";
		char[] array = ['c', 'l', 'i', 'c', 'k'];
		int sum = text.AsSpan()[2];
		sum = Mix(sum, text.AsSpan(7, 5)[4]);
		sum = Mix(sum, text.AsSpan()[text.Length - 1]);
		sum = Mix(sum, new string(text.AsSpan(7, 5)).Length);
		sum = Mix(sum, Bit(new string(text.AsSpan(7, 5)) == new string(array)));
		sum = Mix(sum, Bit(text.AsSpan(1, 3).ToString() == "-->"));
		sum = Mix(sum, Bit(text.AsSpan()[^7..].ToString() == "click B"));
		sum = Mix(sum, Bit(array.AsSpan(1, 2).ToString() == "li"));
		sum = Mix(sum, Bit(new string(text.AsSpan().Slice(7).Slice(0, 5)) == "click"));
		switch (text.AsSpan(7, 5))
		{
			case "click":
				sum = Mix(sum, 1);
				break;
			default:
				sum = Mix(sum, 2);
				break;
		}

		foreach (var range in text.AsSpan().Split(' '))
			sum = Mix(sum, range.End.GetOffset(text.Length));
		foreach (var range in text.AsSpan().SplitAny("; "))
			sum = Mix(sum, range.Start.GetOffset(text.Length));
		return sum;
	}
}
