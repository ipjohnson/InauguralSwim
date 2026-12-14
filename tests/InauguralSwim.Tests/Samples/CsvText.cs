using System.Globalization;
using System.Text;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Text of the subset: lines built with + and interpolation, searched with the ordinal members of string, split and
/// joined, parsed into ints, and built with StringBuilder and from a span. A switch over a string, ?. and ?? pick
/// between texts.
/// </summary>
internal static class CsvText
{
	/// <summary>A row with a string, an int, a char and a bool in it, and a $ and a backtick, which TypeScript and Dart escape.</summary>
	public static string Row(string name, int count, char mark, bool done) => $"{name}: ${count} `{mark}` {done} {{{-count}}}";

	/// <summary>Text joined with + and +=, where a null string is empty and 1 + 2 is added before it is joined.</summary>
	public static string Mixed(int count, char mark, bool flag, string? maybe)
	{
		var text = "n=" + count;
		text += mark;
		text += flag;
		text += maybe;
		text += '|' + maybe + '|';
		text = 1 + 2 + text + 3 + 4;
		text = mark + text;
		return text + (mark + 1) + mark.ToString() + count.ToString() + count.ToString(CultureInfo.InvariantCulture);
	}

	/// <summary>The sum of the field of each line that is an int, as int.TryParse reads it after Trim.</summary>
	public static int SumOf(string text, int field)
	{
		var sum = 0;
		foreach (var line in text.Split('\n'))
		{
			var fields = line.Split(',');
			if (field < fields.Length && int.TryParse(fields[field].Trim(), out var value))
				sum += value;
		}

		return sum;
	}

	/// <summary>The value of a key in a line such as <c>name=ada;age=36</c>, found with IndexOf, StartsWith and Substring.</summary>
	public static string? ValueOf(string line, string key)
	{
		var at = 0;
		while (at < line.Length)
		{
			var end = line.IndexOf(';', at);
			if (end < 0)
				end = line.Length;
			var pair = line.Substring(at, end - at);
			if (pair.StartsWith(key + "=", StringComparison.Ordinal))
				return pair.Substring(key.Length + 1);
			at = end + 1;
		}

		return null;
	}

	/// <summary>Where each search finds its text, or -1.</summary>
	public static int Searches(string text)
	{
		var from = Math.Min(3, text.Length);
		var found = text.IndexOf("na", StringComparison.Ordinal) * 1000 + text.IndexOf("na", from, StringComparison.Ordinal) * 100;
		found += text.IndexOf('a') * 10 + text.IndexOf('a', from) + text.IndexOf("", from, StringComparison.Ordinal) * 7;
		found += (text.Contains("an") ? 1 : 0) << 16;
		found += (text.Contains('z') ? 1 : 0) << 17;
		found += (text.Contains("AN", StringComparison.Ordinal) ? 1 : 0) << 18;
		found += (text.StartsWith('b') ? 1 : 0) << 19;
		found += (text.StartsWith("ban", StringComparison.Ordinal) ? 1 : 0) << 20;
		found += (text.EndsWith('a') ? 1 : 0) << 21;
		found += (text.EndsWith("nas", StringComparison.Ordinal) ? 1 : 0) << 22;
		return found;
	}

	/// <summary>The words of a line, trimmed and joined back with a separator, which skips none of the empty ones.</summary>
	public static string Rejoined(string line, char separator)
	{
		var words = line.Split(separator);
		for (var i = 0; i < words.Length; i++)
			words[i] = words[i].Trim();
		return string.Join(" | ", words) + "#" + string.Join(separator, words) + "#" + words.Length;
	}

	/// <summary>An array of strings with null in it, which Join writes as empty.</summary>
	public static string Holes(string? separator)
	{
		var parts = new string?[4];
		parts[0] = "a";
		parts[2] = "c";
		string?[] more = ["x", null, string.IsNullOrEmpty(separator) ? "empty" : "set"];
		return string.Join(separator, parts) + string.Join(separator, more);
	}

	/// <summary>A switch statement over a string.</summary>
	public static int Weight(string word)
	{
		switch (word)
		{
			case "a":
			case "an":
			case "the":
				return 0;
			case "":
				return -1;
			default:
				return word.Length;
		}
	}

	/// <summary>A switch expression over a string that may be null.</summary>
	public static string Describe(string? text) => text switch
	{
		null => "none",
		"" => "empty",
		"yes" or "y" => "true",
		_ => "other " + text,
	};

	/// <summary>?. and ?? of strings and of the members of a type of the sources.</summary>
	public static string Lookup(Tag? tag, string? text)
	{
		tag?.Touch();
		var length = text?.Length ?? -1;
		var trimmed = text?.Trim() ?? "";
		var label = tag?.Next?.Label ?? "-";
		var own = tag?.Label ?? text ?? "?";
		return $"{length}/{trimmed}/{label}/{own}/{(tag is null ? 0 : tag.Touches)}";
	}

	/// <summary>The text backwards, made from a span with new string, and a slice of it with ToString.</summary>
	public static string Reversed(string text)
	{
		Span<char> buffer = stackalloc char[text.Length];
		for (var i = 0; i < text.Length; i++)
			buffer[text.Length - 1 - i] = text[i];
		var chars = new char[text.Length];
		buffer.CopyTo(chars);
		return new string(buffer) + "/" + buffer.Slice(1).ToString() + "/" + new string(chars, 1, chars.Length - 1);
	}

	/// <summary>A list in brackets, built with StringBuilder's Append of strings, chars and ints, chained, and its Length.</summary>
	public static string Listed(int[] values)
	{
		var text = new StringBuilder();
		text.Append('[');
		for (var i = 0; i < values.Length; i++)
		{
			if (i > 0)
				text.Append(", ");
			text.Append(values[i]);
		}

		string? none = null;
		text.Append(']').Append(none).Append(text.Length);
		text.Append($"<{values.Length}>");
		return text.ToString();
	}
}

/// <summary>A label that may be missing, and the next tag, which ?. reads.</summary>
internal sealed class Tag
{
	private int _touches;

	public Tag(string? label)
	{
		Label = label;
	}

	public string? Label { get; set; }

	public Tag? Next { get; set; }

	public int Touches => _touches;

	public void Touch() => _touches++;
}
