using System.Collections.Immutable;
using System.Reflection;
using System.Runtime.InteropServices;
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
	/// paths of the assemblies the sources compile against beyond the framework. Each feature of C# that the units use in
	/// a target is lowered and taken through the passes with them, and written as a feature of that target's runtime.
	/// </summary>
	public static TranspileResult Run(
		IReadOnlyList<Unit> units, IReadOnlyList<Target> targets, IReadOnlyList<BindingFile>? bindingFiles = null, IReadOnlyList<string>? references = null) =>
		Run(units, targets, bindingFiles, references, Feature.BuiltIn);

	/// <summary>A run with <paramref name="builtIn"/> in place of the built-in features of the runtime, which the tests give.</summary>
	internal static TranspileResult Run(
		IReadOnlyList<Unit> units, IReadOnlyList<Target> targets, IReadOnlyList<BindingFile>? bindingFiles, IReadOnlyList<string>? references, IReadOnlyDictionary<string, Feature> builtIn)
	{
		ArgumentNullException.ThrowIfNull(units);
		ArgumentNullException.ThrowIfNull(targets);
		if (targets.GroupBy(target => target.Name).FirstOrDefault(group => group.Count() > 1) is { } twice)
			throw new ArgumentException($"The target {twice.Key} is given {twice.Count()} times.", nameof(targets));

		var problems = new List<Problem>();
		var (entries, features) = Entries(bindingFiles ?? [], builtIn, problems);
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

		// Each unit compiles on its own over the units it uses, as a project does, and the sources of the features of C#
		// compile once beside them, so their calls take the run's bindings.
		var compilations = Compile(units, [.. features.Values.SelectMany(feature => feature.Sources)], references ?? [], problems);
		var files = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal);
		if (problems.Count > 0)
			return new TranspileResult(problems, files);
		var bindings = new Bindings();
		var lowerer = new Lowerer(compilations, units, features, entries, bindings, problems);
		var lowered = lowerer.Lower();
		var csharp = LowerFeatures(lowerer, lowered, targets.Count > 0 ? targets : Target.All, features);
		var refused = CheckTypeNames(lowered, csharp, null, problems);

		// The passes take the tree when the front end refused a construct, which it lowers as an int, so a run reports the
		// refusals of both. Two targets may take one pass, and its refusal is reported once.
		var rewritten = targets.ToDictionary(target => target.Name, target => target.Rewrite([.. lowered, .. csharp], problems, refused));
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
	/// The version of InauguralSwim, such as <c>0.5.0-alpha</c>, which is the version of the runtime package that
	/// <see cref="Runtime"/> writes when it is given none.
	/// </summary>
	public static string Version { get; } =
		typeof(Transpiler).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0] ?? "0.0.0";

	/// <summary>
	/// The runtime package of a target, which a target whose runtime is published depends on: every feature of the runtime
	/// that has a file in the target, a file each, and the package's manifest, by the path under its folder. Its name is
	/// the target's <see cref="Target.DefaultRuntimeName"/> and its version <see cref="Version"/> when they are not given.
	/// <paramref name="bindingFiles"/> add their features, which the problems of the result refuse as a run does. Each
	/// feature of C# is transpiled into its file, with the built-in bindings.
	/// </summary>
	public static TranspileResult Runtime(Target target, string? name = null, string? version = null, IReadOnlyList<BindingFile>? bindingFiles = null) =>
		Runtime(target, name, version, bindingFiles, Feature.BuiltIn);

	/// <summary>The runtime package with <paramref name="builtIn"/> in place of the built-in features of the runtime, which the tests give.</summary>
	internal static TranspileResult Runtime(Target target, string? name, string? version, IReadOnlyList<BindingFile>? bindingFiles, IReadOnlyDictionary<string, Feature> builtIn)
	{
		ArgumentNullException.ThrowIfNull(target);
		name ??= target.DefaultRuntimeName;
		version ??= Version;
		if (target.RuntimePackageProblem(name, version) is { } problem)
			throw new ArgumentException(problem, nameof(name));

		var problems = new List<Problem>();
		var (_, features) = Entries(bindingFiles ?? [], builtIn, problems);
		var files = new Dictionary<string, IReadOnlyDictionary<string, string>>(StringComparer.Ordinal);
		if (problems.Count > 0)
			return new TranspileResult(problems, files);

		// The features of C# take the built-in bindings, which are those they call. A binding file's ids may name the
		// assemblies of its swim.json's references, which the runtime package does not compile against. They are lowered in
		// the order of their names, as a build lowers them, because the names of temporaries count across features.
		var csharp = features.Values.Where(feature => feature.IsCSharp).OrderBy(feature => feature.Name, StringComparer.Ordinal).ToList();
		var compilations = Compile([], [.. csharp.SelectMany(feature => feature.Sources)], [], problems);
		if (problems.Count > 0)
			return new TranspileResult(problems, files);
		var bindings = new Bindings();
		var lowerer = new Lowerer(compilations, [], features, BindingFile.BuiltIn.Read(problems).Entries, bindings, problems);
		lowerer.Lower();
		List<LoweredUnit> lowered = [.. csharp.Select(feature => lowerer.LowerFeature(feature.Name))];
		var rewritten = problems.Count > 0 ? [] : target.Rewrite(lowered, problems);
		bindings.Check([target.Name], problems);
		if (problems.Count == 0)
			files[target.Name] = target.RuntimePackage(features, rewritten, new Dependency(name, version));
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
	/// A type's name in the output is its own within its unit, and each unit is a module, a library and a package of its
	/// own. The rule type refuses two types of one name in a unit, and a type of a unit named as the class of a feature of
	/// C#, which the unit's files import by its name. The names are those of the C#, or of the output of
	/// <paramref name="target"/>. It gives the names it refused, each with its unit.
	/// </summary>
	/// <param name="named">The units of a target's check before the target's names, in the order of <paramref name="units"/>.</param>
	/// <param name="refused">The names the check of the C# refused, which a target's check does not refuse again.</param>
	internal static HashSet<(string Unit, string Type)> CheckTypeNames(
		IReadOnlyList<LoweredUnit> units, IEnumerable<LoweredUnit> features, string? target, List<Problem> problems, IReadOnlyList<LoweredUnit>? named = null, IReadOnlySet<(string Unit, string Type)>? refused = null)
	{
		var featureNames = features.SelectMany(unit => unit.TypeNames()).ToHashSet(StringComparer.Ordinal);
		var where = target is null ? "" : $" in the target {target}";
		var refusing = new HashSet<(string Unit, string Type)>();
		for (var at = 0; at < units.Count; at++)
		{
			var unit = units[at];
			if (unit.IsFeature)
				continue;

			// A rewrite keeps the order of a unit's types, so each type's name before the target's names is at its place.
			var names = unit.TypeNames().ToList();
			var before = named?[at].TypeNames().ToList() ?? names;
			var types = names.Select((name, place) => (Name: name, Before: before[place])).ToList();
			bool Refused(string type) => refused?.Contains((unit.Unit, type)) == true;
			foreach (var repeated in types.GroupBy(type => type.Name).Where(group => group.Count() > 1 && !group.All(type => Refused(type.Before))))
			{
				refusing.Add((unit.Unit, repeated.Key));
				problems.Add(new Problem(repeated.Key, 0, "type", $"The type {repeated.Key} is named {repeated.Count()} times in the unit {unit.Unit}{where}. A type's name is its own within its unit."));
			}

			foreach (var name in types.Where(type => featureNames.Contains(type.Name) && !Refused(type.Before)).Select(type => type.Name).Distinct())
			{
				refusing.Add((unit.Unit, name));
				problems.Add(new Problem(name, 0, "type", $"The type {name} of the unit {unit.Unit} has the name of the class of a feature of the runtime{where}, which the unit's files import by that name."));
			}
		}

		return refusing;
	}

	/// <summary>
	/// The compilations of the units and of <paramref name="features"/>, the sources of the features of C#. Each unit
	/// compiles as an assembly named after it, which references the compilations of the units it uses, directly or through
	/// another, and of the features. A unit grants each unit that uses it its internal members, as InternalsVisibleTo does
	/// in .NET. A unit of a cycle, which the rule unit refuses, references the units it uses that compiled before it.
	/// </summary>
	private static Compilations Compile(IReadOnlyList<Unit> units, IReadOnlyList<SourceFile> features, IReadOnlyList<string> references, List<Problem> problems)
	{
		List<MetadataReference> metadata = [.. References(), .. references.Where(File.Exists).Select(path => MetadataReference.CreateFromFile(path))];
		var compiledFeatures = Compile("InauguralSwim.Features", features, metadata, [], problems);
		var compiled = new Dictionary<string, CSharpCompilation>(StringComparer.Ordinal);
		var left = units.ToList();
		while (left.Count > 0)
		{
			var unit = left.FirstOrDefault(unit => unit.Uses.All(used => compiled.ContainsKey(used) || units.All(other => other.Name != used))) ?? left[0];
			left.Remove(unit);
			var below = Below(unit, units).Where(compiled.ContainsKey).Select(used => compiled[used].ToMetadataReference());
			var users = units.Where(other => other.Uses.Contains(unit.Name)).Select(other => other.Name).ToList();
			compiled[unit.Name] = Compile(unit.Name, unit.Sources, [.. metadata, compiledFeatures.ToMetadataReference(), .. below], users, problems, NamesJsMath(unit));
		}

		return new Compilations(compiledFeatures, compiled, metadata);
	}

	/// <summary>The units that a unit uses, directly or through another, each once.</summary>
	private static IEnumerable<string> Below(Unit unit, IReadOnlyList<Unit> units)
	{
		var seen = new HashSet<string>(StringComparer.Ordinal);
		var next = new Queue<string>(unit.Uses);
		while (next.TryDequeue(out var used))
		{
			if (used == unit.Name || !seen.Add(used))
				continue;
			foreach (var deeper in units.Where(other => other.Name == used).SelectMany(other => other.Uses))
				next.Enqueue(deeper);
		}

		return seen;
	}

	/// <summary>
	/// Whether a unit's sources name JsMath. A unit that does not can neither call nor declare it, so its compilation
	/// leaves out the files of InauguralSwim.Portable.
	/// </summary>
	private static bool NamesJsMath(Unit unit) => unit.Sources.Any(source => source.Text.Contains(Feature.ClassName(Feature.JsMath), StringComparison.Ordinal));

	/// <summary>
	/// The sources compiled as the assembly <paramref name="name"/> with the implicit usings of an SDK project and
	/// <paramref name="references"/>, with the file of InauguralSwim.Annotations, with the files of InauguralSwim.Portable
	/// when <paramref name="portable"/>, and with InternalsVisibleTo of each of <paramref name="users"/>. A source that
	/// declares a class of those packages is refused, and then the compilation is not checked. Each error is a problem with
	/// the rule csharp.
	/// </summary>
	private static CSharpCompilation Compile(string name, IReadOnlyList<SourceFile> sources, IReadOnlyList<MetadataReference> references, IReadOnlyList<string> users, List<Problem> problems, bool portable = false)
	{
		var options = CSharpParseOptions.Default.WithLanguageVersion(LanguageVersion.Latest);
		var trees = sources.Select(source => CSharpSyntaxTree.ParseText(source.Text, options, source.Path)).ToList();
		trees.Add(CSharpSyntaxTree.ParseText(Usings, options, "usings"));
		if (users.Count > 0)
			trees.Add(CSharpSyntaxTree.ParseText(string.Concat(users.Select(user => $"[assembly: System.Runtime.CompilerServices.InternalsVisibleTo(\"{user}\")]\n")), options, "internals"));
		var compilation = CSharpCompilation.Create(
			name, trees, references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));

		// The sources take the attributes from the file of InauguralSwim.Annotations, and JsMath from the files of
		// InauguralSwim.Portable, as the author's project does. Those are the sources of the feature js_math by their paths,
		// so the lowerer finds JsMath in the feature's unit and a call of it is a call of the feature.
		List<(string Package, SyntaxTree Tree)> added = [("InauguralSwim.Annotations", CSharpSyntaxTree.ParseText(Annotations(), options, AnnotationsPath))];
		if (portable)
			added.AddRange(Feature.BuiltIn[Feature.JsMath].Sources.Select(source => ("InauguralSwim.Portable", CSharpSyntaxTree.ParseText(source.Text, options, source.Path))));
		var declared = added
			.SelectMany(file => file.Tree.GetRoot().DescendantNodes().OfType<ClassDeclarationSyntax>()
				.Select(type => (file.Package, Type: compilation.Assembly.GetTypeByMetadataName("InauguralSwim." + type.Identifier.Text))))
			.Where(found => found.Type is not null)
			.DistinctBy(found => found.Type, SymbolEqualityComparer.Default)
			.ToList();
		foreach (var (package, type) in declared)
		{
			var span = type!.Locations[0].GetLineSpan();
			problems.Add(new Problem(span.Path, span.StartLinePosition.Line + 1, "csharp", $"The sources declare {type.ToDisplayString()}, which {package} declares. Remove this declaration."));
		}

		if (declared.Count > 0)
			return compilation;
		compilation = compilation.AddSyntaxTrees(added.Select(file => file.Tree));
		foreach (var diagnostic in compilation.GetDiagnostics().Where(diagnostic => diagnostic.Severity == DiagnosticSeverity.Error))
		{
			var span = diagnostic.Location.GetLineSpan();
			problems.Add(new Problem(span.Path, span.StartLinePosition.Line + 1, "csharp", diagnostic.GetMessage()));
		}

		return compilation;
	}

	/// <summary>
	/// The features of C# that the units use in any of the targets, with each feature of C# that those use and those need,
	/// each lowered once, and those that a pass of a target calls in its place. A target writes those it uses itself.
	/// </summary>
	private static List<LoweredUnit> LowerFeatures(Lowerer lowerer, IReadOnlyList<LoweredUnit> units, IReadOnlyList<Target> targets, IReadOnlyDictionary<string, Feature> features)
	{
		var lowered = new List<LoweredUnit>();
		var seen = new HashSet<string>(StringComparer.Ordinal);
		var next = new Queue<IReadOnlyList<LoweredUnit>>([units]);
		while (next.TryDequeue(out var trees))
		{
			var references = InauguralSwim.References.Of(trees.SelectMany(unit => unit.Files()));
			var used = targets.SelectMany(target => target.Features(references).Concat(Pass.All.Where(pass => pass.Selects(target.Profile)).SelectMany(pass => pass.Features(trees))));
			foreach (var feature in Feature.Closure(used, features).Where(feature => feature.IsCSharp && seen.Add(feature.Name)))
			{
				var unit = lowerer.LowerFeature(feature.Name);
				lowered.Add(unit);
				next.Enqueue([unit]);
			}
		}

		return lowered;
	}

	/// <summary>
	/// The entries of the built-in binding file and of the author's, and the features of the runtime with those the
	/// author's list, each by its name. An author's entry replaces the built-in one of its id, and an id that two of the
	/// author's files bind is refused at the second. A feature that another file lists is refused at its line, and so is
	/// a feature a feature needs that is not one. A binding that needs a feature that is
	/// not one, or that has no file for the binding's target, is refused at the target's line. A binding of a member calls
	/// the member of a feature of C# with no template and no import, and a binding of a feature written by hand, or of a
	/// type, has a template or a type.
	/// </summary>
	private static (List<BindingEntry> Entries, Dictionary<string, Feature> Features) Entries(
		IReadOnlyList<BindingFile> files, IReadOnlyDictionary<string, Feature> builtIn, List<Problem> problems)
	{
		var entries = BindingFile.BuiltIn.Read(problems).Entries.ToDictionary(entry => entry.Id, StringComparer.Ordinal);
		var features = new Dictionary<string, Feature>(builtIn, StringComparer.Ordinal);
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
					: !feature.HasFile(target.Target)
					? $"The binding of {entry.Id} for {target.Target} needs the feature {target.Feature}, which has no file for {target.Target}."
					: feature.IsCSharp && target.Type is not null
					? $"The binding of {entry.Id} for {target.Target} needs the feature {target.Feature}, which is C#. A bound type takes a feature written by hand."
					: feature.IsCSharp && (target.Template is not null || target.Import is not null)
					? $"The binding of {entry.Id} for {target.Target} calls a member of the feature {target.Feature}, which is C#, so it has no template and no import."
					: !feature.IsCSharp && target.Template is null && target.Type is null
					? $"The binding of {entry.Id} for {target.Target} has no template, which the feature {target.Feature} needs, because it is written by hand."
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

	// Each run makes its own references, because a compilation can take the symbols another compilation made from the
	// same reference object, and the lowerer compares the types of one run's compilations. The images are read once,
	// because CreateFromFile reads each assembly into native memory that the GC frees late.
	private static List<MetadataReference> References() =>
		[.. SystemImages.Value.Select(image => MetadataReference.CreateFromImage(image.Bytes, filePath: image.Path))];

	private static readonly Lazy<List<(string Path, ImmutableArray<byte> Bytes)>> SystemImages = new(() =>
	[
		.. ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(Path.PathSeparator)
			.Where(path => Path.GetFileName(path).StartsWith("System.", StringComparison.Ordinal))
			.Select(path => (path, ImmutableCollectionsMarshal.AsImmutableArray(File.ReadAllBytes(path)))),
	]);
}
