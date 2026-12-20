namespace InauguralSwim.Tests.Samples;

/// <summary>A point of a polyline, a readonly record struct, whose array holds null until it is written in the output.</summary>
internal readonly record struct Bend(int X, int Y);

/// <summary>A polyline whose points are a list of a readonly record struct.</summary>
internal sealed record Polyline(List<Bend> Points);

/// <summary>
/// Elements of an array and of a list of a readonly record struct, read into locals, deconstructed from a tuple literal
/// and passed on, which C# types as the struct and never null.
/// </summary>
public static class StructElementTuples
{
	private static int Run(Bend a, Bend b) => Math.Abs(b.X - a.X) + Math.Abs(b.Y - a.Y);

	/// <summary>The points of the line, the first moved by <paramref name="by"/>, as a new array.</summary>
	private static Bend[] Moved(Polyline line, int by)
	{
		var points = line.Points;
		var result = points.ToArray();
		if (points.Count < 2)
		{
			return result;
		}

		var (a, b) = (points[0], points[1]);
		result[0] = new Bend(a.X + by, b.Y);
		return result;
	}

	/// <summary>The length of the segments a jump names, each read from a tuple literal of two elements.</summary>
	private static int Jumped(Polyline line, List<int> jumps)
	{
		var points = Moved(line, 1);
		var length = 0;
		foreach (var jump in jumps)
		{
			if (jump < 0 || jump >= points.Length - 1)
			{
				continue;
			}

			var (a, b) = (points[jump], points[jump + 1]);
			length += Run(a, b) * (jump + 1);
		}

		return length;
	}

	/// <summary>The length of each segment, read from a tuple literal, then by single reads, then swapped into locals.</summary>
	private static int Walked(Polyline line)
	{
		var points = Moved(line, 2);
		var length = 0;
		for (var i = 0; i < points.Length - 1; i++)
		{
			var (a, b) = (points[i], points[i + 1]);
			length += Run(a, b);
		}

		var first = points[0];
		var last = points[^1];
		var (from, to) = (first, last);
		(from, to) = (points[1], points[0]);
		return length * 1000 + Run(first, last) * 10 + from.X - to.X;
	}

	/// <summary>The elements of an array made with a count, written, then deconstructed.</summary>
	private static int Filled(int count)
	{
		var bends = new Bend[count];
		for (var i = 0; i < count; i++)
		{
			bends[i] = new Bend(i * i, i);
		}

		var (a, b) = (bends[count - 2], bends[count - 1]);
		var c = bends[0];
		return Run(a, b) * 100 + c.X + c.Y + (a == bends[count - 2] ? 1 : 0);
	}

	public static int ProbeStructElementTuples()
	{
		var line = new Polyline([new Bend(0, 0), new Bend(3, 4), new Bend(3, 10), new Bend(-2, 10)]);
		return Jumped(line, [0, 2, 7, -1]) * 1_000_000 + Walked(line);
	}

	public static int ProbeFilledStructElements() => Filled(4) * 10 + Filled(2);
}
