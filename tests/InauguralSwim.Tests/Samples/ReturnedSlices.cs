using System.Text;
using InauguralSwim.Tests.Helpers;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Members that return a slice of their own field, which TypeScript writes at the call as an offset and a length where the
/// member only reads: called on this, on another object, inside another call's arguments, in a loop's condition, on a
/// receiver with a side effect and with arguments that change the fields the slice reads. An override and the virtual
/// member it replaces are called too. Members that run statements before they slice, which TypeScript passes through static
/// cells, change the fields first, return from several places, call themselves and each other, and are called inside each
/// other's arguments. A class and its base each have such members.
/// </summary>
internal static class ReturnedSlices
{
	private static int Mix(int sum, int value) => unchecked((sum * 31) + value);

	private static int Hash(ReadOnlySpan<char> text)
	{
		var sum = text.Length;
		foreach (var c in text)
			sum = Mix(sum, c);
		return sum;
	}

	private static int Sum(ReadOnlySpan<int> values)
	{
		var sum = values.Length;
		foreach (var value in values)
			sum = Mix(sum, value);
		return sum;
	}

	private static int Both(ReadOnlySpan<char> first, int between, ReadOnlySpan<char> second) => Mix(Mix(Hash(first), between), Hash(second));

	/// <summary>A place in a text, whose slices start at a field that its methods move.</summary>
	private sealed class Cursor(string text)
	{
		private readonly string _text = text;
		private int _at;
		private int _moves;

		public int Moves => _moves;

		public ReadOnlySpan<char> Rest => _text.AsSpan(_at);

		/// <summary>A slice of another member's slice, and that member's slice itself.</summary>
		public ReadOnlySpan<char> Tail => Rest[1..];

		public ReadOnlySpan<char> Same => Rest;

		private ReadOnlySpan<char> Before => _text.AsSpan(0, _at);

		public ReadOnlySpan<char> From(int extra) => _text.AsSpan(_at + extra);

		/// <summary>A slice that reads one parameter twice.</summary>
		public ReadOnlySpan<char> Window(int start, int end) => _text.AsSpan(_at + start, Math.Max(end - start, 0));

		/// <summary>A slice that starts where the call moves the field to.</summary>
		public ReadOnlySpan<char> Skip(int count)
		{
			_at += count;
			_moves++;
			return _text.AsSpan(_at);
		}

		/// <summary>Moves the field and gives how far, for an argument of a slice that reads it.</summary>
		public int Move(int count)
		{
			_at += count;
			_moves++;
			return count;
		}

		public int Passed() => Mix(Hash(Before), Before.Length);

		/// <summary>The slice before the field moves and the one after.</summary>
		public int Kept()
		{
			var rest = Rest;
			_at++;
			var next = Rest;
			_at--;
			return Mix(Hash(rest), Hash(next));
		}

		public int Until(char stop)
		{
			var i = 0;
			while (i < Rest.Length && Rest[i] != stop)
				i++;
			return i;
		}
	}

	/// <summary>A buffer whose members change its fields before they return a slice of its array.</summary>
	private sealed class SliceBuffer(int capacity)
	{
		private int[] _items = new int[capacity];
		private int _count;
		private int _calls;

		public int Calls => _calls;

		public ReadOnlySpan<int> Written => _items.AsSpan(0, _count);

		/// <summary>The free part, of an array that a larger one may have replaced.</summary>
		public Span<int> Room(int size)
		{
			Grow(size);
			return _items.AsSpan(_count);
		}

		/// <summary>The slice of another member that runs statements, returned and sliced again.</summary>
		public Span<int> Same(int size) => Room(size);

		public Span<int> Taken(int size)
		{
			var room = Room(size);
			_count += size;
			return room[..size];
		}

		/// <summary>A slice from where the field was before the member moved it.</summary>
		public Span<int> Filled(int value, int size)
		{
			Grow(size);
			var start = _count;
			_count += size;
			for (var i = start; i < _count; i++)
				_items[i] = value + i;
			return _items.AsSpan(start, size);
		}

		/// <summary>A parameter that the member changes before it slices.</summary>
		public ReadOnlySpan<int> Tail(int size)
		{
			_calls++;
			if (size > _count)
				size = _count;
			return _items.AsSpan(_count - size, size);
		}

		/// <summary>Several returns, one of them of the empty span.</summary>
		public ReadOnlySpan<int> Run(int from)
		{
			_calls++;
			if (from >= _count)
				return [];
			var end = from + 1;
			while (end < _count)
			{
				if (_items[end] != _items[end - 1] + 1)
					return _items.AsSpan(from, end - from);
				end++;
			}

			return _items.AsSpan(from, _count - from);
		}

		/// <summary>A call of itself before it slices, whose slice it reads after the call.</summary>
		public ReadOnlySpan<int> Deep(int depth)
		{
			_calls++;
			if (depth == 0)
				return _items.AsSpan(0, 1);
			var inner = Deep(depth - 1);
			_calls += inner.Length;
			return _items.AsSpan(depth, inner.Length + 1);
		}

		/// <summary>A length that a call of a member which slices gives.</summary>
		public ReadOnlySpan<int> Between(int from) => _items.AsSpan(from, Count(from + 1));

		/// <summary>A slice returned from a try whose finally slices again.</summary>
		public ReadOnlySpan<int> Kept(int size)
		{
			try
			{
				_calls++;
				return _items.AsSpan(1, size);
			}
			finally
			{
				var tail = Tail(1);
				_calls += tail.Length;
			}
		}

		private int Count(int from)
		{
			var run = Run(from);
			return run.Length;
		}

		private void Grow(int size)
		{
			_calls++;
			if (_items.Length - _count >= size)
				return;
			var larger = new int[Math.Max(_items.Length * 2, _count + size)];
			_items.AsSpan(0, _count).CopyTo(larger);
			_items = larger;
		}
	}

	/// <summary>A class whose base, in another unit, has a member that changes a field and slices, as this one has.</summary>
	private class BackFeed(int[] items) : SliceFeed(items)
	{
		public int Place => At;

		public ReadOnlySpan<int> Back(int count)
		{
			At -= count;
			return Items.AsSpan(At, count);
		}
	}

	/// <summary>A class below both, which slices an array of its own after calls of their members.</summary>
	private sealed class MarkedFeed(int[] items, int[] marks) : BackFeed(items)
	{
		private readonly int[] _marks = marks;
		private int _mark;

		public ReadOnlySpan<int> Marks(int count)
		{
			var next = Next(count);
			_mark += next[0] & 1;
			return _marks.AsSpan(_mark, next.Length);
		}

		public int Own()
		{
			var marks = Marks(2);
			var next = Next(1);
			var back = base.Back(2);
			return Mix(Mix(Sum(marks), Sum(next)), Sum(back));
		}
	}

	/// <summary>Blanks of a text cut by static members, one of which returns what another does.</summary>
	private static ReadOnlySpan<char> CutStart(ReadOnlySpan<char> text)
	{
		var start = 0;
		while (start < text.Length && text[start] == ' ')
			start++;
		return text[start..];
	}

	private static ReadOnlySpan<char> CutEnd(ReadOnlySpan<char> text)
	{
		for (var end = text.Length; end > 0; end--)
		{
			if (text[end - 1] != ' ')
				return text[..end];
		}

		return default;
	}

	private static ReadOnlySpan<char> Cut(ReadOnlySpan<char> text) => CutEnd(CutStart(text));

	/// <summary>Two cursors and which of them is current, which reading the next one changes.</summary>
	private sealed class Holder(Cursor first, Cursor second)
	{
		private readonly Cursor[] _cursors = [first, second];
		private int _reads;

		public Cursor Current { get; private set; } = first;

		public int Reads => _reads;

		public Cursor Next()
		{
			_reads++;
			Current = _cursors[_reads % 2];
			return Current;
		}
	}

	/// <summary>A list of ints whose filled part a virtual member returns, and one that is not virtual.</summary>
	private class Filled(int[] values, int count)
	{
		protected readonly int[] Values = values;
		protected int Count = count;

		public virtual ReadOnlySpan<int> Part => Values.AsSpan(0, Count);

		public virtual ReadOnlySpan<int> Last(int count) => Values.AsSpan(Count - count, count);

		public ReadOnlySpan<int> Free => Values.AsSpan(Count);

		public int Total() => Mix(Sum(Part), Sum(Last(1)));
	}

	/// <summary>One whose filled part leaves out the first int.</summary>
	private sealed class Headed(int[] values, int count) : Filled(values, count)
	{
		public override ReadOnlySpan<int> Part => Values.AsSpan(1, Count - 1);

		public override ReadOnlySpan<int> Last(int count) => Values.AsSpan(Count - count - 1, count);

		public int Whole() => Mix(Sum(base.Part), Sum(Free));
	}

	/// <summary>A lexer over a span, whose rest is a slice of its span field.</summary>
	private ref struct Reader(ReadOnlySpan<char> text)
	{
		private readonly ReadOnlySpan<char> _text = text;
		private int _at = 0;

		private readonly ReadOnlySpan<char> Rest => _text[_at..];

		public int Words()
		{
			var sum = 0;
			while (Rest.Length > 0)
			{
				var rest = Rest;
				var space = rest.IndexOf(' ');
				var word = space < 0 ? rest : rest[..space];
				_at += space < 0 ? rest.Length : space + 1;
				sum = Mix(Mix(sum, Hash(word)), Rest.Length);
			}

			return sum;
		}
	}

	public static int ProbeReturnedSlices()
	{
		var cursor = new Cursor("alpha beta gamma");
		var sum = Mix(Hash(cursor.Rest), cursor.Passed());
		cursor.Move(3);
		sum = Mix(Mix(sum, Hash(cursor.Rest)), Hash(cursor.Tail));
		sum = Mix(Mix(sum, Hash(cursor.Same)), cursor.Passed());
		sum = Mix(Mix(sum, cursor.Kept()), cursor.Until(' '));
		sum = Mix(sum, Hash(cursor.Window(1, 4)));
		sum = Mix(sum, Hash(cursor.Window(4, 1)));
		sum = Mix(sum, Hash(cursor.Window(sum % 2 + 2, sum % 3 + 6)));
		var i = 0;
		while (i < cursor.Rest.Length && cursor.Rest[i] != 'g')
			i++;
		sum = Mix(sum, i);
		return Mix(sum, new Reader("one two  three").Words());
	}

	public static int ProbeChangedFields()
	{
		var cursor = new Cursor("alpha beta gamma");
		var sum = Hash(cursor.Skip(2));
		sum = Mix(sum, Hash(cursor.From(cursor.Move(2))));
		sum = Mix(sum, Hash(cursor.Window(cursor.Move(1), cursor.Move(2) + 3)));
		var from = cursor.From(cursor.Move(1));
		cursor.Move(1);
		sum = Mix(sum, Hash(from));
		var other = new Cursor("delta epsilon");
		var start = 1;
		sum = Mix(sum, Hash(other.Window(start, start = 5)));
		sum = Mix(sum, start);
		return Mix(sum, cursor.Moves);
	}

	public static int ProbeReceivers()
	{
		var holder = new Holder(new Cursor("alpha beta"), new Cursor("gamma delta epsilon"));
		var sum = Hash(holder.Next().Rest);
		sum = Mix(sum, Hash(holder.Next().Window(1, 6)));
		sum = Mix(sum, holder.Next().Tail.Length);
		sum = Mix(sum, Hash(holder.Current.Rest));
		sum = Mix(sum, Hash(holder.Current.From(holder.Current.Move(2))));
		Cursor[] cursors = [new Cursor("one"), new Cursor("three"), new Cursor("seventeen")];
		var at = 0;
		sum = Mix(sum, Hash(cursors[at++].Rest));
		var last = cursors[++at].From(1);
		sum = Mix(sum, Hash(last));
		return Mix(Mix(sum, at), holder.Reads);
	}

	public static int ProbeNestedCalls()
	{
		var cursor = new Cursor("alpha beta gamma");
		var other = new Cursor("delta");
		var sum = Both(cursor.Rest, cursor.Rest.Length, other.Tail);
		sum = Mix(sum, Both(cursor.Skip(1), cursor.Move(1), cursor.Rest));
		sum = Mix(sum, Hash(cursor.From(other.From(other.Rest.Length - 2).Length)));
		sum = Mix(sum, Hash(cursor.Window(Hash(other.Rest) & 1, other.Skip(1).Length)));
		return Mix(sum, Mix(cursor.Moves, other.Moves));
	}

	/// <summary>Slices of members that change the fields first, with the array that a member replaced.</summary>
	public static int ProbeSlicesAfterStatements()
	{
		var buffer = new SliceBuffer(2);
		var room = buffer.Room(1);
		var sum = room.Length;
		room[0] = 7;
		sum = Mix(sum, buffer.Room(5).Length);
		var taken = buffer.Taken(3);
		taken.Fill(4);
		sum = Mix(Mix(sum, Sum(taken)), Sum(buffer.Written));
		sum = Mix(sum, Sum(buffer.Filled(10, 4)));
		sum = Mix(sum, buffer.Same(9).Length);
		sum = Mix(Mix(sum, Sum(buffer.Tail(2))), Sum(buffer.Tail(100)));
		sum = Mix(Mix(sum, Sum(buffer.Run(0))), Sum(buffer.Run(3)));
		sum = Mix(Mix(sum, buffer.Run(50).Length), Sum(buffer.Kept(2)));
		sum = Mix(Mix(sum, Hash(Cut("  one two "))), Hash(Cut("   ")));
		buffer.Room(30);
		return Mix(sum, buffer.Calls);
	}

	/// <summary>Such calls inside each other's arguments, after each other and in a member that calls itself.</summary>
	public static int ProbeNestedSlicesAfterStatements()
	{
		var buffer = new SliceBuffer(1);
		buffer.Filled(1, 6);
		buffer.Filled(20, 3);
		var other = new SliceBuffer(4);
		var first = buffer.Tail(4);
		var second = other.Filled(first.Length, 2);
		var third = buffer.Run(1);
		var sum = Mix(Mix(Sum(first), Sum(second)), Sum(third));
		sum = Mix(sum, Sum(buffer.Tail(buffer.Run(buffer.Tail(2).Length).Length)));
		sum = Mix(sum, Sum(buffer.Filled(other.Taken(2).Length, buffer.Run(4).Length)));
		sum = Mix(Mix(sum, Sum(buffer.Deep(0))), Sum(buffer.Deep(3)));
		sum = Mix(sum, Sum(buffer.Between(1)));
		first = buffer.Tail(3);
		buffer.Run(0).CopyTo(other.Room(12));
		sum = Mix(Mix(sum, Sum(first)), Sum(other.Tail(2)));
		return Mix(Mix(sum, buffer.Calls), other.Calls);
	}

	/// <summary>Slices after statements of a base class and of two below it, on this and on other objects.</summary>
	public static int ProbeInheritedSlicesAfterStatements()
	{
		int[] items = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12];
		var marked = new MarkedFeed(items, [20, 30, 40, 50, 60, 70, 80, 90]);
		var back = new BackFeed(items);
		SliceFeed feed = new SliceFeed(items);
		var sum = Mix(Mix(marked.Own(), back.Twice()), feed.Twice());
		var marks = marked.Marks(3);
		var next = marked.Next(1);
		var before = back.Back(2);
		var after = feed.Next(before.Length);
		sum = Mix(Mix(sum, Sum(marks)), Sum(next));
		sum = Mix(Mix(sum, Sum(before)), Sum(after));
		feed = marked;
		sum = Mix(Mix(sum, Sum(feed.Next(1))), Sum(marked.Back(3)));
		return Mix(Mix(sum, marked.Place), back.Place);
	}

	/// <summary>Private slices that TypeScript drops once their calls are written as reads, and what only they named.</summary>
	public static int ProbePrivateSlices()
	{
		var chain = new ReturnedSliceChain("alpha beta");
		chain.Move();
		var sized = new ReturnedSliceLength([4, 5, 6, 7], 1, 2);
		return Mix(Mix(chain.Use(), sized.Count()), sized.Moved());
	}

	/// <summary>Slices whose length alone is read, so the call was all that read a private field.</summary>
	public static int ProbeUnreadFields()
	{
		var part = new ReturnedSlicePart([4, 5, 6, 7, 8, 9], 1);
		var reads = new ReturnedSliceReads(part, 2);
		var sum = Mix(reads.Argument(), reads.Receiver());
		sum = Mix(Mix(sum, reads.Static(part)), reads.Property(part));
		sum = Mix(Mix(sum, reads.Own()), reads.Capacity(part));
		return Mix(Mix(sum, reads.Builder(part)), reads.Kept(part));
	}

	public static int ProbeOverrides()
	{
		int[] values = [3, 1, 4, 1, 5, 9];
		Filled[] lists = [new Filled(values, 3), new Headed(values, 4)];
		var sum = 0;
		foreach (var list in lists)
		{
			sum = Mix(Mix(sum, Sum(list.Part)), Sum(list.Last(2)));
			sum = Mix(Mix(sum, list.Total()), Sum(list.Free));
			var i = 0;
			while (i < list.Part.Length && list.Part[i] != 4)
				i++;
			sum = Mix(sum, i);
		}

		return Mix(sum, new Headed(values, 5).Whole());
	}
}

/// <summary>A private slice of a private slice of a private slice, of which only the outer one is called.</summary>
internal sealed class ReturnedSliceChain(string text)
{
	private readonly string _text = text;
	private int _at;

	private ReadOnlySpan<char> Rest => _text.AsSpan(_at);

	private ReadOnlySpan<char> Tail => Rest[1..];

	private ReadOnlySpan<char> Same => Tail;

	public void Move() => _at++;

	public int Use()
	{
		var same = Same;
		return same.Length * 1000 + same[0];
	}
}

/// <summary>A private slice whose callers read only its length, so nothing else reads the fields of its offset.</summary>
internal sealed class ReturnedSliceLength(int[] items, int start, int size)
{
	private readonly int[] _items = items;
	private readonly int _start = start;
	private readonly int _size = size;
	private int _moves;

	private ReadOnlySpan<int> Part => _items.AsSpan(_start + _moves, _size);

	public int Count()
	{
		var part = Part;
		return part.Length;
	}

	public int Moved()
	{
		_moves++;
		return Part.Length + _items.Length;
	}
}

/// <summary>An array and where its slices start.</summary>
internal sealed class ReturnedSlicePart(int[] items, int at)
{
	private readonly int[] _items = items;
	private readonly int _at = at;

	public ReadOnlySpan<int> Head => _items.AsSpan(_at, 3);

	public ReadOnlySpan<int> Window(int start, int count) => _items.AsSpan(_at + start, count);
}

/// <summary>Callers that read only the length of a slice, each of which alone reads a private field for the call.</summary>
internal sealed class ReturnedSliceReads(ReturnedSlicePart part, int start)
{
	private static readonly int First = 1;
	private readonly ReturnedSlicePart _argumentPart = part;
	private readonly int _argument = start;
	private readonly ReturnedSlicePart _receiver = part;
	private readonly int[] _items = [1, 2, 3, 4];
	private readonly int _own = start;
	private readonly int _capacity = start;
	private readonly int _builder = start;
	private readonly int _kept = start;

	private int Start { get; } = start;

	private ReadOnlySpan<int> Pair(int at) => _items.AsSpan(at, 2);

	public int Argument()
	{
		var window = _argumentPart.Window(_argument, 3);
		return window.Length;
	}

	public int Receiver()
	{
		var i = 0;
		while (i < _receiver.Head.Length)
			i++;
		return i;
	}

	public int Static(ReturnedSlicePart part)
	{
		var window = part.Window(First, 2);
		return window.Length;
	}

	public int Property(ReturnedSlicePart part)
	{
		var window = part.Window(Start, 1);
		return window.Length;
	}

	public int Own()
	{
		var pair = Pair(_own);
		return pair.Length;
	}

	/// <summary>The field is the capacity of a list too, which TypeScript does not write.</summary>
	public int Capacity(ReturnedSlicePart part)
	{
		var list = new List<int>(_capacity) { 1 };
		var window = part.Window(_capacity, 3);
		return window.Length + list.Count;
	}

	/// <summary>The field is the capacity of a StringBuilder too, which TypeScript does not write.</summary>
	public int Builder(ReturnedSlicePart part)
	{
		var text = new StringBuilder(_builder);
		text.Append('a');
		var window = part.Window(_builder, 2);
		return window.Length + text.Length;
	}

	/// <summary>The field is read after the call too, so it stays private.</summary>
	public int Kept(ReturnedSlicePart part)
	{
		var window = part.Window(_kept, 3);
		return window.Length + _kept;
	}
}
