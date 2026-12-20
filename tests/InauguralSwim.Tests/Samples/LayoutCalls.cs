using System.Runtime.InteropServices;
using System.Text;

namespace InauguralSwim.Tests.Samples;

/// <summary>A vertex of a graph, which .NET compares by reference.</summary>
internal sealed class Vertex(int id)
{
	public int Id { get; } = id;
}

/// <summary>A cell of a grid that a layout sorts by its column, then its row.</summary>
internal readonly record struct GridSlot(double Column, double Row, int Order);

/// <summary>The order of grid slots, which Array.Sort takes as an IComparer.</summary>
internal sealed class GridSlotOrder : IComparer<GridSlot>
{
	public static readonly GridSlotOrder Instance = new();

	public int Compare(GridSlot x, GridSlot y)
	{
		var byColumn = x.Column.CompareTo(y.Column);
		if (byColumn != 0)
			return byColumn;
		return x.Row.CompareTo(y.Row);
	}
}

/// <summary>
/// Members of .NET that SplashTheMusical's layout calls: Array.IndexOf of objects, Contains of a set or a list as a
/// delegate, writes of the Length of a StringBuilder, Array.Resize of an out local, long.CompareTo, var patterns of the
/// parts of a tuple, Array.Sort by an IComparer of the sources, and CollectionsMarshal.AsSpan of a list.
/// </summary>
internal static class LayoutCalls
{
	public static int Probe()
	{
		var sum = ObjectIndexes();
		sum = Mix(sum, SearchDelegates());
		sum = Mix(sum, BuilderLengths());
		sum = Mix(sum, OutResizes());
		sum = Mix(sum, LongOrders());
		sum = Mix(sum, TupleParts());
		sum = Mix(sum, ComparerSorts());
		sum = Mix(sum, ListSpans());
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

	private static Vertex? At(Vertex?[] vertices, int index, ref int reads)
	{
		reads++;
		return vertices[index];
	}

	/// <summary>Array.IndexOf of vertices finds the same object, or null, from a start and for a count.</summary>
	private static int ObjectIndexes()
	{
		var a = new Vertex(1);
		var b = new Vertex(2);
		var vertices = new Vertex?[] { a, null, b, a };
		var reads = 0;
		var sum = Array.IndexOf(vertices, a);
		sum = Mix(sum, Array.IndexOf(vertices, null));
		sum = Mix(sum, Array.IndexOf(vertices, a, 1));
		sum = Mix(sum, Array.IndexOf(vertices, b, 0, 2));
		sum = Mix(sum, Array.IndexOf(vertices, new Vertex(1)));
		sum = Mix(sum, Array.IndexOf(vertices, At(vertices, 2, ref reads)));
		return Mix(sum, reads);
	}

	/// <summary>Contains of a set and of a list as the predicate of FindAll, Exists and FindIndex.</summary>
	private static int SearchDelegates()
	{
		var kept = new HashSet<string>(StringComparer.Ordinal) { "a", "c" };
		var words = new List<string> { "a", "b", "c", "d" };
		var found = words.FindAll(kept.Contains);
		var sum = found.Count;
		foreach (var word in found)
			sum = Mix(sum, Text(word));
		var a = new Vertex(1);
		var b = new Vertex(2);
		var vertices = new List<Vertex> { a, b };
		var others = new List<Vertex> { b, new Vertex(1) };
		sum = Mix(sum, vertices.FindIndex(others.Contains));
		var copies = new List<Vertex> { new(2) };
		sum = Mix(sum, vertices.Exists(copies.Contains) ? 1 : 0);
		var numbers = new List<int> { 3, 5 };
		Predicate<int> isNumber = numbers.Contains;
		return Mix(sum, (isNumber(5) ? 2 : 0) + (isNumber(4) ? 1 : 0));
	}

	/// <summary>The Length of a StringBuilder cut by --, -= and =, padded with '\0' by =, and given by an assignment.</summary>
	private static int BuilderLengths()
	{
		var builder = new StringBuilder("abc,");
		builder.Length--;
		var sum = Text(builder.ToString());
		builder.Length = 5;
		sum = Mix(sum, builder.Length);
		sum = Mix(sum, builder[4]);
		builder.Length -= 4;
		sum = Mix(sum, Text(builder.ToString()));
		sum = Mix(sum, --builder.Length);
		var length = builder.Length = 2;
		sum = Mix(sum, length);
		builder.Append('z');
		sum = Mix(sum, Text(builder.ToString()));
		for (var i = 0; i < 2; builder.Length++)
			i++;
		return Mix(sum, builder.Length);
	}

	/// <summary>Array.Resize of the out local of TryGetValue, which grows a table of names as a layout's graph does.</summary>
	private static int OutResizes()
	{
		var made = new Dictionary<string, string?[]>(StringComparer.Ordinal);
		var sum = 0;
		for (var number = 1; number < 6; number++)
		{
			if (!made.TryGetValue("p", out var names) || names.Length <= number)
			{
				Array.Resize(ref names, Math.Max(number + 1, (names?.Length ?? 1) * 2));
				made["p"] = names;
			}

			names[number] = "n" + number;
			sum = Mix(sum, names.Length);
		}

		foreach (var name in made["p"])
			sum = Mix(sum, name is null ? 0 : Text(name));
		return sum;
	}

	/// <summary>long.CompareTo gives -1, 0 or 1, past an int's range too, and orders a list of tuples by a long.</summary>
	private static int LongOrders()
	{
		var sum = 5L.CompareTo(3L) + 10;
		sum = Mix(sum, (-3L).CompareTo(5000000000L));
		sum = Mix(sum, 5000000000L.CompareTo(5000000000L));
		sum = Mix(sum, (-5000000000L).CompareTo(-5000000001L));
		var indexed = new List<(long Index, int Value)> { (5000000000L, 1), (-3L, 2), (7L, 3) };
		indexed.Sort(static (a, b) => a.Index.CompareTo(b.Index));
		foreach (var (_, value) in indexed)
			sum = Mix(sum, value);
		return sum;
	}

	private static (double Column, double Row)? Cell(int i) => i % 3 == 0 ? null : (i * 1.5, i - 2.0);

	/// <summary>var (a, b) of a nullable tuple, which matches one that is not null, of a tuple local, and of a switch's arm.</summary>
	private static int TupleParts()
	{
		var sum = 0;
		for (var i = 0; i < 7; i++)
		{
			if (Cell(i) is var (column, row) && column > 2)
				sum = Mix(sum, (int)(column * 10 + row));
			sum = Mix(sum, Cell(i) switch
			{
				var (c, r) => (int)(c + r),
				_ => 1,
			});
		}

		var pair = (3, "four");
		if (pair is var (count, word) && count > 2)
			sum = Mix(sum, count + Text(word));
		return sum;
	}

	private static GridSlotOrder Order(ref int orders)
	{
		orders++;
		return GridSlotOrder.Instance;
	}

	/// <summary>Array.Sort of a run and of a whole array by an IComparer of the sources, which is read once.</summary>
	private static int ComparerSorts()
	{
		var orders = 0;
		var slots = new GridSlot[]
		{
			new(2.5, 1, 0), new(1.0, 3, 1), new(2.5, 0, 2), new(-1, 2, 3), new(1.0, 1, 4), new(1.0, 3, 5),
		};
		Array.Sort(slots, 1, 3, GridSlotOrder.Instance);
		var sum = 0;
		foreach (var slot in slots)
			sum = Mix(sum, slot.Order);
		Array.Sort(slots, Order(ref orders));
		foreach (var slot in slots)
			sum = Mix(sum, slot.Order);
		return Mix(sum, orders);
	}

	/// <summary>A span of a list, read and written by index and by foreach, whose writes the list sees.</summary>
	private static int ListSpans()
	{
		var numbers = new List<int> { 4, 8, 15, 16 };
		var span = CollectionsMarshal.AsSpan(numbers);
		var sum = span.Length;
		for (var i = 0; i < span.Length - 1; i++)
			sum = Mix(sum, span[i + 1] - span[i]);
		span[1] = 40;
		span[^1] = span[^1] + 2;
		sum = Mix(sum, numbers[1] + numbers[3]);
		ReadOnlySpan<int> view = CollectionsMarshal.AsSpan(numbers);
		foreach (var number in view)
			sum = Mix(sum, number);
		var vertices = new List<Vertex> { new(7), new(9) };
		var held = CollectionsMarshal.AsSpan(vertices);
		foreach (var vertex in held)
			sum = Mix(sum, vertex.Id);
		return sum;
	}
}
