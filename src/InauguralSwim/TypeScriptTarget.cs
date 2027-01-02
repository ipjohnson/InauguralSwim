using System.Text.RegularExpressions;

namespace InauguralSwim;

/// <summary>
/// TypeScript: a module per unit, <c>&lt;unit&gt;.ts</c>, that exports each type from its file
/// <c>&lt;unit&gt;/&lt;type&gt;.ts</c>, and each feature of the runtime the units use in <c>runtime/&lt;feature&gt;.ts</c>
/// beside them. With a package name in swim.json the files go under <c>src</c>, beside a package.json that exports each
/// unit and a tsconfig.json that compiles them to <c>dist</c>.
/// </summary>
internal sealed partial class TypeScriptTarget(PackageInfo? package = null) : Target
{
	/// <summary>The runtime's folder beside the units, whose feature a type's file imports as <c>../runtime/&lt;feature&gt;.ts</c>.</summary>
	public const string RuntimeFolderName = "runtime";

	/// <summary>The version of TypeScript a package builds with, its one dependency.</summary>
	public const string TypeScriptVersion = "7.0.2";

	private const string NpmNameText = "an npm package name: lower case letters, digits, -, ., _ and ~, not starting with . or _, and an @scope/ before it when it has one";

	private const string TsConfig = """
		{
		  "compilerOptions": {
		    "target": "es2022",
		    "lib": ["es2022"],
		    "types": [],
		    "module": "nodenext",
		    "rewriteRelativeImportExtensions": true,
		    "verbatimModuleSyntax": true,
		    "erasableSyntaxOnly": true,
		    "rootDir": "src",
		    "outDir": "dist",
		    "declaration": true,
		    "stripInternal": true,
		    "strict": true,
		    "exactOptionalPropertyTypes": true,
		    "noFallthroughCasesInSwitch": true,
		    "noImplicitOverride": true,
		    "noImplicitReturns": true,
		    "noPropertyAccessFromIndexSignature": true,
		    "noUnusedLocals": true,
		    "noUnusedParameters": true
		  },
		  "include": ["src"]
		}

		""";

	public override string Name => "ts";

	internal override Profile Profile { get; } =
		new() { Overloads = false, Properties = true, ConstructorCalls = true, InterfaceTypes = false, BaseImportCycles = false, Tuples = true, Coalesce = true, LocalFunctions = true, MutableCaptures = true, Shadowing = true, ListIndexer = true, BoolOperators = false, KeyEquality = false, GenericArrays = true, ValueStatements = true, Threads = false, LazyStaticFields = false, LargeStaticValues = true, TrimsStaticMembers = false, OutCells = true, PackedSpans = false, ByteArrays = true, SignedBytes = false, InPlacePrefixes = true, SetTables = true };

	private string Source => package is null ? "" : "src/";

	private protected override string UnitsFolder => Source;

	private protected override string RuntimeFolder => $"{Source}{RuntimeFolderName}/";

	internal override string FeatureFile(string feature) => feature + ".ts";

	private protected override string FeatureSource(Module module, IReadOnlyDictionary<string, Feature> features) =>
		new TypeScriptEmitter(features, feature: true).Emit(module);

	internal override IEnumerable<string> Features(References references) => TypeScriptEmitter.Features(references);

	internal override string NativeFile(string unit, string type) => $"{unit}/{type}.ts";

	public override string DefaultRuntimeName => "inauguralswim-runtime";

	private protected override string RuntimePackageFolder => "src/";

	private protected override IReadOnlyList<Dependency> Dependencies => package?.Dependencies ?? [];

	internal override Target Configure(TargetOptions options)
	{
		var package = options.Package("version");
		var dependencies = options.Dependencies(dependency => CheckDependency(dependency, "dependency", options));
		if (package is not [var name, var version])
			return this;
		var valid = options.Check(IsNpmName(name), $"The name {name} of the target ts is not {NpmNameText}.");
		valid &= options.Check(IsSemanticVersion(version), $"The version {version} of the target ts is not a semantic version, such as 1.2.0.");
		return valid ? new TypeScriptTarget(new PackageInfo(name, version, dependencies)) : this;
	}

	private protected override bool CheckDependency(Dependency dependency, string what, TargetOptions options) =>
		options.Check(IsNpmName(dependency.Name), $"The {what} {dependency.Name} of the target ts is not {NpmNameText}.")
		& options.Check(
			dependency.Version.Length > 0 && !dependency.Version.Any(c => char.IsControl(c) || c is '"' or '\\'),
			$"The version of the {what} {dependency.Name} of the target ts is empty or holds a quote, a backslash or a control character.");

	public override string? RuntimePackageProblem(string name, string version) =>
		!IsNpmName(name) ? $"The name {name} of the runtime package for ts is not {NpmNameText}."
		: !IsSemanticVersion(version) ? $"The version {version} of the runtime package for ts is not a semantic version, such as 1.2.0."
		: null;

	internal override IEnumerable<(string Path, string Text)> Files(LoweredUnit unit, IReadOnlyDictionary<string, Feature> features)
	{
		yield return ($"{Source}{unit.Unit}.ts", TypeScriptEmitter.Index(unit));
		foreach (var file in unit.Files())
			yield return ($"{Source}{unit.Unit}/{file.Identifier}.ts", new TypeScriptEmitter(features, Published?.Name).Emit(file));
	}

	internal override string? ImportProblem(string import) => TypeScriptEmitter.ImportClause().IsMatch(import)
		? null
		: $"The import {import} of a binding for ts is what TypeScript writes after import: {{ names }} from 'module', * as name from 'module', or name from 'module'.";

	internal override IEnumerable<(string Path, string Text)> Manifest(IReadOnlyList<LoweredUnit> units)
	{
		if (package is null)
			yield break;
		yield return ("package.json", PackageJson(package.Name, package.Version, [.. units.Select(unit => unit.Unit)], ManifestDependencies(package.Dependencies)));
		yield return ("tsconfig.json", TsConfig);
	}

	/// <summary>The runtime package: an export of each feature as a subpath, as <c>name/array_empty</c>, and no dependency.</summary>
	private protected override IEnumerable<(string Path, string Text)> RuntimeManifest(Dependency package, IReadOnlyList<string> features)
	{
		yield return ("package.json", PackageJson(package.Name, package.Version, features, []));
		yield return ("tsconfig.json", TsConfig);
	}

	/// <summary>
	/// A package.json of an ES module without side effects, which exports each of <paramref name="modules"/> as its subpath,
	/// with the JavaScript and the types that tsc writes from its file under <c>src</c>.
	/// </summary>
	private static string PackageJson(string name, string version, IEnumerable<string> modules, IReadOnlyList<Dependency> dependencies)
	{
		var listed = dependencies.Count == 0
			? ""
			: $"  \"dependencies\": {{\n{string.Join(",\n", dependencies.Select(dependency => $"    \"{dependency.Name}\": \"{dependency.Version}\""))}\n  }},\n";
		var exports = modules.Order(StringComparer.Ordinal).Select(module => $$"""
			    "./{{module}}": {
			      "types": "./dist/{{module}}.d.ts",
			      "default": "./dist/{{module}}.js"
			    }
			""");
		return $$"""
			{
			  "name": "{{name}}",
			  "version": "{{version}}",
			  "type": "module",
			  "sideEffects": false,
			  "exports": {
			{{string.Join(",\n", exports)}}
			  },
			  "files": ["dist"],
			  "scripts": {
			    "build": "tsc"
			  },
			{{listed}}  "devDependencies": {
			    "typescript": "{{TypeScriptVersion}}"
			  }
			}

			""";
	}

	private static bool IsNpmName(string name) => name.Length <= 214 && NpmName().IsMatch(name);

	[GeneratedRegex("^(@[a-z0-9~-][a-z0-9._~-]*/)?[a-z0-9~-][a-z0-9._~-]*$")]
	private static partial Regex NpmName();
}
