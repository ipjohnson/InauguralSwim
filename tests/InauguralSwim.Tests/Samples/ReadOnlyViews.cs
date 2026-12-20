using System.Collections.ObjectModel;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Classes that extend ReadOnlyCollection&lt;T&gt; and ReadOnlyDictionary&lt;TKey, TValue&gt;, the classes of the features
/// read_only_list and read_only_map in every target, as SplashTheMusical's LayoutEngines and ElkOptions extend them: held
/// as a list or a dictionary type, found again by a type test, read through the list's and the dictionary's members, and
/// seeing what the wrapped list gains after.
/// </summary>
internal static class ReadOnlyViews
{
	public static int Probe()
	{
		var sum = 0;
		sum = Mix(sum, Engines());
		sum = Mix(sum, Options());
		return sum;
	}

	/// <summary>A list of engines with an engine of its own, held as an IReadOnlyList and found again by a type test.</summary>
	private static int Engines()
	{
		List<IEngine> given = [new Engine("dagre", 1), new Engine("elk", 2)];
		IReadOnlyList<IEngine> engines = new EngineList(given, new Engine("custom", 7), dagreForCustom: true);
		var sum = engines.Count;
		foreach (var engine in engines)
			sum = Mix(sum, engine.Name.Length * 10 + engine.Weight);
		sum = Mix(sum, engines[1].Weight);
		sum = Mix(sum, engines is EngineList list ? list.Custom!.Weight : -1);
		sum = Mix(sum, engines is EngineList { DagreForCustom: true } ? 1 : 2);
		given.Add(new Engine("late", 3));
		sum = Mix(sum, engines.Count);
		sum = Mix(sum, engines[2].Weight);
		IReadOnlyList<IEngine> plain = given;
		sum = Mix(sum, plain is EngineList ? 1 : 2);
		var held = (EngineList)engines;
		return Mix(sum, held.Count + (held.Contains(given[0]) ? 100 : 0));
	}

	/// <summary>
	/// Options that keep the last value of each key and leave out a null one, held as an IReadOnlyDictionary, as STM's
	/// ElkOptions keeps them, and shared views made once in static fields.
	/// </summary>
	private static int Options()
	{
		var sum = 0;
		IReadOnlyDictionary<string, string> options = new LabelOptions(["inline", "true", "placement", "TAIL", "inline", null, "placement", "HEAD"]);
		sum = Mix(sum, options.Count);
		sum = Mix(sum, options.TryGetValue("placement", out var placement) ? placement.Length : -1);
		sum = Mix(sum, options.TryGetValue("inline", out var inline) ? inline.Length : -1);
		sum = Mix(sum, options.ContainsKey("placement") ? 1 : 2);
		sum = Mix(sum, options["placement"].Length);
		foreach (var pair in options)
			sum = Mix(sum, pair.Key.Length * 10 + pair.Value.Length);
		sum = Mix(sum, LabelOptions.Center.Count);
		sum = Mix(sum, ReferenceEquals(Shared(true), LabelOptions.Center) ? 1 : 2);
		return Mix(sum, Shared(false) is LabelOptions shared ? shared.Count : -1);
	}

	private static IReadOnlyDictionary<string, string> Shared(bool center) => center ? LabelOptions.Center : LabelOptions.Tail;

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);
}

internal interface IEngine
{
	string Name { get; }

	int Weight { get; }
}

internal sealed class Engine(string name, int weight) : IEngine
{
	public string Name { get; } = name;

	public int Weight { get; } = weight;
}

/// <summary>The engines a host gives with an engine of its own, which a render reads from the list it already holds.</summary>
internal sealed class EngineList(IList<IEngine> engines, IEngine? custom, bool dagreForCustom = false) : ReadOnlyCollection<IEngine>(engines)
{
	public IEngine? Custom { get; } = custom;

	public bool DagreForCustom { get; } = dagreForCustom;
}

/// <summary>The options of a label: the last value of each key, where a key whose last value is null is left out.</summary>
internal sealed class LabelOptions(string?[] pairs) : ReadOnlyDictionary<string, string>(Last(pairs))
{
	public static readonly LabelOptions Center = new(["placement", "CENTER", "inline", "true"]);

	public static readonly LabelOptions Tail = new(["placement", "TAIL"]);

	private static Dictionary<string, string> Last(string?[] pairs)
	{
		var last = new Dictionary<string, string>(StringComparer.Ordinal);
		for (var i = 0; i < pairs.Length; i += 2)
		{
			var key = pairs[i]!;
			var value = pairs[i + 1];
			if (value is null)
				last.Remove(key);
			else
				last[key] = value;
		}

		return last;
	}
}
