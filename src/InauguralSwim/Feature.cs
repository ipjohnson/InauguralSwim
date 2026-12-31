using System.Text.Json;
using System.Text.RegularExpressions;

namespace InauguralSwim;

/// <summary>
/// A feature of the runtime: a named piece of the code beside what is transpiled, and the features it needs. A feature
/// written by hand has its file in each target that has one, by the target's name, and a target without a file for it
/// writes what needs it with the target's own API. A feature of C# has <see cref="Sources"/> in the subset, which every
/// target transpiles into its file. docs/runtime.md gives what a feature is.
/// </summary>
internal sealed partial record Feature(string Name, IReadOnlyList<string> Needs, IReadOnlyDictionary<string, string> Files, Place Place)
{
	/// <summary>The empty array of each element type, which <c>default</c> of a span and <c>[]</c> of an array of numbers or chars are.</summary>
	public const string ArrayEmpty = "array_empty";

	/// <summary><c>Array.Copy</c> and <c>CopyTo</c> of a span.</summary>
	public const string ArrayCopy = "array_copy";

	/// <summary>A double rounded to the nearest float, which Dart writes through a list of floats.</summary>
	public const string FloatRound = "float_round";

	/// <summary>A string as a span of its UTF-16 units.</summary>
	public const string StringChars = "string_chars";

	/// <summary>A new string of a run of an array of chars.</summary>
	public const string StringFromChars = "string_from_chars";

	/// <summary>The reads of a span of chars that may be over a string or over an array of chars.</summary>
	public const string TextOrChars = "text_or_chars";

	/// <summary>The arena that <c>stackalloc</c> lowers to.</summary>
	public const string StackArena = "stack_arena";

	/// <summary><c>Math.Clamp</c> of <c>int</c> and <c>double</c>, a feature of C#.</summary>
	public const string MathClamp = "math_clamp";

	/// <summary>The value of a dictionary's key, which throws .NET's <c>KeyNotFoundException</c> when it has none.</summary>
	public const string DictionaryGet = "dictionary_get";

	/// <summary><c>TryGetValue</c> of a dictionary, which writes the value or a default to an out argument's array.</summary>
	public const string DictionaryTryGetValue = "dictionary_try_get_value";

	/// <summary><c>GetValueOrDefault</c> of a dictionary, which reads the key once.</summary>
	public const string DictionaryGetValueOrDefault = "dictionary_get_value_or_default";

	/// <summary><c>IndexOf</c> and <c>GetAt</c> of an <c>OrderedDictionary</c>, which walk the map from its first key.</summary>
	public const string OrderedDictionary = "ordered_dictionary";

	/// <summary>The pairs of a dictionary as tuples, which a spread of it adds to a list of <c>KeyValuePair</c>s.</summary>
	public const string DictionaryPairs = "dictionary_pairs";

	/// <summary><c>double.Parse</c> and <c>double.TryParse</c> with the invariant culture, of a string or a span of chars.</summary>
	public const string DoubleParse = "double_parse";

	/// <summary><c>GetString</c>, <c>GetBytes</c> and <c>GetByteCount</c> of <c>Encoding.UTF8</c> through each target's own UTF-8 codec.</summary>
	public const string EncodingUtf8 = "encoding_utf8";

	/// <summary>A list's array of bytes, which Java's streams do not make.</summary>
	public const string ByteList = "byte_list";

	/// <summary>A list of elements and spreads of a collection expression, which Java adds in a chain of calls.</summary>
	public const string ListSpread = "list_spread";

	/// <summary>An array as a list and a list as a list of a base type of its elements, each a view, which Java makes with a class or a cast.</summary>
	public const string ListViews = "list_views";

	/// <summary>The hash of an object's identity, which TypeScript keeps in a WeakMap.</summary>
	public const string IdentityHash = "identity_hash";

	/// <summary>The functional interfaces of a Func or an Action of more than two parameters, which java.util.function has not.</summary>
	public const string Functions = "functions";

	/// <summary>The holder of a local of a type Java has no array for that a lambda captures and that changes, which Java's lambdas cannot capture.</summary>
	public const string CapturedLocal = "captured_local";

	/// <summary>An array of a type parameter or of a generic type, which Java makes with an unchecked cast.</summary>
	public const string GenericArray = "generic_array";

	/// <summary><c>Volatile</c> and <c>Interlocked</c> of a field or an element, which Java writes in a synchronized block.</summary>
	public const string Atomics = "atomics";

	/// <summary>The call that throws in the place of a throw expression, which Java has not.</summary>
	public const string ThrowExpression = "throw_expression";

	/// <summary>The copy of a value of a type parameter that may hold a struct that is not readonly, and the mark of such a struct.</summary>
	public const string StructValue = "struct_value";

	/// <summary>The map and the set of TypeScript whose keys are compared by value, as a tuple's, a record's and an equatable class's are.</summary>
	public const string ValueKeys = "value_keys";

	/// <summary>JsMath of InauguralSwim.Portable, a feature of C#, whose files the transpiler adds to a unit's compilation.</summary>
	public const string JsMath = "js_math";

	/// <summary>The manifest of the built-in features, a resource of the assembly.</summary>
	private const string Manifest = "runtime/features.json";

	/// <summary>
	/// The C# files of a feature of C#, which declare one class named <see cref="ClassName"/> of the feature, or none for a
	/// feature written by hand.
	/// </summary>
	public IReadOnlyList<SourceFile> Sources { get; init; } = [];

	/// <summary>Whether the feature is C# of the subset, which every target transpiles, and not written by hand.</summary>
	public bool IsCSharp => Sources.Count > 0;

	/// <summary>Whether the feature has a file in the target: a feature of C# has one in every target.</summary>
	public bool HasFile(string target) => IsCSharp || Files.ContainsKey(target);

	/// <summary>
	/// The built-in features of src/InauguralSwim/Runtime/features.json, by name, each with the file of each target that
	/// has one, which the assembly holds as the resource <c>runtime/&lt;file&gt;</c>.
	/// </summary>
	public static IReadOnlyDictionary<string, Feature> BuiltIn { get; } = LoadBuiltIn();

	/// <summary>Lower case letters, digits and _, starting with a letter, which every target takes in a file's name.</summary>
	public static bool IsName(string name) => FeatureName().IsMatch(name);

	/// <summary>The class of a feature, its name in Pascal case: <c>array_empty</c> is <c>ArrayEmpty</c>.</summary>
	public static string ClassName(string feature) =>
		string.Concat(feature.Split('_', StringSplitOptions.RemoveEmptyEntries).Select(word => char.ToUpperInvariant(word[0]) + word[1..]));

	/// <summary>The features and each feature they need, each once, in the order of their names.</summary>
	public static IReadOnlyList<Feature> Closure(IEnumerable<string> used, IReadOnlyDictionary<string, Feature> features) => Closure(used, features, _ => []);

	/// <summary>
	/// The features and each feature they need, each once, in the order of their names. A feature needs those of its
	/// <see cref="Needs"/> and those <paramref name="uses"/> gives it, which are the features the tree of a feature of C# uses.
	/// </summary>
	public static IReadOnlyList<Feature> Closure(IEnumerable<string> used, IReadOnlyDictionary<string, Feature> features, Func<Feature, IEnumerable<string>> uses)
	{
		var found = new SortedDictionary<string, Feature>(StringComparer.Ordinal);
		var next = new Stack<string>(used);
		while (next.TryPop(out var name))
		{
			if (found.ContainsKey(name))
				continue;
			var feature = features[name];
			found[name] = feature;
			foreach (var need in feature.Needs.Concat(uses(feature)))
				next.Push(need);
		}

		return [.. found.Values];
	}

	/// <summary>
	/// The features of an object of features, as features.json and the key <c>features</c> of a binding file give it: each
	/// feature's name with an object whose key <c>needs</c> lists the names of the features it needs. A problem is given
	/// to <paramref name="refuse"/> with the index of its feature in the object, and the feature is left out. With
	/// <paramref name="takesSources"/>, as features.json is read, the key <c>sources</c> lists the C# files of a feature of C#.
	/// </summary>
	public static List<(string Name, IReadOnlyList<string> Needs, IReadOnlyList<string> Sources, int Index)> Read(JsonElement features, Action<int?, string> refuse, bool takesSources = false)
	{
		var read = new List<(string Name, IReadOnlyList<string> Needs, IReadOnlyList<string> Sources, int Index)>();
		if (features.ValueKind != JsonValueKind.Object)
		{
			refuse(null, "The features are an object with an entry for each feature, which has the key needs.");
			return read;
		}

		foreach (var (property, index) in features.EnumerateObject().Select((property, index) => (property, index)))
		{
			void Refuse(string text) => refuse(index, text);

			var name = property.Name;
			if (!IsName(name))
			{
				Refuse($"The feature {name} is not a feature's name: lower case letters, digits and _, starting with a letter.");
				continue;
			}

			if (read.Any(feature => feature.Name == name))
			{
				Refuse($"The feature {name} is listed twice.");
				continue;
			}

			if (property.Value.ValueKind != JsonValueKind.Object)
			{
				Refuse($"The feature {name} is an object with the key needs.");
				continue;
			}

			var needs = new List<string>();
			var sources = new List<string>();
			var valid = true;
			foreach (var key in property.Value.EnumerateObject())
			{
				if (key.Name != "needs" && !(takesSources && key.Name == "sources"))
				{
					Refuse($"The feature {name} has the key {key.Name}, which it does not take. Its key is needs.");
					valid = false;
				}
				else if (key.Value.ValueKind != JsonValueKind.Array || key.Value.EnumerateArray().Any(need => need.ValueKind != JsonValueKind.String))
				{
					Refuse($"The {key.Name} of the feature {name} are an array of {(key.Name == "needs" ? "the names of features" : "the names of C# files")}.");
					valid = false;
				}
				else
				{
					(key.Name == "needs" ? needs : sources).AddRange(key.Value.EnumerateArray().Select(need => need.GetString()!));
				}
			}

			if (valid)
				read.Add((name, needs, sources, index));
		}

		return read;
	}

	/// <summary>The built-in features. A feature that needs a feature the manifest does not list is a fault of the assembly.</summary>
	private static Dictionary<string, Feature> LoadBuiltIn()
	{
		using var document = JsonDocument.Parse(Resource(Manifest) ?? throw new InvalidOperationException($"The manifest {Manifest} is not a resource of the assembly."));
		var listed = Read(document.RootElement, (_, text) => throw new InvalidOperationException($"{Manifest}: {text}"), takesSources: true);
		var features = new Dictionary<string, Feature>(StringComparer.Ordinal);
		foreach (var (name, needs, sources, _) in listed)
		{
			if (needs.FirstOrDefault(need => listed.All(feature => feature.Name != need)) is { } unknown)
				throw new InvalidOperationException($"{Manifest}: The feature {name} needs {unknown}, which the manifest does not list.");
			var files = Target.All
				.Select(target => (target.Name, Text: Resource("runtime/" + target.FeatureFile(name))))
				.Where(file => file.Text is not null)
				.ToDictionary(file => file.Name, file => file.Text!, StringComparer.Ordinal);
			if (sources.Count > 0 && files.Count > 0)
				throw new InvalidOperationException($"{Manifest}: The feature {name} is C# and has a file written by hand for {string.Join(", ", files.Keys)}.");
			var read = sources.Select(source => new SourceFile(
				"InauguralSwim/runtime/" + source,
				Resource("runtime/" + source) ?? throw new InvalidOperationException($"{Manifest}: The source {source} of the feature {name} is not a resource of the assembly.")));
			features.Add(name, new Feature(name, needs, files, new Place("InauguralSwim/" + Manifest, 0)) { Sources = [.. read] });
		}

		return features;
	}

	/// <summary>A resource of the assembly, or null when it has none of the name.</summary>
	private static string? Resource(string name)
	{
		using var stream = typeof(Feature).Assembly.GetManifestResourceStream(name);
		if (stream is null)
			return null;
		using var reader = new StreamReader(stream);
		return reader.ReadToEnd();
	}

	[GeneratedRegex("^[a-z][a-z0-9_]*$")]
	private static partial Regex FeatureName();
}
