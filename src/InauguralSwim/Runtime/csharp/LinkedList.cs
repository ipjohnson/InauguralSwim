namespace InauguralSwim.Features;

/// <summary>
/// <c>LinkedList&lt;T&gt;</c> as .NET has it: a list of nodes linked both ways, whose ends <c>First</c> and <c>Last</c> are
/// null when it is empty. A node removed from the list, or of a list that is cleared, belongs to no list and links to no
/// node. A node of another list, or of none, throws <c>InvalidOperationException</c> where .NET's does.
/// </summary>
internal sealed class LinkedList<T>
{
	private LinkedListNode<T>? _first;
	private LinkedListNode<T>? _last;
	private int _count;

	// The node that At read last and its index, so a foreach reads each node once. A change forgets it.
	private LinkedListNode<T>? _cursor;
	private int _cursorIndex;

	public LinkedList()
	{
	}

	public LinkedList(IEnumerable<T> collection)
	{
		foreach (var item in collection)
			AddLast(item);
	}

	public int Count => _count;

	public LinkedListNode<T>? First => _first;

	public LinkedListNode<T>? Last => _last;

	public LinkedListNode<T> AddFirst(T value)
	{
		var node = new LinkedListNode<T>(value);
		Insert(node, null, _first);
		return node;
	}

	public LinkedListNode<T> AddLast(T value)
	{
		var node = new LinkedListNode<T>(value);
		Insert(node, _last, null);
		return node;
	}

	public LinkedListNode<T> AddBefore(LinkedListNode<T> node, T value)
	{
		Owns(node);
		var added = new LinkedListNode<T>(value);
		Insert(added, node.Previous, node);
		return added;
	}

	public LinkedListNode<T> AddAfter(LinkedListNode<T> node, T value)
	{
		Owns(node);
		var added = new LinkedListNode<T>(value);
		Insert(added, node, node.Next);
		return added;
	}

	public void Remove(LinkedListNode<T> node)
	{
		Owns(node);
		Unlink(node);
	}

	public void RemoveFirst()
	{
		if (_first is null)
			throw new InvalidOperationException("The LinkedList is empty.");
		Unlink(_first);
	}

	public void RemoveLast()
	{
		if (_last is null)
			throw new InvalidOperationException("The LinkedList is empty.");
		Unlink(_last);
	}

	public void Clear()
	{
		var node = _first;
		while (node is not null)
		{
			var next = node.Next;
			node.Link(null, null, null);
			node = next;
		}

		_first = null;
		_last = null;
		_count = 0;
		_cursor = null;
	}

	/// <summary>The value at an index from the first node, which <c>foreach</c> reads in order.</summary>
	public T At(int index)
	{
		if (_cursor is null || index < _cursorIndex)
		{
			_cursor = _first;
			_cursorIndex = 0;
		}

		while (_cursorIndex < index)
		{
			_cursor = _cursor!.Next;
			_cursorIndex++;
		}

		return _cursor!.Value;
	}

	private void Owns(LinkedListNode<T> node)
	{
		if (node.List != this)
			throw new InvalidOperationException("The LinkedList node does not belong to current LinkedList.");
	}

	private void Insert(LinkedListNode<T> node, LinkedListNode<T>? previous, LinkedListNode<T>? next)
	{
		node.Link(this, previous, next);
		if (previous is null)
			_first = node;
		else
			previous.LinkNext(node);
		if (next is null)
			_last = node;
		else
			next.LinkPrevious(node);
		_count++;
		_cursor = null;
	}

	private void Unlink(LinkedListNode<T> node)
	{
		var previous = node.Previous;
		var next = node.Next;
		if (previous is null)
			_first = next;
		else
			previous.LinkNext(next);
		if (next is null)
			_last = previous;
		else
			next.LinkPrevious(previous);
		node.Link(null, null, null);
		_count--;
		_cursor = null;
	}
}
