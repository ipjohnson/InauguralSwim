using System.Text;
using System.Text.Json;

namespace InauguralSwim;

/// <summary>
/// A binding file: JSON that binds members and types the sources do not declare, each by its documentation comment id,
/// and lists the features of the runtime its bindings need with their folder, as docs/escape-hatches.md gives it. A
/// problem names the file as <see cref="Path"/> writes it. <see cref="FeatureFiles"/> are the files of its feature
/// folder by their path under it, such as <c>ts/fraction.ts</c>, written with <c>/</c>. When it is null they are read
/// from the folder, relative to the folder of <see cref="Path"/>.
/// </summary>
public sealed record BindingFile(string Path, string Text, IReadOnlyDictionary<string, string>? FeatureFiles = null)
{
	/// <summary>The key of the features the file lists, which is no id.</summary>
	private const string FeaturesKey = "features";

	/// <summary>The key of the folder that holds a folder of feature files for each target, which is no id.</summary>
	private const string FeatureFolderKey = "featureFolder";

	/// <summary>The binding file that ships with the transpiler, which binds the functions of System.Math in the subset.</summary>
	internal static BindingFile BuiltIn { get; } = Load("bindings.json");

	/// <summary>
	/// The entries of the file, each with its place, and the features it lists, each with its files. Both are empty when the
	/// file is not an object of entries. A problem of an entry or a feature is added and the entry or the feature left out.
	/// </summary>
	internal BindingFileContents Read(List<Problem> problems)
	{
		JsonDocument document;
		try
		{
			document = JsonDocument.Parse(Text);
		}
		catch (JsonException exception)
		{
			problems.Add(new Problem(Path, (int)(exception.LineNumber ?? 0) + 1, "binding", exception.Message.Split(" Path:")[0].Split(" LineNumber:")[0]));
			return new BindingFileContents([], []);
		}

		using (document)
		{
			var root = document.RootElement;
			if (root.ValueKind != JsonValueKind.Object)
			{
				problems.Add(new Problem(Path, 1, "binding", "A binding file is an object with an entry for each id it binds."));
				return new BindingFileContents([], []);
			}

			var lines = Lines();
			var entries = new List<BindingEntry>();
			var seen = new Dictionary<string, int>(StringComparer.Ordinal);
			(JsonElement Value, int Line, List<int> Lines)? features = null;
			(JsonElement Value, int Line)? folder = null;
			foreach (var (property, index) in root.EnumerateObject().Select((property, index) => (property, index)))
			{
				var (line, targetLines) = lines[index];
				void Refuse(int at, string text) => problems.Add(new Problem(Path, at, "binding", text));

				var id = property.Name;
				if (seen.TryGetValue(id, out var first))
				{
					Refuse(line, $"{id} is bound twice in the file, first at line {first}.");
					continue;
				}

				seen[id] = line;
				if (id == FeaturesKey)
				{
					features = (property.Value.Clone(), line, targetLines);
					continue;
				}

				if (id == FeatureFolderKey)
				{
					folder = (property.Value.Clone(), line);
					continue;
				}

				var isType = id.StartsWith("T:", StringComparison.Ordinal);
				if (!isType && !id.StartsWith("M:", StringComparison.Ordinal) && !id.StartsWith("P:", StringComparison.Ordinal))
				{
					Refuse(line, $"{id} is not the id of a method, a property or a type, which starts with M:, P: or T:, nor {FeaturesKey} or {FeatureFolderKey}.");
					continue;
				}

				if (property.Value.ValueKind != JsonValueKind.Object)
				{
					Refuse(line, $"The entry of {id} is an object with a key for each target.");
					continue;
				}

				var targets = new List<TargetEntry>();
				foreach (var (target, at) in property.Value.EnumerateObject().Zip(targetLines))
				{
					if (!Target.ByName.ContainsKey(target.Name))
					{
						Refuse(at, $"The target {target.Name} of a binding of {id} is not one of {string.Join(", ", Target.ByName.Keys)}.");
						continue;
					}

					if (targets.Any(given => given.Target == target.Name))
					{
						Refuse(at, $"{id} has two bindings for {target.Name}.");
						continue;
					}

					if (ReadTarget(id, target, isType, text => Refuse(at, text)) is { } read)
						targets.Add(read with { Place = new Place(Path, at) });
				}

				entries.Add(new BindingEntry(id, new Place(Path, line), targets));
			}

			return new BindingFileContents(entries, ReadFeatures(features, folder, problems));
		}
	}

	/// <summary>
	/// The features the file lists under <c>features</c>, each with its file of each target that its folder holds as
	/// <c>&lt;target&gt;/&lt;file&gt;</c> under <c>featureFolder</c>. A feature is refused at its line when it has the name
	/// of a built-in feature, the folder has no file of it or a target refuses its file, and a file of the folder that is
	/// no feature's is refused at the folder's line.
	/// </summary>
	private List<Feature> ReadFeatures((JsonElement Value, int Line, List<int> Lines)? features, (JsonElement Value, int Line)? folder, List<Problem> problems)
	{
		void Refuse(int at, string text) => problems.Add(new Problem(Path, at, "binding", text));

		var read = new List<Feature>();
		if (features is null)
		{
			if (folder is { } alone)
				Refuse(alone.Line, $"The binding file has a {FeatureFolderKey} and lists no {FeaturesKey}.");
			return read;
		}

		var (value, line, lines) = features.Value;
		if (folder is not { Value.ValueKind: JsonValueKind.String } named)
		{
			if (folder is { } given)
				Refuse(given.Line, $"The {FeatureFolderKey} of the binding file is a string, the path of a folder relative to the file.");
			else
				Refuse(line, $"The binding file lists {FeaturesKey} and has no {FeatureFolderKey}, which holds their files.");
			return read;
		}

		var path = named.Value.GetString()!;
		var files = FeatureFiles;
		if (files is null)
		{
			var full = System.IO.Path.GetFullPath(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(Path))!, path));
			if (!Directory.Exists(full))
			{
				Refuse(named.Line, $"The {FeatureFolderKey} {path} of the binding file does not exist.");
				return read;
			}

			files = NativeFolder.Read(full).Files;
		}

		var listed = Feature.Read(value, (index, text) => Refuse(index is { } at ? lines[at] : line, text));
		var taken = new HashSet<string>(StringComparer.Ordinal);
		foreach (var (name, needs, _, index) in listed)
		{
			var place = new Place(Path, lines[index]);
			if (Feature.BuiltIn.ContainsKey(name))
			{
				Refuse(place.Line, $"The feature {name} is a feature of InauguralSwim's runtime.");
				continue;
			}

			var paths = Target.All.Select(target => (Target: target, File: $"{target.Name}/{target.FeatureFile(name)}")).ToList();
			taken.UnionWith(paths.Select(pair => pair.File));
			if (paths.All(pair => !files.ContainsKey(pair.File)))
			{
				Refuse(place.Line, $"The feature {name} has no file in the {FeatureFolderKey} {path}: {string.Join(", ", paths.Select(pair => pair.File))}.");
				continue;
			}

			var own = new Dictionary<string, string>(StringComparer.Ordinal);
			foreach (var (target, file) in paths.Where(pair => files.ContainsKey(pair.File)))
			{
				if (target.FeatureProblem(name, files[file]) is { } problem)
					Refuse(place.Line, problem);
				own[target.Name] = files[file];
			}

			read.Add(new Feature(name, needs, own, place));
		}

		// A feature that is refused takes no file, so its files are not refused again.
		if (value.ValueKind == JsonValueKind.Object && listed.Count == value.EnumerateObject().Count())
		{
			foreach (var stray in files.Keys.Where(file => !taken.Contains(file)).Order(StringComparer.Ordinal))
				Refuse(named.Line, $"The file {stray} of the {FeatureFolderKey} {path} is not the file of a feature the binding file lists, as ts/name.ts, dart/name.dart and java/Name.java are of the feature name.");
		}

		return read;
	}

	/// <summary>
	/// A target's object of an entry: <c>template</c>, <c>import</c> and <c>feature</c> for a member, and <c>type</c>,
	/// <c>import</c> and <c>feature</c> for a type. Gives null when it reports a problem.
	/// </summary>
	private static TargetEntry? ReadTarget(string id, JsonProperty target, bool isType, Action<string> refuse)
	{
		var required = isType ? "type" : "template";
		if (target.Value.ValueKind != JsonValueKind.Object)
		{
			refuse($"The binding of {id} for {target.Name} is an object with the keys {required}, import and feature.");
			return null;
		}

		var values = new Dictionary<string, string>(StringComparer.Ordinal);
		var valid = true;
		foreach (var key in target.Value.EnumerateObject())
		{
			if (key.Name != required && key.Name is not ("import" or "feature"))
			{
				refuse($"The binding of {id} for {target.Name} has the key {key.Name}, which it does not take. Its keys are {required}, import and feature.");
				valid = false;
			}
			else if (key.Value.ValueKind != JsonValueKind.String)
			{
				refuse($"The key {key.Name} of the binding of {id} for {target.Name} is a string.");
				valid = false;
			}
			else
			{
				values[key.Name] = key.Value.GetString()!;
			}
		}

		// A binding of a member that names a feature and no template calls the member of the feature of C# that replaces it.
		if (!isType && !values.ContainsKey(required) && values.TryGetValue("feature", out var calls))
			return valid ? new TargetEntry(target.Name, null, null, values.GetValueOrDefault("import"), calls, new Place("", 0)) : null;
		if (!values.TryGetValue(required, out var text))
		{
			if (valid)
				refuse($"The binding of {id} for {target.Name} has no {required}{(isType ? "" : ", or a feature of C# whose member it calls")}.");
			return null;
		}

		if (isType && (text.Trim().Length == 0 || text.Any(char.IsControl)))
		{
			refuse($"The type of the binding of {id} for {target.Name} is empty or holds a control character.");
			return null;
		}

		return valid
			? new TargetEntry(target.Name, isType ? null : text, isType ? text : null, values.GetValueOrDefault("import"), values.GetValueOrDefault("feature"), new Place("", 0))
			: null;
	}

	/// <summary>The line of each entry's id, with the line of each of its targets' names, in the order of the file.</summary>
	private List<(int Line, List<int> Targets)> Lines()
	{
		var bytes = Encoding.UTF8.GetBytes(Text);
		var reader = new Utf8JsonReader(bytes);
		var lines = new List<(int Line, List<int> Targets)>();
		var line = 1;
		var counted = 0;
		while (reader.Read())
		{
			if (reader.TokenType != JsonTokenType.PropertyName || reader.CurrentDepth > 2)
				continue;
			for (; counted < reader.TokenStartIndex; counted++)
			{
				if (bytes[counted] == (byte)'\n')
					line++;
			}

			if (reader.CurrentDepth == 1)
				lines.Add((line, []));
			else
				lines[^1].Targets.Add(line);
		}

		return lines;
	}

	private static BindingFile Load(string name)
	{
		using var stream = typeof(BindingFile).Assembly.GetManifestResourceStream(name)
			?? throw new InvalidOperationException($"The binding file {name} is not a resource of {typeof(BindingFile).Assembly.GetName().Name}.");
		using var reader = new StreamReader(stream);
		return new BindingFile("InauguralSwim/" + name, reader.ReadToEnd());
	}
}

/// <summary>What a binding file gives: its entries, and the features of the runtime it lists with their files.</summary>
internal sealed record BindingFileContents(IReadOnlyList<BindingEntry> Entries, IReadOnlyList<Feature> Features);

/// <summary>An entry of a binding file: the id it binds, the place of the id, and its binding for each target it gives.</summary>
internal sealed record BindingEntry(string Id, Place Place, IReadOnlyList<TargetEntry> Targets);

/// <summary>
/// A target's binding of an entry: the <see cref="Template"/> of a member or the <see cref="Type"/> of a type, what a
/// file that writes it imports, and the <see cref="Feature"/> of the runtime it needs, if any. A member's binding with a
/// feature and no template calls the member of that feature of C# with the member's name and parameters.
/// </summary>
internal sealed record TargetEntry(string Target, string? Template, string? Type, string? Import, string? Feature, Place Place);
