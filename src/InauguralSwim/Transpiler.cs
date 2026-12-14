using System.Reflection;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

/// <summary>A C# source the transpiler reads.</summary>
public sealed record SourceFile(string Path, string Text);

/// <summary>
/// A unit: the sources each target writes as one module, library or package, and the units it may take types from.
/// The units are the same in every language.
/// </summary>
public sealed record Unit(string Name, IReadOnlyList<string> Uses, IReadOnlyList<SourceFile> Sources);

/// <summary>
/// What a run gives: the problems, and when there are none the files of each target by the target's name. A target's
/// files are by their path under its out folder, such as <c>layout/JavaRandom.ts</c>, and hold its runtime when it is
/// vendored.
/// </summary>
public sealed record TranspileResult(IReadOnlyList<Problem> Problems, IReadOnlyDictionary<string, IReadOnlyDictionary<string, string>> Files)
{
	/// <summary>What a run that has no problem warns of, which does not stop it writing the files.</summary>
	public IReadOnlyList<Problem> Warnings { get; init; } = [];
}

/// <summary>
/// Turns C# of the subset of docs/subset.md into the languages of <see cref="Target"/>. The C# is the one source: what
/// it cannot lower it reports, and it writes nothing until every construct has a lowering.
/// </summary>
public static class Transpiler
{
	// The implicit usings of an SDK project, so a source that compiles in its project compiles here.
	private const string Usings = """
		global using System;
		global using System.Collections.Generic;
		global using System.IO;
		global using System.Linq;
		global using System.Net.Http;
		global using System.Threading;
		global using System.Threading.Tasks;

		""";

	/// <summary>
	/// Checks and lowers the units, takes them through the passes of each target, and when nothing is refused writes the
	/// files of each target. A target's passes may refuse what another target writes, so a run with no targets checks only
	/// what every target refuses. <paramref name="bindingFiles"/> bind members and types of .NET after the built-in
	/// binding file, and an entry of theirs replaces the built-in one of its id. <paramref name="references"/> are the
	/// paths of the assemblies the sources compile against beyond the framework.
	/// </summary>
	public static TranspileResult Run(
		IReadOnlyList<Unit> units, IReadOnlyList<Target> targets, IReadOnlyList<BindingFile>? bindingFiles = null, IReadOnlyList<string>? references = null)
	{
		ArgumentNullException.ThrowIfNull(units);
		ArgumentNullException.ThrowIfNull(targets);
		if (targets.GroupBy(target => target.Name).FirstOrDefault(group => group.Count() > 1) is { } twice)
			throw new ArgumentException($"The target {twice.Key} is given {twice.Count()} times.", nameof(targets));

		var problems = new List<Problem>();
		var (entries, features) = Entries(bindingFiles ?? [], problems);
		foreach (var missing in (references ?? []).Where(path => !File.Exists(path)))
			problems.Add(new Problem(missing, 0, "csharp", "The assembly that the sources reference does not exist."));
		foreach (var unit in units)
		{
			if (unit.Name.Length == 0 || !unit.Name.All(c => c is >= 'a' and <= 'z') || unit.Name == "runtime")
				problems.Add(new Problem(unit.Name, 0, "unit", "A unit's name is lower case letters, which every target takes as a file and a package name."));
			foreach (var used in unit.Uses.Where(used => units.All(other => other.Name != used) || used == unit.Name))
				problems.Add(new Problem(unit.Name, 0, "unit", $"The unit {unit.Name} uses {used}, which is not another unit."));
		}

		// Units lie one over the other, as projects do: what is left when no unit can be taken off the bottom is a cycle.
		var above = units.ToList();
		while (above.RemoveAll(unit => unit.Uses.All(used => above.All(other => other.Name != used))) > 0)
		{
		}

		foreach (var unit in above)
			problems.Add(new Problem(unit.Name, 0, "unit", $"The unit {unit.Name} uses a unit that uses it."));

		var options = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest);
		var trees = units.SelectMany(unit => unit.Sources).Select(source => CSharpSyntaxTree.ParseText(source.Text, options, source.Path)).ToList();
		trees.Add(CSharpSyntaxTree.ParseText(Usings, options, "usings"));
		var compilation = CSharpCompilation.Create(
			"Transpiled", trees, [.. References(), .. (references ?? []).Where(File.Exists).Select(path => MetadataReference.CreateFromFile(path))], new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
		// The sources take the attributes from the file of InauguralSwim.Annotations, as the author's project does.
		var annotations = CSharpSyntaxTree.ParseText(Annotations(), options, AnnotationsPath);
		var declared = annotations.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>()
			.Select(type => compilation.Assembly.GetTypeByMetadataName("InauguralSwim." + type.Identifier.Text))
			.OfType<INamedTypeSymbol>()
			.ToList();
		foreach (var type in declared)
		{
			var span = type.Locations[0].GetLineSpan();
			problems.Add(new Problem(span.Path, span.StartLinePosition.Line + 1, "csharp", $"The sources declare {type.ToDisplayString()}, which InauguralSwim.Annotations declares. Remove this declaration."));
		}

		if (declared.Count > 0)
			return new TranspileResult(problems, new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal));
		compilation = compilation.AddSyntaxTrees(annotations);
		foreach (var diagnostic in compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error))
		{
			var span = diagnostic.Location.GetLineSpan();
			problems.Add(new Problem(span.Path, span.StartLinePosition.Line + 1, "csharp", diagnostic.GetMessage()));
		}

		var files = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal);
		if (problems.Count > 0)
			return new TranspileResult(problems, files);
		var bindings = new Bindings();
		var lowered = new Lowerer(compilation, units, entries, bindings, problems).Lower();

		// The output has no namespaces, so a type's name is its own in all the units.
		foreach (var repeated in lowered.SelectMany(unit => unit.TypeNames()).GroupBy(name => name).Where(group => group.Count() > 1))
			problems.Add(new Problem(repeated.Key, 0, "type", $"The type {repeated.Key} is declared {repeated.Count()} times. The output has no namespaces."));
		if (problems.Count > 0)
			return new TranspileResult(problems, files);

		// Two targets may take one pass, and its refusal is reported once.
		var rewritten = targets.ToDictionary(target => target.Name, target => target.Rewrite(lowered, problems));
		bindings.Check([.. targets.Select(target => target.Name)], problems);
		if (problems.Count > 0)
			return new TranspileResult([.. problems.Distinct()], files);

		// A target refuses a native type whose file its native folder does not hold.
		foreach (var target in targets)
			files[target.Name] = target.Write(rewritten[target.Name], features, problems);
		if (problems.Count > 0)
			return new TranspileResult(problems, new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal));
		return new TranspileResult(problems, files) { Warnings = [.. targets.SelectMany(target => target.Warnings(lowered)).Distinct().OrderBy(warning => warning.File, StringComparer.Ordinal).ThenBy(warning => warning.Line)] };
	}

	/// <summary>
	/// The version of InauguralSwim, such as <c>0.1.0-alpha</c>, which is the version of the runtime package that
	/// <see cref="Runtime"/> writes when it is given none.
	/// </summary>
	public static string Version { get; } =
		typeof(Transpiler).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";

	/// <summary>
	/// The runtime package of a target, which a target whose runtime is published depends on: every feature of the runtime
	/// that has a file in the target, a file each, and the package's manifest, by the path under its folder. Its name is
	/// the target's <see cref="Target.DefaultRuntimeName"/> and its version <see cref="Version"/> when they are not given.
	/// <paramref name="bindingFiles"/> add their features, which the problems of the result refuse as a run does.
	/// </summary>
	public static TranspileResult Runtime(Target target, string? name = null, string? version = null, IReadOnlyList<BindingFile>? bindingFiles = null)
	{
		ArgumentNullException.ThrowIfNull(target);
		name ??= target.DefaultRuntimeName;
		version ??= Version;
		if (target.RuntimePackageProblem(name, version) is { } problem)
			throw new ArgumentException(problem, nameof(name));

		var problems = new List<Problem>();
		var (_, features) = Entries(bindingFiles ?? [], problems);
		var files = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal);
		if (problems.Count == 0)
			files[target.Name] = target.RuntimePackage(features, new Dependency(name, version));
		return new TranspileResult(problems, files);
	}

	/// <summary>Writes one target's files under its out folder, and gives the path of each file it wrote.</summary>
	public static IReadOnlyList<string> Write(IReadOnlyDictionary<string, string> files, string folder)
	{
		ArgumentNullException.ThrowIfNull(files);
		var written = new List<string>();
		foreach (var (path, text) in files)
		{
			var full = Path.Combine(folder, path);
			Directory.CreateDirectory(Path.GetDirectoryName(full)!);
			File.WriteAllText(full, text);
			written.Add(full);
		}

		return written;
	}

	/// <summary>
	/// The C# files of a folder, without build output and without those that an exclude glob matches. A glob matches a
	/// file's path relative to <paramref name="root"/>, written with <c>/</c>.
	/// </summary>
	public static IReadOnlyList<SourceFile> Sources(string folder, IReadOnlyList<string> exclude, string root)
	{
		ArgumentNullException.ThrowIfNull(exclude);
		var globs = exclude.Select(Glob.Of).ToList();
		return
		[
			.. Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories)
				.Where(path => !Path.GetRelativePath(folder, path).Split(Path.DirectorySeparatorChar).Any(part => part is "bin" or "obj"))
				.Where(path => !globs.Any(glob => glob.IsMatch(Path.GetRelativePath(root, path).Replace(Path.DirectorySeparatorChar, '/'))))
				.Order(StringComparer.Ordinal)
				.Select(path => new SourceFile(path, File.ReadAllText(path))),
		];
	}

	/// <summary>
	/// The entries of the built-in binding file and of the author's, and the features of the runtime with those the
	/// author's list, each by its name. An author's entry replaces the built-in one of its id, and an id that two of the
	/// author's files bind is refused at the second. A feature that another file lists is refused at its line, and so is
	/// a feature a feature needs that is not one. A binding that needs a feature that is
	/// not one, or that has no file for the binding's target, is refused at the target's line.
	/// </summary>
	private static (List<BindingEntry> Entries, Dictionary<string, Feature> Features) Entries(IReadOnlyList<BindingFile> files, List<Problem> problems)
	{
		var entries = BindingFile.BuiltIn.Read(problems).Entries.ToDictionary(entry => entry.Id, StringComparer.Ordinal);
		var features = new Dictionary<string, Feature>(Feature.BuiltIn, StringComparer.Ordinal);
		var given = new Dictionary<string, Place>(StringComparer.Ordinal);
		foreach (var file in files)
		{
			var read = file.Read(problems);
			foreach (var entry in read.Entries)
			{
				if (given.TryGetValue(entry.Id, out var first))
				{
					problems.Add(new Problem(entry.Place.File, entry.Place.Line, "binding", $"{entry.Id} is bound in {first.File} at line {first.Line} too."));
					continue;
				}

				given[entry.Id] = entry.Place;
				entries[entry.Id] = entry;
			}

			foreach (var feature in read.Features)
			{
				if (features.TryGetValue(feature.Name, out var first))
					problems.Add(new Problem(feature.Place.File, feature.Place.Line, "binding", $"The feature {feature.Name} is listed in {first.Place.File} at line {first.Place.Line} too."));
				else
					features.Add(feature.Name, feature);
			}
		}

		foreach (var feature in features.Values)
		{
			foreach (var need in feature.Needs.Where(need => !features.ContainsKey(need)))
				problems.Add(new Problem(feature.Place.File, feature.Place.Line, "binding", $"The feature {feature.Name} needs {need}, which is not a feature of the runtime or of a binding file."));
		}

		foreach (var entry in entries.Values)
		{
			foreach (var target in entry.Targets.Where(target => target.Feature is not null))
			{
				var problem = !features.TryGetValue(target.Feature!, out var feature)
					? $"The binding of {entry.Id} for {target.Target} needs the feature {target.Feature}, which is not a feature of the runtime or of a binding file."
					: !feature.Files.ContainsKey(target.Target)
					? $"The binding of {entry.Id} for {target.Target} needs the feature {target.Feature}, which has no file for {target.Target}."
					: null;
				if (problem is not null)
					problems.Add(new Problem(target.Place.File, target.Place.Line, "binding", problem));
			}
		}

		return ([.. entries.Values], features);
	}

	private const string AnnotationsPath = "annotations/Annotations.cs";

	/// <summary>The source of the attributes of InauguralSwim.Annotations, the file the package adds to an author's project.</summary>
	private static string Annotations()
	{
		using var stream = typeof(Transpiler).Assembly.GetManifestResourceStream(AnnotationsPath)!;
		using var reader = new StreamReader(stream);
		return reader.ReadToEnd();
	}

	private static List<MetadataReference> References() =>
	[
		.. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
			.Where(path => Path.GetFileName(path).StartsWith("System.", StringComparison.Ordinal))
			.Select(path => MetadataReference.CreateFromFile(path)),
	];
}
