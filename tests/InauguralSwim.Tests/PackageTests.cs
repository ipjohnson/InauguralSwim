using System.Diagnostics;

namespace InauguralSwim.Tests;

/// <summary>
/// Holds the NuGet packages: the tool InauguralSwim.Tool, installed from its package, writes the three packages of
/// samples/quickstart, and a project that references InauguralSwim.Build fails dotnet build at the line of a construct
/// outside the subset. The packages are packed once, from the repository, to .artifacts/package-tests. Each test works
/// on a copy of samples/quickstart under the temporary folder, which restores from those packages alone.
/// </summary>
public sealed class PackageTests
{
	private const string Wide = "namespace Quickstart;\n\npublic static class Wide\n{\n\tpublic static int One() => 1;\n\n\tpublic static long Twice(long value) => value * 2;\n}\n";

	private static readonly Lazy<Packages> Packed = new(Pack);

	/// <summary>The quickstart and the documents reference InauguralSwim.Build at the version the repository packs.</summary>
	[VerifyTest]
	[Row("samples/quickstart/Quickstart.csproj")]
	[Row("README.md")]
	[Row("docs/config.md")]
	public void TheVersionOfInauguralSwimBuildIsThePackedOne(string path)
	{
		File.ReadAllText(Path.Combine(Repository(), path))
			.Should().Contain($"<PackageReference Include=\"InauguralSwim.Build\" Version=\"{Packed.Value.Version}\" />");
	}

	/// <summary>
	/// The sample builds with InauguralSwim.Build, which finds it in the subset, and the installed tool writes its three
	/// packages. Its README shows the Luhn of each target as swim build writes it.
	/// </summary>
	[VerifyTest]
	public void TheInstalledToolWritesTheQuickstartsThreePackages()
	{
		using var folder = new Copy(Packed.Value);
		var tools = Path.Combine(folder.Path, "tools");

		var build = Run(folder.Path, "dotnet", ["build", folder.Project, .. folder.Restore]);
		var install = Run(folder.Path, "dotnet", "tool", "install", "InauguralSwim.Tool", "--version", Packed.Value.Version, "--tool-path", tools, "--configfile", folder.NuGetConfig);
		var swim = Run(folder.Path, Path.Combine(tools, "swim"), "build");

		build.Code.Should().Be(0, build.Output);
		install.Code.Should().Be(0, install.Output);
		swim.Code.Should().Be(0, swim.Output);

		var written = new[]
		{
			"out/ts/package.json", "out/ts/tsconfig.json", "out/ts/src/logic.ts", "out/ts/src/logic/Luhn.ts", "out/ts/src/logic/RunningStats.ts",
			"out/dart/pubspec.yaml", "out/dart/analysis_options.yaml", "out/dart/lib/logic.dart",
			"out/dart/lib/src/logic/luhn.dart", "out/dart/lib/src/logic/running_stats.dart",
			"out/java/pom.xml", "out/java/src/main/java/com/example/quickstart/logic/Luhn.java",
			"out/java/src/main/java/com/example/quickstart/logic/RunningStats.java",
		};
		foreach (var path in written)
			File.Exists(Path.Combine(folder.Path, path)).Should().BeTrue(path);

		// The quickstart's spans are parameters, which use no feature of the runtime.
		foreach (var path in new[] { "out/ts/src/runtime", "out/dart/lib/src/runtime", "out/java/src/main/java/com/example/quickstart/runtime" })
			Directory.Exists(Path.Combine(folder.Path, path)).Should().BeFalse(path);

		var readme = File.ReadAllText(Path.Combine(folder.Path, "README.md")).ReplaceLineEndings("\n");
		foreach (var path in new[] { "out/ts/src/logic/Luhn.ts", "out/dart/lib/src/logic/luhn.dart", "out/java/src/main/java/com/example/quickstart/logic/Luhn.java" })
			readme.Should().Contain(File.ReadAllText(Path.Combine(folder.Path, path)).ReplaceLineEndings("\n"), $"README.md shows {path} as swim build writes it.");
	}

	/// <summary>
	/// InauguralSwim.Build reports the construct as an error at its file and line, with no other error, and SwimCheck set
	/// to false turns the check off.
	/// </summary>
	[VerifyTest]
	public void DotnetBuildOfAConstructOutsideTheSubsetFailsAtItsFileAndLine()
	{
		using var folder = new Copy(Packed.Value);
		var wide = Path.Combine(folder.Path, "src", "Wide.cs");
		File.WriteAllText(wide, Wide);

		var failed = Run(folder.Path, "dotnet", ["build", folder.Project, .. folder.Restore]);
		var off = Run(folder.Path, "dotnet", ["build", folder.Project, "-p:SwimCheck=false", .. folder.Restore]);

		failed.Code.Should().NotBe(0, failed.Output);
		failed.Output.Should().Contain($"{wide}(7): error SWIMtype: The type long has no lowering.");
		failed.Output.Should().NotContain("MSB3073");
		failed.Output.Should().NotContain("swim check exited");
		off.Code.Should().Be(0, off.Output);
	}

	/// <summary>Packs the projects of src with a build of their own, and gives the folder of the packages and their version.</summary>
	private static Packages Pack()
	{
		var root = Path.Combine(Repository(), ".artifacts", "package-tests");
		var folder = Path.Combine(root, "packages");
		if (Directory.Exists(root))
			Directory.Delete(root, recursive: true);

		var (code, output) = Run(Repository(), "dotnet", "pack", "InauguralSwim.slnx", "-c", "Release", "-o", folder, "--artifacts-path", Path.Combine(root, "build"));
		code.Should().Be(0, output);
		foreach (var id in new[] { "InauguralSwim", "InauguralSwim.Annotations", "InauguralSwim.Tool", "InauguralSwim.Build" })
			Directory.GetFiles(folder, $"{id}.*.nupkg").Should().NotBeEmpty($"dotnet pack writes {id}.");

		var tool = Path.GetFileNameWithoutExtension(Directory.GetFiles(folder, "InauguralSwim.Tool.*.nupkg").Single());
		return new Packages(folder, tool["InauguralSwim.Tool.".Length..]);
	}

	/// <summary>
	/// Runs a command and gives its exit code with its output and error. The variables MSBuild sets for the test run are
	/// left out, so a dotnet the test starts finds its own SDK.
	/// </summary>
	private static (int Code, string Output) Run(string folder, string tool, params string[] arguments)
	{
		var start = new ProcessStartInfo(tool) { WorkingDirectory = folder, RedirectStandardOutput = true, RedirectStandardError = true };
		foreach (var argument in arguments)
			start.ArgumentList.Add(argument);
		foreach (var name in start.Environment.Keys.Where(name => name.StartsWith("MSBuild", StringComparison.OrdinalIgnoreCase)).ToList())
			start.Environment.Remove(name);

		using var process = Process.Start(start)!;
		var error = process.StandardError.ReadToEndAsync();
		var output = process.StandardOutput.ReadToEnd();
		process.WaitForExit();
		return (process.ExitCode, $"{tool} {string.Join(' ', arguments)}\n{output}\n{error.Result}");
	}

	private static string Quickstart() => Path.Combine(Repository(), "samples", "quickstart");

	private static string Repository()
	{
		for (var folder = AppContext.BaseDirectory; folder is not null; folder = Path.GetDirectoryName(folder))
		{
			if (File.Exists(Path.Combine(folder, "InauguralSwim.slnx")))
				return folder;
		}

		throw new InvalidOperationException("InauguralSwim.slnx not found above " + AppContext.BaseDirectory);
	}

	private sealed record Packages(string Folder, string Version);

	/// <summary>
	/// A copy of samples/quickstart, without its build output, under the temporary folder, with a nuget.config whose one
	/// source is the packed packages. Its restore has a packages folder of its own, so a package of the same version
	/// restored before is not used.
	/// </summary>
	private sealed class Copy : IDisposable
	{
		public Copy(Packages packages)
		{
			foreach (var file in Directory.EnumerateFiles(Quickstart(), "*", SearchOption.AllDirectories))
			{
				var relative = System.IO.Path.GetRelativePath(Quickstart(), file);
				if (relative.Split(System.IO.Path.DirectorySeparatorChar)[0] is "bin" or "obj" or "out")
					continue;
				var target = System.IO.Path.Combine(Path, relative);
				Directory.CreateDirectory(System.IO.Path.GetDirectoryName(target)!);
				File.Copy(file, target);
			}

			File.WriteAllText(NuGetConfig, $"""
				<?xml version="1.0" encoding="utf-8"?>
				<configuration>
				  <packageSources>
				    <clear />
				    <add key="packed" value="{packages.Folder}" />
				  </packageSources>
				</configuration>
				""");
		}

		public string Path { get; } = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "inauguralswim-tests", Guid.NewGuid().ToString("N"));

		public string Project => System.IO.Path.Combine(Path, "Quickstart.csproj");

		public string NuGetConfig => System.IO.Path.Combine(Path, "nuget.config");

		public string[] Restore => [$"-p:RestorePackagesPath={System.IO.Path.Combine(Path, "packages")}", $"-p:RestoreConfigFile={NuGetConfig}"];

		public void Dispose()
		{
			if (Directory.Exists(Path))
				Directory.Delete(Path, recursive: true);
		}
	}
}
