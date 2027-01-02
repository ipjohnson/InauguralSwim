using System.Security;
using System.Text.RegularExpressions;

namespace InauguralSwim;

/// <summary>
/// Java: a package per unit, <c>&lt;package&gt;.&lt;unit&gt;</c>, with each type in its file, and a class for each
/// feature of the runtime the units use in <c>&lt;package&gt;.runtime</c>, so two libraries on one classpath do not
/// share it. The root package is the option <c>package</c>, and <c>swim</c> without it. With a package name in swim.json
/// the sources go under <c>src/main/java</c>, beside a pom.xml that Maven builds.
/// </summary>
internal sealed partial class JavaTarget(string package = JavaTarget.DefaultPackage, JavaTarget.Pom? pom = null) : Target
{
	public const string DefaultPackage = "swim";

	/// <summary>The Java release a package compiles for.</summary>
	public const int Release = 17;

	/// <summary>The package of the runtime under the root package.</summary>
	public const string RuntimeFolderName = "runtime";

	/// <summary>
	/// The package of the runtime package's classes, which a feature's file declares. The target writes it as the runtime's
	/// package under the root package when its runtime is vendored.
	/// </summary>
	public const string RuntimePackageName = $"{DefaultPackage}.{RuntimeFolderName}";

	private const string FeaturePackage = $"package {RuntimePackageName};";

	private const string Written = "<!-- Written by InauguralSwim from swim.json. Do not edit. -->";

	private const string RuntimeWritten = "<!-- Written by InauguralSwim's swim runtime. Do not edit. -->";

	// The words Java reserves, which no part of a package name may be.
	private static readonly HashSet<string> Keywords =
	[
		"abstract", "assert", "boolean", "break", "byte", "case", "catch", "char", "class", "const", "continue", "default", "do", "double", "else", "enum",
		"extends", "final", "finally", "float", "for", "goto", "if", "implements", "import", "instanceof", "int", "interface", "long", "native", "new",
		"package", "private", "protected", "public", "return", "short", "static", "strictfp", "super", "switch", "synchronized", "this", "throw", "throws",
		"transient", "try", "void", "volatile", "while", "true", "false", "null", "_",
	];

	public override string Name => "java";

	internal override Profile Profile { get; } =
		new() { Overloads = true, Properties = false, ConstructorCalls = true, InterfaceTypes = true, BaseImportCycles = true, Tuples = false, Coalesce = false, LocalFunctions = false, MutableCaptures = false, Shadowing = false, ListIndexer = false, BoolOperators = true, KeyEquality = true, GenericArrays = false, ValueStatements = false, Threads = true, LazyStaticFields = true, LargeStaticValues = false, TrimsStaticMembers = true, OutCells = false, PackedSpans = true, ByteArrays = true, SignedBytes = true, InPlacePrefixes = false, SetTables = true };

	/// <summary>The root package, which holds a package per unit and the package <c>runtime</c>.</summary>
	public string Package => package;

	private string Folder => (pom is null ? "" : "src/main/java/") + package.Replace('.', '/');

	private protected override string UnitsFolder => Folder + "/";

	private protected override string RuntimeFolder => $"{Folder}/{RuntimeFolderName}/";

	/// <summary>The class of a feature, its name in Pascal case: <c>array_empty</c> is <c>ArrayEmpty</c>.</summary>
	public static string FeatureClass(string feature) => Feature.ClassName(feature);

	internal override string FeatureFile(string feature) => FeatureClass(feature) + ".java";

	private protected override string FeatureSource(Module module, IReadOnlyDictionary<string, Feature> features) =>
		new JavaEmitter(package, RuntimePackageName, feature: true).Emit(module);

	internal override IEnumerable<string> Features(References references) => JavaEmitter.Features(references);

	/// <summary>A feature's file declares the package swim.runtime, which the target writes as its runtime's package.</summary>
	internal override string? FeatureProblem(string feature, string text) =>
		text.Contains(FeaturePackage, StringComparison.Ordinal) ? null : $"The file {FeatureFile(feature)} of the feature {feature} for java does not declare {FeaturePackage}";

	private protected override string FeatureText(string text) =>
		text.Replace(FeaturePackage, $"package {package}.{RuntimeFolderName};", StringComparison.Ordinal);

	internal override string NativeFile(string unit, string type) => $"{unit}/{type}.java";

	public override string DefaultRuntimeName => "inauguralswim:inauguralswim-runtime";

	private protected override string RuntimePackageFolder => $"src/main/java/{RuntimePackageName.Replace('.', '/')}/";

	private protected override IReadOnlyList<string> RuntimePackageKeys => ["groupId", "artifactId", "version"];

	private protected override IReadOnlyList<Dependency> Dependencies => pom?.Dependencies ?? [];

	/// <summary>The runtime package as a dependency, whose name is <c>groupId:artifactId</c>.</summary>
	private protected override Dependency? RuntimeDependency(IReadOnlyDictionary<string, string> package) =>
		new($"{package["groupId"]}:{package["artifactId"]}", package["version"]);

	/// <summary>A native type is in its unit's package, which its file declares.</summary>
	private protected override string? NativeProblem(string unit, string path, string text) =>
		text.Contains($"package {package}.{unit};", StringComparison.Ordinal) ? null : $"The native file {path} of the target java does not declare package {package}.{unit};, the package of its unit.";

	internal override Target Configure(TargetOptions options)
	{
		var configured = options.Text("package");
		var root = package;
		if (configured is not null && IsPackage(configured))
			root = configured;
		else if (configured is not null)
			options.Report(
				$"The package {configured} of the target java is not a root package: lower case words of letters, digits and _ joined by dots, none of them a word Java reserves, and not under java.");

		var coordinates = options.Package("version", "groupId", "artifactId");
		var dependencies = options.Dependencies(dependency => CheckDependency(dependency, "dependency", options));
		if (coordinates is not [var name, var version, var groupId, var artifactId])
			return new JavaTarget(root);
		var valid = options.Check(name.Length > 0 && !name.Any(char.IsControl), "The name of the target java is empty or holds a control character.");
		valid &= options.Check(MavenVersion().IsMatch(version), $"The version {version} of the target java is not a Maven version: letters, digits, ., -, _ and +, starting with a letter or a digit.");
		valid &= options.Check(MavenId().IsMatch(groupId), $"The groupId {groupId} of the target java is not a Maven id: letters, digits, ., - and _.");
		valid &= options.Check(MavenId().IsMatch(artifactId), $"The artifactId {artifactId} of the target java is not a Maven id: letters, digits, ., - and _.");
		return new JavaTarget(root, valid ? new Pom(name, version, groupId, artifactId, dependencies) : null);
	}

	private protected override bool CheckDependency(Dependency dependency, string what, TargetOptions options) =>
		options.Check(IsMavenName(dependency.Name), $"The {what} {dependency.Name} of the target java is not groupId:artifactId, each of letters, digits, ., - and _.")
		& options.Check(
			MavenRange().IsMatch(dependency.Version),
			$"The version {dependency.Version} of the {what} {dependency.Name} of the target java is not a Maven version or range: letters, digits, ., -, _, +, brackets and commas.");

	public override string? RuntimePackageProblem(string name, string version) =>
		!IsMavenName(name) ? $"The name {name} of the runtime package for java is not groupId:artifactId, each of letters, digits, ., - and _."
		: !MavenVersion().IsMatch(version) ? $"The version {version} of the runtime package for java is not a Maven version: letters, digits, ., -, _ and +, starting with a letter or a digit."
		: null;

	/// <summary>A file imports the class of a feature from the runtime's package under the root package, or from the runtime package's.</summary>
	internal override IEnumerable<(string Path, string Text)> Files(LoweredUnit unit, IReadOnlyDictionary<string, Feature> features) =>
		unit.Files().Select(file => ($"{Folder}/{unit.Unit}/{file.Identifier}.java", new JavaEmitter(package, Published is null ? $"{package}.{RuntimeFolderName}" : RuntimePackageName).Emit(file)));

	internal override string? ImportProblem(string import) => JavaImport().IsMatch(import)
		? null
		: $"The import {import} of a binding for java is the full name of a class, such as java.util.Locale.";

	internal override IEnumerable<(string Path, string Text)> Manifest(IReadOnlyList<LoweredUnit> units)
	{
		if (pom is null)
			yield break;
		yield return ("pom.xml", PomXml(Written, pom with { Dependencies = ManifestDependencies(pom.Dependencies) }));
	}

	/// <summary>The runtime package is a jar of the classes of the package swim.runtime.</summary>
	private protected override IEnumerable<(string Path, string Text)> RuntimeManifest(Dependency package, IReadOnlyList<string> features)
	{
		var (groupId, artifactId) = Coordinates(package.Name);
		yield return ("pom.xml", PomXml(RuntimeWritten, new Pom("InauguralSwim runtime", package.Version, groupId, artifactId, [])));
	}

	private static string PomXml(string written, Pom pom)
	{
		var dependencies = pom.Dependencies.Count == 0
			? ""
			: "  <dependencies>\n" + string.Concat(pom.Dependencies.Select(dependency => $"""
				    <dependency>
				      <groupId>{Coordinates(dependency.Name).GroupId}</groupId>
				      <artifactId>{Coordinates(dependency.Name).ArtifactId}</artifactId>
				      <version>{dependency.Version}</version>
				    </dependency>

				""")) + "  </dependencies>\n";
		return $"""
			<?xml version="1.0" encoding="UTF-8"?>
			{written}
			<project xmlns="http://maven.apache.org/POM/4.0.0" xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xsi:schemaLocation="http://maven.apache.org/POM/4.0.0 https://maven.apache.org/xsd/maven-4.0.0.xsd">
			  <modelVersion>4.0.0</modelVersion>
			  <groupId>{pom.GroupId}</groupId>
			  <artifactId>{pom.ArtifactId}</artifactId>
			  <version>{pom.Version}</version>
			  <packaging>jar</packaging>
			  <name>{SecurityElement.Escape(pom.Name)}</name>
			  <properties>
			    <project.build.sourceEncoding>UTF-8</project.build.sourceEncoding>
			    <maven.compiler.release>{Release}</maven.compiler.release>
			  </properties>
			{dependencies}  <build>
			    <plugins>
			      <plugin>
			        <groupId>org.apache.maven.plugins</groupId>
			        <artifactId>maven-compiler-plugin</artifactId>
			        <version>3.13.0</version>
			        <configuration>
			          <compilerArgs>
			            <arg>-Xlint:all</arg>
			            <arg>-Werror</arg>
			          </compilerArgs>
			        </configuration>
			      </plugin>
			    </plugins>
			  </build>
			</project>

			""";
	}

	/// <summary>The groupId and the artifactId of a Maven package's name, <c>groupId:artifactId</c>.</summary>
	private static (string GroupId, string ArtifactId) Coordinates(string name) => (name.Split(':')[0], name.Split(':')[1]);

	private static bool IsMavenName(string name) => name.Split(':') is [var group, var artifact] && MavenId().IsMatch(group) && MavenId().IsMatch(artifact);

	private static bool IsPackage(string name)
	{
		var parts = name.Split('.');
		return parts[0] != "java" && parts.All(part =>
			part.Length > 0 && part[0] is >= 'a' and <= 'z' && part.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '_') && !Keywords.Contains(part));
	}

	[GeneratedRegex("^[A-Za-z0-9_.-]+$")]
	private static partial Regex MavenId();

	[GeneratedRegex(@"^[A-Za-z_$][A-Za-z0-9_$]*(\.[A-Za-z_$][A-Za-z0-9_$]*)+$")]
	private static partial Regex JavaImport();

	[GeneratedRegex("^[A-Za-z0-9][A-Za-z0-9._+-]*$")]
	private static partial Regex MavenVersion();

	[GeneratedRegex(@"^([A-Za-z0-9][A-Za-z0-9._+-]*|[\[(][A-Za-z0-9._+,-]*[\])])$")]
	private static partial Regex MavenRange();

	/// <summary>The coordinates, the name and the dependencies of the Maven project a package is. A dependency's name is groupId:artifactId.</summary>
	internal sealed record Pom(string Name, string Version, string GroupId, string ArtifactId, IReadOnlyList<Dependency> Dependencies);
}
