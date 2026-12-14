using System.Text.Json;

namespace InauguralSwim;

/// <summary>
/// A language the transpiler writes. A target is one type that gives its profile, its emitter, the path of each file it
/// writes and its runtime, and reads its own options from swim.json. docs/adding-a-target.md lists what a new target supplies.
/// </summary>
public abstract class Target
{
	/// <summary>Every target with its default options, in the order the documents list them.</summary>
	public static IReadOnlyList<Target> All { get; } = [new TypeScriptTarget(), new DartTarget(), new JavaTarget()];

	/// <summary>Every target with its default options, by its name.</summary>
	public static IReadOnlyDictionary<string, Target> ByName { get; } = All.ToDictionary(target => target.Name, StringComparer.Ordinal);

	/// <summary>The target's key in swim.json and its name for <c>--target</c>, such as <c>ts</c>.</summary>
	public abstract string Name { get; }

	/// <summary>What the target's language has, which selects the passes of <see cref="Pass.All"/> it takes.</summary>
	internal abstract Profile Profile { get; }

	/// <summary>The target with the options of its object in swim.json. A target without options gives itself.</summary>
	internal virtual Target Configure(TargetOptions options) => this;

	/// <summary>The files of one unit, each by its path under the target's out folder.</summary>
	internal abstract IEnumerable<(string Path, string Text)> Files(LoweredUnit unit);

	/// <summary>The target's hand-written runtime, each file by its path under the target's out folder.</summary>
	internal abstract IEnumerable<(string Path, string Text)> Runtime();

	/// <summary>
	/// The units as the target's emitter prints them: taken through each pass that its profile selects, in order. What a
	/// pass refuses is added to <paramref name="problems"/>.
	/// </summary>
	internal IReadOnlyList<LoweredUnit> Rewrite(IReadOnlyList<LoweredUnit> units, List<Problem> problems) =>
		Pass.All.Where(pass => pass.Selects(Profile)).Aggregate(units, (rewritten, pass) => pass.Run(rewritten, problems));

	/// <summary>Every file of the target for the units, with its runtime, by the path under its out folder.</summary>
	internal IReadOnlyDictionary<string, string> Write(IReadOnlyList<LoweredUnit> units)
	{
		var files = new SortedDictionary<string, string>(StringComparer.Ordinal);
		foreach (var (path, text) in units.SelectMany(Files).Concat(Runtime()))
			files.Add(path, text);
		return files;
	}

	/// <summary>A file of src/InauguralSwim/Runtime, which the assembly holds as a resource named by its file name.</summary>
	private protected static string RuntimeFile(string name)
	{
		using var stream = typeof(Target).Assembly.GetManifestResourceStream(name)
			?? throw new InvalidOperationException($"The runtime file {name} is not a resource of {typeof(Target).Assembly.GetName().Name}.");
		using var reader = new StreamReader(stream);
		return reader.ReadToEnd();
	}
}

/// <summary>
/// The keys of a target's object in swim.json other than <c>out</c>, which the target reads as its options. A key the
/// target does not read is unknown, and swim.json is refused with its name.
/// </summary>
internal sealed class TargetOptions(string target, IReadOnlyDictionary<string, JsonElement> values, Action<string> report)
{
	private readonly List<string> _keys = [];

	/// <summary>The keys the target read, which are the options it takes.</summary>
	public IReadOnlyList<string> Keys => _keys;

	/// <summary>The keys of the object that the target did not read.</summary>
	public IEnumerable<string> Unknown => values.Keys.Where(key => !_keys.Contains(key));

	/// <summary>An option whose value is a string, or null when the object does not have it.</summary>
	public string? Text(string key)
	{
		_keys.Add(key);
		if (!values.TryGetValue(key, out var value) || value.ValueKind == JsonValueKind.Null)
			return null;
		if (value.ValueKind == JsonValueKind.String)
			return value.GetString();
		report($"The key {key} of the target {target} is a string.");
		return null;
	}

	public void Report(string text) => report(text);
}
