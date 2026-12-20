using System.Diagnostics;
using System.IO.Compression;
using System.Reflection;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Text.RegularExpressions;

namespace InauguralSwim.Tests;

/// <summary>
/// Holds the NuGet packages: InauguralSwim.Build writes the three packages of samples/quickstart with dotnet build
/// -t:SwimBuild and fails dotnet build at the line of a construct outside the subset, the tool InauguralSwim.Tool writes
/// the same packages, InauguralSwim.Portable is the source of JsMath, and the quickstart's own package carries no
/// InauguralSwim dependency, no InauguralSwim attribute and no public type of InauguralSwim.
/// The packages are packed once, from the repository, to .artifacts/package-tests. Each test works on a copy of
/// samples/quickstart under the temporary folder, which restores from those packages alone.
/// </summary>
[ScheduleGroup("tools", MaxParallel = 1)]
public sealed class PackageTests
{
	private const string Wide = "namespace Quickstart;\n\npublic static class Wide\n{\n\tpublic static int One() => 1;\n\n\tpublic static float Twice(float value) => value * 2;\n}\n";

	private static readonly Lazy<Packages> Packed = new(Pack);

	/// <summary>The quickstart and the documents reference the packages at the version the repository packs, as private assets.</summary>
	[VerifyTest]
	[Row("samples/quickstart/Quickstart.csproj", "InauguralSwim.Build")]
	[Row("samples/quickstart/Quickstart.csproj", "InauguralSwim.Annotations")]
	[Row("samples/quickstart/Quickstart.csproj", "InauguralSwim.Portable")]
	[Row("README.md", "InauguralSwim.Build")]
	[Row("README.md", "InauguralSwim.Annotations")]
	[Row("docs/config.md", "InauguralSwim.Build")]
	[Row("docs/escape-hatches.md", "InauguralSwim.Annotations")]
	[Row("docs/runtime.md", "InauguralSwim.Portable")]
	public void TheVersionOfEachPackageIsThePackedOne(string path, string id)
	{
		File.ReadAllText(Path.Combine(Repository(), path))
			.Should().Contain($"<PackageReference Include=\"{id}\" Version=\"{Packed.Value.Version}\" PrivateAssets=\"all\" />");
	}

	/// <summary>
	/// dotnet build -t:SwimBuild writes the three packages of the quickstart, and of a copy that references InauguralSwim.Build
	/// alone, with no tool installed. The quickstart's call of JsMath writes the feature js_math in each target's runtime,
	/// and the copy without it writes no runtime. The quickstart's README shows the Luhn of each target as swim build writes it.
	/// </summary>
	[VerifyTest]
	[Row(false)]
	[Row(true)]
	public void SwimBuildWritesTheQuickstartsThreePackages(bool buildOnly)
	{
		using var folder = new Copy(Packed.Value, buildOnly);

		var build = Run(folder.Path, "dotnet", ["build", folder.Project, "-t:SwimBuild", .. folder.Restore]);

		build.Code.Should().Be(0, build.Output);
		var written = Written(folder.Path);
		foreach (var path in Expected.Concat(buildOnly ? [] : WithJsMath))
			written.Should().ContainKey(path);

		// The quickstart's spans are parameters, which use no feature of the runtime. Its bearing calls JsMath.
		written.Keys.Where(path => path.Contains("/runtime/", StringComparison.Ordinal)).Order(StringComparer.Ordinal).Should().Equal(buildOnly ? [] : JsMathRuntime);

		var readme = File.ReadAllText(Path.Combine(folder.Path, "README.md")).ReplaceLineEndings("\n");
		foreach (var path in new[] { "out/ts/src/logic/Luhn.ts", "out/dart/lib/src/logic/luhn.dart", "out/java/src/main/java/com/example/quickstart/logic/Luhn.java" })
			readme.Should().Contain(written[path].ReplaceLineEndings("\n"), $"README.md shows {path} as swim build writes it.");
	}

	/// <summary>The tool InauguralSwim.Tool, installed from its package, writes what dotnet build -t:SwimBuild writes.</summary>
	[VerifyTest]
	public void TheInstalledToolWritesWhatSwimBuildWrites()
	{
		using var folder = new Copy(Packed.Value);
		var tools = Path.Combine(folder.Path, "tools");

		var build = Run(folder.Path, "dotnet", ["build", folder.Project, "-t:SwimBuild", .. folder.Restore]);
		var fromBuild = Written(folder.Path);
		Directory.Delete(Path.Combine(folder.Path, "out"), recursive: true);
		var install = Run(folder.Path, "dotnet", "tool", "install", "InauguralSwim.Tool", "--version", Packed.Value.Version, "--tool-path", tools, "--configfile", folder.NuGetConfig);
		var swim = Run(folder.Path, Path.Combine(tools, "swim"), "build");

		build.Code.Should().Be(0, build.Output);
		install.Code.Should().Be(0, install.Output);
		swim.Code.Should().Be(0, swim.Output);
		Expected.Concat(WithJsMath).Where(path => !fromBuild.ContainsKey(path)).Should().BeEmpty();
		Written(folder.Path).Should().Equal(fromBuild);
	}

	/// <summary>
	/// A project that references InauguralSwim.Build alone fails dotnet build with the construct as an error at its file
	/// and line, with no other error, and SwimCheck set to false turns the check off. dotnet build -t:SwimBuild fails at
	/// the same line and writes nothing, and fails without swim.json.
	/// </summary>
	[VerifyTest]
	public void DotnetBuildOfAConstructOutsideTheSubsetFailsAtItsFileAndLine()
	{
		using var folder = new Copy(Packed.Value, buildOnly: true);
		var wide = Path.Combine(folder.Path, "src", "Wide.cs");
		File.WriteAllText(wide, Wide);

		var failed = Run(folder.Path, "dotnet", ["build", folder.Project, .. folder.Restore]);
		var off = Run(folder.Path, "dotnet", ["build", folder.Project, "-p:SwimCheck=false", .. folder.Restore]);
		var swimBuild = Run(folder.Path, "dotnet", ["build", folder.Project, "-t:SwimBuild", .. folder.Restore]);
		File.Delete(Path.Combine(folder.Path, "swim.json"));
		var noConfig = Run(folder.Path, "dotnet", ["build", folder.Project, "-t:SwimBuild", .. folder.Restore]);

		failed.Code.Should().NotBe(0, failed.Output);
		failed.Output.Should().Contain($"{wide}(7): error SWIMtype: The type float has no lowering.");
		failed.Output.Should().NotContain("MSB3073");
		failed.Output.Should().NotContain("swim check exited");
		off.Code.Should().Be(0, off.Output);
		swimBuild.Code.Should().NotBe(0, swimBuild.Output);
		swimBuild.Output.Should().Contain($"{wide}(7): error SWIMtype: The type float has no lowering.");
		swimBuild.Output.Should().NotContain("swim build exited");
		Directory.Exists(Path.Combine(folder.Path, "out")).Should().BeFalse();
		noConfig.Code.Should().NotBe(0, noConfig.Output);
		noConfig.Output.Should().Contain("SwimBuild writes the targets of swim.json, and the project's folder holds no swim.json.");
	}

	/// <summary>
	/// The quickstart's own package lists no InauguralSwim package, and its assembly references no assembly of InauguralSwim
	/// and carries no attribute of InauguralSwim on any type or member, though its sources use DotNetOnly and JsMath. The
	/// attributes and JsMath are internal classes of the assembly.
	/// </summary>
	[VerifyTest]
	public void ThePackedQuickstartCarriesNothingOfInauguralSwim()
	{
		using var folder = new Copy(Packed.Value);
		var output = Path.Combine(folder.Path, "nupkg");

		var pack = Run(folder.Path, "dotnet", ["pack", folder.Project, "-c", "Release", "-o", output, .. folder.Restore]);

		pack.Code.Should().Be(0, pack.Output);
		File.ReadAllText(Path.Combine(folder.Path, "src", "RunningStats.DotNet.cs")).Should().Contain("[DotNetOnly]");
		using var package = ZipFile.OpenRead(Directory.GetFiles(output, "Quickstart.*.nupkg").Single());
		using (var nuspec = new StreamReader(package.GetEntry("Quickstart.nuspec")!.Open()))
			nuspec.ReadToEnd().Should().NotContain("InauguralSwim");

		using var assembly = new MemoryStream();
		using (var entry = package.GetEntry("lib/net10.0/Quickstart.dll")!.Open())
			entry.CopyTo(assembly);
		assembly.Position = 0;
		using var pe = new PEReader(assembly);
		var reader = pe.GetMetadataReader();
		var attributes = reader.CustomAttributes.Select(handle => AttributeType(reader, reader.GetCustomAttribute(handle))).ToList();
		attributes.Should().NotBeEmpty();
		attributes.Where(name => name.StartsWith("InauguralSwim.", StringComparison.Ordinal)).Should().BeEmpty();
		var declared = reader.TypeDefinitions.Select(reader.GetTypeDefinition).Where(type => reader.GetString(type.Namespace) == "InauguralSwim").ToList();
		declared.Select(type => reader.GetString(type.Name)).Should().Contain("DotNetOnlyAttribute");
		declared.Select(type => reader.GetString(type.Name)).Should().Contain("JsMath");
		reader.AssemblyReferences.Select(handle => reader.GetString(reader.GetAssemblyReference(handle).Name)).Where(name => name.StartsWith("InauguralSwim", StringComparison.Ordinal)).Should().BeEmpty();
		declared.Where(type => (type.Attributes & TypeAttributes.VisibilityMask) != TypeAttributes.NotPublic).Should().BeEmpty();
	}

	/// <summary>
	/// A pack fails when a reference of InauguralSwim.Build, InauguralSwim.Annotations or InauguralSwim.Portable would make
	/// the package depend on it.
	/// </summary>
	[VerifyTest]
	[Row("InauguralSwim.Build")]
	[Row("InauguralSwim.Annotations")]
	[Row("InauguralSwim.Portable")]
	public void APackThatWouldDependOnAnInauguralSwimPackageFails(string id)
	{
		using var folder = new Copy(Packed.Value);
		var reference = $"<PackageReference Include=\"{id}\" Version=\"{Packed.Value.Version}\" PrivateAssets=\"all\" />";
		var project = File.ReadAllText(folder.Project);
		project.Should().Contain(reference);
		File.WriteAllText(folder.Project, project.Replace(reference, $"<PackageReference Include=\"{id}\" Version=\"{Packed.Value.Version}\" />", StringComparison.Ordinal));

		var pack = Run(folder.Path, "dotnet", ["pack", folder.Project, "-o", Path.Combine(folder.Path, "nupkg"), .. folder.Restore]);

		pack.Code.Should().NotBe(0, pack.Output);
		pack.Output.Should().Contain($"The PackageReference of {id} has no PrivateAssets=\"all\", so this package would depend on it.");
	}

	/// <summary>
	/// The package InauguralSwim.Portable holds the files of the feature js_math as they are in src/InauguralSwim/Runtime/csharp,
	/// as content files that compile into the project, and no assembly, and it is a development dependency.
	/// </summary>
	[VerifyTest]
	public void ThePortablePackageIsTheSourceOfJsMath()
	{
		var path = Directory.GetFiles(Packed.Value.Folder, $"InauguralSwim.Portable.{Packed.Value.Version}.nupkg").Single();
		using var package = ZipFile.OpenRead(path);
		var sources = Feature.BuiltIn[Feature.JsMath].Sources;

		package.Entries.Where(entry => entry.FullName.StartsWith("contentFiles/", StringComparison.Ordinal)).Select(entry => entry.FullName).Order(StringComparer.Ordinal)
			.Should().Equal(sources.Select(source => "contentFiles/cs/any/InauguralSwim/" + Path.GetFileName(source.Path)).Order(StringComparer.Ordinal));
		foreach (var source in sources)
		{
			using var reader = new StreamReader(package.GetEntry("contentFiles/cs/any/InauguralSwim/" + Path.GetFileName(source.Path))!.Open());
			reader.ReadToEnd().ReplaceLineEndings("\n").Should().Be(source.Text.ReplaceLineEndings("\n"), source.Path);
		}

		package.Entries.Where(entry => entry.FullName.StartsWith("lib/", StringComparison.Ordinal)).Should().BeEmpty();
		using var nuspec = new StreamReader(package.GetEntry("InauguralSwim.Portable.nuspec")!.Open());
		var text = nuspec.ReadToEnd();
		text.Should().Contain("<developmentDependency>true</developmentDependency>");
		text.Should().Contain("<files include=\"cs/any/InauguralSwim/JsMath.cs\" buildAction=\"Compile\" />");
		text.Should().NotContain("<dependencies>");
	}

	/// <summary>The files every target of the quickstart writes, by their path under its folder.</summary>
	private static readonly string[] Expected =
	[
		"out/ts/package.json", "out/ts/tsconfig.json", "out/ts/src/logic.ts", "out/ts/src/logic/Luhn.ts", "out/ts/src/logic/RunningStats.ts",
		"out/dart/pubspec.yaml", "out/dart/analysis_options.yaml", "out/dart/lib/logic.dart",
		"out/dart/lib/src/logic/luhn.dart", "out/dart/lib/src/logic/running_stats.dart",
		"out/java/pom.xml", "out/java/src/main/java/com/example/quickstart/logic/Luhn.java",
		"out/java/src/main/java/com/example/quickstart/logic/RunningStats.java",
	];

	/// <summary>The files of the quickstart's bearing, which a copy that references InauguralSwim.Build alone does not write.</summary>
	private static readonly string[] WithJsMath =
	[
		"out/ts/src/logic/Bearing.ts", "out/dart/lib/src/logic/bearing.dart", "out/java/src/main/java/com/example/quickstart/logic/Bearing.java",
	];

	/// <summary>
	/// The files of the runtime that the quickstart's call of JsMath writes, in order: the feature js_math and the features it
	/// uses where the target's own API does not give them.
	/// </summary>
	private static readonly string[] JsMathRuntime =
	[
		"out/dart/lib/src/runtime/bit_converter.dart", "out/dart/lib/src/runtime/js_math.dart", "out/dart/lib/src/runtime/math_fused_multiply_add.dart",
		"out/dart/lib/src/runtime/math_round.dart", "out/dart/lib/src/runtime/math_scale_b.dart", "out/dart/lib/src/runtime/stack_arena.dart",
		"out/java/src/main/java/com/example/quickstart/runtime/JsMath.java",
		"out/ts/src/runtime/bit_converter.ts", "out/ts/src/runtime/exceptions.ts", "out/ts/src/runtime/js_math.ts", "out/ts/src/runtime/math_fused_multiply_add.ts",
		"out/ts/src/runtime/math_round.ts", "out/ts/src/runtime/math_scale_b.ts", "out/ts/src/runtime/stack_arena.ts",
	];

	/// <summary>Each file under the folder out, by its path under <paramref name="folder"/> with /, and its text.</summary>
	private static Dictionary<string, string> Written(string folder) =>
		Directory.EnumerateFiles(Path.Combine(folder, "out"), "*", SearchOption.AllDirectories)
			.ToDictionary(path => Path.GetRelativePath(folder, path).Replace(Path.DirectorySeparatorChar, '/'), File.ReadAllText, StringComparer.Ordinal);

	/// <summary>The full name of the type of an attribute, which its constructor declares.</summary>
	private static string AttributeType(MetadataReader reader, CustomAttribute attribute)
	{
		var type = attribute.Constructor.Kind == HandleKind.MethodDefinition
			? (EntityHandle)reader.GetMethodDefinition((MethodDefinitionHandle)attribute.Constructor).GetDeclaringType()
			: reader.GetMemberReference((MemberReferenceHandle)attribute.Constructor).Parent;
		return type.Kind switch
		{
			HandleKind.TypeDefinition => Name(reader.GetTypeDefinition((TypeDefinitionHandle)type).Namespace, reader.GetTypeDefinition((TypeDefinitionHandle)type).Name),
			HandleKind.TypeReference => Name(reader.GetTypeReference((TypeReferenceHandle)type).Namespace, reader.GetTypeReference((TypeReferenceHandle)type).Name),
			_ => type.Kind.ToString(),
		};

		string Name(StringHandle space, StringHandle name) => reader.GetString(space) + "." + reader.GetString(name);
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
		foreach (var id in new[] { "InauguralSwim", "InauguralSwim.Annotations", "InauguralSwim.Portable", "InauguralSwim.Tool", "InauguralSwim.Build" })
			Directory.GetFiles(folder, $"{id}.*.nupkg").Should().NotBeEmpty($"dotnet pack writes {id}.");

		var tool = Path.GetFileNameWithoutExtension(Directory.GetFiles(folder, "InauguralSwim.Tool.*.nupkg").Single());
		return new Packages(folder, tool["InauguralSwim.Tool.".Length..]);
	}

	/// <summary>
	/// Runs a command and gives its exit code with its output and error. The variables MSBuild sets for the test run are
	/// left out, so a dotnet the test starts finds its own SDK. A dotnet build or pack runs at most two MSBuild nodes and
	/// keeps none after it ends, because by default it starts a node for each core.
	/// </summary>
	private static (int Code, string Output) Run(string folder, string tool, params string[] arguments)
	{
		var start = new ProcessStartInfo(tool) { WorkingDirectory = folder, RedirectStandardOutput = true, RedirectStandardError = true };
		foreach (var argument in arguments)
			start.ArgumentList.Add(argument);
		if (tool == "dotnet" && arguments is ["build" or "pack", ..])
		{
			start.ArgumentList.Add("-m:2");
			start.ArgumentList.Add("-nodeReuse:false");
		}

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
		/// <summary>
		/// A copy of the quickstart. With <paramref name="buildOnly"/>, it references InauguralSwim.Build alone, and the files
		/// that use the attributes and JsMath are left out.
		/// </summary>
		public Copy(Packages packages, bool buildOnly = false)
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

			if (buildOnly)
			{
				File.Delete(System.IO.Path.Combine(Path, "src", "RunningStats.DotNet.cs"));
				File.Delete(System.IO.Path.Combine(Path, "src", "Bearing.cs"));
				File.WriteAllText(Project, Regex.Replace(File.ReadAllText(Project), @"\s*<!--[^>]*-->\s*<PackageReference Include=""InauguralSwim\.(Annotations|Portable)""[^>]*/>", ""));
				File.ReadAllText(Project).Should().NotContain("InauguralSwim.Annotations");
				File.ReadAllText(Project).Should().NotContain("InauguralSwim.Portable");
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

		/// <summary>The restore's packages folder, beside the copy, because the project compiles every C# file under its folder.</summary>
		public string Packages => Path + "-packages";

		public string[] Restore => [$"-p:RestorePackagesPath={Packages}", $"-p:RestoreConfigFile={NuGetConfig}"];

		public void Dispose()
		{
			if (Directory.Exists(Path))
				Directory.Delete(Path, recursive: true);
			if (Directory.Exists(Packages))
				Directory.Delete(Packages, recursive: true);
		}
	}
}
