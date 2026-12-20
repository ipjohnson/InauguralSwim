namespace InauguralSwim.Features;

/// <summary>
/// <c>Queue&lt;T&gt;</c> as .NET has it: a ring buffer, in which Enqueue writes at the tail and Dequeue reads at the head,
/// each in constant time but when the ring grows to twice its size. The ring is a list, because Java makes no array of a
/// type parameter. The subset has no default of a type parameter, so a slot that holds no element holds the element whose
/// Enqueue grew the ring, or the one a Dequeue left, until an Enqueue writes over it. TryDequeue takes .NET's default of
/// the element type, which the transpiler gives. It is a T?, because that default is null for a T of a class, as .NET's
/// out value is after a false.
/// </summary>
internal sealed class Queue<T>
{
	private List<T> _ring = [];
	private int _head;
	private int _count;

	public int Count => _count;

	public void Enqueue(T item)
	{
		if (_count == _ring.Count)
			Grow(item);
		_ring[(_head + _count) % _ring.Count] = item;
		_count++;
	}

	public T Dequeue()
	{
		if (_count == 0)
			throw new InvalidOperationException("Queue empty.");
		var item = _ring[_head];
		_head = (_head + 1) % _ring.Count;
		_count--;
		return item;
	}

	public T Peek()
	{
		if (_count == 0)
			throw new InvalidOperationException("Queue empty.");
		return _ring[_head];
	}

	public bool TryDequeue(out T? result, T? absent)
	{
		if (_count == 0)
		{
			result = absent;
			return false;
		}

		result = Dequeue();
		return true;
	}

	public void Clear()
	{
		_head = 0;
		_count = 0;
	}

	/// <summary>The element at an index from the head, which <c>foreach</c> reads.</summary>
	public T At(int index) => _ring[(_head + index) % _ring.Count];

	/// <summary>Moves the elements to a ring of twice the size, or of 4, from its start, and fills the rest with <paramref name="filler"/>.</summary>
	private void Grow(T filler)
	{
		var grown = new List<T>();
		for (var i = 0; i < _count; i++)
			grown.Add(_ring[(_head + i) % _ring.Count]);
		var size = _ring.Count < 4 ? 4 : _ring.Count * 2;
		while (grown.Count < size)
			grown.Add(filler);
		_ring = grown;
		_head = 0;
	}
}
