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

	private const string AnalysisOptions = """
		# Written by InauguralSwim from swim.json. Do not edit.
		analyzer:
		  language:
		    strict-casts: true
		    strict-inference: true
		    strict-raw-types: true

		""";

	// The words Dart reserves, which pub refuses as a package name.
	private static readonly HashSet<string> Reserved =
	[
		"assert", "break", "case", "catch", "class", "const", "continue", "default", "do", "else", "enum", "extends", "false", "final", "finally", "for",
		"if", "in", "is", "new", "null", "rethrow", "return", "super", "switch", "this", "throw", "true", "try", "var", "void", "while", "with",
	];

	public override string Name => "dart";

	internal override Profile Profile { get; } = new() { Overloads = false, Properties = true, ConstructorCalls = false };

	private string Library => package is null ? "" : "lib/";

	/// <summary>The folder of the parts and the runtime's folder, relative to the libraries.</summary>
	private string Parts => package is null ? "" : "src/";

	private protected override string UnitsFolder => Library + Parts;

	private protected override string RuntimeFolder => $"{Library}{Parts}{RuntimeFolderName}/";

	internal override string FeatureFile(string feature) => feature + ".dart";

	internal override IEnumerable<string> Features(References references) => DartEmitter.Features(references);

	internal override string NativeFile(string unit, string type) => $"{unit}/{DartEmitter.FileName(type)}";

	internal override Target Configure(TargetOptions options)
	{
		var package = options.Package("version");
		var dependencies = options.Dependencies(dependency =>
			options.Check(
				DartName().IsMatch(dependency.Name) && !Reserved.Contains(dependency.Name),
				$"The dependency {dependency.Name} of the target dart is not a Dart package name: lower case letters, digits and _, not starting with a digit, and not a word Dart reserves.")
			& options.Check(
				dependency.Version.Length > 0 && !dependency.Version.Any(c => char.IsControl(c) || c == '\''),
				$"The version of the dependency {dependency.Name} of the target dart is empty or holds a quote or a control character."));
		if (package is not [var name, var version])
			return this;
		var valid = options.Check(
			DartName().IsMatch(name) && !Reserved.Contains(name),
			$"The name {name} of the target dart is not a Dart package name: lower case letters, digits and _, not starting with a digit, and not a word Dart reserves.");
		valid &= options.Check(IsSemanticVersion(version), $"The version {version} of the target dart is not a semantic version, such as 1.2.0.");
		return valid ? new DartTarget(new PackageInfo(name, version, dependencies)) : this;
	}

	internal override IEnumerable<(string Path, string Text)> Files(LoweredUnit unit, IReadOnlyDictionary<string, Feature> features)
	{
		yield return ($"{Library}{unit.Unit}.dart", DartEmitter.Library(unit, Parts));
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
		var dependencies = package.Dependencies.Count == 0
			? ""
			: "dependencies:\n" + string.Concat(package.Dependencies.Select(dependency => $"  {dependency.Name}: '{dependency.Version}'\n"));
		yield return ("pubspec.yaml", $"""
			# Written by InauguralSwim from swim.json. Do not edit.
			name: {package.Name}
			version: {package.Version}
			environment:
			  sdk: {Sdk}

			""" + dependencies);
		yield return ("analysis_options.yaml", AnalysisOptions);
	}

	[GeneratedRegex("^[a-z_][a-z0-9_]*$")]
	private static partial Regex DartName();

	[GeneratedRegex(@"^(dart:[a-z_]+|[^\s']+\.dart)( as [A-Za-z_][A-Za-z0-9_]*| (show|hide) [A-Za-z_$][A-Za-z0-9_$]*(, *[A-Za-z_$][A-Za-z0-9_$]*)*)?$")]
	private static partial Regex DartImport();
}
