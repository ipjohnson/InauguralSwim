using System.Buffers;
using System.Runtime.CompilerServices;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// A list over an array of <see cref="ArrayPool{T}.Shared"/>, whose indexer gives a ref to an element, as
/// SplashTheMusical's PooledList is. Its type parameter holds a struct that is not readonly, so its generic code copies
/// a value where C# copies it: an item it adds, the span it adds and the list it makes.
/// </summary>
internal struct PooledItems<T>
{
	private T[] _items;
	private int _count;

	public PooledItems(int capacity) => _items = ArrayPool<T>.Shared.Rent(capacity);

	public readonly int Count => _count;

	public readonly ref T this[int index]
	{
		get
		{
			if ((uint)index >= (uint)_count)
				throw new IndexOutOfRangeException("The index is past the list's end.");
			return ref _items[index];
		}
	}

	public readonly Span<T> AsSpan() => _items.AsSpan(0, _count);

	public void Add(T item)
	{
		if (_count == _items.Length)
			Grow(_count + 1);
		_items[_count] = item;
		_count++;
	}

	public void AddRange(ReadOnlySpan<T> items)
	{
		if (_count + items.Length > _items.Length)
			Grow(_count + items.Length);
		items.CopyTo(_items.AsSpan(_count));
		_count += items.Length;
	}

	public readonly T Last() => _items[_count - 1];

	public readonly List<T> ToList()
	{
		var list = new List<T>(_count);
		list.AddRange(AsSpan());
		return list;
	}

	public void Dispose()
	{
		ArrayPool<T>.Shared.Return(_items, RuntimeHelpers.IsReferenceOrContainsReferences<T>());
		_items = [];
		_count = 0;
	}

	private void Grow(int minimum)
	{
		var grown = ArrayPool<T>.Shared.Rent(Math.Max(minimum, _items.Length * 2));
		_items.AsSpan(0, _count).CopyTo(grown);
		ArrayPool<T>.Shared.Return(_items, RuntimeHelpers.IsReferenceOrContainsReferences<T>());
		_items = grown;
	}
}

/// <summary>A struct that is not readonly, which a pooled list holds.</summary>
internal struct Tallied
{
	public string Name;
	public int Count;
}

/// <summary>A struct of numbers only, which holds no reference.</summary>
internal struct NumberPair
{
	public int Start { get; set; }

	public int Length { get; set; }
}

internal sealed record Duotone(string Background, string Foreground)
{
	public string? Accent { get; init; }
}

internal sealed record Glaze
{
	public double Opacity { get; init; } = 1;

	public double? Radius { get; init; }

	public Duotone? Duotone { get; init; }

	public bool Flat { get; init; }
}

/// <summary>
/// A struct that is not readonly as the type argument of a pooled list, IsReferenceOrContainsReferences of types C# knows,
/// BinarySearch of a span and HashCode.Combine of records, as SplashTheMusical's parsers and caches call them, as a
/// sample the transpiler's tests run in every target.
/// </summary>
internal static class StructArguments
{
	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	/// <summary>Each copy of a struct in and out of a pooled list is its own, and a ref to an element changes the element.</summary>
	public static int Copies()
	{
		var tallies = new PooledItems<Tallied>(2);
		var added = new Tallied { Name = "a", Count = 1 };
		tallies.Add(added);
		added.Count = 10;
		tallies.Add(new Tallied { Name = "b", Count = 2 });
		tallies.Add(added);
		tallies[0].Count += 5;
		var read = tallies[1];
		read.Count = 50;
		var last = tallies.Last();
		last.Count = 70;
		var third = new Tallied { Name = "c", Count = 3 };
		var fourth = new Tallied { Name = "d", Count = 4 };
		Tallied[] more = [third, fourth];
		tallies.AddRange(more);
		more[0].Count = 30;
		var list = tallies.ToList();
		tallies[3].Count = 33;
		tallies[4].Count += 40;
		var sum = 0;
		for (var i = 0; i < tallies.Count; i++)
			sum = Mix(sum, tallies[i].Count + tallies[i].Name.Length);
		foreach (var tally in list)
			sum = Mix(sum, tally.Count);
		sum = Mix(sum, added.Count + read.Count + last.Count + more[0].Count);
		tallies.Dispose();
		return Mix(sum, tallies.Count);
	}

	/// <summary>IsReferenceOrContainsReferences of a number, a string, a struct of numbers and a struct with a string.</summary>
	public static int References() =>
		Bit(RuntimeHelpers.IsReferenceOrContainsReferences<int>(), 1)
		+ Bit(RuntimeHelpers.IsReferenceOrContainsReferences<string>(), 2)
		+ Bit(RuntimeHelpers.IsReferenceOrContainsReferences<NumberPair>(), 4)
		+ Bit(RuntimeHelpers.IsReferenceOrContainsReferences<Tallied>(), 8)
		+ Bit(RuntimeHelpers.IsReferenceOrContainsReferences<Duotone>(), 16);

	private static int Bit(bool set, int bit) => set ? bit : 0;

	/// <summary>BinarySearch of spans of ints, whole and a run, and of spans of chars, found and not found.</summary>
	public static int Searches()
	{
		int[] opened = [2, 5, 9, 14];
		var sum = 0;
		for (var value = 0; value < 16; value++)
		{
			sum = Mix(sum, opened.AsSpan().BinarySearch(value));
			sum = Mix(sum, opened.AsSpan(1, 2).BinarySearch(value));
		}

		ReadOnlySpan<char> letters = "bdfh";
		sum = Mix(sum, letters.BinarySearch('f'));
		sum = Mix(sum, letters.BinarySearch('a'));
		sum = Mix(sum, letters[1..].BinarySearch('z'));
		return sum;
	}

	private static int Hash(Duotone colors, Glaze shade) => HashCode.Combine(colors, shade);

	/// <summary>
	/// HashCode.Combine of two records gives one hash of records that are equal and another of records that differ, as
	/// .NET's does. .NET seeds its hash at random in each process, so the hashes are compared, not printed.
	/// </summary>
	public static int Hashes()
	{
		var night = new Duotone("#000", "#fff");
		var shade = new Glaze { Radius = 2, Duotone = night };
		var equal = new Glaze { Radius = 2, Duotone = new Duotone("#000", "#fff") };
		var same = Hash(new Duotone("#000", "#fff"), equal);
		var accented = Hash(night with { Accent = "#f00" }, shade);
		var flat = Hash(night, shade with { Flat = true });
		var unrounded = Hash(night, shade with { Radius = null });
		var bare = Hash(night, shade with { Duotone = null });
		var first = Hash(night, shade);
		var unpainted = new Glaze { Radius = 2 };
		return (first == same ? 1 : 0) + (first != accented ? 2 : 0) + (first != flat ? 4 : 0) + (first != unrounded ? 8 : 0) + (first != bare ? 16 : 0)
			+ (bare == Hash(night, unpainted) ? 32 : 0);
	}

	public static int Probe() => Mix(Mix(Mix(Copies(), References()), Searches()), Hashes());
}
