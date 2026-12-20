using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// ConcurrentDictionary&lt;TKey, TValue&gt;, ConditionalWeakTable&lt;TKey, TValue&gt; and IEqualityComparer&lt;T&gt;, the
/// classes and the interface of the features concurrent_dictionary, conditional_weak_table and key_comparer in every
/// target, and ImmutableArray&lt;T&gt;.Builder, each target's list, used as SplashTheMusical's caches and icons use them.
/// A walk of a dictionary adds what it reads, because .NET does not define the order of its pairs.
/// </summary>
internal static class Caches
{
	public static int Probe()
	{
		var sum = 0;
		sum = Mix(sum, Styles());
		sum = Mix(sum, Looks());
		sum = Mix(sum, Members());
		sum = Mix(sum, Themes());
		sum = Mix(sum, Icons());
		sum = Mix(sum, Elements());
		return sum;
	}

	/// <summary>
	/// A cache of styles by a record key, as STM's MermaidStyleCache keeps them: GetOrAdd with a factory for the keys it
	/// keeps, and up to a capacity of the others, which evicts the key used longest ago through foreach over its pairs and
	/// TryRemove.
	/// </summary>
	private static int Styles()
	{
		var cache = new StyleCache(3);
		var sum = 0;
		string[] types = ["pie", "flow", "pie", "gantt", "flow", "pie", "class", "state", "pie", "gantt"];
		for (var i = 0; i < types.Length; i++)
		{
			var styles = cache.GetOrAdd(new StyleKey(types[i], i % 3 == 0), key => new Styles(key.Type.Length * 10 + (key.Called ? 1 : 0)));
			sum = Mix(sum, styles.Size);
			sum = Mix(sum, cache.Count);
		}

		sum = Mix(sum, cache.Made);
		cache.Clear();
		return Mix(sum, cache.Count);
	}

	/// <summary>
	/// A cache of looks by a comparer of the sources, as STM's ResolvedLookCache keeps them: TryGetValue, the indexer's set,
	/// Count, foreach and TryRemove of a dictionary whose comparer compares two named looks by name and any other by reference.
	/// </summary>
	private static int Looks()
	{
		var cache = new ConcurrentDictionary<ILook, int>(LookKey.Comparer);
		ILook plain = new PlainLook(5);
		ILook[] looks = [new NamedLook("hand", 1), new NamedLook("hand", 2), plain, new NamedLook("sketch", 3), new PlainLook(5), plain];
		var sum = 0;
		foreach (var look in looks)
		{
			if (cache.TryGetValue(look, out var held))
			{
				sum = Mix(sum, held);
				continue;
			}

			cache[look] = look.Weight * 7;
			sum = Mix(sum, cache.Count);
		}

		var total = 0;
		foreach (var pair in cache)
			total += pair.Key.Weight * 100 + pair.Value;
		sum = Mix(sum, total);
		sum = Mix(sum, cache.TryRemove(new NamedLook("hand", 9), out var removed) ? removed : -1);
		sum = Mix(sum, cache.TryRemove(new NamedLook("hand", 9), out var none) ? none : -1);
		sum = Mix(sum, cache.ContainsKey(plain) ? 1 : 2);
		return Mix(sum, cache.Count);
	}

	/// <summary>
	/// The other members of a dictionary of strings: TryAdd, AddOrUpdate with a value and with factories, GetOrAdd with a
	/// value, IsEmpty, the indexer's get of a missing key, which throws KeyNotFoundException, and foreach while it removes.
	/// </summary>
	private static int Members()
	{
		var counts = new ConcurrentDictionary<string, int>();
		var sum = counts.IsEmpty ? 1 : 2;
		sum = Mix(sum, counts.TryAdd("a", 1) ? 1 : 2);
		sum = Mix(sum, counts.TryAdd("a", 5) ? 1 : 2);
		sum = Mix(sum, counts.AddOrUpdate("a", 10, (key, old) => old + key.Length * 100));
		sum = Mix(sum, counts.AddOrUpdate("b", key => key.Length + 20, (key, old) => old * 2));
		sum = Mix(sum, counts.AddOrUpdate("b", key => key.Length + 20, (key, old) => old * 2));
		sum = Mix(sum, counts.GetOrAdd("c", 30));
		sum = Mix(sum, counts.GetOrAdd("c", 40));
		sum = Mix(sum, counts["b"]);
		try
		{
			sum = Mix(sum, counts["z"]);
		}
		catch (KeyNotFoundException)
		{
			sum = Mix(sum, 99);
		}

		var total = 0;
		foreach (var pair in counts)
		{
			total += pair.Value;
			counts.TryRemove(pair.Key, out _);
		}

		sum = Mix(sum, total);
		sum = Mix(sum, counts.IsEmpty ? 1 : 2);
		return Mix(sum, counts.Count);
	}

	/// <summary>
	/// A table of styles by theme, as STM's ConfigSite keeps them: GetValue with a static lambda, which makes a value once for
	/// each object, and TryGetValue, Add, AddOrUpdate and Remove. Two themes that are equal by value are two keys, because the
	/// table compares its keys by reference.
	/// </summary>
	private static int Themes()
	{
		var table = new ConditionalWeakTable<Theme, Styles>();
		var dark = new Theme("dark");
		var other = new Theme("dark");
		var sum = dark.Equals(other) ? 1 : 2;
		sum = Mix(sum, table.GetValue(dark, static theme => new Styles(theme.Name.Length)).Size);
		sum = Mix(sum, ReferenceEquals(table.GetValue(dark, static theme => new Styles(0)), table.GetValue(dark, static theme => new Styles(0))) ? 1 : 2);
		sum = Mix(sum, table.TryGetValue(other, out var missing) ? missing.Size : -1);
		table.Add(other, new Styles(40));
		sum = Mix(sum, table.TryGetValue(other, out var added) ? added.Size : -1);
		table.AddOrUpdate(other, new Styles(41));
		sum = Mix(sum, table.TryGetValue(other, out var updated) ? updated.Size : -1);
		sum = Mix(sum, table.Remove(dark) ? 1 : 2);
		sum = Mix(sum, table.Remove(dark) ? 1 : 2);
		return Mix(sum, table.GetValue(dark, static theme => new Styles(theme.Name.Length + 100)).Size);
	}

	/// <summary>
	/// Icons built with ImmutableArray.CreateBuilder, Add and ToImmutable, as STM's IconContent builds them. ToImmutable
	/// copies, so an Add after it does not change the array it gave.
	/// </summary>
	private static int Icons()
	{
		var elements = ImmutableArray.CreateBuilder<Glyph>();
		string[] names = ["circle", "", "path", "rect"];
		foreach (var name in names)
		{
			if (name.Length > 0)
				elements.Add(new Glyph(name, Attributes(name)));
		}

		var made = elements.ToImmutable();
		elements.Add(new Glyph("late", []));
		var sum = Mix(made.Length, elements.Count);
		foreach (var glyph in made)
		{
			sum = Mix(sum, glyph.Name.Length);
			sum = Mix(sum, glyph.Attributes.Length);
		}

		elements.Clear();
		return Mix(sum, elements.Count);
	}

	private static ImmutableArray<string> Attributes(string name)
	{
		var attributes = ImmutableArray.CreateBuilder<string>(name.Length);
		for (var i = 0; i < name.Length; i += 2)
			attributes.Add(name[i..(i + 1)]);
		return attributes.ToImmutable();
	}

	/// <summary>EqualityComparer&lt;T&gt;.Default.Equals of a readonly record struct and of a class compared by reference, as STM's highlights compare elements.</summary>
	private static int Elements()
	{
		Mote[] motes = [new Mote("a", 1), new Mote("b", 2), new Mote("a", 1)];
		var sum = 0;
		foreach (var mote in motes)
			sum = Mix(sum, EqualityComparer<Mote>.Default.Equals(mote, motes[0]) ? 1 : 2);
		var plain = new PlainLook(1);
		sum = Mix(sum, EqualityComparer<PlainLook>.Default.Equals(plain, plain) ? 1 : 2);
		return Mix(sum, EqualityComparer<PlainLook>.Default.Equals(plain, new PlainLook(1)) ? 1 : 2);
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}

internal sealed record StyleKey(string Type, bool Called);

internal sealed class Styles(int size)
{
	public int Size { get; } = size;
}

/// <summary>A theme compared by its name, whose objects a ConditionalWeakTable still tells apart.</summary>
internal sealed class Theme(string name)
{
	public string Name { get; } = name;

	public override bool Equals(object? obj) => obj is Theme other && other.Name == Name;

	public override int GetHashCode() => Name.Length;
}

internal readonly record struct Mote(string Id, int Kind);

internal interface ILook
{
	int Weight { get; }
}

internal sealed class NamedLook(string name, int weight) : ILook
{
	public string Name { get; } = name;

	public int Weight { get; } = weight;
}

internal sealed class PlainLook(int weight) : ILook
{
	public int Weight { get; } = weight;
}

/// <summary>When two looks are one key: two named looks by their names, and any other by reference.</summary>
internal static class LookKey
{
	public static IEqualityComparer<ILook> Comparer => LookComparer.Instance;

	private sealed class LookComparer : IEqualityComparer<ILook>
	{
		public static LookComparer Instance { get; } = new();

		public bool Equals(ILook? x, ILook? y)
		{
			if (ReferenceEquals(x, y))
				return true;
			return x is NamedLook a && y is NamedLook b && a.Name == b.Name;
		}

		public int GetHashCode(ILook look) => look is NamedLook named ? named.Name.Length : RuntimeHelpers.GetHashCode(look);
	}
}

/// <summary>
/// A cache of styles: those of a key that is not called kept for good, and those of a called key up to a capacity, which
/// evicts the key used longest ago.
/// </summary>
internal sealed class StyleCache(int capacity)
{
	private readonly ConcurrentDictionary<StyleKey, Styles> _kept = new();
	private readonly ConcurrentDictionary<StyleKey, Entry> _bounded = new();
	private long _clock;

	public int Count => _kept.Count + _bounded.Count;

	public int Made { get; private set; }

	public Styles GetOrAdd(StyleKey key, Func<StyleKey, Styles> create)
	{
		if (!key.Called)
			return _kept.TryGetValue(key, out var kept) ? kept : _kept.GetOrAdd(key, made => Make(made, create));
		if (_bounded.TryGetValue(key, out var entry))
		{
			entry.LastUse = ++_clock;
			return entry.Styles;
		}

		var styles = Make(key, create);
		if (_bounded.Count >= capacity)
			EvictLeastRecent();
		_bounded[key] = new Entry(styles, ++_clock);
		return styles;
	}

	public void Clear()
	{
		_kept.Clear();
		_bounded.Clear();
	}

	private Styles Make(StyleKey key, Func<StyleKey, Styles> create)
	{
		Made++;
		return create(key);
	}

	private void EvictLeastRecent()
	{
		StyleKey? oldest = null;
		var oldestUse = long.MaxValue;
		foreach (var pair in _bounded)
		{
			var key = pair.Key;
			var entry = pair.Value;
			if (entry.LastUse < oldestUse)
			{
				oldest = key;
				oldestUse = entry.LastUse;
			}
		}

		if (oldest is not null)
			_bounded.TryRemove(oldest, out _);
	}

	private sealed class Entry(Styles styles, long use)
	{
		public Styles Styles { get; } = styles;

		public long LastUse { get; set; } = use;
	}
}
