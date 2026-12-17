using System.Buffers;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// A list of a type parameter that keeps the elements past its count, a generic struct that is not readonly, as
/// SplashTheMusical's PooledList is.
/// </summary>
internal struct GrownList<T>
{
	private readonly List<T> _items;
	private int _count;

	public GrownList(T first)
	{
		_items = [first];
		_count = 1;
	}

	public readonly int Count => _count;

	public readonly T this[int index]
	{
		get
		{
			if ((uint)index >= (uint)_count)
				throw new IndexOutOfRangeException("The index is past the list's end.");
			return _items[index];
		}
	}

	public void Add(T item)
	{
		if (_count == _items.Count)
			_items.Add(item);
		else
			_items[_count] = item;
		_count++;
	}

	public void Truncate(int count) => _count = count;
}

/// <summary>
/// A list over an array of a type parameter that it grows, whose readonly indexer gives a ref to an element, as
/// SplashTheMusical's PooledList does. Java makes no array of a type parameter that is not constrained to class.
/// </summary>
internal struct RefList<T>
	where T : class
{
	private T?[] _items;
	private int _count;

	public RefList(int capacity) => _items = new T?[capacity];

	public readonly int Count => _count;

	public readonly ref T? this[int index]
	{
		get
		{
			if ((uint)index >= (uint)_count)
				throw new IndexOutOfRangeException("The index is past the list's end.");
			return ref _items[index];
		}
	}

	public void Add(T item)
	{
		if (_count == _items.Length)
			Array.Resize(ref _items, _items.Length * 2);
		_items[_count] = item;
		_count++;
	}
}

/// <summary>A run of bytes over an array that it grows, whose indexer gives a ref to a byte.</summary>
internal struct ByteRun
{
	private byte[] _bytes;
	private int _count;

	public ByteRun(int capacity) => _bytes = new byte[capacity];

	public readonly int Count => _count;

	public readonly ref byte this[int index] => ref _bytes[index];

	public void Add(byte value)
	{
		if (_count == _bytes.Length)
			Array.Resize(ref _bytes, (_bytes.Length * 2) + 1);
		_bytes[_count] = value;
		_count++;
	}
}

/// <summary>A stack of conditions in a list of bytes, as a lexer of SplashTheMusical keeps its states.</summary>
internal sealed class Conditions
{
	private GrownList<byte> _conditions;

	public Conditions(byte initial)
	{
		_conditions = new GrownList<byte>(initial);
	}

	public byte Condition => _conditions[_conditions.Count - 1];

	public void Push(byte condition) => _conditions.Add(condition);

	public void Pop()
	{
		if (_conditions.Count > 1)
			_conditions.Truncate(_conditions.Count - 1);
	}
}

/// <summary>A struct that reads a readonly field's list in a readonly member, which C# reads without a copy.</summary>
internal struct Lookup
{
	private readonly GrownList<int> _values;

	public Lookup(int first, int second)
	{
		_values = new GrownList<int>(first);
		_values.Add(second);
	}

	public readonly int Sum() => _values[0] + _values[_values.Count - 1];
}

/// <summary>
/// ArrayBufferWriter of bytes: written by Write and by GetSpan and Advance, grown from empty and from a capacity, read by
/// its written span, its counts and ToArray, cleared and reset, and the exceptions of Advance and of a capacity of 0. And
/// the indexers of generic structs of bytes, of ints and of strings, and indexers that give a ref.
/// </summary>
internal static class ByteBuffers
{
	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	private static int Checksum(ReadOnlySpan<byte> bytes)
	{
		var sum = 0;
		foreach (var value in bytes)
			sum = Mix(sum, value);
		return Mix(sum, bytes.Length);
	}

	/// <summary>Writes the low byte of each char through GetSpan and Advance, as SvgWriter writes an ASCII name.</summary>
	private static void WriteAscii(ArrayBufferWriter<byte> output, string text)
	{
		var span = output.GetSpan(text.Length);
		for (var i = 0; i < text.Length; i++)
			span[i] = (byte)text[i];
		output.Advance(text.Length);
	}

	private static int Counts(int sum, ArrayBufferWriter<byte> buffer)
	{
		sum = Mix(sum, buffer.WrittenCount);
		sum = Mix(sum, buffer.Capacity);
		return Mix(sum, buffer.FreeCapacity);
	}

	public static int Writers()
	{
		var buffer = new ArrayBufferWriter<byte>();
		var sum = Counts(0, buffer);
		buffer.Write("<svg>"u8);
		sum = Counts(sum, buffer);
		WriteAscii(buffer, "path");
		buffer.Write((ReadOnlySpan<byte>)[200, 7]);
		sum = Counts(sum, buffer);
		sum = Mix(sum, Checksum(buffer.WrittenSpan));
		var start = buffer.WrittenCount;
		buffer.Write("</svg>"u8);
		var tail = buffer.WrittenSpan[start..].ToArray();
		sum = Mix(sum, Checksum(tail));
		var whole = buffer.WrittenSpan.ToArray();
		whole[0] = 0;
		sum = Mix(sum, buffer.WrittenSpan[0] + whole.Length);
		buffer.Clear();
		sum = Counts(sum, buffer);
		var span = buffer.GetSpan();
		sum = Mix(sum, span.Length);
		sum = Mix(sum, span[0]);

		var sized = new ArrayBufferWriter<byte>(4);
		sum = Counts(sum, sized);
		sized.Write("0123456789"u8);
		sum = Counts(sum, sized);
		sized.GetSpan(100);
		sum = Counts(sum, sized);
		sized.ResetWrittenCount();
		sized.Write("ab"u8);
		sum = Mix(sum, Checksum(sized.WrittenSpan));
		return Counts(sum, sized);
	}

	public static int Throws()
	{
		var sum = 0;
		var buffer = new ArrayBufferWriter<byte>(8);
		try
		{
			buffer.Advance(9);
		}
		catch (InvalidOperationException)
		{
			sum = Mix(sum, 1);
		}

		try
		{
			buffer.Advance(-1);
		}
		catch (ArgumentException)
		{
			sum = Mix(sum, 2);
		}

		try
		{
			sum = Mix(sum, new ArrayBufferWriter<byte>(0).Capacity);
		}
		catch (ArgumentException)
		{
			sum = Mix(sum, 3);
		}

		return Mix(sum, buffer.WrittenCount);
	}

	public static int Lists()
	{
		var conditions = new Conditions(3);
		var sum = Mix(0, conditions.Condition);
		conditions.Push(250);
		conditions.Push(7);
		sum = Mix(sum, conditions.Condition);
		conditions.Pop();
		sum = Mix(sum, conditions.Condition);
		conditions.Pop();
		conditions.Pop();
		sum = Mix(sum, conditions.Condition);

		var registered = new GrownList<byte>(0);
		for (var i = 1; i < 5; i++)
			registered.Add(unchecked((byte)(i * 100)));
		registered.Truncate(3);
		registered.Add(9);
		for (var i = 0; i < registered.Count; i++)
			sum = Mix(sum, registered[i]);
		try
		{
			sum = Mix(sum, registered[4]);
		}
		catch (IndexOutOfRangeException)
		{
			sum = Mix(sum, -1);
		}

		var copied = registered;
		copied.Add(77);
		sum = Mix(sum, copied.Count * 10 + registered.Count);

		var words = new RefList<string>(1);
		words.Add("a");
		words.Add("bc");
		words.Add("def");
		sum = Mix(sum, words[2]!.Length + words.Count);
		try
		{
			sum = Mix(sum, words[3]!.Length);
		}
		catch (IndexOutOfRangeException)
		{
			sum = Mix(sum, -2);
		}

		var run = new ByteRun(0);
		for (var i = 0; i < 4; i++)
			run.Add(unchecked((byte)(250 + i * 3)));
		for (var i = 0; i < run.Count; i++)
			sum = Mix(sum, run[i]);
		return Mix(sum, new Lookup(5, 9).Sum());
	}

	public static int Probe() => Mix(Mix(Writers(), Throws()), Lists());
}
