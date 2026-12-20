namespace InauguralSwim.Tests.Samples;

/// <summary>A class that the type parameter of <see cref="CapturedGenerics"/>'s <c>Heaviest</c> is constrained to.</summary>
internal class Ballast(int amount)
{
	public int Amount { get; } = amount;
}

/// <summary>A generic class whose object a local holds that a lambda captures and that changes.</summary>
internal sealed class Tagged<T>(string tag, T value)
{
	public string Tag { get; } = tag;

	public T Value { get; } = value;
}

/// <summary>
/// Locals and parameters of types that Java makes no array of, which a lambda or a local function captures and which
/// change: lists, a nullable list, a list that a pattern declares, a dictionary, type parameters, one of them constrained to
/// a class, a generic class, a nullable int and a ulong.
/// </summary>
internal static class CapturedGenerics
{
	public static int ProbeCapturedLists() => (Runs([1, 2, 0, 3, 0, 4, 5, 6]) * 100000) + (Scored([4, 7], true) * 1000) + (Scored([4, 7], false) * 100) + Above() + (Grown([5], 3).Count * 10);

	public static int ProbeCapturedTypeParameters() =>
		(Last(["a", "b", "c"], "z") == "c" ? 1 : 0) + (Last<string>([], "z") == "z" ? 10 : 0) + (Last([3, 8, 5], 0) * 100) + (Heaviest([new Ballast(4), new Ballast(9), new Ballast(2)]).Amount * 1000);

	public static int ProbeCapturedValues()
	{
		var tagged = new Tagged<int>("a", 1);
		Action bump = () => tagged = new Tagged<int>(tagged.Tag + "b", tagged.Value + 1);
		bump();
		bump();

		int? found = null;
		Action<int> see = value =>
		{
			if (value > 2 && found is null)
			{
				found = value;
			}
		};
		foreach (var value in new[] { 1, 4, 6 })
		{
			see(value);
		}

		ulong mask = 0;
		Action<int> set = bit => mask |= 1UL << bit;
		set(3);
		set(63);

		var counts = new Dictionary<string, int>();
		void Reset() => counts = new Dictionary<string, int>();
		counts["a"] = 1;
		Reset();
		counts["b"] = 2;

		return (tagged.Value * 10) + tagged.Tag.Length + ((found ?? -1) * 100) + ((int)(mask >> 60) * 1000) + ((int)(mask & 0xFF) * 10000) + (counts.Count * 1000000);
	}

	/// <summary>The length of each run of numbers between zeros, each a digit, as a local function replaces the list of the run.</summary>
	private static int Runs(int[] values)
	{
		var sets = new List<List<int>>();
		var current = new List<int>();
		void Flush()
		{
			if (current.Count > 0)
			{
				sets.Add(current);
				current = new List<int>();
			}
		}

		foreach (var value in values)
		{
			if (value == 0)
			{
				Flush();
			}
			else
			{
				current.Add(value);
			}
		}

		Flush();
		var total = 0;
		foreach (var set in sets)
		{
			total = (total * 10) + set.Count;
		}

		return total;
	}

	/// <summary>A nullable list that is assigned after the local function that reads it is declared.</summary>
	private static int Scored(int[] values, bool doubled)
	{
		List<int>? extra = null;
		int Score(int bonus) => values.Length + bonus + (extra is not null ? extra[extra.Count - 1] : 0);

		var first = Score(1);
		if (doubled)
		{
			extra = [];
			foreach (var value in values)
			{
				extra.Add(value * 2);
			}
		}

		return first + Score(0);
	}

	private static List<int>? RowAt(int at) => at == 1 ? null : [at, at + 1, at * 3];

	/// <summary>A list that a pattern declares, which a lambda captures.</summary>
	private static int Above()
	{
		var found = 0;
		for (var at = 0; at < 4; at++)
		{
			if (RowAt(at) is not { Count: >= 2 } items)
			{
				continue;
			}

			found += items.FindAll(item => item > items[0]).Count;
		}

		return found;
	}

	/// <summary>A parameter of a list that changes after a lambda captures it.</summary>
	private static List<int> Grown(List<int> items, int count)
	{
		Func<int> size = () => items.Count;
		while (size() < count)
		{
			var next = new List<int>(items);
			next.Add(next.Count);
			items = next;
		}

		return items;
	}

	private static T Last<T>(List<T> items, T fallback)
	{
		var last = fallback;
		Action<T> keep = item => last = item;
		foreach (var item in items)
		{
			keep(item);
		}

		return last;
	}

	private static T Heaviest<T>(List<T> items)
		where T : Ballast
	{
		var heaviest = items[0];
		void Weigh(T item)
		{
			if (item.Amount > heaviest.Amount)
			{
				heaviest = item;
			}
		}

		foreach (var item in items)
		{
			Weigh(item);
		}

		return heaviest;
	}
}
