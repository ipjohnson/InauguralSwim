using System.Text.Json;
using System.Text.RegularExpressions;

namespace InauguralSwim;

/// <summary>The name, version and dependencies of the package a target writes, which its object in swim.json gives.</summary>
internal sealed record PackageInfo(string Name, string Version, IReadOnlyList<Dependency> Dependencies);

/// <summary>A package that a target's package depends on, by its name in the target's registry and its version.</summary>
internal sealed record Dependency(string Name, string Version);

/// <summary>
/// A target's native folder of swim.json, which holds the files written by hand for its native types: its full path, and
/// each file by its path under it, written with <c>/</c>.
/// </summary>
internal sealed record NativeFolder(string Path, IReadOnlyDictionary<string, string> Files)
{
	/// <summary>The files of a folder and its subfolders, less those in a folder or of a name that starts with a dot.</summary>
	public static NativeFolder Read(string path) => new(path, new SortedDictionary<string, string>(
		Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories)
			.Select(file => System.IO.Path.GetRelativePath(path, file).Replace(System.IO.Path.DirectorySeparatorChar, '/'))
			.Where(relative => !relative.Split('/').Any(part => part.StartsWith('.')))
			.ToDictionary(relative => relative, relative => File.ReadAllText(System.IO.Path.Combine(path, relative))),
		StringComparer.Ordinal));
}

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

	/// <summary>The target's native folder, or null when swim.json gives it none.</summary>
	internal NativeFolder? Native { get; private set; }

	/// <summary>
	/// The folder under the out folder that holds the folder of each unit, such as <c>src/</c>. The native folder is copied
	/// into it, so a native type's file is beside the files of its unit's types.
	/// </summary>
	private protected abstract string UnitsFolder { get; }

	/// <summary>The target with the options of its object in swim.json. A target without options gives itself.</summary>
	internal virtual Target Configure(TargetOptions options) => this;

	/// <summary>The target with the native folder that swim.json gives it.</summary>
	internal Target WithNative(NativeFolder native)
	{
		var target = (Target)MemberwiseClone();
		target.Native = native;
		return target;
	}

	/// <summary>The path of a native type's file under the native folder, such as <c>layout/Clock.ts</c>.</summary>
	internal abstract string NativeFile(string unit, string type);

	/// <summary>Why the target refuses the file of a native type, or null when it takes it.</summary>
	private protected virtual string? NativeProblem(string unit, string path, string text) => null;

	/// <summary>
	/// The files of one unit, each by its path under the target's out folder. <paramref name="features"/> are the features
	/// of the run by name, whose files the unit's files may import.
	/// </summary>
	internal abstract IEnumerable<(string Path, string Text)> Files(LoweredUnit unit, IReadOnlyDictionary<string, Feature> features);

	/// <summary>
	/// The text of the problem with the <c>Import</c> of a binding for the target, or null when the target takes it. Its
	/// emitter writes the import in each file that calls the member.
	/// </summary>
	internal abstract string? ImportProblem(string import);

	/// <summary>The folder under the out folder that holds the file of each feature of the runtime the units use, such as <c>src/runtime/</c>.</summary>
	private protected abstract string RuntimeFolder { get; }

	/// <summary>The name of a feature's file in the target, such as <c>array_empty.ts</c>, which is its name in a feature folder too.</summary>
	internal abstract string FeatureFile(string feature);

	/// <summary>The features of the runtime that the files of a tree use in the target, as its emitter writes them.</summary>
	internal abstract IEnumerable<string> Features(References references);

	/// <summary>Why the target refuses the file of a feature of a binding file, or null when it takes it.</summary>
	internal virtual string? FeatureProblem(string feature, string text) => null;

	/// <summary>A feature's file as the target writes it in its runtime folder.</summary>
	private protected virtual string FeatureText(string text) => text;

	/// <summary>
	/// The file of each feature of the runtime the units use in the target, and of each feature those need, by its path
	/// under the out folder. A feature without a file in the target writes none.
	/// </summary>
	internal IEnumerable<(string Path, string Text)> Runtime(IReadOnlyList<LoweredUnit> units, IReadOnlyDictionary<string, Feature> features) =>
		Feature.Closure(Features(References.Of(units.SelectMany(unit => unit.Files()))), features)
			.Where(feature => feature.Files.ContainsKey(Name))
			.Select(feature => (RuntimeFolder + FeatureFile(feature.Name), FeatureText(feature.Files[Name])));

	/// <summary>
	/// The units as the target's emitter prints them: taken through each pass that its profile selects, in order. What a
	/// pass refuses is added to <paramref name="problems"/>.
	/// </summary>
	internal IReadOnlyList<LoweredUnit> Rewrite(IReadOnlyList<LoweredUnit> units, List<Problem> problems) =>
		OutputNames.Run(Name, Pass.All.Where(pass => pass.Selects(Profile)).Aggregate(units, (rewritten, pass) => pass.Run(rewritten, problems)), problems);

	/// <summary>
	/// The files that make the target's output a package of its language, such as its manifest, by their path under the
	/// out folder. None when swim.json gives the target no package name.
	/// </summary>
	internal virtual IEnumerable<(string Path, string Text)> Manifest(IReadOnlyList<LoweredUnit> units) => [];

	/// <summary>
	/// Every file of the target for the units, with the features of its runtime they use, its package and its native
	/// folder, by the path under its out folder. A native type whose file the native folder does not hold is refused at
	/// the type, and a native file in the place of a file the transpiler writes is refused at the file.
	/// </summary>
	internal IReadOnlyDictionary<string, string> Write(IReadOnlyList<LoweredUnit> units, IReadOnlyDictionary<string, Feature> features, List<Problem> problems)
	{
		var files = new SortedDictionary<string, string>(StringComparer.Ordinal);
		foreach (var (path, text) in units.SelectMany(unit => Files(unit, features)).Concat(Runtime(units, features)).Concat(Manifest(units)))
			files.Add(path, text);
		foreach (var unit in units)
		{
			foreach (var native in unit.Natives)
			{
				var path = NativeFile(unit.Unit, native.Identifier);
				var problem = Native is null ? $"{native.Identifier} is native, and swim.json gives the target {Name} no native folder to take it from as {path}."
					: !Native.Files.TryGetValue(path, out var text) ? $"The native folder of the target {Name} has no file {path} for {native.Identifier}."
					: NativeProblem(unit.Unit, path, text);
				if (problem is not null)
					problems.Add(new Problem(native.Place.File, native.Place.Line, "native", problem));
			}
		}

		foreach (var (path, text) in Native?.Files ?? new Dictionary<string, string>())
		{
			if (!files.TryAdd(UnitsFolder + path, text))
				problems.Add(new Problem(Path.Combine(Native!.Path, path), 0, "native", $"The native file {path} of the target {Name} is in the place of a file the transpiler writes."));
		}

		return files;
	}

	/// <summary>A version of Semantic Versioning 2.0.0, such as <c>1.2.0</c> or <c>1.2.0-beta.1</c>, as npm and pub take it.</summary>
	private protected static bool IsSemanticVersion(string version) => SemanticVersion().IsMatch(version);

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
