namespace InauguralSwim.Tests.Samples;

/// <summary>An interface whose properties a class implements with auto-properties, and whose members have default bodies.</summary>
internal interface ITally
{
	string Title { get; }

	int Count { get; set; }

	int Weight => Title.Length * 10 + Count;

	int Twice(int by) => Count * by * 2;
}

/// <summary>An interface that a class implements by an explicit implementation that forwards to a virtual method.</summary>
internal interface IRanked
{
	int Rank(int seed);
}

/// <summary>A base with a virtual getter, a virtual auto-property and the virtual method an explicit implementation calls.</summary>
internal abstract class Slab : IRanked
{
	internal virtual int Size => 1;

	public virtual string Kind { get; } = "piece";

	internal virtual int Rank(int seed) => seed + Size;

	int IRanked.Rank(int seed) => Rank(seed);
}

/// <summary>Overrides of a virtual getter by an auto-property its constructor assigns, of an auto-property and of the method.</summary>
internal sealed class Brick : Slab
{
	public Brick(int size)
	{
		Size = size;
	}

	internal override int Size { get; }

	public override string Kind { get; } = "brick";

	internal override int Rank(int seed) => seed * Size;
}

/// <summary>An override of an auto-property by an auto-property, which a derived class overrides in turn.</summary>
internal class Stone : Slab
{
	public override string Kind { get; } = "stone";
}

internal sealed class Grain : Stone
{
	public override string Kind => base.Kind + "!";
}

/// <summary>A class that implements the interface's properties with auto-properties and takes its default bodies.</summary>
internal sealed class Counted : ITally
{
	public Counted(string title)
	{
		Title = title;
	}

	public string Title { get; }

	public int Count { get; set; }
}

/// <summary>A class that implements one member with a default body itself and takes the other.</summary>
internal sealed class HeavyTally : ITally
{
	public string Title => "heavy";

	public int Count { get; set; } = 3;

	public int Weight => 1000;
}

/// <summary>Properties whose accessors read field, and one whose getter has no body and whose setter has one.</summary>
internal sealed class LazyText
{
	private int _made;

	public string Text
	{
		get => field ??= Make();
		private set;
	}

	public int Checked { get; init => field = value < 0 ? 0 : value; } = 5;

	public int Made => _made;

	public void Reset(string text) => Text = text;

	private string Make()
	{
		_made++;
		return "made" + _made;
	}
}

/// <summary>A positional record with an Equals, a GetHashCode and a ToString of its own.</summary>
internal sealed record Badge(string Text, int Seen)
{
	public bool Equals(Badge? other) => other is not null && Text == other.Text;

	public override int GetHashCode() => Text.Length;

	public override string ToString() => Text + "#" + Seen;
}

/// <summary>A readonly struct with an Equals of its type, an Equals(object) that calls it, a GetHashCode and a ToString.</summary>
internal readonly struct Stamp : IEquatable<Stamp>
{
	public Stamp(string text, int weight)
	{
		Text = text;
		Weight = weight;
	}

	public string Text { get; }

	public int Weight { get; }

	public bool Equals(Stamp other) => Text == other.Text;

	public override bool Equals(object? obj) => obj is Stamp other && Equals(other);

	public override int GetHashCode() => Text.Length;

	public override string ToString() => Text + ":" + Weight;
}

/// <summary>A class that overrides Equals and GetHashCode, which object.Equals calls.</summary>
internal sealed class Coin
{
	public Coin(int value)
	{
		Value = value;
	}

	public int Value { get; }

	public override bool Equals(object? obj) => obj is Coin other && other.Value == Value;

	public override int GetHashCode() => Value;
}

/// <summary>A class that using disposes of.</summary>
internal sealed class Lease : IDisposable
{
	public int Open { get; private set; } = 1;

	public void Dispose() => Open = 0;
}

/// <summary>A struct that using disposes of, which disposes of the lease it holds.</summary>
internal readonly struct Ticket : IDisposable
{
	private readonly Lease _lease;

	public Ticket(Lease lease)
	{
		_lease = lease;
	}

	public void Dispose() => _lease.Dispose();
}

/// <summary>A comparer of the sources, whose Compare is a method.</summary>
internal sealed class ByLength : IComparer<string>
{
	public int Compare(string? x, string? y) => (x is null ? 0 : x.Length) - (y is null ? 0 : y.Length);
}

/// <summary>A comparable of the sources, whose CompareTo is a method.</summary>
internal sealed class Grade : IComparable<Grade>
{
	public Grade(int value)
	{
		Value = value;
	}

	public int Value { get; }

	public int CompareTo(Grade? other) => other is null ? 1 : Value - other.Value;
}

/// <summary>A type with a nested type whose joined name, CrateLid, is the name of another type of the unit.</summary>
internal static class Crate
{
	public static int LidSize() => new Lid().Size;

	internal sealed class Lid
	{
		public int Size => 2;
	}
}

internal sealed class CrateLid
{
	public int Size => 3;
}

/// <summary>Calls through the interfaces and the bases, of the record's and the struct's equality, and using.</summary>
internal static class Members
{
	public static int ProbeMembers()
	{
		var sum = Overrides();
		sum = Mix(sum, Tallies());
		sum = Mix(sum, Lazies());
		sum = Mix(sum, Equalities());
		return Mix(sum, Others());
	}

	private static int Overrides()
	{
		IRanked ranked = new Brick(3);
		var sum = ranked.Rank(2);
		Slab piece = new Brick(4);
		sum = Mix(sum, piece.Size);
		sum = Mix(sum, piece.Kind.Length);
		Slab pebble = new Grain();
		sum = Mix(sum, pebble.Kind.Length);
		sum = Mix(sum, new Stone().Kind.Length);
		return Mix(sum, ((IRanked)pebble).Rank(5));
	}

	private static int Tallies()
	{
		ITally tally = new Counted("abc") { Count = 2 };
		var sum = tally.Weight;
		sum = Mix(sum, tally.Twice(3));
		tally.Count = tally.Count + 4;
		sum = Mix(sum, tally.Count);
		ITally heavy = new HeavyTally();
		return Mix(sum, heavy.Weight + heavy.Twice(2));
	}

	private static int Lazies()
	{
		var lazy = new LazyText();
		var first = lazy.Text;
		var second = lazy.Text;
		var sum = lazy.Made;
		sum = Mix(sum, first == second ? 1 : 0);
		lazy.Reset("again");
		sum = Mix(sum, lazy.Text.Length + lazy.Checked + lazy.Made);
		var guarded = new LazyText { Checked = -4 };
		return Mix(sum, guarded.Checked);
	}

	private static int Equalities()
	{
		var north = new Badge("north", 1);
		var again = new Badge("north", 2);
		var south = new Badge("south", 1);
		var sum = north == again ? 1 : 0;
		sum = Mix(sum, north.Equals(south) ? 1 : 0);
		sum = Mix(sum, north.ToString().Length);
		sum = Mix(sum, north.GetHashCode());
		var badges = new HashSet<Badge>();
		badges.Add(north);
		badges.Add(again);
		badges.Add(south);
		sum = Mix(sum, badges.Count);
		var light = new Stamp("x", 1);
		var heavy = new Stamp("x", 9);
		sum = Mix(sum, light.Equals(heavy) ? 1 : 0);
		sum = Mix(sum, heavy.ToString().Length);
		var tags = new Dictionary<Stamp, int>();
		tags[light] = 1;
		tags[heavy] = 5;
		sum = Mix(sum, tags.Count * 10 + tags[light]);
		var missing = Maybe(false, north);
		var found = Maybe(true, again);
		var alsoMissing = Maybe(false, south);
		sum = Mix(sum, (missing == found ? 1 : 0) + (found == north ? 2 : 0) + (missing != found ? 4 : 0) + (missing == alsoMissing ? 8 : 0));
		sum = Mix(sum, (Equals(found, north) ? 1 : 0) + (Equals(missing, found) ? 2 : 0) + (Equals(missing, alsoMissing) ? 4 : 0));
		var none = Maybe(false, new Coin(1));
		var one = Maybe(true, new Coin(1));
		return Mix(sum, (Equals(one, new Coin(1)) ? 1 : 0) + (Equals(none, one) ? 2 : 0) + (Equals(one, new Coin(2)) ? 4 : 0));
	}

	private static int Others()
	{
		var lease = new Lease();
		var sum = 0;
		using (lease)
		{
			sum = lease.Open;
		}

		sum = Mix(sum, lease.Open);
		var held = new Lease();
		using (var ticket = new Ticket(held))
		{
			sum = Mix(sum, held.Open);
		}

		sum = Mix(sum, held.Open);
		sum = Mix(sum, new ByLength().Compare("abc", "de"));
		sum = Mix(sum, new Grade(5).CompareTo(new Grade(3)));
		return Mix(sum, Crate.LidSize() * 10 + new CrateLid().Size);
	}

	private static Badge? Maybe(bool has, Badge badge) => has ? badge : null;

	private static Coin? Maybe(bool has, Coin coin) => has ? coin : null;

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}
