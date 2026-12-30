namespace InauguralSwim.Tests.Samples;

/// <summary>Columns of each type of number and of chars, which start as <c>[]</c> and grow by Array.Resize, beside a list that does.</summary>
internal sealed class GrowingColumns
{
	private int[] _keys = [];
	private double[] _weights = [];
	private char[] _marks = [];
	private byte[] _codes = [];
	private long[] _stamps = [];
	private readonly List<int> _order = [];
	private int _count;

	public int[] Keys => _keys;

	public long[] Stamps => _stamps;

	public int Capacity => _keys.Length + _weights.Length + _marks.Length + _codes.Length + _stamps.Length;

	public void Add(int key)
	{
		if (_count == _keys.Length)
		{
			var size = _count == 0 ? 2 : _count * 2;
			Array.Resize(ref _keys, size);
			Array.Resize(ref _weights, size);
			Array.Resize(ref _marks, size);
			Array.Resize(ref _codes, size);
			Array.Resize(ref _stamps, size);
		}

		_keys[_count] = key;
		_weights[_count] = key / 4.0;
		_marks[_count] = (char)('a' + (key % 26));
		_codes[_count] = (byte)(key + 200);
		_stamps[_count] = key * 3_000_000_000L;
		_order.Add(key);
		_count++;
	}

	public void Reset()
	{
		_keys = [];
		_weights = [];
		_marks = [];
		_codes = [];
		_stamps = [];
		_order.Clear();
		_count = 0;
	}

	public int Mixed()
	{
		var sum = Capacity;
		for (var i = 0; i < _count; i++)
			sum = unchecked((sum * 31) + _keys[i] + (int)(_weights[i] * 4) + _marks[i] + _codes[i] + (int)(_stamps[i] % 1009) + _order[i]);
		return unchecked((sum * 31) + _order.Count);
	}
}

/// <summary>
/// Arrays that start as <c>[]</c>, in fields, locals, a params parameter, a span and a static table, and that every target
/// reads from one shared empty array: no object sees what another added, and the members that write an array write none of
/// it. <c>new int[0]</c> and a list are new for each object.
/// </summary>
internal static class EmptyArrays
{
	private static readonly int[] None = [];

	private static int Mix(int sum, int value) => unchecked((sum * 31) + value);

	private static int Given(params int[] values) => ReferenceEquals(values, None) ? 1 : values.Length + 10;

	private static int[] Squares(int count)
	{
		int[] squares = [];
		for (var i = 0; i < count; i++)
		{
			if (i == squares.Length)
				Array.Resize(ref squares, i + 2);
			squares[i] = i * i;
		}

		Array.Resize(ref squares, count);
		return squares;
	}

	private static int Lengths(Span<long> stamps, ReadOnlySpan<long> added)
	{
		stamps.Clear();
		stamps.Fill(7);
		added.CopyTo(stamps);
		return stamps.Length;
	}

	public static int Probe()
	{
		var first = new GrowingColumns();
		var second = new GrowingColumns();
		var third = new GrowingColumns();
		for (var i = 0; i < 5; i++)
			first.Add(i * 7);
		second.Add(3);
		var sum = Mix(first.Mixed(), second.Mixed());
		sum = Mix(sum, third.Capacity);
		first.Reset();
		sum = Mix(sum, first.Capacity);
		first.Add(11);
		sum = Mix(sum, first.Mixed());
		sum = Mix(sum, second.Mixed());
		return Mix(sum, third.Mixed());
	}

	public static int ProbeLocals()
	{
		var sum = 0;
		foreach (var square in Squares(5))
			sum = Mix(sum, square);
		sum = Mix(sum, Squares(0).Length);
		foreach (var square in Squares(3))
			sum = Mix(sum, square);
		int[]? held = null;
		held ??= [];
		Array.Resize(ref held, 2);
		held[1] = 4;
		int[] picked = held.Length > 2 ? held : [];
		return Mix(Mix(sum, held[1] + held.Length), picked.Length + None.Length);
	}

	public static int ProbeShared()
	{
		var first = new GrowingColumns();
		var second = new GrowingColumns();
		int[] made = new int[0];
		int[] listed = new int[] { };
		var sum = ReferenceEquals(first.Keys, second.Keys) ? 1 : 0;
		sum = Mix(sum, ReferenceEquals(first.Stamps, second.Stamps) ? 1 : 0);
		sum = Mix(sum, ReferenceEquals(first.Keys, Array.Empty<int>()) ? 1 : 0);
		sum = Mix(sum, ReferenceEquals(first.Keys, made) ? 1 : 0);
		sum = Mix(sum, ReferenceEquals(first.Keys, listed) ? 1 : 0);
		sum = Mix(sum, ReferenceEquals(made, new int[0]) ? 1 : 0);
		sum = Mix(sum, Given());
		return Mix(sum, Given(4));
	}

	public static int ProbeWritten()
	{
		int[] keys = [];
		double[] weights = [];
		long[] stamps = [];
		char[] marks = [];
		byte[] codes = [];
		Array.Sort(keys);
		Array.Sort(weights);
		Array.Sort(stamps);
		Array.Clear(keys);
		Array.Clear(stamps);
		marks.AsSpan().Fill('x');
		codes.AsSpan().Clear();
		var copied = Lengths(stamps, stamps) + Lengths(default, []) + Lengths([], default);
		return keys.Length + weights.Length + stamps.Length + marks.Length + codes.Length + copied + new GrowingColumns().Mixed();
	}
}
