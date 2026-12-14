using System.Text.Json;
using System.Text.RegularExpressions;

namespace InauguralSwim;

/// <summary>The name, version and dependencies of the package a target writes, which its object in swim.json gives.</summary>
internal sealed record PackageInfo(string Name, string Version, IReadOnlyList<Dependency> Dependencies);

/// <summary>A package that a target's package depends on, by its name in the target's registry and its version.</summary>
internal sealed record Dependency(string Name, string Version);

/// <summary>
/// A language the transpiler writes. A target is one type that gives its profile, its emitter, the path of each file it
/// writes and its runtime, and reads its own options from swim.json. docs/adding-a-target.md lists what a new target supplies.
/// </summary>
public abstract partial class Target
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

	/// <summary>
	/// The text of the problem with the <c>Import</c> of a binding for the target, or null when the target takes it. Its
	/// emitter writes the import in each file that calls the member.
	/// </summary>
	internal abstract string? ImportProblem(string import);

	/// <summary>The target's hand-written runtime, each file by its path under the target's out folder.</summary>
	internal abstract IEnumerable<(string Path, string Text)> Runtime();

	/// <summary>
	/// The units as the target's emitter prints them: taken through each pass that its profile selects, in order. What a
	/// pass refuses is added to <paramref name="problems"/>.
	/// </summary>
	internal IReadOnlyList<LoweredUnit> Rewrite(IReadOnlyList<LoweredUnit> units, List<Problem> problems) =>
		Pass.All.Where(pass => pass.Selects(Profile)).Aggregate(units, (rewritten, pass) => pass.Run(rewritten, problems));

	/// <summary>
	/// The files that make the target's output a package of its language, such as its manifest, by their path under the
	/// out folder. None when swim.json gives the target no package name.
	/// </summary>
	internal virtual IEnumerable<(string Path, string Text)> Manifest(IReadOnlyList<LoweredUnit> units) => [];

	/// <summary>Every file of the target for the units, with its runtime and its package, by the path under its out folder.</summary>
	internal IReadOnlyDictionary<string, string> Write(IReadOnlyList<LoweredUnit> units)
	{
		var files = new SortedDictionary<string, string>(StringComparer.Ordinal);
		foreach (var (path, text) in units.SelectMany(Files).Concat(Runtime()).Concat(Manifest(units)))
			files.Add(path, text);
		return files;
	}

	/// <summary>A version of Semantic Versioning 2.0.0, such as <c>1.2.0</c> or <c>1.2.0-beta.1</c>, as npm and pub take it.</summary>
	private protected static bool IsSemanticVersion(string version) => SemanticVersion().IsMatch(version);

	/// <summary>A file of src/InauguralSwim/Runtime, which the assembly holds as a resource named by its file name.</summary>
	private protected static string RuntimeFile(string name)
	{
		using var stream = typeof(Target).Assembly.GetManifestResourceStream(name)
			?? throw new InvalidOperationException($"The runtime file {name} is not a resource of {typeof(Target).Assembly.GetName().Name}.");
		using var reader = new StreamReader(stream);
		return reader.ReadToEnd();
	}

	[GeneratedRegex(@"^(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)(-[0-9A-Za-z-]+(\.[0-9A-Za-z-]+)*)?(\+[0-9A-Za-z-]+(\.[0-9A-Za-z-]+)*)?$")]
	private static partial Regex SemanticVersion();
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

	/// <summary>
	/// The keys of a package: <c>name</c>, which makes the target write a package, and the <paramref name="keys"/> that
	/// a package then needs. Gives the name and then their values, or null when the object has no name or misses one of
	/// them. A key of a package without the name is refused, and so is a name without one of the keys.
	/// </summary>
	public IReadOnlyList<string>? Package(params string[] keys)
	{
		var name = Text("name");
		var given = keys.Select(key => (Key: key, Value: Text(key))).ToList();
		if (!IsGiven("name"))
		{
			foreach (var key in keys.Append("dependencies").Where(IsGiven))
				report($"The target {target} has the key {key} and no name. The keys of a package go with name, which makes the target write a package.");
			return null;
		}

		foreach (var key in keys.Where(key => !IsGiven(key)))
			report($"The target {target} has a name and no {key}, which its package needs.");
		return name is null || given.Any(pair => pair.Value is null) ? null : [name, .. given.Select(pair => pair.Value!)];
	}

	/// <summary>
	/// The option <c>dependencies</c>: an object of each package's name and its version, sorted by name, each that
	/// <paramref name="isValid"/> takes. Empty when the object does not have it. <see cref="Package"/> refuses it without a
	/// name. <paramref name="isValid"/> reports the problem of a dependency it does not take.
	/// </summary>
	public IReadOnlyList<Dependency> Dependencies(Func<Dependency, bool> isValid)
	{
		_keys.Add("dependencies");
		if (!values.TryGetValue("dependencies", out var value) || value.ValueKind == JsonValueKind.Null)
			return [];
		if (value.ValueKind != JsonValueKind.Object)
		{
			report($"The key dependencies of the target {target} is an object of each package's name and its version.");
			return [];
		}

		var dependencies = new List<Dependency>();
		foreach (var property in value.EnumerateObject())
		{
			if (property.Value.ValueKind != JsonValueKind.String)
				report($"The version of the dependency {property.Name} of the target {target} is a string.");
			else if (dependencies.Any(dependency => dependency.Name == property.Name))
				report($"The dependency {property.Name} of the target {target} is given twice.");
			else if (new Dependency(property.Name, property.Value.GetString()!) is var dependency && isValid(dependency))
				dependencies.Add(dependency);
		}

		return [.. dependencies.OrderBy(dependency => dependency.Name, StringComparer.Ordinal)];
	}

	/// <summary>Reports the text when the value is not valid, and gives whether it is.</summary>
	public bool Check(bool valid, string text)
	{
		if (!valid)
			report(text);
		return valid;
	}

	public void Report(string text) => report(text);

	private bool IsGiven(string key) => values.TryGetValue(key, out var value) && value.ValueKind != JsonValueKind.Null;
}
