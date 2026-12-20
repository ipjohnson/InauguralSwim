namespace InauguralSwim.Features;

/// <summary>
/// <c>Stack&lt;T&gt;</c> as .NET has it: a list whose end is the top, so Push and Pop each take constant time but when the
/// list grows. The subset has no default of a type parameter, so a slot that holds no element holds the element a Pop
/// left, until a Push writes over it. TryPop and TryPeek take .NET's default of the element type, which the transpiler
/// gives. It is a T?, because that default is null for a T of a class, as .NET's out value is after a false.
/// </summary>
internal sealed class Stack<T>
{
	private readonly List<T> _items = [];
	private int _count;

	public int Count => _count;

	public void Push(T item)
	{
		if (_count == _items.Count)
			_items.Add(item);
		else
			_items[_count] = item;
		_count++;
	}

	public T Pop()
	{
		if (_count == 0)
			throw new InvalidOperationException("Stack empty.");
		_count--;
		return _items[_count];
	}

	public T Peek()
	{
		if (_count == 0)
			throw new InvalidOperationException("Stack empty.");
		return _items[_count - 1];
	}

	public bool TryPop(out T? result, T? absent)
	{
		if (_count == 0)
		{
			result = absent;
			return false;
		}

		_count--;
		result = _items[_count];
		return true;
	}

	public bool TryPeek(out T? result, T? absent)
	{
		if (_count == 0)
		{
			result = absent;
			return false;
		}

		result = _items[_count - 1];
		return true;
	}

	public void Clear()
	{
		_count = 0;
	}

	/// <summary>The element at an index from the top, which <c>foreach</c> reads.</summary>
	public T At(int index) => _items[_count - 1 - index];
}
