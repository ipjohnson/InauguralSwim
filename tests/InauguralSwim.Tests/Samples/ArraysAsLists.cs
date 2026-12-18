namespace InauguralSwim.Tests.Samples;

/// <summary>A peak of a range, a record that arrays and lists hold by reference.</summary>
internal sealed record Peak(string Name, int Height);

/// <summary>A notch that changes, a struct that is not readonly, which C# copies where a list gives it.</summary>
internal struct Notch
{
	public int Depth;
}

/// <summary>What has a price, an interface that a list of the class that implements it becomes a list of by variance.</summary>
internal interface IPriced
{
	int Price();
}

/// <summary>A panel, the base class that a list or an array of its derived class becomes a list of.</summary>
internal abstract class Panel
{
	public abstract int Area();
}

internal sealed class GlassPanel : Panel, IPriced
{
	private readonly int _side;

	public GlassPanel(int side)
	{
		_side = side;
	}

	public override int Area() => _side * _side;

	public int Price() => _side * 3;
}

/// <summary>A class that holds an array as a list it was given, which sees the array's later writes.</summary>
internal sealed class HeldHeights
{
	private readonly IReadOnlyList<int> _heights;

	public HeldHeights(int[] heights)
	{
		_heights = heights;
	}

	public IReadOnlyList<int> Heights => _heights;

	public int Highest()
	{
		var top = int.MinValue;
		foreach (var height in _heights)
			top = Math.Max(top, height);
		return top;
	}
}

/// <summary>
/// Arrays of ints, strings, records, structs, doubles, longs, chars, bools and lists passed, held and returned where a list
/// type is expected, each written after and read through the list, and lists of a derived class as lists of its base by
/// variance.
/// </summary>
internal static class ArraysAsLists
{
	public static int Probe()
	{
		var sum = 0;
		sum = Mix(sum, Ints());
		sum = Mix(sum, Texts());
		sum = Mix(sum, Records());
		sum = Mix(sum, Structs());
		sum = Mix(sum, Numbers());
		sum = Mix(sum, Nested());
		sum = Mix(sum, Variance());
		return sum;
	}

	/// <summary>An array of ints as IReadOnlyList, IEnumerable and IList, whose writes each sees, and copied into a list.</summary>
	private static int Ints()
	{
		int[] values = [3, 1, 4];
		IReadOnlyList<int> list = values;
		var sum = Total(values);
		values[1] = 10;
		sum = Mix(sum, list[1]);
		sum = Mix(sum, list.Count);
		sum = Mix(sum, Total(values));
		IList<int> writable = values;
		writable[0] = 7;
		sum = Mix(sum, values[0]);
		sum = Mix(sum, list[0]);
		sum = Mix(sum, writable.IndexOf(4));
		sum = Mix(sum, writable.Contains(10) ? 1 : 2);
		var copy = new List<int>(values);
		values[2] = 99;
		sum = Mix(sum, copy[2]);
		copy.AddRange(values);
		sum = Mix(sum, copy.Count);
		sum = Mix(sum, copy[5]);
		List<int> spread = [.. list, 5];
		sum = Mix(sum, spread.Count);
		sum = Mix(sum, spread[2]);

		var held = new HeldHeights(values);
		values[1] = 500;
		sum = Mix(sum, held.Highest());
		sum = Mix(sum, held.Heights[1]);

		int[]? none = null;
		IReadOnlyList<int>? nothing = none;
		sum = Mix(sum, nothing is null ? 1 : 2);
		return sum;
	}

	private static int Total(IEnumerable<int> items)
	{
		var sum = 0;
		foreach (var item in items)
			sum = Mix(sum, item);
		return sum;
	}

	/// <summary>An array of strings as a list, returned from a method and read after a write.</summary>
	private static int Texts()
	{
		var names = new string[] { "alpha", "be", "gamma" };
		var list = Listed(names);
		names[0] = "a";
		var sum = Mix(0, list[0].Length);
		sum = Mix(sum, Letters(names));
		IList<string> writable = names;
		writable[2] = "omega!";
		sum = Mix(sum, names[2].Length);
		sum = Mix(sum, writable.IndexOf("be"));
		return sum;
	}

	private static IReadOnlyList<string> Listed(string[] names) => names;

	private static int Letters(IEnumerable<string> words)
	{
		var sum = 0;
		foreach (var word in words)
			sum = Mix(sum, word.Length);
		return sum;
	}

	/// <summary>An array of records as a list, whose elements the array replaces after.</summary>
	private static int Records()
	{
		Peak[] peaks = [new("low", 100), new("high", 900)];
		IReadOnlyList<Peak> list = peaks;
		var sum = Heights(peaks);
		peaks[0] = new Peak("mid", 450);
		sum = Mix(sum, list[0].Height);
		sum = Mix(sum, list[0] == new Peak("mid", 450) ? 1 : 2);
		sum = Mix(sum, Heights(peaks));
		foreach (var (name, height) in list)
			sum = Mix(sum, name.Length + height);
		return sum;
	}

	private static int Heights(IEnumerable<Peak> peaks)
	{
		var sum = 0;
		foreach (var peak in peaks)
			sum = Mix(sum, peak.Height);
		return sum;
	}

	/// <summary>
	/// An array of structs as a list: the list sees the array's writes, a struct read from the list is a copy, and a struct
	/// written to the list is a copy too.
	/// </summary>
	private static int Structs()
	{
		var notches = new Notch[2];
		IReadOnlyList<Notch> list = notches;
		notches[0].Depth = 5;
		var sum = Mix(0, list[0].Depth);
		var read = list[0];
		read.Depth = 50;
		sum = Mix(sum, notches[0].Depth);
		IList<Notch> writable = notches;
		var written = new Notch();
		written.Depth = 8;
		writable[1] = written;
		written.Depth = 80;
		sum = Mix(sum, notches[1].Depth);
		sum = Mix(sum, Depths(notches));
		return sum;
	}

	private static int Depths(IEnumerable<Notch> notches)
	{
		var sum = 0;
		foreach (var notch in notches)
			sum = Mix(sum, notch.Depth);
		return sum;
	}

	/// <summary>Arrays of doubles, longs, chars and bools as lists, each written after.</summary>
	private static int Numbers()
	{
		double[] weights = [0.5, 2.25];
		IReadOnlyList<double> weightList = weights;
		weights[1] = 4.75;
		var sum = Mix(0, (int)(weightList[1] * 4));

		long[] counts = [1L << 40, 7];
		IReadOnlyList<long> countList = counts;
		counts[0] += 1;
		sum = Mix(sum, (int)(countList[0] >> 20));

		char[] letters = ['a', 'b'];
		IReadOnlyList<char> letterList = letters;
		letters[1] = 'z';
		sum = Mix(sum, letterList[1]);

		bool[] flags = [false, false];
		IReadOnlyList<bool> flagList = flags;
		flags[0] = true;
		sum = Mix(sum, flagList[0] ? 3 : 4);
		sum = Mix(sum, flagList.Count);
		return sum;
	}

	/// <summary>An array of lists as a list of lists, and an array of arrays as a list of arrays.</summary>
	private static int Nested()
	{
		var rows = new List<int>[] { [1, 2], [3] };
		IReadOnlyList<IReadOnlyList<int>> grid = rows;
		rows[1] = [4, 5, 6];
		var sum = Mix(0, grid[1].Count);
		rows[0].Add(9);
		sum = Mix(sum, grid[0][2]);

		var blocks = new int[][] { [1], [2, 3] };
		IReadOnlyList<int[]> blockList = blocks;
		blocks[0][0] = 40;
		sum = Mix(sum, blockList[0][0]);
		return sum;
	}

	/// <summary>
	/// A list of a derived class as an IEnumerable and an IReadOnlyList of its base and of an interface, which sees the list's
	/// later changes, an array of the derived class as a list of its base, a list of lists as a list of read-only lists, and
	/// a list of tuples as a list of tuples whose elements C# names otherwise, which is the list itself.
	/// </summary>
	private static int Variance()
	{
		var glass = new List<GlassPanel> { new(2), new(3) };
		var sum = Areas(glass);
		IReadOnlyList<Panel> panels = glass;
		glass.Add(new GlassPanel(4));
		sum = Mix(sum, panels.Count);
		sum = Mix(sum, panels[2].Area());
		IReadOnlyList<IPriced> priced = glass;
		sum = Mix(sum, priced[1].Price());

		var array = new GlassPanel[] { new(5) };
		IReadOnlyList<Panel> fromArray = array;
		array[0] = new GlassPanel(6);
		sum = Mix(sum, fromArray[0].Area());
		sum = Mix(sum, Areas(array));

		var lists = new List<List<int>> { new() { 1 } };
		IReadOnlyList<IReadOnlyList<int>> readOnly = lists;
		lists[0].Add(2);
		sum = Mix(sum, readOnly[0].Count);

		var pairs = new List<(int, string)> { (1, "a") };
		IReadOnlyList<(int Rank, string Name)> named = pairs;
		List<(int Order, string Label)> renamed = pairs;
		pairs.Add((2, "bb"));
		sum = Mix(sum, named[1].Rank + named[1].Name.Length);
		sum = Mix(sum, renamed.Count);
		return sum;
	}

	private static int Areas(IEnumerable<Panel> panels)
	{
		var sum = 0;
		foreach (var panel in panels)
			sum = Mix(sum, panel.Area());
		return sum;
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
