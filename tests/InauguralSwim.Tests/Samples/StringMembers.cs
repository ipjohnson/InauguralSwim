using System.Globalization;
using System.Text;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// The members of string and StringBuilder that SplashTheMusical's mockup type calls: comparisons with Ordinal and
/// OrdinalIgnoreCase, StringComparer.Ordinal's hash, string.Empty, string.Create of an interpolation, Split with options,
/// Trim of chars, Join of a list, Replace, and the slices, repeats, indexer and clearing of a StringBuilder.
/// </summary>
internal static class StringMembers
{
	private static string[] Words() => ["none", "NONE", "None", "nonE ", "currentColor", "CURRENTCOLOR", "", "ſ", "S", "straße", "STRASSE", "\U00010428x", "\U00010400X", "ı", "I"];

	public static int ProbeStringComparisons()
	{
		var sum = 0;
		foreach (var word in Words())
		{
			sum = Mix(sum, word.Equals("none", StringComparison.OrdinalIgnoreCase) ? 1 : 0);
			sum = Mix(sum, word.Equals("none", StringComparison.Ordinal) ? 1 : 0);
			sum = Mix(sum, word.Contains("color", StringComparison.OrdinalIgnoreCase) ? 1 : 0);
			sum = Mix(sum, word.StartsWith("CUR", StringComparison.OrdinalIgnoreCase) ? 1 : 0);
			sum = Mix(sum, word.EndsWith("E", StringComparison.OrdinalIgnoreCase) ? 1 : 0);
			sum = Mix(sum, word.IndexOf("o", StringComparison.OrdinalIgnoreCase));
			sum = Mix(sum, word.Length > 0 ? word.IndexOf("N", 1, StringComparison.OrdinalIgnoreCase) : -2);
			sum = Mix(sum, word.IndexOf('o', StringComparison.Ordinal));
			sum = Mix(sum, word.Contains('E', StringComparison.Ordinal) ? 1 : 0);
			sum = Mix(sum, StringComparer.Ordinal.GetHashCode(word) == StringComparer.Ordinal.GetHashCode(word.ToLowerInvariant()) ? 1 : 0);
			foreach (var other in Words())
			{
				sum = Mix(sum, string.Equals(word, other, StringComparison.OrdinalIgnoreCase) ? 1 : 0);
				sum = Mix(sum, word.Equals(other, StringComparison.OrdinalIgnoreCase) ? 1 : 0);
			}
		}

		string? missing = null;
		sum = Mix(sum, string.Equals(missing, null, StringComparison.OrdinalIgnoreCase) ? 1 : 0);
		sum = Mix(sum, string.Equals(missing, "", StringComparison.OrdinalIgnoreCase) ? 1 : 0);
		sum = Mix(sum, "x".Equals(missing, StringComparison.OrdinalIgnoreCase) ? 1 : 0);
		return Mix(sum, string.Equals("", missing, StringComparison.Ordinal) ? 1 : 0);
	}

	public static int ProbeStringCreates()
	{
		var empty = string.Empty;
		var sum = Text(0, empty);
		sum = Mix(sum, empty.Length);
		var id = 7;
		var name = "edge";
		sum = Text(sum, string.Create(CultureInfo.InvariantCulture, $"L_{id}_{name}_{-3}"));
		return Text(sum, string.Create(
			CultureInfo.InvariantCulture,
			$"line {id + 1}, {name}{string.Empty}{'!'}"));
	}

	public static int ProbeStringSplits()
	{
		var sum = Parts(0, " a, b ,, c ".Split(',', StringSplitOptions.RemoveEmptyEntries));
		sum = Parts(sum, " a, b ,, c ".Split(',', StringSplitOptions.TrimEntries));
		sum = Parts(sum, " a; b ;; ;c ".Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
		sum = Parts(sum, "0 0,100\t50\n".Split([' ', ',', '\t', '\n'], StringSplitOptions.RemoveEmptyEntries));
		sum = Parts(sum, "0 0,100".Split([' ', ','], StringSplitOptions.None));
		sum = Parts(sum, " node  edge\u2003label ".Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
		sum = Parts(sum, "a<br/>b<br/><br/>".Split("<br/>", StringSplitOptions.None));
		sum = Parts(sum, "a<br/>b<br/><br/>".Split("<br/>", StringSplitOptions.RemoveEmptyEntries));
		sum = Parts(sum, "aaa".Split("aa", StringSplitOptions.None));
		sum = Parts(sum, "".Split(',', StringSplitOptions.RemoveEmptyEntries));
		return Parts(sum, "x,y".Split(','));
	}

	public static int ProbeStringTrims()
	{
		var sum = Text(0, "--x--".Trim('-'));
		sum = Text(sum, " \t x\r\n".Trim([' ', '\t', '\r', '\n']));
		sum = Text(sum, "\u00A0x\u00A0".Trim([]));
		sum = Text(sum, "ab;;".TrimEnd(';'));
		sum = Text(sum, "x \u3000".TrimEnd());
		sum = Text(sum, "\u2028 x".TrimStart());
		sum = Text(sum, "..x..".TrimStart('.'));
		sum = Text(sum, "xyzzy".TrimEnd(new[] { 'y', 'z' }));
		sum = Text(sum, "\"'x'\"".Trim('"', '\''));
		sum = Text(sum, "----".Trim('-'));
		return Text(sum, "same".Trim('-'));
	}

	public static int ProbeStringJoins()
	{
		List<string> classes = ["node", "edge"];
		var sum = Text(0, string.Join(' ', classes));
		sum = Text(sum, string.Join(";", classes));
		classes.Clear();
		sum = Text(sum, string.Join(',', classes));
		List<string?> some = ["a", null, "c"];
		return Text(sum, string.Join("--", some));
	}

	public static int ProbeStringReplaces()
	{
		var sum = Text(0, "a\r\nb\rc".Replace("\r\n", "\n").Replace('\r', '\n'));
		sum = Text(sum, "x!importanty!important".Replace("!important", "", StringComparison.Ordinal));
		sum = Text(sum, "say \"hi\"".Replace("\"", "\"\"", StringComparison.Ordinal));
		sum = Text(sum, "aaaa".Replace("aa", "b"));
		sum = Text(sum, "a-b".Replace("-", null));
		sum = Text(sum, "none".Replace('z', 'y'));
		try
		{
			sum = Text(sum, "abc".Replace("", "x"));
		}
		catch (ArgumentException)
		{
			sum = Mix(sum, 77);
		}

		return sum;
	}

	public static int ProbeStringBuilders()
	{
		var builder = new StringBuilder("text".Length);
		var rest = "var(--a, 1px) tail".AsSpan();
		var open = rest.IndexOf('(');
		builder.Append(rest[..open]);
		var comma = rest.IndexOf(',');
		builder.Append('[').Append(rest[(open + 1)..comma]).Append(']');
		builder.Append("say hi".AsSpan(4, 2));
		char[] chars = ['x', 'y', 'z'];
		builder.Append(chars.AsSpan(1));
		builder.Append('\n', 3).Append('-', 0);
		var entry = new StringBuilder().Append("entry");
		var missing = entry.Length > 100 ? entry : null;
		builder.Append(entry).Append(missing);
		var sum = Text(0, builder.ToString());
		sum = Mix(sum, builder[0] + builder[^1] * 3 + builder[builder.Length - 4] * 7);
		builder.Clear();
		sum = Mix(sum, builder.Length);
		sum = Text(sum, builder.Append("after").ToString());
		try
		{
			builder.Append('x', -1);
		}
		catch (ArgumentException)
		{
			sum = Mix(sum, 99);
		}

		builder.Clear();
		builder.Append(rest.Trim());
		return Text(sum, builder.ToString());
	}

	private static int Parts(int sum, string[] parts)
	{
		sum = Mix(sum, parts.Length);
		foreach (var part in parts)
			sum = Text(sum, part);
		return sum;
	}

	private static int Text(int sum, string text)
	{
		sum = Mix(sum, text.Length);
		foreach (var c in text)
			sum = Mix(sum, c);
		return sum;
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
