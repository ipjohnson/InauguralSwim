namespace InauguralSwim.Features;

/// <summary>
/// <c>StringInfo.GetNextTextElementLength(string)</c> and <c>StringInfo.GetTextElementEnumerator(string)</c> as .NET 10
/// gives them: text elements are Unicode's extended grapheme clusters of UAX #29, by the rules .NET 10 takes, of the
/// grapheme-break property of each code point in the table of StringInfo.Table.cs, which tools/GenerateGraphemeBreaks.cs
/// writes from .NET's own. .NET 10 has no rule GB9c of Indic conjuncts, and reads a surrogate that is not in a pair as
/// U+FFFD, which is Other. No target's own segmentation follows .NET's rules and version of Unicode.
/// </summary>
internal static partial class StringInfo
{
	private const int Other = 0;
	private const int CR = 1;
	private const int LF = 2;
	private const int Control = 3;
	private const int Extend = 4;
	private const int Zwj = 5;
	private const int RegionalIndicator = 6;
	private const int Prepend = 7;
	private const int SpacingMark = 8;
	private const int L = 9;
	private const int V = 10;
	private const int T = 11;
	private const int LV = 12;
	private const int LVT = 13;
	private const int ExtendedPictographic = 14;

	/// <summary>The runs of the table, each its first code point shifted left by 4 and its property in the low 4 bits, in order.</summary>
	private static readonly int[] Runs = Decode();

	/// <summary>The property of each code point of Latin-1.</summary>
	private static readonly int[] Latin1 = Latin1Properties();

	public static int GetNextTextElementLength(string str) => LengthAt(str, 0);

	public static TextElementEnumerator GetTextElementEnumerator(string str) => new TextElementEnumerator(str);

	/// <summary>
	/// The length in chars of the text element that starts at <paramref name="start"/>, or 0 at the end of the text: a run
	/// of Prepend (GB9b) unless a control follows it (GB5), CR LF (GB3), a control alone (GB4), Hangul's syllables (GB6 to
	/// GB8), pictographs joined by ZWJ after their Extend (GB11), a pair of regional indicators (GB12, GB13), and then
	/// Extend, ZWJ and SpacingMark (GB9, GB9a).
	/// </summary>
	internal static int LengthAt(string str, int start)
	{
		var at = start;
		while (PropertyAt(str, at) == Prepend)
			at += WidthAt(str, at);
		var first = PropertyAt(str, at);
		if (first == CR || first == LF || first == Control)
		{
			if (at > start)
				return at - start;
			at += WidthAt(str, at);
			if (first == CR && PropertyAt(str, at) == LF)
				at += WidthAt(str, at);
			return at - start;
		}

		at += WidthAt(str, at);
		if (first == L || first == V || first == T || first == LV || first == LVT)
			at = AfterHangul(str, at, first);
		else if (first == ExtendedPictographic)
			at = AfterPictographs(str, at);
		else if (first == RegionalIndicator && PropertyAt(str, at) == RegionalIndicator)
			at += WidthAt(str, at);
		while (PropertyAt(str, at) == Extend || PropertyAt(str, at) == Zwj || PropertyAt(str, at) == SpacingMark)
			at += WidthAt(str, at);
		return at - start;
	}

	/// <summary>The end of the Hangul syllable whose last code point before <paramref name="at"/> has the property <paramref name="last"/>.</summary>
	private static int AfterHangul(string str, int at, int last)
	{
		while (true)
		{
			var next = PropertyAt(str, at);
			var joins = last == L ? next == L || next == V || next == LV || next == LVT
				: last == V || last == LV ? next == V || next == T
				: next == T;
			if (!joins)
				return at;
			last = next;
			at += WidthAt(str, at);
		}
	}

	/// <summary>The end of a pictograph before <paramref name="at"/>, its Extend, and each ZWJ and pictograph after them, with their Extend.</summary>
	private static int AfterPictographs(string str, int at)
	{
		while (true)
		{
			while (PropertyAt(str, at) == Extend)
				at += WidthAt(str, at);
			if (PropertyAt(str, at) != Zwj)
				return at;
			at += WidthAt(str, at);
			if (PropertyAt(str, at) != ExtendedPictographic)
				return at;
			at += WidthAt(str, at);
		}
	}

	/// <summary>The chars of the code point at an index: 2 of a surrogate pair, 0 at the end of the text, and 1 otherwise.</summary>
	private static int WidthAt(string str, int at)
	{
		if (at >= str.Length)
			return 0;
		var c = str[at];
		return c >= 0xD800 && c <= 0xDBFF && at + 1 < str.Length && str[at + 1] >= 0xDC00 && str[at + 1] <= 0xDFFF ? 2 : 1;
	}

	/// <summary>The property of the code point at an index, and Other at the end of the text and of a surrogate that is not in a pair.</summary>
	private static int PropertyAt(string str, int at)
	{
		if (at >= str.Length)
			return Other;
		int c = str[at];
		if (c < 0x100)
			return Latin1[c];
		if (c < 0xD800 || c > 0xDFFF)
			return Search(c);
		if (WidthAt(str, at) == 1)
			return Other;
		return Search(0x10000 + ((c - 0xD800) << 10) + (str[at + 1] - 0xDC00));
	}

	private static int Search(int codePoint)
	{
		var low = 0;
		var high = Runs.Length - 1;
		while (low < high)
		{
			var middle = (low + high + 1) / 2;
			if (Runs[middle] >> 4 <= codePoint)
				low = middle;
			else
				high = middle - 1;
		}

		return Runs[low] & 15;
	}

	private static int[] Decode()
	{
		var table = Table;
		var runs = new int[table.Length];
		var start = 0;
		for (var i = 0; i < table.Length; i++)
		{
			int unit = table[i];
			runs[i] = (start << 4) | (unit & 15);
			start += (unit >> 4) + 1;
		}

		return runs;
	}

	private static int[] Latin1Properties()
	{
		var properties = new int[0x100];
		for (var i = 0; i < properties.Length; i++)
			properties[i] = Search(i);
		return properties;
	}
}
