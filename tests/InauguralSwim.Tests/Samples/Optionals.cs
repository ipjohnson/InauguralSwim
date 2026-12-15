namespace InauguralSwim.Tests.Samples;

/// <summary>A side of a box, which a nullable enum holds or not.</summary>
internal enum FrameSide
{
	Left,
	Right,
	Top,
	Bottom,
}

/// <summary>A box of doubles, a readonly record struct, which a nullable record struct holds or not.</summary>
internal readonly record struct Frame(double Left, double Right, double Top, double Bottom)
{
	public double Width => Right - Left;
}

/// <summary>A count and a sum, a struct that is not readonly, which a nullable struct copies.</summary>
internal struct Running
{
	public int Count;
	public int Sum;
}

/// <summary>Nullable structs, enums and tuples, a conditional of a tuple or null, a switch over a string, and a double's bits.</summary>
internal static class Optionals
{
	public static Frame? Valid(double left, double right, double top, double bottom) =>
		right > left && bottom > top ? new Frame(left, right, top, bottom) : null;

	public static FrameSide? SideOf(double x, double y, Frame box)
	{
		FrameSide? side = x < box.Left ? FrameSide.Left : x > box.Right ? FrameSide.Right : null;
		if (side is null && y < box.Top)
			side = FrameSide.Top;
		return side;
	}

	public static int Code(FrameSide? side) => side.HasValue ? (int)side.Value + 1 : 0;

	public static double WidthOr(Frame? box, double fallback) => box.HasValue ? box.Value.Width : fallback;

	public static Frame Or(Frame? box) => box ?? new Frame(0, 1, 0, 1);

	public static int Wide(Frame? box)
	{
		if (box is { } found)
			return found.Width > 2 ? 2 : 1;
		return box is null ? 0 : -1;
	}

	public static int Same(Frame? a, Frame b) => a is null ? -1 : a.Value == b ? 1 : 0;

	public static (int Quotient, int Remainder)? Divide(int a, int b) => b == 0 ? null : (a / b, a % b);

	public static int Divided(int a, int b)
	{
		var result = Divide(a, b);
		if (result is { } d)
			return d.Quotient * 100 + d.Remainder;
		return result.HasValue ? -2 : -1;
	}

	public static int QuotientOr(int a, int b)
	{
		var result = Divide(a, b);
		return result?.Quotient ?? -9;
	}

	public static double WidthOf(Frame? frame) => frame?.Width ?? -1;

	public static int Highest(int[] values)
	{
		(int Top, int At)? best = null;
		for (var i = 0; i < values.Length; i++)
		{
			if (best is null || values[i] > best.Value.Top)
				best = (values[i], i);
		}

		if (best is null)
			return -1;
		var (top, at) = best.Value;
		return top * 10 + at;
	}

	public static int Ran(int[] values)
	{
		var tally = new Running();
		Running? kept = null;
		foreach (var value in values)
		{
			tally.Count++;
			tally.Sum += value;
			if (value < 0 && kept is null)
				kept = tally;
		}

		var copy = kept.GetValueOrDefault();
		return kept.HasValue ? kept.Value.Count * 1000 + kept.Value.Sum * 10 + copy.Count : tally.Count;
	}

	public static int Word(string? word)
	{
		switch (word)
		{
			case "one":
				return 1;
			case "two":
				return 2;
			case null:
				return -1;
			default:
				return 0;
		}
	}

	public static int Named(FrameSide? side)
	{
		switch (side)
		{
			case FrameSide.Left:
				return 1;
			case FrameSide.Top:
				return 3;
			case null:
				return -1;
			default:
				return 0;
		}
	}

	public static int Spaces(string text)
	{
		var count = 0;
		for (var i = 0; i < text.Length; i++)
		{
			if (char.IsWhiteSpace(text[i]))
				count++;
		}

		return count;
	}

	public static int Equal(string? a, string? b) => (string.Equals(a, b) ? 1 : 0) + (string.Equals(a, b, StringComparison.Ordinal) ? 2 : 0);

	public static int Deeper(int depth)
	{
		var total = Depth(new Settings { Depth = depth, Mode = "slow" });
		return total + new Settings { Depth = 1 }.Depth;
	}

	public static double Wider(Frame frame) => (frame with { Right = frame.Right + 2 }).Width;

	private static int Depth(Settings settings) => settings.Depth * 10 + settings.Mode.Length;

	public static int Find(string text, char c)
	{
		ReadOnlySpan<char> span = text;
		var inner = span.Slice(1);
		Span<double> numbers = stackalloc double[3];
		numbers[1] = double.NaN;
		return inner.IndexOf(c) * 100 + numbers.IndexOf(double.NaN) * 10 + numbers.IndexOf(-0.0);
	}

	public static int Copied(string text, int room)
	{
		Span<char> buffer = stackalloc char[room];
		ReadOnlySpan<char> source = text;
		if (!source.TryCopyTo(buffer.Slice(1)))
			return -1;
		var sum = 0;
		for (var i = 0; i < buffer.Length; i++)
			sum = sum * 31 + buffer[i];
		return sum;
	}

	public static string Joined(string text, string? tail)
	{
		var at = text.IndexOf("--", StringComparison.Ordinal);
		var cut = at < 0 ? text : string.Concat(text.AsSpan(0, at), " ", text.AsSpan(at + 2));
		return string.Concat(cut, tail) + string.Concat("<", cut, tail, ">");
	}

	public static long Bits(double value) => BitConverter.DoubleToInt64Bits(value);

	public static double FromBits(long bits) => BitConverter.Int64BitsToDouble(bits);

	public static int High(double value) => (int)(BitConverter.DoubleToInt64Bits(value) >> 32);

	public static double WithLow(double value, long low) =>
		BitConverter.Int64BitsToDouble((BitConverter.DoubleToInt64Bits(value) & unchecked((long)0xFFFFFFFF00000000)) | low);
}
