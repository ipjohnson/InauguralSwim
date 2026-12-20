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
	/// The runtime package the target's files import the features from, by its name in the target's registry and its
	/// version, when its runtime is published. Null when its runtime is vendored, and its files import the features from
	/// the runtime's folder of its output.
	/// </summary>
	internal Dependency? Published { get; private set; }

	/// <summary>The name <c>swim runtime</c> gives the runtime package of the target when it is given none, such as <c>inauguralswim-runtime</c>.</summary>
	public abstract string DefaultRuntimeName { get; }

	/// <summary>The keys of the object <c>runtimePackage</c> of the target in swim.json, its version last.</summary>
	private protected virtual IReadOnlyList<string> RuntimePackageKeys => ["name", "version"];

	/// <summary>The folder under the runtime package's folder that holds the file of each feature, such as <c>src/</c>.</summary>
	private protected abstract string RuntimePackageFolder { get; }

	/// <summary>The dependencies swim.json lists for the target's package.</summary>
	private protected abstract IReadOnlyList<Dependency> Dependencies { get; }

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

	/// <summary>The target with its runtime published as the runtime package, or vendored when it is null.</summary>
	internal Target WithRuntime(Dependency? published)
	{
		var target = (Target)MemberwiseClone();
		target.Published = published;
		return target;
	}

	/// <summary>
	/// The target with the options <c>runtime</c> and <c>runtimePackage</c> of its object in swim.json. The runtime is
	/// vendored when the object does not have it. A published runtime needs the package's name and a runtimePackage, which
	/// is not one of the dependencies, and a runtimePackage needs the runtime published.
	/// </summary>
	internal Target ConfigureRuntime(TargetOptions options)
	{
		var runtime = options.Text("runtime");
		var package = options.Strings("runtimePackage", RuntimePackageKeys);
		if (runtime is not (null or RuntimeMode.Vendored or RuntimeMode.Published))
		{
			options.Report($"The runtime {runtime} of the target {Name} is not {RuntimeMode.Vendored} or {RuntimeMode.Published}.");
			return this;
		}

		if (runtime != RuntimeMode.Published)
		{
			if (options.Has("runtimePackage"))
				options.Report($"The target {Name} has a runtimePackage and its runtime is {RuntimeMode.Vendored}. A runtimePackage goes with the runtime {RuntimeMode.Published}.");
			return this;
		}

		if (!options.Has("name"))
		{
			options.Report($"The target {Name} has the runtime {RuntimeMode.Published} and no name. The runtime package is a dependency of the target's package, which name makes the target write.");
			return this;
		}

		if (!options.Has("runtimePackage"))
		{
			options.Report($"The target {Name} has the runtime {RuntimeMode.Published} and no runtimePackage, which gives the runtime package that its files import.");
			return this;
		}

		if (package is null || RuntimeDependency(package) is not { } dependency || !CheckDependency(dependency, "runtime package", options))
			return this;
		if (Dependencies.Any(listed => listed.Name == dependency.Name))
		{
			options.Report($"The runtime package {dependency.Name} of the target {Name} is one of its dependencies too.");
			return this;
		}

		return WithRuntime(dependency);
	}

	/// <summary>The runtime package of the values of the keys of <see cref="RuntimePackageKeys"/>, as a dependency.</summary>
	private protected virtual Dependency? RuntimeDependency(IReadOnlyDictionary<string, string> package) => new(package["name"], package["version"]);

	/// <summary>
	/// Reports each problem of a package the target's package depends on, a dependency or the runtime package as
	/// <paramref name="what"/> says, and gives whether there is none.
	/// </summary>
	private protected abstract bool CheckDependency(Dependency dependency, string what, TargetOptions options);

	/// <summary>The dependencies of the target's manifest: those of swim.json and the runtime package when it is published, sorted by name.</summary>
	private protected IReadOnlyList<Dependency> ManifestDependencies(IReadOnlyList<Dependency> dependencies) =>
		Published is null ? dependencies : [.. dependencies.Append(Published).OrderBy(dependency => dependency.Name, StringComparer.Ordinal)];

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
	/// The file of a feature of C#, its one class as the target's emitter writes it in the runtime package, where it imports
	/// another feature from the file beside it. <see cref="FeatureText"/> makes it the file of the runtime's folder.
	/// </summary>
	private protected abstract string FeatureSource(Module module, IReadOnlyDictionary<string, Feature> features);

	/// <summary>
	/// The file of each feature of the runtime the units use in the target, and of each feature those need, by its path
	/// under the out folder. A feature of C# among <paramref name="units"/> needs the features its tree uses, and the target
	/// writes its file from the tree. A feature written by hand without a file in the target writes none.
	/// </summary>
	internal IEnumerable<(string Path, string Text)> Runtime(IReadOnlyList<LoweredUnit> units, IReadOnlyDictionary<string, Feature> features)
	{
		var csharp = units.Where(unit => unit.IsFeature).ToDictionary(unit => unit.Unit, StringComparer.Ordinal);
		var used = Features(References.Of(units.Where(unit => !unit.IsFeature).SelectMany(unit => unit.Files())));
		return Feature.Closure(used, features, feature => csharp.TryGetValue(feature.Name, out var unit) ? Features(References.Of(unit.Files())) : [])
			.Where(feature => feature.HasFile(Name))
			.Select(feature => (RuntimeFolder + FeatureFile(feature.Name), FeatureText(FeatureFileText(feature, csharp, features))));
	}

	/// <summary>The text of a feature's file in the target: written by hand, or written from the rewritten unit of a feature of C#.</summary>
	private string FeatureFileText(Feature feature, IReadOnlyDictionary<string, LoweredUnit> csharp, IReadOnlyDictionary<string, Feature> features) =>
		feature.IsCSharp ? FeatureSource(csharp[feature.Name].Files().Single(), features) : feature.Files[Name];

	/// <summary>
	/// The units as the target's emitter prints them: each call that a binding for the target makes a call of a member of
	/// a feature of C#, then taken through each pass that its profile selects, in order. What a pass refuses is added to
	/// <paramref name="problems"/>. A collision of type names that the front end refused, as <paramref name="refused"/>
	/// gives them, is not refused again.
	/// </summary>
	internal IReadOnlyList<LoweredUnit> Rewrite(IReadOnlyList<LoweredUnit> units, List<Problem> problems, IReadOnlySet<(string Unit, string Type)>? refused = null) =>
		OutputNames.Run(Name, Pass.All.Where(pass => pass.Selects(Profile)).Aggregate(FeatureCalls.Run(Name, units), (rewritten, pass) => pass.Run(rewritten, problems)), problems, refused);

	/// <summary>
	/// The files that make the target's output a package of its language, such as its manifest, by their path under the
	/// out folder. None when swim.json gives the target no package name.
	/// </summary>
	internal virtual IEnumerable<(string Path, string Text)> Manifest(IReadOnlyList<LoweredUnit> units) => [];

	/// <summary>
	/// Every file of the target for the units, with the features of its runtime they use when it is vendored, its package
	/// and its native folder, by the path under its out folder. The units of features of C# are written only as features of
	/// the runtime. A native type whose file the native folder does not hold is refused at
	/// the type, and a native file in the place of a file the transpiler writes is refused at the file.
	/// </summary>
	internal IReadOnlyDictionary<string, string> Write(IReadOnlyList<LoweredUnit> units, IReadOnlyDictionary<string, Feature> features, List<Problem> problems)
	{
		var files = new SortedDictionary<string, string>(StringComparer.Ordinal);
		var own = LoweredUnit.Qualify([.. units.Where(unit => !unit.IsFeature)]);
		foreach (var (path, text) in own.SelectMany(unit => Files(unit, features)).Concat(Published is null ? Runtime(units, features) : []).Concat(Manifest(own)))
			files.Add(path, text);
		foreach (var unit in own)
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

	/// <summary>
	/// The runtime package of the target, which <c>swim runtime</c> writes: the file of every feature that has one in the
	/// target, in <see cref="RuntimePackageFolder"/>, and its manifest, by the path under its folder. <paramref name="csharp"/>
	/// are the rewritten units of the features of C#, each of which has a file.
	/// </summary>
	internal IReadOnlyDictionary<string, string> RuntimePackage(IReadOnlyDictionary<string, Feature> features, IReadOnlyList<LoweredUnit> csharp, Dependency package)
	{
		var units = csharp.ToDictionary(unit => unit.Unit, StringComparer.Ordinal);
		var written = features.Values.Where(feature => feature.HasFile(Name)).OrderBy(feature => feature.Name, StringComparer.Ordinal).ToList();
		var files = new SortedDictionary<string, string>(StringComparer.Ordinal);
		foreach (var feature in written)
			files.Add(RuntimePackageFolder + FeatureFile(feature.Name), FeatureFileText(feature, units, features));
		foreach (var (path, text) in RuntimeManifest(package, [.. written.Select(feature => feature.Name)]))
			files.Add(path, text);
		return files;
	}

	/// <summary>The manifest of the runtime package, which lists the features, by the path under its folder.</summary>
	private protected abstract IEnumerable<(string Path, string Text)> RuntimeManifest(Dependency package, IReadOnlyList<string> features);

	/// <summary>
	/// Why the target refuses the name or the version of the runtime package that <c>swim runtime</c> writes, or null when
	/// it takes them. A Java package's name is <c>groupId:artifactId</c>.
	/// </summary>
	public abstract string? RuntimePackageProblem(string name, string version);

	/// <summary>
	/// The warnings of the units in the target. Under the runtime vendored, a public member whose signature names a type of
	/// a feature of the runtime is warned at its line, because a library built separately holds a different copy of that type.
	/// </summary>
	internal IReadOnlyList<Problem> Warnings(IReadOnlyList<LoweredUnit> units)
	{
		var warnings = new List<Problem>();
		if (Published is not null)
			return warnings;
		foreach (var unit in units)
		{
			foreach (var declaration in unit.Delegates)
				Warn(declaration.Identifier, declaration.Place, [.. declaration.Parameters.Select(parameter => parameter.Type), declaration.ReturnType]);
			foreach (var declaration in unit.Classes)
			{
				foreach (var field in declaration.Fields.Where(field => !field.IsPrivate))
					Warn($"{declaration.Identifier}.{field.Identifier}", field.Place, [field.Type]);
				foreach (var constructor in declaration.Constructors)
					Warn($"The constructor of {declaration.Identifier}", constructor.Place, [.. constructor.Parameters.Select(parameter => parameter.Type)]);

				// A setter takes the type its getter gives, which is warned at the property.
				foreach (var method in declaration.Methods.Where(method => !method.IsPrivate && !method.IsSetter))
					Warn($"{declaration.Identifier}.{method.Identifier}", method.Place, [.. method.Parameters.Select(parameter => parameter.Type), method.ReturnType]);
			}

			void Warn(string member, Place? place, IReadOnlyList<IrType> signature)
			{
				var named = signature
					.Select(type => type.Reference?.Bound?.GetValueOrDefault(Name))
					.OfType<TypeBinding>()
					.Where(binding => binding.Feature is not null)
					.DistinctBy(binding => binding.Type);
				foreach (var binding in named)
				{
					warnings.Add(new Problem(
						place?.File ?? unit.Unit,
						place?.Line ?? 0,
						RuntimeMode.Rule,
						$"{member} is public and its signature names {binding.Type}, a type of the feature {binding.Feature} of the runtime of {Name}. A library built separately holds a different copy of that type, which it does not take. With the runtime {RuntimeMode.Published}, the libraries share the runtime package and its types."));
				}
			}
		}

		return warnings;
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

	/// <summary>
	/// An option whose value is an object of the <paramref name="keys"/>, each a string, such as <c>runtimePackage</c>.
	/// Null when the object does not have it, or when it is refused: when it is not an object, has another key, or misses
	/// one of the keys.
	/// </summary>
	public IReadOnlyDictionary<string, string>? Strings(string key, IReadOnlyList<string> keys)
	{
		_keys.Add(key);
		if (!values.TryGetValue(key, out var value) || value.ValueKind == JsonValueKind.Null)
			return null;
		if (value.ValueKind != JsonValueKind.Object)
		{
			report($"The key {key} of the target {target} is an object with the keys {Config.Join(keys)}.");
			return null;
		}

		var read = new Dictionary<string, string>(StringComparer.Ordinal);
		foreach (var property in value.EnumerateObject())
		{
			if (!keys.Contains(property.Name))
				report($"The {key} of the target {target} has the key {property.Name}, which it does not take. Its keys are {Config.Join(keys)}.");
			else if (property.Value.ValueKind != JsonValueKind.String)
				report($"The key {property.Name} of the {key} of the target {target} is a string.");
			else
				read[property.Name] = property.Value.GetString()!;
		}

		foreach (var missing in keys.Where(name => !value.TryGetProperty(name, out _)))
			report($"The {key} of the target {target} has no {missing}.");
		return read.Count == keys.Count ? read : null;
	}

	/// <summary>Whether the object has the key with a value that is not null.</summary>
	public bool Has(string key) => IsGiven(key);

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
