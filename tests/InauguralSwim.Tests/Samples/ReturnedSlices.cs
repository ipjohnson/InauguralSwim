using System.Text;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Members that return a slice of their own field, which TypeScript writes at the call as an offset and a length where the
/// member only reads: called on this, on another object, inside another call's arguments, in a loop's condition, on a
/// receiver with a side effect and with arguments that change the fields the slice reads. Members that assign a field, an
/// override and the virtual member it replaces are called too.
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
