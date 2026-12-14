using System.Text.Json;
using System.Text.Json.Serialization;

namespace InauguralSwim;

/// <summary>A unit of swim.json, with its folders as full paths.</summary>
public sealed record UnitConfig(string Name, IReadOnlyList<string> Uses, IReadOnlyList<string> Folders, IReadOnlyList<string> Exclude);

/// <summary>A target of swim.json with its options, and the full path of its out folder.</summary>
public sealed record TargetConfig(Target Target, string Out);

/// <summary>
/// swim.json: the units of a library and the targets to write them in, as docs/config.md documents it. Its paths are
/// relative to its folder.
/// </summary>
public sealed class Config
{
	public const string FileName = "swim.json";

	private Config(string folder, IReadOnlyList<UnitConfig> units, IReadOnlyList<TargetConfig> targets, IReadOnlyList<string> bindings, IReadOnlyList<string> references)
	{
		Folder = folder;
		Units = units;
		Targets = targets;
		Bindings = bindings;
		References = references;
	}

	/// <summary>A unit's exclude when it gives none: every folder named Platform, which is written by hand per target.</summary>
	public static IReadOnlyList<string> DefaultExclude { get; } = ["**/Platform/**"];

	/// <summary>The full path of the folder of swim.json, which its paths are relative to.</summary>
	public string Folder { get; }

	public IReadOnlyList<UnitConfig> Units { get; }

	/// <summary>The targets swim.json lists, in its order.</summary>
	public IReadOnlyList<TargetConfig> Targets { get; }

	/// <summary>The full paths of the binding files, in the order swim.json lists them.</summary>
	public IReadOnlyList<string> Bindings { get; }

	/// <summary>The full paths of the assemblies the sources compile against beyond the framework.</summary>
	public IReadOnlyList<string> References { get; }

	/// <summary>
	/// Reads swim.json, or gives null and adds the problems that refuse it. A problem names the file as
	/// <paramref name="path"/> writes it.
	/// </summary>
	public static Config? Read(string path, ICollection<Problem> problems)
	{
		ArgumentNullException.ThrowIfNull(problems);
		var count = problems.Count;
		void Report(string text) => problems.Add(new Problem(path, 0, "config", text));

		if (!File.Exists(path))
		{
			Report("The file does not exist.");
			return null;
		}

		ConfigJson? json;
		try
		{
			json = JsonSerializer.Deserialize(File.ReadAllText(path), ConfigJsonContext.Default.ConfigJson);
		}
		catch (JsonException exception)
		{
			problems.Add(new Problem(path, (int)(exception.LineNumber ?? -1) + 1, "config", JsonText(exception)));
			return null;
		}

		if (json is null)
		{
			Report("The file holds null, where swim.json is an object.");
			return null;
		}

		var folder = Path.GetDirectoryName(Path.GetFullPath(path))!;
		foreach (var key in Keys(json.Unknown))
			Report($"swim.json has the key {key}, which it does not take. Its keys are units, targets, bindings and references.");

		var units = new List<UnitConfig>();
		if (json.Units is not { Count: > 0 })
			Report("swim.json lists no units.");
		foreach (var (unit, index) in (json.Units ?? []).Select((unit, index) => (unit, index)))
		{
			if (unit is null)
			{
				Report($"The unit units[{index}] is null, where a unit is an object.");
				continue;
			}

			var name = unit.Name ?? $"units[{index}]";
			foreach (var key in Keys(unit.Unknown))
				Report($"The unit {name} has the key {key}, which a unit does not take. A unit's keys are name, uses, folders and exclude.");
			if (unit.Name is null)
				Report($"The unit {name} has no name.");
			if (unit.Folders is not { Count: > 0 })
				Report($"The unit {name} lists no folders.");
			foreach (var (key, list) in new[] { ("uses", unit.Uses), ("folders", unit.Folders), ("exclude", unit.Exclude) })
			{
				if (list?.Contains(null) == true)
					Report($"The {key} of the unit {name} holds null, where each is a string.");
			}

			var folders = (unit.Folders ?? []).OfType<string>().ToList();
			foreach (var missing in folders.Where(relative => !Directory.Exists(Path.Combine(folder, relative))))
				Report($"The folder {missing} of the unit {name} does not exist.");
			units.Add(new UnitConfig(
				name,
				[.. (unit.Uses ?? []).OfType<string>()],
				[.. folders.Select(relative => Path.GetFullPath(Path.Combine(folder, relative)))],
				unit.Exclude is null ? DefaultExclude : [.. unit.Exclude.OfType<string>()]));
		}

		foreach (var repeated in units.GroupBy(unit => unit.Name).Where(group => group.Count() > 1))
			Report($"The unit {repeated.Key} is listed {repeated.Count()} times.");

		var targets = new List<TargetConfig>();
		foreach (var (name, entry) in json.Targets ?? [])
		{
			if (!Target.ByName.TryGetValue(name, out var target))
			{
				Report($"The target {name} is not one InauguralSwim writes. The targets are {Join(Target.All.Select(known => known.Name))}.");
				continue;
			}

			var options = new TargetOptions(name, entry?.Options ?? [], Report);
			target = target.Configure(options).ConfigureRuntime(options);
			foreach (var key in options.Unknown)
				Report($"The target {name} has the key {key}, which it does not take. Its keys are {Join(["out", "native", .. options.Keys])}.");
			if (entry?.Native is { } native)
			{
				var full = Path.GetFullPath(Path.Combine(folder, native));
				if (Directory.Exists(full))
					target = target.WithNative(NativeFolder.Read(full));
				else
					Report($"The native folder {native} of the target {name} does not exist.");
			}

			if (entry?.Out is null)
				Report($"The target {name} has no out folder.");
			else
				targets.Add(new TargetConfig(target, Path.GetFullPath(Path.Combine(folder, entry.Out))));
		}

		var bindings = Files("bindings", "binding file", json.Bindings);
		var references = Files("references", "assembly", json.References);
		return problems.Count > count ? null : new Config(folder, units, targets, bindings, references);

		List<string> Files(string key, string what, List<string?>? paths)
		{
			if (paths?.Contains(null) == true)
				Report($"The {key} of swim.json holds null, where each is a string.");
			var full = (paths ?? []).OfType<string>().Select(relative => (Relative: relative, Full: Path.GetFullPath(Path.Combine(folder, relative)))).ToList();
			foreach (var (relative, _) in full.Where(path => !File.Exists(path.Full)))
				Report($"The {what} {relative} of swim.json does not exist.");
			return [.. full.Select(path => path.Full)];
		}
	}

	/// <summary>The binding files with their text, each at its full path.</summary>
	public IReadOnlyList<BindingFile> ReadBindings() => [.. Bindings.Select(path => new BindingFile(path, File.ReadAllText(path)))];

	/// <summary>The units with the C# files of their folders, less those that their exclude globs match.</summary>
	public IReadOnlyList<Unit> ReadUnits() =>
	[
		.. Units.Select(unit => new Unit(unit.Name, unit.Uses, [.. unit.Folders.SelectMany(folder => Transpiler.Sources(folder, unit.Exclude, Folder))])),
	];

	private static IEnumerable<string> Keys(IEnumerable<KeyValuePair<string, JsonElement>>? unknown) => unknown?.Select(pair => pair.Key) ?? [];

	/// <summary>The words joined by commas, the last two by and.</summary>
	internal static string Join(IEnumerable<string> words)
	{
		var list = words.ToList();
		return list.Count < 2 ? string.Concat(list) : string.Join(", ", list[..^1]) + " and " + list[^1];
	}

	/// <summary>The exception's message without the place, which the problem gives, and with the path of the value.</summary>
	private static string JsonText(JsonException exception)
	{
		var message = exception.Message;
		var place = message.IndexOf(" Path: ", StringComparison.Ordinal);
		if (place < 0)
			place = message.IndexOf(" LineNumber: ", StringComparison.Ordinal);
		if (place >= 0)
			message = message[..place];
		return exception.Path is { Length: > 1 } at ? $"{at}: {message}" : message;
	}
}

internal sealed class ConfigJson
{
	public List<UnitJson?>? Units { get; set; }

	public Dictionary<string, TargetJson?>? Targets { get; set; }

	public List<string?>? Bindings { get; set; }

	public List<string?>? References { get; set; }

	[JsonExtensionData]
	public Dictionary<string, JsonElement>? Unknown { get; set; }
}

internal sealed class UnitJson
{
	public string? Name { get; set; }

	public List<string?>? Uses { get; set; }

	public List<string?>? Folders { get; set; }

	public List<string?>? Exclude { get; set; }

	[JsonExtensionData]
	public Dictionary<string, JsonElement>? Unknown { get; set; }
}

/// <summary>A target's object: its out folder, its native folder, and each other key as an option the target reads.</summary>
internal sealed class TargetJson
{
	public string? Out { get; set; }

	public string? Native { get; set; }

	[JsonExtensionData]
	public Dictionary<string, JsonElement>? Options { get; set; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(ConfigJson))]
internal sealed partial class ConfigJsonContext : JsonSerializerContext;
