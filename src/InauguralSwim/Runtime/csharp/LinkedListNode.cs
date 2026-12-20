namespace InauguralSwim.Features;

/// <summary><c>LinkedListNode&lt;T&gt;</c>: a value, the list that holds the node, and the nodes before and after it there.</summary>
internal sealed class LinkedListNode<T>
{
	private LinkedList<T>? _list;
	private LinkedListNode<T>? _next;
	private LinkedListNode<T>? _previous;

	public LinkedListNode(T value) => Value = value;

	public T Value { get; set; }

	public LinkedList<T>? List => _list;

	public LinkedListNode<T>? Next => _next;

	public LinkedListNode<T>? Previous => _previous;

	internal void Link(LinkedList<T>? list, LinkedListNode<T>? previous, LinkedListNode<T>? next)
	{
		_list = list;
		_previous = previous;
		_next = next;
	}

	internal void LinkNext(LinkedListNode<T>? next) => _next = next;

	internal void LinkPrevious(LinkedListNode<T>? previous) => _previous = previous;
}
