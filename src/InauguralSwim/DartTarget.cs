using System.Text.RegularExpressions;

namespace InauguralSwim;

/// <summary>
/// Dart: a library per unit, <c>&lt;unit&gt;.dart</c>, whose parts are its types, each in
/// <c>&lt;unit&gt;/&lt;type in snake case&gt;.dart</c>, and each feature of the runtime the units use in
/// <c>runtime/&lt;feature&gt;.dart</c> beside them. With a package name in swim.json the libraries go under <c>lib</c>,
/// their parts and the runtime under <c>lib/src</c>, beside a pubspec.yaml and an analysis_options.yaml.
/// </summary>
internal sealed partial class DartTarget(PackageInfo? package = null) : Target
{
	/// <summary>The runtime's folder, beside the parts' folders, whose features a unit's library imports.</summary>
	public const string RuntimeFolderName = "runtime";

	/// <summary>The lowest Dart SDK a package takes.</summary>
	public const string Sdk = "^3.0.0";

	private const string Written = "# Written by InauguralSwim from swim.json. Do not edit.";

	private const string RuntimeWritten = "# Written by InauguralSwim's swim runtime. Do not edit.";

	private const string AnalysisOptions = """
		# Written by InauguralSwim from swim.json. Do not edit.
		analyzer:
		  language:
		    strict-casts: true
		    strict-inference: true
		    strict-raw-types: true

		""";

	private const string DartNameText = "a Dart package name: lower case letters, digits and _, not starting with a digit, and not a word Dart reserves";

	// The words Dart reserves, which pub refuses as a package name.
	private static readonly HashSet<string> Reserved =
	[
		"assert", "break", "case", "catch", "class", "const", "continue", "default", "do", "else", "enum", "extends", "false", "final", "finally", "for",
		"if", "in", "is", "new", "null", "rethrow", "return", "super", "switch", "this", "throw", "true", "try", "var", "void", "while", "with",
	];

	public override string Name => "dart";

	internal override Profile Profile { get; } =
		new() { Overloads = false, Properties = true, ConstructorCalls = false, InterfaceTypes = true, BaseImportCycles = true, Tuples = true, Coalesce = true, LocalFunctions = true, MutableCaptures = true, Shadowing = true, ListIndexer = true, BoolOperators = true, KeyEquality = true, GenericArrays = true, ValueStatements = true, Threads = false, LazyStaticFields = true, LargeStaticValues = true, TrimsStaticMembers = true, OutCells = false, PackedSpans = true, ByteArrays = true, SignedBytes = false, InPlacePrefixes = true, SetTables = true };

	private string Library => package is null ? "" : "lib/";

	/// <summary>The folder of the parts and the runtime's folder, relative to the libraries.</summary>
	private string Parts => package is null ? "" : "src/";

	private protected override string UnitsFolder => Library + Parts;

	private protected override string RuntimeFolder => $"{Library}{Parts}{RuntimeFolderName}/";

	internal override string FeatureFile(string feature) => feature + ".dart";

	private protected override string FeatureSource(Module module, IReadOnlyDictionary<string, Feature> features) =>
		new DartEmitter(feature: true).Emit(module);

	internal override IEnumerable<string> Features(References references) => DartEmitter.Features(references);

	internal override string NativeFile(string unit, string type) => $"{unit}/{DartEmitter.FileName(type)}";

	public override string DefaultRuntimeName => "inauguralswim_runtime";

	/// <summary>The runtime package's libraries, each feature one, which a unit's library imports as <c>package:name/feature.dart</c>.</summary>
	private protected override string RuntimePackageFolder => "lib/";

	private protected override IReadOnlyList<Dependency> Dependencies => package?.Dependencies ?? [];

	internal override Target Configure(TargetOptions options)
	{
		var package = options.Package("version");
		var dependencies = options.Dependencies(dependency => CheckDependency(dependency, "dependency", options));
		if (package is not [var name, var version])
			return this;
		var valid = options.Check(IsDartName(name), $"The name {name} of the target dart is not {DartNameText}.");
		valid &= options.Check(IsSemanticVersion(version), $"The version {version} of the target dart is not a semantic version, such as 1.2.0.");
		return valid ? new DartTarget(new PackageInfo(name, version, dependencies)) : this;
	}

	private protected override bool CheckDependency(Dependency dependency, string what, TargetOptions options) =>
		options.Check(IsDartName(dependency.Name), $"The {what} {dependency.Name} of the target dart is not {DartNameText}.")
		& options.Check(
			dependency.Version.Length > 0 && !dependency.Version.Any(c => char.IsControl(c) || c == '\''),
			$"The version of the {what} {dependency.Name} of the target dart is empty or holds a quote or a control character.");

	public override string? RuntimePackageProblem(string name, string version) =>
		!IsDartName(name) ? $"The name {name} of the runtime package for dart is not {DartNameText}."
		: !IsSemanticVersion(version) ? $"The version {version} of the runtime package for dart is not a semantic version, such as 1.2.0."
		: null;

	internal override IEnumerable<(string Path, string Text)> Files(LoweredUnit unit, IReadOnlyDictionary<string, Feature> features)
	{
		yield return ($"{Library}{unit.Unit}.dart", DartEmitter.Library(unit, Parts, Published?.Name));
		foreach (var file in unit.Files())
			yield return ($"{Library}{Parts}{unit.Unit}/{DartEmitter.FileName(file.Identifier)}", new DartEmitter(Parts).Emit(file));
	}

	internal override string? ImportProblem(string import) => DartImport().IsMatch(import)
		? null
		: $"The import {import} of a binding for dart is a library, dart:name or a path that ends in .dart, and then as a prefix, or show or hide and names, as dart:math as math.";

	internal override IEnumerable<(string Path, string Text)> Manifest(IReadOnlyList<LoweredUnit> units)
	{
		if (package is null)
			yield break;
		yield return ("pubspec.yaml", Pubspec(Written, package.Name, package.Version, ManifestDependencies(package.Dependencies)));
		yield return ("analysis_options.yaml", AnalysisOptions);
	}

	private protected override IEnumerable<(string Path, string Text)> RuntimeManifest(Dependency package, IReadOnlyList<string> features)
	{
		yield return ("pubspec.yaml", Pubspec(RuntimeWritten, package.Name, package.Version, []));
		yield return ("analysis_options.yaml", AnalysisOptions);
	}

	private static string Pubspec(string written, string name, string version, IReadOnlyList<Dependency> dependencies) => $"""
		{written}
		name: {name}
		version: {version}
		environment:
		  sdk: {Sdk}

		""" + (dependencies.Count == 0 ? "" : "dependencies:\n" + string.Concat(dependencies.Select(dependency => $"  {dependency.Name}: '{dependency.Version}'\n")));

	private static bool IsDartName(string name) => DartName().IsMatch(name) && !Reserved.Contains(name);

	[GeneratedRegex("^[a-z_][a-z0-9_]*$")]
	private static partial Regex DartName();

	[GeneratedRegex(@"^(dart:[a-z_]+|[^\s']+\.dart)( as [A-Za-z_][A-Za-z0-9_]*| (show|hide) [A-Za-z_$][A-Za-z0-9_$]*(, *[A-Za-z_$][A-Za-z0-9_$]*)*)?$")]
	private static partial Regex DartImport();
}
