namespace InauguralSwim.Tests.Samples;

/// <summary>A circle of a set, whose place a search moves.</summary>
internal sealed class SetCircle
{
	public SetCircle(string setId, double radius)
	{
		SetId = setId;
		Radius = radius;
	}

	public string SetId { get; }

	public double Radius { get; }

	public double X { get; set; }

	public double Y { get; set; }

	public void MoveBy(string[] names, int at) => (X, Y) = (X + names[at].Length, Y - names[at + 1].Length);
}

/// <summary>Values by key, read and written through an indexer of a string.</summary>
internal sealed class KeyedValues<T>
{
	private readonly Dictionary<string, T> _values = new(StringComparer.Ordinal);

	public T this[string key]
	{
		get => _values[key];
		set => _values[key] = value;
	}
}

/// <summary>
/// The right sides of deconstructions, and lambdas passed to calls there, which read elements of a <c>string[]</c>, a local
/// of an indexer, a <c>string?</c> that a test makes not null and one that is null.
/// </summary>
internal static class DeconstructedLambdas
{
	/// <summary>The value of the function at the start and at the start moved by one, the lower with its point.</summary>
	private static (double Fx, double[] X) Search(Func<double[], double> f, double[] start)
	{
		var best = f(start);
		var moved = new double[start.Length];
		for (var i = 0; i < start.Length; i++)
		{
			moved[i] = start[i] - 1;
		}

		var fx = f(moved);
		return fx < best ? (fx, moved) : (best, start);
	}

	/// <summary>The count and the parts joined with commas.</summary>
	private static (int Count, string Text) Join(Func<int, string> part, int count)
	{
		var text = "";
		for (var i = 0; i < count; i++)
		{
			text += (i > 0 ? "," : "") + part(i);
		}

		return (count, text);
	}

	private static int Measure(string text) => text.Length;

	private static (int First, int Second) Lengths(string first, string second) => (first.Length, second.Length);

	public static int ProbeDeconstructedLambdas()
	{
		var keys = new List<string> { "a", "bb", "ccc" };
		var setIds = new string[keys.Count];
		for (var i = 0; i < setIds.Length; i++)
		{
			setIds[i] = keys[i];
		}

		var circles = new KeyedValues<SetCircle>();
		var initial = new double[setIds.Length * 2];
		for (var i = 0; i < setIds.Length; i++)
		{
			circles[setIds[i]] = new SetCircle(setIds[i], i + 1);
			initial[2 * i] = i;
			initial[(2 * i) + 1] = 2 * i;
		}

		var (_, positions) = Search(
			values =>
			{
				var loss = 0.0;
				for (var i = 0; i < setIds.Length; ++i)
				{
					var circle = circles[setIds[i]];
					circle.X = values[2 * i];
					circle.Y = values[(2 * i) + 1];
					loss += (circle.X * circle.X) + (circle.Y * circle.Y) - circle.Radius + setIds[i].Length;
				}

				return loss;
			},
			initial);

		string? label = keys.Count > 2 ? "set" : null;
		string? missing = keys.Count > 5 ? "many" : null;
		var count = 0;
		var text = "";
		if (label != null)
		{
			(count, text) = Join(i => label + setIds[i] + missing + Measure(label) + circles[setIds[i]].SetId.Length, setIds.Length);
		}

		var (first, second) = label == null ? (0, 0) : Lengths(setIds[2], label);
		string written;
		(count, written) = (count + first + second, setIds[1] + missing);

		circles[setIds[0]].MoveBy(setIds, 1);
		var moved = circles[setIds[0]];

		var sum = moved.X - moved.Y;
		foreach (var position in positions)
		{
			sum += position;
		}

		return (int)(sum * 10) + (count * 1000) + (text.Length * 100) + Measure(text.Substring(0, 6)) + (written.Length * 10000);
	}
}
