namespace InauguralSwim.Tests.Samples;

/// <summary>A generic class whose one constructor has only optional parameters, as STM's Dagre Graph.</summary>
internal class Scorer<T>
{
	private readonly List<T> _items;

	public Scorer(bool doubled = true, int start = 3, string tag = "t", int capacity = 16)
	{
		Doubled = doubled;
		Start = start;
		Tag = tag;
		_items = new List<T>(capacity);
	}

	public bool Doubled { get; }

	public int Start { get; }

	public string Tag { get; }

	public int Count => _items.Count;

	public void Add(T item) => _items.Add(item);

	public int Score() => (Doubled ? 2 : 1) * (Start * 100 + Count * 10 + Tag.Length);
}

/// <summary>A sealed class that declares no constructor, so C# calls the base's with its defaults, as STM's ConstraintGraph.</summary>
internal sealed class TextScorer : Scorer<string>
{
	private readonly int _bonus = 4;

	public int Bonus() => _bonus + Score();
}

/// <summary>An abstract class that declares no constructor, which a class that declares none extends.</summary>
internal abstract class MarkScorer : Scorer<string>
{
	public abstract int Mark();
}

/// <summary>A class two levels below the base, with no constructor at either level.</summary>
internal sealed class StarScorer : MarkScorer
{
	public override int Mark() => Score() + 1;
}

/// <summary>A class whose constructor calls <c>base()</c> and leaves out every argument.</summary>
internal sealed class PlainScorer : Scorer<string>
{
	public PlainScorer(string item)
		: base()
	{
		Add(item);
	}
}

/// <summary>A class whose constructor names one argument of the base's and leaves out the others.</summary>
internal sealed class NamedScorer : Scorer<string>
{
	public NamedScorer()
		: base(start: 5)
	{
	}
}

/// <summary>Constructors that leave out the optional parameters of a base's constructor, and creations that leave them out.</summary>
internal static class BaseDefaults
{
	public static int Implicit()
	{
		var words = new TextScorer();
		words.Add("a");
		words.Add("b");
		return words.Bonus();
	}

	public static int TwoDeep()
	{
		MarkScorer marks = new StarScorer();
		marks.Add("one");
		return marks.Mark();
	}

	public static int Explicit() => new PlainScorer("seven").Score() * 1000 + new NamedScorer().Score();

	public static int Created()
	{
		var all = new Scorer<string>();
		var named = new Scorer<string>(tag: "named");
		var some = new Scorer<string>(false, 2);
		return all.Score() + named.Score() * 10 + some.Score() * 100000;
	}

	public static int ProbeBaseDefaults() => Implicit() + TwoDeep() * 7 + Explicit() * 3 + Created();
}
