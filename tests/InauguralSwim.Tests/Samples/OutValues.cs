namespace InauguralSwim.Tests.Samples;

/// <summary>A readonly struct, which an out parameter holds.</summary>
internal readonly record struct Extent(int X, int Y);

/// <summary>A value of a type parameter that a method gives through an out parameter, as TryGetValue does.</summary>
internal sealed class Slot<T>
{
	private readonly T _value;
	private readonly bool _has;

	public Slot(T value, bool has)
	{
		_value = value;
		_has = has;
	}

	public bool TryGet(out T value)
	{
		value = _value;
		return _has;
	}

	/// <summary>A discard and a local of the type parameter, passed to an out parameter of it.</summary>
	public bool Has() => TryGet(out _);

	public T Or(T fallback)
	{
		if (TryGet(out var value))
			return value;
		return fallback;
	}
}

/// <summary>
/// Out parameters of a string, a long, a list, an array, a readonly struct, a dictionary and a type parameter, each held in
/// the array of one element the target writes for its type.
/// </summary>
internal static class OutValues
{
	/// <summary>An out string and an out long.</summary>
	public static bool Parse(string text, out string name, out long value)
	{
		name = "";
		value = 0;
		var at = 0;
		while (at < text.Length && text[at] != '=')
			at++;
		if (at == text.Length)
			return false;
		name = text.Substring(0, at);
		for (var i = at + 1; i < text.Length; i++)
			value = value * 10 + (text[i] - '0');
		return true;
	}

	/// <summary>An out list and an out array, which the method writes and then changes through the out parameters.</summary>
	public static bool Digits(int value, out List<int> digits, out int[] counts)
	{
		digits = [];
		counts = new int[10];
		if (value < 0)
			return false;
		do
		{
			digits.Add(value % 10);
			counts[value % 10]++;
			value /= 10;
		}
		while (value > 0);
		return true;
	}

	/// <summary>An out readonly struct and an out dictionary.</summary>
	public static void Measure(string text, out Extent extent, out Dictionary<char, int> letters)
	{
		var counted = new Dictionary<char, int>();
		for (var i = 0; i < text.Length; i++)
		{
			var c = text[i];
			counted[c] = counted.ContainsKey(c) ? counted[c] + 1 : 1;
		}

		letters = counted;
		extent = new Extent(text.Length, counted.Count);
	}

	/// <summary>Out values of a type parameter: of an int, a string and a list, a discard, and a local of the type parameter.</summary>
	public static int Slots()
	{
		var sum = 0;
		if (new Slot<int>(41, true).TryGet(out var number))
			sum = Mix(sum, number + 1);
		if (!new Slot<string>("xyz", false).TryGet(out var text))
			sum = Mix(sum, text.Length);
		var lists = new Slot<List<int>>([4, 5], true);
		sum = Mix(sum, lists.Has() ? 1 : 0);
		if (lists.TryGet(out var list))
			sum = Mix(sum, list[1]);
		sum = Mix(sum, new Slot<int>(7, false).Or(-1));
		return Mix(sum, new Slot<string>("kept", true).Or("lost").Length);
	}

	/// <summary>Each method above, through locals that out var declares and locals passed again.</summary>
	public static int Run()
	{
		var sum = Parse("width=1234567890123", out var name, out var value) ? 1 : 0;
		sum = Mix(sum, name.Length * 1000 + (int)(value % 1000003));
		sum = Mix(sum, Parse("nothing", out name, out value) ? 1 : 0);
		sum = Mix(sum, name.Length + (int)value);
		if (Digits(40213, out var digits, out var counts))
		{
			foreach (var digit in digits)
				sum = Mix(sum, digit);
			sum = Mix(sum, counts[0] * 10 + counts[4]);
		}

		sum = Mix(sum, Digits(-5, out digits, out counts) ? 1 : digits.Count + counts.Length);
		Measure("mississippi", out var extent, out var letters);
		sum = Mix(sum, extent.X * 100 + extent.Y);
		sum = Mix(sum, letters['s'] * 10 + letters['p']);
		return Mix(sum, Slots());
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
