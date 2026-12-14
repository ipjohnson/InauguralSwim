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

	internal override Profile Profile { get; } = new() { Overloads = false, Properties = true, ConstructorCalls = true };

	private string Source => package is null ? "" : "src/";

	private protected override string UnitsFolder => Source;

	private protected override string RuntimeFolder => $"{Source}{RuntimeFolderName}/";

	internal override string FeatureFile(string feature) => feature + ".ts";

	internal override IEnumerable<string> Features(References references) => TypeScriptEmitter.Features(references);

	internal override string NativeFile(string unit, string type) => $"{unit}/{type}.ts";

	internal override Target Configure(TargetOptions options)
	{
		var package = options.Package("version");
		var dependencies = options.Dependencies(dependency =>
			options.Check(
				dependency.Name.Length <= 214 && NpmName().IsMatch(dependency.Name),
				$"The dependency {dependency.Name} of the target ts is not an npm package name: lower case letters, digits, -, ., _ and ~, not starting with . or _, and an @scope/ before it when it has one.")
			& options.Check(
				dependency.Version.Length > 0 && !dependency.Version.Any(c => char.IsControl(c) || c is '"' or '\\'),
				$"The version of the dependency {dependency.Name} of the target ts is empty or holds a quote, a backslash or a control character."));
		if (package is not [var name, var version])
			return this;
		var valid = options.Check(
			name.Length <= 214 && NpmName().IsMatch(name),
			$"The name {name} of the target ts is not an npm package name: lower case letters, digits, -, ., _ and ~, not starting with . or _, and an @scope/ before it when it has one.");
		valid &= options.Check(IsSemanticVersion(version), $"The version {version} of the target ts is not a semantic version, such as 1.2.0.");
		return valid ? new TypeScriptTarget(new PackageInfo(name, version, dependencies)) : this;
	}

	internal override IEnumerable<(string Path, string Text)> Files(LoweredUnit unit, IReadOnlyDictionary<string, Feature> features)
	{
		yield return ($"{Source}{unit.Unit}.ts", TypeScriptEmitter.Index(unit));
		foreach (var file in unit.Files())
			yield return ($"{Source}{unit.Unit}/{file.Identifier}.ts", new TypeScriptEmitter(features).Emit(file));
	}

	internal override string? ImportProblem(string import) => TypeScriptEmitter.ImportClause().IsMatch(import)
		? null
		: $"The import {import} of a binding for ts is what TypeScript writes after import: {{ names }} from 'module', * as name from 'module', or name from 'module'.";

	internal override IEnumerable<(string Path, string Text)> Manifest(IReadOnlyList<LoweredUnit> units)
	{
		if (package is null)
			yield break;
		var dependencies = package.Dependencies.Count == 0
			? ""
			: $"  \"dependencies\": {{\n{string.Join(",\n", package.Dependencies.Select(dependency => $"    \"{dependency.Name}\": \"{dependency.Version}\""))}\n  }},\n";
		var exports = units.Select(unit => unit.Unit).Order(StringComparer.Ordinal).Select(unit => $$"""
			    "./{{unit}}": {
			      "types": "./dist/{{unit}}.d.ts",
			      "default": "./dist/{{unit}}.js"
			    }
			""");
		yield return ("package.json", $$"""
			{
			  "name": "{{package.Name}}",
			  "version": "{{package.Version}}",
			  "type": "module",
			  "sideEffects": false,
			  "exports": {
			{{string.Join(",\n", exports)}}
			  },
			  "files": ["dist"],
			  "scripts": {
			    "build": "tsc"
			  },
			{{dependencies}}  "devDependencies": {
			    "typescript": "{{TypeScriptVersion}}"
			  }
			}

			""");
		yield return ("tsconfig.json", TsConfig);
	}

	[GeneratedRegex("^(@[a-z0-9~-][a-z0-9._~-]*/)?[a-z0-9~-][a-z0-9._~-]*$")]
	private static partial Regex NpmName();
}
