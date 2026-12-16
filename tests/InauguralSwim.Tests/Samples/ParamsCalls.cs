namespace InauguralSwim.Tests.Samples;

/// <summary>A tag with its attributes and children, which a constructor and a method take as params arrays.</summary>
internal sealed class MarkupTag
{
	private readonly string _name;
	private readonly string[] _attributes;
	private int _children;

	public MarkupTag(string name, params string[] attributes)
	{
		_name = name;
		_attributes = attributes;
	}

	public int Size => _name.Length * 100 + _attributes.Length * 10 + _children;

	public MarkupTag Nest(params MarkupTag[] children)
	{
		foreach (var child in children)
			_children += child.Size;
		return this;
	}
}

/// <summary>The values of a primary constructor's params list.</summary>
internal sealed class ParamsTally(params IReadOnlyList<int> values)
{
	public int Total()
	{
		var sum = values.Count * 1000;
		foreach (var value in values)
			sum += value;
		return sum;
	}
}

/// <summary>
/// Calls of params arrays, spans and lists with no value, one, many, the collection itself and a collection expression.
/// </summary>
internal static class ParamsCalls
{
	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	public static int Sum(params int[] values)
	{
		var sum = values.Length * 1000;
		foreach (var value in values)
			sum += value;
		return sum;
	}

	public static double Total(params double[] values)
	{
		var total = 0.0;
		foreach (var value in values)
			total += value;
		return total;
	}

	public static string Joined(string separator, params string[] parts)
	{
		var text = "";
		for (var i = 0; i < parts.Length; i++)
			text += (i == 0 ? "" : separator) + parts[i];
		return text;
	}

	public static int Weighted(params ReadOnlySpan<int> values)
	{
		var sum = values.Length * 1000;
		for (var i = 0; i < values.Length; i++)
			sum += (i + 1) * values[i];
		return sum;
	}

	public static int Sizes(params ReadOnlySpan<MarkupTag?> tags)
	{
		var sum = 0;
		foreach (var tag in tags)
			sum = Mix(sum, tag is null ? -1 : tag.Size);
		return sum;
	}

	public static int Letters(params IEnumerable<string> words)
	{
		var sum = 0;
		foreach (var word in words)
			sum = sum * 10 + word.Length;
		return sum;
	}

	public static T Last<T>(T fallback, params T[] items) => items.Length == 0 ? fallback : items[items.Length - 1];

	public static int Pairs(params (string Name, int Value)[] pairs)
	{
		var sum = 0;
		foreach (var (name, value) in pairs)
			sum = Mix(sum, name.Length * 10 + value);
		return sum;
	}

	public static int Probe()
	{
		var sum = 0;
		int[] given = [5, 6];
		sum = Mix(sum, Sum());
		sum = Mix(sum, Sum(4));
		sum = Mix(sum, Sum(1, 2, 3));
		sum = Mix(sum, Sum(given));
		sum = Mix(sum, Sum([7, 8]));
		sum = Mix(sum, Sum(values: 9));
		sum = Mix(sum, (int)(Total(1, 2.5, 3) * 10));
		sum = Mix(sum, Joined(", ").Length);
		sum = Mix(sum, Joined("-", "a", "bc", "d").Length * 100 + Joined("+", "x").Length);
		sum = Mix(sum, Weighted());
		sum = Mix(sum, Weighted(3));
		sum = Mix(sum, Weighted(1, 2, 3));
		sum = Mix(sum, Weighted(given));
		sum = Mix(sum, Weighted([8, 9]));
		sum = Mix(sum, Sizes(new MarkupTag("a"), null, new MarkupTag("p", "id", "class")));
		sum = Mix(sum, Sizes());
		sum = Mix(sum, Letters());
		sum = Mix(sum, Letters("a", "bb", "ccc"));
		sum = Mix(sum, Letters(new List<string> { "dddd", "e" }));
		sum = Mix(sum, Last("none").Length * 10 + Last("none", "x", "yz").Length);
		var last = Last<MarkupTag?>(null, new MarkupTag("b"), new MarkupTag("em"));
		sum = Mix(sum, last is null ? -1 : last.Size);
		sum = Mix(sum, Pairs(("a", 1), ("bc", 2)) + Pairs());
		sum = Mix(sum, new MarkupTag("ul").Nest(new MarkupTag("li"), new MarkupTag("li", "x")).Size);
		sum = Mix(sum, new MarkupTag("br").Nest().Size);
		sum = Mix(sum, new ParamsTally(1, 2, 3).Total() + new ParamsTally().Total() * 10 + new ParamsTally([4]).Total() * 100);
		sum = Mix(sum, Count() * 100 + Count('a', 'b'));
		return sum;

		static int Count(params char[] letters) => letters.Length;
	}
}
