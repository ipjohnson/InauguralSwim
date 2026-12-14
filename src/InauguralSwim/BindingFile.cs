using System.Text;
using System.Text.Json;

namespace InauguralSwim;

/// <summary>
/// A binding file: JSON that binds members and types the sources do not declare, each by its documentation comment id,
/// as docs/escape-hatches.md gives it. A problem names the file as <see cref="Path"/> writes it.
/// </summary>
public sealed record BindingFile(string Path, string Text)
{
	/// <summary>The binding file that ships with the transpiler, which binds the functions of System.Math in the subset.</summary>
	internal static BindingFile BuiltIn { get; } = Load("bindings.json");

	/// <summary>
	/// The entries of the file, each with its place, or none when the file is not an object of entries. A problem of an
	/// entry is added and the entry left out.
	/// </summary>
	internal IReadOnlyList<BindingEntry> Read(List<Problem> problems)
	{
		JsonDocument document;
		try
		{
			document = JsonDocument.Parse(Text);
		}
		catch (JsonException exception)
		{
			problems.Add(new Problem(Path, (int)(exception.LineNumber ?? 0) + 1, "binding", exception.Message.Split(" Path:")[0].Split(" LineNumber:")[0]));
			return [];
		}

		using (document)
		{
			var root = document.RootElement;
			if (root.ValueKind != JsonValueKind.Object)
			{
				problems.Add(new Problem(Path, 1, "binding", "A binding file is an object with an entry for each id it binds."));
				return [];
			}

			var lines = Lines();
			var entries = new List<BindingEntry>();
			var seen = new Dictionary<string, int>(StringComparer.Ordinal);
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
				var isType = id.StartsWith("T:", StringComparison.Ordinal);
				if (!isType && !id.StartsWith("M:", StringComparison.Ordinal) && !id.StartsWith("P:", StringComparison.Ordinal))
				{
					Refuse(line, $"{id} is not the id of a method, a property or a type, which starts with M:, P: or T:.");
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

			return entries;
		}
	}

	/// <summary>
	/// A target's object of an entry: <c>template</c> and <c>import</c> for a member, and <c>type</c> and <c>import</c>
	/// for a type. Gives null when it reports a problem.
	/// </summary>
	private static TargetEntry? ReadTarget(string id, JsonProperty target, bool isType, Action<string> refuse)
	{
		var required = isType ? "type" : "template";
		if (target.Value.ValueKind != JsonValueKind.Object)
		{
			refuse($"The binding of {id} for {target.Name} is an object with the keys {required} and import.");
			return null;
		}

		var values = new Dictionary<string, string>(StringComparer.Ordinal);
		var valid = true;
		foreach (var key in target.Value.EnumerateObject())
		{
			if (key.Name != required && key.Name != "import")
			{
				refuse($"The binding of {id} for {target.Name} has the key {key.Name}, which it does not take. Its keys are {required} and import.");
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

		if (!values.TryGetValue(required, out var text))
		{
			if (valid)
				refuse($"The binding of {id} for {target.Name} has no {required}.");
			return null;
		}

		if (isType && (text.Trim().Length == 0 || text.Any(char.IsControl)))
		{
			refuse($"The type of the binding of {id} for {target.Name} is empty or holds a control character.");
			return null;
		}

		return valid ? new TargetEntry(target.Name, isType ? null : text, isType ? text : null, values.GetValueOrDefault("import"), new Place("", 0)) : null;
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

/// <summary>An entry of a binding file: the id it binds, the place of the id, and its binding for each target it gives.</summary>
internal sealed record BindingEntry(string Id, Place Place, IReadOnlyList<TargetEntry> Targets);

/// <summary>
/// A target's binding of an entry: the <see cref="Template"/> of a member or the <see cref="Type"/> of a type, and what
/// a file that writes it imports.
/// </summary>
internal sealed record TargetEntry(string Target, string? Template, string? Type, string? Import, Place Place);
