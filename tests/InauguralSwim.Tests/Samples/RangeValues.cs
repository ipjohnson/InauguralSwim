namespace InauguralSwim.Tests.Samples;

/// <summary>The ranges a label keeps, a field of Range values, as STM's HTML sanitizer keeps what it removes.</summary>
internal sealed class Removals
{
	public List<Range> Removed { get; } = [];

	public Range Last;
}

/// <summary>
/// System.Range and System.Index as values, the structs of the features range and index in every target: ranges made
/// with a..b, from the end and open on either side, returned, passed out, held in a list, an array and a field, read
/// with Start, End, GetOffset, Value and IsFromEnd, written with ToString, and the run of a string and its memory that a
/// range gives, with the ranges and indexes that throw.
/// </summary>
internal static class RangeValues
{
	public static int Probe()
	{
		var sum = Made();
		sum = Mix(sum, Slices());
		sum = Mix(sum, Kept());
		sum = Mix(sum, Throws());
		sum = Mix(sum, Indexed(true));
		sum = Mix(sum, Indexed(false));
		return sum;
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	private static int Text(string text)
	{
		var sum = text.Length;
		foreach (var c in text)
			sum = Mix(sum, c);
		return sum;
	}

	private static int Of(Range range, int length)
	{
		var sum = Text(range.ToString());
		sum = Mix(sum, range.Start.Value);
		sum = Mix(sum, range.Start.IsFromEnd ? 1 : 0);
		sum = Mix(sum, range.End.Value);
		sum = Mix(sum, range.End.IsFromEnd ? 1 : 0);
		sum = Mix(sum, range.Start.GetOffset(length));
		return Mix(sum, range.End.GetOffset(length));
	}

	/// <summary>The run of the text without its spaces, as STM's block diagram trims an id.</summary>
	private static Range Trimmed(string text)
	{
		var start = 0;
		while (start < text.Length && text[start] == ' ')
			start++;
		var end = text.Length;
		while (end > start && text[end - 1] == ' ')
			end--;
		return start..end;
	}

	/// <summary>Ranges of each form, and the members of their indexes.</summary>
	private static int Made()
	{
		var at = 2;
		Range[] made =
		[
			1..4, (..3), 2.., (..), ^3.., (..^1), ^4..^2, at..(at + 2), Range.All, Range.StartAt(3), Range.EndAt(^2),
			new Range(1, ^1), new Range(Index.FromStart(2), Index.FromEnd(0)), new Range(new Index(1), new Index(2, true)),
		];
		var sum = 0;
		foreach (var range in made)
			sum = Mix(sum, Of(range, 10));
		var zeros = new Range[2];
		sum = Mix(sum, Of(zeros[1], 5));
		Range none = default;
		sum = Mix(sum, Of(none, 5));
		Index index = 4;
		sum = Mix(sum, Text(index.ToString() + Index.End.ToString() + Index.Start.ToString() + (^7).ToString()));
		return sum;
	}

	private static bool Words(string text, out Range first, out Range rest)
	{
		first = default;
		rest = default;
		var space = text.IndexOf(' ');
		if (space < 0)
			return false;
		first = ..space;
		rest = (space + 1)..;
		return true;
	}

	/// <summary>The runs of strings that ranges give, and their memory.</summary>
	private static int Slices()
	{
		var sum = 0;
		string[] texts = ["  block a ", "id", "", "one two three"];
		foreach (var text in texts)
		{
			var trimmed = Trimmed(text);
			sum = Mix(sum, Text(text[trimmed]));
			var memory = text.AsMemory(trimmed);
			sum = Mix(sum, memory.Length);
			sum = Mix(sum, Text(memory.ToString()));
			if (Words(text, out var first, out var rest))
			{
				sum = Mix(sum, Text(text[first]));
				sum = Mix(sum, Text(text[rest]));
			}
		}

		return sum;
	}

	private static void Remove(string html, Removals into)
	{
		for (var i = 0; i < html.Length; i++)
		{
			if (html[i] != '<')
				continue;
			var end = html.IndexOf('>', i);
			if (end < 0)
			{
				into.Removed.Add(i..html.Length);
				break;
			}

			into.Removed.Add(i..(end + 1));
			into.Last = i..;
			i = end;
		}
	}

	/// <summary>A list and a field of ranges, as STM's sanitizer reports what it removed.</summary>
	private static int Kept()
	{
		var html = "a<b>c</b>d<e";
		var removals = new Removals();
		Remove(html, removals);
		var sum = removals.Removed.Count;
		foreach (var range in removals.Removed)
		{
			sum = Mix(sum, Text(html[range]));
			sum = Mix(sum, range.End.GetOffset(html.Length) > range.Start.GetOffset(html.Length) ? 1 : 0);
		}

		return Mix(sum, Of(removals.Last, html.Length));
	}

	/// <summary>Index values as the indexes of an array, a string and a span, alone and as a branch of a conditional.</summary>
	private static int Indexed(bool first)
	{
		int[] values = [3, 5, 7, 9];
		var text = "index";
		ReadOnlySpan<int> span = values;
		Index last = ^1;
		var second = new Index(1);
		var sum = values[last];
		sum = Mix(sum, values[second]);
		sum = Mix(sum, text[last]);
		sum = Mix(sum, span[last]);
		sum = Mix(sum, values[first ? second : last]);
		sum = Mix(sum, text[first ? 0 : last]);
		return Mix(sum, values[first ? last : 2]);
	}

	/// <summary>A range outside the string and a negative index, which throw an ArgumentOutOfRangeException.</summary>
	private static int Throws()
	{
		var sum = 0;
		Range[] ranges = [2..9, 3..1, ^9.., 1..^0];
		foreach (var range in ranges)
		{
			try
			{
				sum = Mix(sum, Text("short"[range]));
			}
			catch (ArgumentException)
			{
				sum = Mix(sum, -1);
			}
		}

		var at = -1;
		try
		{
			sum = Mix(sum, Of(at..2, 4));
		}
		catch (ArgumentException)
		{
			sum = Mix(sum, -2);
		}

		return sum;
	}
}
