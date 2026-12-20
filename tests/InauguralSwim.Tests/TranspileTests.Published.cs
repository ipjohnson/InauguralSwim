using InauguralSwim.Cli;

namespace InauguralSwim.Tests;

/// <summary>
/// Holds the runtime published of docs/runtime.md with each target's own tools and no registry: swim runtime writes the
/// runtime package with the features of the tests' binding file, the tests' units depend on it by path, and their probe
/// gives .NET's results. The folders are under <c>published</c> beside the out folders of the tests' swim.json.
/// </summary>
public sealed partial class TranspileTests
{
	private const string RuntimeVersion = "1.0.0";

	/// <summary>The tests' units with each target's runtime vendored and published differ only in the imports, the manifests and the runtime's files.</summary>
	[VerifyTest]
	public void PublishingTheRuntimeChangesOnlyImportsManifestsAndRuntimeFiles()
	{
		var vendored = Subset();
		var published = Published(Target.All.Select(target => target.Name).ToArray());

		published.Problems.Should().BeEmpty($"{string.Join('\n', published.Problems)}");
		RuntimeModes.ShouldDifferOnlyInTheRuntime(vendored.Files["ts"], published.Files["ts"], "inauguralswim-runtime");
		RuntimeModes.ShouldDifferOnlyInTheRuntime(vendored.Files["dart"], published.Files["dart"], "inauguralswim_runtime");
		RuntimeModes.ShouldDifferOnlyInTheRuntime(vendored.Files["java"], published.Files["java"], "<artifactId>inauguralswim-runtime</artifactId>");
		published.Files["ts"]["src/samples/Framework.ts"].Should().Contain("import { roundDigits } from 'inauguralswim-runtime/round_digits';");
		published.Files["dart"]["lib/samples.dart"].Should().Contain("import 'package:inauguralswim_runtime/round_digits.dart';\nimport 'package:inauguralswim_runtime/rune.dart';\nimport 'package:inauguralswim_runtime/search_values.dart';\nimport 'package:inauguralswim_runtime/set_members.dart';\nimport 'package:inauguralswim_runtime/sorted_dictionary.dart';\nimport 'package:inauguralswim_runtime/sorted_set.dart';\nimport 'package:inauguralswim_runtime/span_index_of.dart';\n");
		published.Files["java"]["src/main/java/example/swim/samples/Framework.java"].Should().Contain("import swim.runtime.RoundDigits;");
		vendored.Warnings.Should().BeEmpty();
	}

	/// <summary>The package builds with npm and tsc against the runtime package as a file: dependency, and gives .NET's results.</summary>
	[VerifyTest]
	[ScheduleGroup("tools", MaxParallel = 1)]
	public void TypeScriptGivesDotNetsResultsWithThePublishedRuntime()
	{
		NeedTool(Runs("npm", "--version") && Runs("node", "--version"), "This needs node and npm on the path.");
		var (library, runtime) = PublishedFolders("ts");
		SwimRuntime("ts", runtime);
		Run(runtime, "npm", "install", "--no-audit", "--no-fund");
		Run(runtime, "npx", "tsc");
		WritePublished("ts", library, $"file:{Path.GetRelativePath(library, runtime).Replace('\\', '/')}");

		Run(library, "npm", "install", "--no-audit", "--no-fund");
		Run(library, "npx", "tsc");
		var lines = Run(library, "node", "--input-type=module", "-e", TypeScriptPackageMain);

		lines.Should().Equal(Expected());
		Directory.Exists(Path.Combine(library, "src", "runtime")).Should().BeFalse();
	}

	/// <summary>The package resolves the runtime package by a path that pubspec_overrides.yaml gives, passes the analyzer, and gives .NET's results.</summary>
	[VerifyTest]
	[ScheduleGroup("tools", MaxParallel = 1)]
	public void DartGivesDotNetsResultsWithThePublishedRuntime()
	{
		NeedTool(Runs("dart", "--version"), "This needs the Dart SDK on the path.");
		var (library, runtime) = PublishedFolders("dart");
		SwimRuntime("dart", runtime);
		Run(runtime, "dart", "pub", "get");
		Run(runtime, "dart", "analyze", "--fatal-infos");
		WritePublished("dart", library, "^" + RuntimeVersion);
		File.WriteAllText(
			Path.Combine(library, "pubspec_overrides.yaml"),
			$"dependency_overrides:\n  inauguralswim_runtime:\n    path: {Path.GetRelativePath(library, runtime).Replace('\\', '/')}\n");
		Directory.CreateDirectory(Path.Combine(library, "bin"));
		File.WriteAllText(Path.Combine(library, "bin", "main.dart"), DartMain);

		Run(library, "dart", "pub", "get");
		Run(library, "dart", "analyze", "--fatal-infos", "lib");
		var lines = Run(library, "dart", "run", Path.Combine("bin", "main.dart"));

		lines.Should().Equal(Expected());
		Directory.Exists(Path.Combine(library, "lib", "src", "runtime")).Should().BeFalse();
	}

	/// <summary>
	/// Maven installs the runtime package in a local repository of the test's own, builds the package against it, and the
	/// classes with the runtime's jar give .NET's results.
	/// </summary>
	[VerifyTest]
	[ScheduleGroup("tools", MaxParallel = 1)]
	public void JavaGivesDotNetsResultsWithThePublishedRuntime()
	{
		var java = JavaTool("java");
		NeedTool(Runs("mvn", "--version") && Runs(java, "-version"), "This needs Maven on the path and a JDK on the path or in JAVA_HOME.");
		var (library, runtime) = PublishedFolders("java");
		var repository = Path.Combine(Path.GetDirectoryName(library)!, "maven-repository");
		var installed = Path.Combine(repository, "inauguralswim", "inauguralswim-runtime");
		if (Directory.Exists(installed))
			Directory.Delete(installed, recursive: true);
		SwimRuntime("java", runtime);
		Run(runtime, "mvn", "-q", $"-Dmaven.repo.local={repository}", "install");
		WritePublished("java", library, RuntimeVersion);
		var main = Path.Combine(library, "src", "main", "java", "example", "swim", "Main.java");
		File.WriteAllText(main, JavaMain);

		Run(library, "mvn", "-q", $"-Dmaven.repo.local={repository}", "package");
		var jar = Path.Combine(installed, RuntimeVersion, $"inauguralswim-runtime-{RuntimeVersion}.jar");
		var lines = Run(library, java, "-cp", string.Join(Path.PathSeparator, Path.Combine(library, "target", "classes"), jar), "example.swim.Main");

		lines.Should().Equal([.. Expected(), "java.util.Random true"]);
		Directory.Exists(Path.Combine(library, "src", "main", "java", "example", "swim", "runtime")).Should().BeFalse();
	}

	/// <summary>The tests' units with the runtime of each of the targets published as the runtime package of its default name.</summary>
	private static TranspileResult Published(string[] targets, string version = RuntimeVersion)
	{
		var config = SwimJson();
		return Transpiler.Run(
			Units(),
			[.. config.Targets.Where(configured => targets.Contains(configured.Target.Name)).Select(configured => configured.Target.WithRuntime(new Dependency(configured.Target.DefaultRuntimeName, version)))],
			config.ReadBindings(),
			config.References);
	}

	/// <summary>The folders of a target's package and of its runtime package, which are emptied.</summary>
	private static (string Library, string Runtime) PublishedFolders(string target)
	{
		var folder = Path.Combine(Path.GetDirectoryName(SwimJson().Targets.Single(configured => configured.Target.Name == target).Out)!, "published");
		var library = Path.Combine(folder, target);
		var runtime = Path.Combine(folder, target + "-runtime");
		foreach (var emptied in new[] { library, runtime })
		{
			if (Directory.Exists(emptied))
				Directory.Delete(emptied, recursive: true);
		}

		return (library, runtime);
	}

	/// <summary>Writes the target's runtime package with swim runtime, with the features of the tests' binding file.</summary>
	private static void SwimRuntime(string target, string folder)
	{
		var output = new StringWriter();
		var error = new StringWriter();
		var config = Path.Combine(TestsFolder(), Config.FileName);

		var code = Command.Run(["runtime", "--target", target, "--out", folder, "--version", RuntimeVersion, "--config", config], output, error);

		code.Should().Be(0, error.ToString());
	}

	/// <summary>Writes the target's package of the tests' units with its runtime published, at the version its manifest gives.</summary>
	private static void WritePublished(string target, string folder, string version)
	{
		var result = Published([target], version);
		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		Transpiler.Write(result.Files[target], folder);
	}
}
