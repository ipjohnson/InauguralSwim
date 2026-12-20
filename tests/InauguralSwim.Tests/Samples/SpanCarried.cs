using System.Runtime.InteropServices;

namespace InauguralSwim.Tests.Samples;

/// <summary>The chars of a text, whose slices another object returns as its own spans.</summary>
internal sealed class CarriedText
{
	private readonly char[] _chars;

	public CarriedText(string text)
	{
		_chars = new char[text.Length];
		text.AsSpan().CopyTo(_chars);
	}

	public ReadOnlySpan<char> Span(int start, int length) => _chars.AsSpan(start, length);

	public ReadOnlySpan<char> AsSpan() => _chars;
}

/// <summary>A node whose word is a slice of the text, and whose root's word is found by walking its parents.</summary>
internal sealed class CarriedNode
{
	private readonly CarriedText _text;
	private readonly int _start;
	private readonly int _length;

	public CarriedNode(CarriedText text, int start, int length, CarriedNode? parent)
	{
		_text = text;
		_start = start;
		_length = length;
		Parent = parent;
	}

	public CarriedNode? Parent { get; }

	public ReadOnlySpan<char> Word => _text.Span(_start, _length);

	public ReadOnlySpan<char> RootWord
	{
		get
		{
			var root = this;
			while (root.Parent is { } parent)
				root = parent;
			return root.Word;
		}
	}
}

/// <summary>The parts of a text between bars, as SplashTheMusical's line enumerator hands them out.</summary>
internal ref struct CarriedLines
{
	private ReadOnlySpan<char> _rest;
	private bool _done;

	public CarriedLines(ReadOnlySpan<char> text)
	{
		_rest = text;
		Current = default;
	}

	public ReadOnlySpan<char> Current { get; private set; }

	public readonly CarriedLines GetEnumerator() => this;

	public bool MoveNext()
	{
		if (_done)
			return false;
		var bar = _rest.IndexOf('|');
		if (bar >= 0)
		{
			Current = _rest[..bar];
			_rest = _rest[(bar + 1)..];
			return true;
		}

		Current = _rest;
		_done = true;
		return true;
	}
}

/// <summary>A flag that an object initializer sets.</summary>
internal sealed class CarriedFlags
{
	public bool Marked { get; init; }
}

/// <summary>
/// Spans that members return with their arrays, span locals of an enumerator, a span parameter left to its default,
/// lists as read-only spans and calls that return spans where no local can be read before the statement, as
/// SplashTheMusical's app writes them, as a sample the transpiler's tests run in every target.
/// </summary>
internal sealed class SpanCarried
{
	private static readonly int[] AllWeights = [5, 2, 7];
	private readonly CarriedText _text;
	private readonly int[] _starts = [0, 4, 9];
	private readonly int[] _lengths = [3, 4, 2];
	private char[] _scratch = new char[2];
	private string _log = "";
	private int _total;

	public SpanCarried(string text) => _text = new CarriedText(text);

	public static ReadOnlySpan<int> Weights => AllWeights;

	public ReadOnlySpan<char> this[int index] => _text.Span(_starts[index], _lengths[index]);

	public ReadOnlySpan<char> All => _text.AsSpan();

	public ReadOnlySpan<char> First => _scratch.AsSpan(0, 1);

	public static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	/// <summary>The value itself, or its copy in the scratch buffer with a and e in upper case.</summary>
	public ReadOnlySpan<char> Upper(ReadOnlySpan<char> value)
	{
		if (!value.ContainsAny('a', 'e'))
			return value;
		var chars = Scratch(value.Length);
		for (var i = 0; i < value.Length; i++)
			chars[i] = value[i] is 'a' or 'e' ? (char)(value[i] - 32) : value[i];
		return chars[..value.Length];
	}

	private Span<char> Scratch(int length)
	{
		if (_scratch.Length < length)
			_scratch = new char[Math.Max(length, _scratch.Length * 2)];
		return _scratch;
	}

	public ReadOnlySpan<char> Slice(int start, int length) => _text.Span(start, length);

	private ReadOnlySpan<char> Cut(ReadOnlySpan<char> text)
	{
		_log += "cut;";
		var end = text.IndexOf(' ');
		return end < 0 ? text : text[..end];
	}

	private int Note(string what)
	{
		_log += what + ";";
		return what.Length;
	}

	private static int Pair(int first, ReadOnlySpan<char> second) => (first * 100) + second.Length;

	private static int Total(ReadOnlySpan<int> first, ReadOnlySpan<int> rest = default)
	{
		var sum = 0;
		foreach (var value in first)
			sum += value;
		foreach (var value in rest)
			sum = (sum * 10) + value;
		return sum;
	}

	private static int Sum(ReadOnlySpan<int> values)
	{
		var sum = 0;
		foreach (var value in values)
			sum = (sum * 7) + value;
		return sum;
	}

	private static int Letters(ReadOnlySpan<string> words)
	{
		var sum = 0;
		foreach (var word in words)
			sum = (sum * 3) + word.Length;
		return sum;
	}

	private static int[] Doubled(int[] values)
	{
		var doubled = new int[values.Length];
		for (var i = 0; i < values.Length; i++)
			doubled[i] = values[i] * 2;
		return doubled;
	}

	private static List<int> Listed(int value) => [value, value + 1];

	private static int Weigh(int first, ReadOnlySpan<int> values) => (first * 1000) + Sum(values);

	private static bool StartsWithLetter(ReadOnlySpan<char> text, char letter) => !text.IsEmpty && text[0] == letter;

	private int Kinds(int kind)
	{
		switch (kind)
		{
			case 1 when StartsWithLetter(All, 'o'):
				return 10;
			case 1 when StartsWithLetter(First, 'A'):
				return 11;
			default:
				return 12;
		}
	}

	private int Heads()
	{
		ReadOnlySpan<char> Head(int length) => _scratch.AsSpan(0, length);
		var head = Head(2);
		return Mix(head.Length, head[0]);
	}

	public static int Probe()
	{
		var carried = new SpanCarried("one two three");
		var sum = 0;
		foreach (var weight in Weights)
			sum = Mix(sum, weight);
		sum = Mix(sum, Weights[1]);
		for (var i = 0; i < 3; i++)
		{
			sum = Mix(sum, carried[i].Length);
			sum = Mix(sum, carried[i][0]);
			sum = Mix(sum, carried.Upper(carried[i])[0]);
			sum = Mix(sum, carried.Upper(carried[i]).Length);
		}

		var upper = carried.Upper("beta");
		sum = Mix(sum, upper[0] + upper[1] + upper[3]);
		sum = Mix(sum, carried.Upper("xyz")[2]);
		sum = Mix(sum, carried.Slice(4, 3)[2]);
		sum = Mix(sum, carried.Heads());

		var text = new CarriedText("root child leaf");
		var root = new CarriedNode(text, 0, 4, null);
		var leaf = new CarriedNode(text, 11, 4, new CarriedNode(text, 5, 5, root));
		sum = Mix(sum, leaf.Word[0]);
		sum = Mix(sum, leaf.RootWord.Length);
		sum = Mix(sum, leaf.RootWord[3]);

		foreach (var line in new CarriedLines("ab|c||def"))
		{
			sum = Mix(sum, line.Length);
			sum = Mix(sum, line.IsEmpty ? -1 : line[^1]);
		}

		sum = Mix(sum, Total([1, 2]));
		sum = Mix(sum, Total([1], [2, 3]));

		var numbers = new List<int> { 4, 5, 6 };
		var words = new List<string> { "a", "bcd", "ef" };
		sum = Mix(sum, Sum(CollectionsMarshal.AsSpan(numbers)));
		sum = Mix(sum, Letters(CollectionsMarshal.AsSpan(words)));
		sum = Mix(sum, Sum(CollectionsMarshal.AsSpan(Listed(7))));

		for (var i = 0; i < carried.All.Length && carried.All[i] != ' '; i++)
			sum = Mix(sum, carried.All[i]);
		sum = Mix(sum, carried.Kinds(1));
		sum = Mix(sum, carried.Kinds(2));
		sum = Mix(sum, new SpanCarried("two").Kinds(1));

		var paired = Pair(carried.Note("first"), carried.Cut("ab cd"));
		var least = Math.Min(2, 5) + carried.Cut("abc def").Length;
		sum = Mix(sum, paired);
		sum = Mix(sum, Weigh(carried.Note("second"), Doubled([4, 5])));
		sum = Mix(sum, least);
		sum = Mix(sum, carried._log.Length);
		sum = Mix(sum, carried._log.IndexOf("cut", StringComparison.Ordinal));

		void Add(int[] values) => carried._total += Sum(Doubled(values));
		Add([1, 2]);
		Add([3]);
		sum = Mix(sum, carried._total);

		double[] dashes = [double.NaN, -0.0, 2.5];
		var others = new List<double> { double.NaN, 0.0, 2.5 };
		if (dashes.AsSpan().SequenceEqual([.. others]))
			sum = Mix(sum, 1);
		sum = Mix(sum, dashes.AsSpan().SequenceEqual([1.0]) ? 1 : 0);

		ReadOnlySpan<byte> bytes = "a b/c"u8;
		sum = Mix(sum, bytes.IndexOfAny((byte)'/', (byte)' '));
		sum = Mix(sum, bytes[2..].IndexOfAny((byte)'/', (byte)'x', (byte)'c'));
		sum = Mix(sum, bytes.IndexOf("b/"u8));
		sum = Mix(sum, bytes.IndexOf("/a"u8));

		string? marks = "one highlight two";
		var flags = new CarriedFlags { Marked = marks is { } found && found.Split(' ').Contains("highlight") };
		sum = Mix(sum, flags.Marked ? 1 : 0);
		return sum;
	}
}
