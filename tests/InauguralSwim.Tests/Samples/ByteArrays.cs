namespace InauguralSwim.Tests.Samples;

/// <summary>A generic holder whose method reads a UTF-8 literal, which its type keeps in a static field of its own.</summary>
internal sealed class TaggedBytes<T>(T value)
{
	public T Value { get; } = value;

	public int Tagged(ReadOnlySpan<byte> bytes) => bytes.SequenceEqual("<tag>"u8) ? 1 : bytes.StartsWith("<"u8) ? 2 : 3;
}

/// <summary>A base class whose method reads a UTF-8 literal, which a class derived from it reads one of too.</summary>
internal class ByteTag
{
	public virtual int Score(ReadOnlySpan<byte> bytes) => bytes.StartsWith("<"u8) ? 1 : 0;
}

/// <summary>A class derived from <see cref="ByteTag"/> whose override reads UTF-8 literals of its own.</summary>
internal class ClosingByteTag : ByteTag
{
	public override int Score(ReadOnlySpan<byte> bytes) => base.Score(bytes) + (bytes.EndsWith(">"u8) ? 2 : 0) + (bytes.StartsWith("</"u8) ? 4 : 0);
}

/// <summary>A class two bases down from <see cref="ByteTag"/>, with a literal of a text its bases read too.</summary>
internal sealed class EmptyByteTag : ClosingByteTag
{
	public override int Score(ReadOnlySpan<byte> bytes) => base.Score(bytes) + (bytes.EndsWith("/>"u8) ? 8 : 0) + (bytes.SequenceEqual("<"u8) ? 16 : 0);
}

/// <summary>A struct that is not readonly whose method reads a UTF-8 literal above 127.</summary>
internal struct ByteCursor
{
	private int _at;

	public int Next(ReadOnlySpan<byte> bytes)
	{
		if (_at >= bytes.Length)
			return -1;
		var value = bytes[_at];
		_at += "\u00e9"u8.IndexOf(value) >= 0 ? 2 : 1;
		return value;
	}
}

/// <summary>
/// Arrays and spans of bytes above 127: reads, writes that wrap, copies short and long, within one array and between
/// two, UTF-8 literals read many times, a static field made from one, stackalloc, the empty array, a list's array and
/// the searches of MemoryExtensions.
/// </summary>
internal static class ByteArrays
{
	/// <summary>A static field made from a literal, which reads the literal's field when the type is made.</summary>
	private static readonly byte[] Marker = "\u00ff\u00fe<"u8.ToArray();

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	private static int Sum(ReadOnlySpan<byte> bytes)
	{
		var sum = 0;
		foreach (var value in bytes)
			sum = Mix(sum, value);
		return sum;
	}

	/// <summary>Reads bytes above 127, writes values that wrap, and an element's compound assignment.</summary>
	public static int ProbeHighBytes()
	{
		unchecked
		{
			var bytes = new byte[] { 0, 127, 128, 200, 255 };
			var sum = Sum(bytes);
			bytes[0] = (byte)300;
			bytes[1] = (byte)-1;
			bytes[2] += 200;
			bytes[3] >>= 1;
			bytes[4]++;
			sum = Mix(sum, Sum(bytes));
			var wide = 0;
			foreach (var value in bytes)
				wide += value;
			sum = Mix(sum, wide);
			sum = Mix(sum, bytes[2] > 127 ? 1 : 0);
			return Mix(sum, bytes.Length);
		}
	}

	/// <summary>Copies of bytes: short and long, between arrays and within one in both directions, and to a span.</summary>
	public static int ProbeCopies()
	{
		var source = new byte[100];
		for (var i = 0; i < source.Length; i++)
			source[i] = unchecked((byte)(i * 37));
		var target = new byte[100];
		Array.Copy(source, 3, target, 5, 4);
		var sum = Sum(target);
		Array.Copy(source, 0, target, 10, 80);
		sum = Mix(sum, Sum(target));
		Array.Copy(target, 10, target, 15, 60);
		sum = Mix(sum, Sum(target));
		Array.Copy(target, 20, target, 2, 40);
		sum = Mix(sum, Sum(target));
		source.AsSpan(50, 40).CopyTo(target.AsSpan(1));
		sum = Mix(sum, Sum(target));
		source.AsSpan(90).CopyTo(target);
		sum = Mix(sum, Sum(target));
		var clone = (byte[])source.Clone();
		clone[0] = 255;
		sum = Mix(sum, source[0] + clone[0]);
		var part = source.AsSpan(98).ToArray();
		sum = Mix(sum, Sum(part));
		Array.Resize(ref part, 40);
		sum = Mix(sum, Sum(part));
		Array.Fill(part, (byte)250);
		sum = Mix(sum, Sum(part));
		Array.Clear(part, 1, 3);
		return Mix(sum, Sum(part));
	}

	/// <summary>
	/// UTF-8 literals read in a loop, one shared by two methods, one in a generic type, one in a struct, and ones in a base
	/// class and in the classes derived from it.
	/// </summary>
	public static int ProbeLiterals()
	{
		var sum = 0;
		for (var i = 0; i < 3; i++)
		{
			ReadOnlySpan<byte> tag = "<tag>"u8;
			sum = Mix(sum, Sum(tag));
			sum = Mix(sum, Sum("\u00e9\u00ff\u20ac"u8));
		}

		sum = Mix(sum, Sum(Marker));
		var marked = (byte[])Marker.Clone();
		marked[0] = 1;
		sum = Mix(sum, Sum(marked) + Marker[0]);
		sum = Mix(sum, Sum("\u00ff\u00fe<"u8));
		var copy = "<tag>"u8.ToArray();
		copy[0] = 255;
		sum = Mix(sum, Sum("<tag>"u8) + copy[0]);
		var holder = new TaggedBytes<string>("x");
		sum = Mix(sum, holder.Tagged("<tag>"u8));
		sum = Mix(sum, holder.Tagged("<a"u8));
		sum = Mix(sum, holder.Tagged(""u8));
		var cursor = new ByteCursor();
		ReadOnlySpan<byte> text = "a\u00e9b"u8;
		var next = cursor.Next(text);
		while (next >= 0)
		{
			sum = Mix(sum, next);
			next = cursor.Next(text);
		}

		ByteTag[] tags = [new ByteTag(), new ClosingByteTag(), new EmptyByteTag()];
		foreach (var tag in tags)
		{
			sum = Mix(sum, tag.Score("</a>"u8));
			sum = Mix(sum, tag.Score("<br/>"u8));
			sum = Mix(sum, tag.Score("<"u8));
		}

		return Mix(sum, ""u8.Length);
	}

	/// <summary>Searches of spans of bytes above 127, stackalloc of bytes, the empty array and a list's array.</summary>
	public static int ProbeSearches()
	{
		byte[] bytes = [3, 200, 7, 255, 200, 128];
		ReadOnlySpan<byte> span = bytes;
		var sum = Mix(0, span.IndexOf((byte)200));
		sum = Mix(sum, span.IndexOf((byte)9));
		sum = Mix(sum, span.Contains((byte)128) ? 1 : 0);
		sum = Mix(sum, span.IndexOfAny((byte)255, (byte)7));
		sum = Mix(sum, span.IndexOfAny((byte)1, (byte)2, (byte)128));
		ReadOnlySpan<byte> run = [255, 200];
		ReadOnlySpan<byte> head = [3, 200];
		ReadOnlySpan<byte> tail = [200, 128];
		sum = Mix(sum, span.IndexOf(run));
		sum = Mix(sum, span.StartsWith(head) ? 1 : 0);
		sum = Mix(sum, span.EndsWith(tail) ? 1 : 0);
		sum = Mix(sum, span.SequenceEqual(bytes) ? 1 : 0);
		sum = Mix(sum, Copied(bytes).AsSpan().IndexOf((byte)255));
		ReadOnlySpan<byte> sorted = [1, 5, 127, 128, 200, 254];
		sum = Mix(sum, sorted.BinarySearch((byte)200));
		sum = Mix(sum, sorted.BinarySearch((byte)129));
		Span<byte> scratch = stackalloc byte[4];
		scratch[0] = 250;
		scratch[3] = unchecked((byte)(scratch[0] + 10));
		sum = Mix(sum, Sum(scratch));
		sum = Mix(sum, Array.Empty<byte>().Length);
		List<byte> list = [255, 1, 128];
		var fromList = list.ToArray();
		return Mix(sum, Sum(fromList));
	}

	/// <summary>
	/// Bytes above 127 written where the write's value is read, by steps and compound assignments and in a loop's
	/// incrementor, through a list view of the array, and read into spreads, a dictionary's key, a generic method and
	/// switches.
	/// </summary>
	public static int ProbeWrites()
	{
		var bytes = new byte[8];
		int chained = bytes[0] = 200;
		var sum = Mix(0, chained);
		sum = Mix(sum, bytes[1] = bytes[2] = unchecked((byte)(chained + 100)));
		for (var i = 3; i < bytes.Length; i++, bytes[7]++)
			bytes[i] = unchecked((byte)(i * 50));
		bytes[3] |= 0x81;
		unchecked
		{
			bytes[4] <<= 1;
		}

		bytes[5]--;
		++bytes[6];
		sum = Mix(sum, Sum(bytes));
		IList<byte> view = bytes;
		view[1] = 255;
		sum = Mix(sum, view[1] + bytes[1] + view[0] + view.Count);
		List<byte> spread = [.. bytes, 129];
		sum = Mix(sum, spread[spread.Count - 1] + spread[0] + Pick(bytes[1], bytes[0]));
		byte[] joined = [.. spread, 7, bytes[0]];
		sum = Mix(sum, Sum(joined));
		var counts = new Dictionary<byte, int> { [bytes[0]] = 1 };
		counts[bytes[1]] = 2;
		sum = Mix(sum, counts[200] + counts[255] + (counts.ContainsKey(bytes[2]) ? 1 : 0));
		var kind = bytes[2] switch
		{
			44 => 1,
			200 => 2,
			_ => 3,
		};
		switch (bytes[0])
		{
			case 200:
				sum = Mix(sum, 9);
				break;
			default:
				sum = Mix(sum, 8);
				break;
		}

		Array.Fill(bytes, (byte)170);
		bytes.AsSpan(2, 3).Fill(129);
		bytes.AsSpan(0, 2).Clear();
		sum = Mix(sum, Sum(bytes) + (bytes[7] == 170 ? 1 : 0));
		return Mix(sum, kind);
	}

	private static T Pick<T>(T first, T second) => first is null ? second : first;

	private static byte[] Copied(byte[] bytes) => (byte[])bytes.Clone();
}
