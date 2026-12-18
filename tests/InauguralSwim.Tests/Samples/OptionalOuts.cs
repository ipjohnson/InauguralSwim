namespace InauguralSwim.Tests.Samples;

/// <summary>An enum that an out parameter holds as a nullable value.</summary>
internal enum Tint
{
	Light,
	Dark,
}

/// <summary>A struct that is not readonly, which an out parameter holds as a nullable struct.</summary>
internal struct Caret
{
	public int Line;
	public int Column;
}

/// <summary>
/// Out parameters of a nullable enum, a nullable struct that is not readonly, a bool?, a double?, an int?, a uint and a
/// span of chars, passed by locals that out var declares, by locals declared before, by out parameters and by discards,
/// and TryGetValue of dictionaries of nullable values.
/// </summary>
internal sealed class OptionalOuts
{
	private Caret _caret;

	private readonly string _text;

	public OptionalOuts(string text)
	{
		_text = text;
		_caret.Line = 3;
		_caret.Column = 7;
	}

	public static int ProbeOptionalOuts()
	{
		var sum = Tints();
		sum = Mix(sum, Carets());
		sum = Mix(sum, Flags("wrap") + Flags("nowrap") * 3 + Flags("other") * 9);
		sum = Mix(sum, Hashes());
		sum = Mix(sum, Lookups());
		return Mix(sum, Spans());
	}

	public static bool TryTint(string name, out Tint? tint)
	{
		tint = name switch
		{
			"light" => Tint.Light,
			"dark" => Tint.Dark,
			_ => null,
		};
		return tint.HasValue;
	}

	/// <summary>An out parameter passed on to another out parameter of its type.</summary>
	public static bool TryEither(string first, string second, out Tint? tint) => TryTint(first, out tint) || TryTint(second, out tint);

	private static int Tints()
	{
		var sum = TryTint("dark", out var tint) ? 1 : 0;
		sum = Mix(sum, tint.HasValue && tint.Value == Tint.Dark ? 5 : 7);
		sum = Mix(sum, TryTint("grey", out tint) ? 1 : 0);
		sum = Mix(sum, tint.HasValue ? 1 : 2);
		Tint? kept = Tint.Light;
		sum = Mix(sum, TryEither("blue", "light", out kept) ? (int)kept!.Value + 10 : 0);
		return Mix(sum, TryTint("none", out _) ? 1 : 0);
	}

	/// <summary>A nullable struct that holds a copy of a field, which the field's later change does not reach.</summary>
	public bool TryCaret(bool has, out Caret? caret)
	{
		if (!has)
		{
			caret = null;
			return false;
		}

		caret = _caret;
		_caret.Column++;
		return true;
	}

	private static int Carets()
	{
		var outs = new OptionalOuts("x");
		var sum = outs.TryCaret(true, out var caret) ? 1 : 0;
		sum = Mix(sum, caret!.Value.Line * 100 + caret.Value.Column);
		sum = Mix(sum, outs._caret.Column);
		sum = Mix(sum, outs.TryCaret(false, out caret) ? 1 : 0);
		return Mix(sum, caret.HasValue ? 1 : 2);
	}

	public static void Options(string text, out bool? wrap, out double? scale, out int? count)
	{
		wrap = null;
		scale = null;
		count = null;
		if (text.StartsWith("no", StringComparison.Ordinal))
			wrap = false;
		else if (text == "wrap")
			wrap = true;
		if (text.Length > 4)
			scale = text.Length / 4.0;
		if (wrap is not null)
			count = text.Length;
	}

	private static int Flags(string text)
	{
		Options(text, out var wrap, out var scale, out var count);
		var sum = wrap is null ? 3 : wrap.Value ? 1 : 2;
		sum = Mix(sum, scale.HasValue ? (int)(scale.Value * 100) : -1);
		return Mix(sum, count ?? -2);
	}

	/// <summary>A uint out parameter written with wrapping arithmetic and a compound assignment.</summary>
	public static bool TryHash(string text, out uint hash)
	{
		hash = 2166136261;
		foreach (var c in text)
		{
			hash ^= c;
			hash = unchecked(hash * 16777619);
		}

		return text.Length > 0;
	}

	private static int Hashes()
	{
		var sum = TryHash("caret", out var hash) ? 1 : 0;
		sum = Mix(sum, (int)(hash % 1000003));
		sum = Mix(sum, hash > 2147483648u ? 1 : 2);
		uint before = 5;
		sum = Mix(sum, TryHash("", out before) ? 1 : 0);
		return Mix(sum, (int)(before >> 7));
	}

	/// <summary>The text before the first <c>:</c>, trimmed, and the text after it up to the next one, trimmed.</summary>
	public static ReadOnlySpan<char> Split(ReadOnlySpan<char> style, out ReadOnlySpan<char> value)
	{
		var text = Trim(style);
		var colon = text.IndexOf(':');
		if (colon < 0)
		{
			value = [];
			return text;
		}

		var rest = text[(colon + 1)..].TrimStart();
		var next = rest.IndexOf(':');
		value = next < 0 ? rest : rest[..next].TrimEnd();
		return Trim(text[..colon]);
	}

	private static ReadOnlySpan<char> Trim(ReadOnlySpan<char> text)
	{
		var start = 0;
		var end = text.Length;
		while (start < end && text[start] == ' ')
			start++;
		while (end > start && text[end - 1] == ' ')
			end--;
		return text[start..end];
	}

	/// <summary>A span of a string field, given through an out span.</summary>
	public bool TryWord(int index, out ReadOnlySpan<char> word)
	{
		var rest = _text.AsSpan();
		for (var i = 0; i < index; i++)
		{
			var space = rest.IndexOf(' ');
			if (space < 0)
			{
				word = default;
				return false;
			}

			rest = rest[(space + 1)..];
		}

		var end = rest.IndexOf(' ');
		word = end < 0 ? rest : rest[..end];
		return true;
	}

	/// <summary>An out span parameter passed on to another out span parameter.</summary>
	public bool TryLast(out ReadOnlySpan<char> word)
	{
		var index = 0;
		while (TryWord(index + 1, out _))
			index++;
		return TryWord(index, out word);
	}

	private static int Spans()
	{
		var name = Split("  color : red : x", out var value);
		var sum = name.Length * 10 + value.Length;
		sum = Mix(sum, value.SequenceEqual("red") ? 1 : 0);
		sum = Mix(sum, Split("plain", out value).Length * 10 + value.Length);
		var words = new OptionalOuts("alpha beta gamma");
		ReadOnlySpan<char> word = "unset";
		sum = Mix(sum, words.TryWord(1, out word) ? word.Length * 10 + word[0] : 0);
		sum = Mix(sum, words.TryWord(5, out word) ? 1 : word.Length + 2);
		sum = Mix(sum, words.TryLast(out var last) ? last.ToString().Length * 100 + last[^1] : 0);
		return Mix(sum, words.TryWord(0, out _) ? 1 : 0);
	}

	/// <summary>TryGetValue of dictionaries of nullable values, whose missing key writes null.</summary>
	private static int Lookups()
	{
		var widths = new Dictionary<int, int?>();
		widths[1] = 40;
		widths[2] = null;
		var sum = widths.TryGetValue(1, out var width) ? (width.HasValue ? width.Value : -1) : -2;
		sum = Mix(sum, widths.TryGetValue(2, out width) ? (width.HasValue ? 3 : 4) : 5);
		sum = Mix(sum, widths.TryGetValue(3, out width) ? 6 : (width.HasValue ? 7 : 8));
		var tints = new Dictionary<string, Tint?>();
		tints["sky"] = Tint.Light;
		sum = Mix(sum, tints.TryGetValue("sky", out var tint) && tint.HasValue && tint.Value == Tint.Light ? 9 : 10);
		return Mix(sum, tints.TryGetValue("sea", out tint) || tint.HasValue ? 11 : 12);
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
