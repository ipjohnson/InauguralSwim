namespace InauguralSwim.Tests;

/// <summary>
/// Holds the files of one target with its runtime vendored and with it published to differ only as docs/runtime.md says:
/// in the specifiers of their imports, in the manifest, and in the runtime's files, which only the vendored has.
/// </summary>
internal static class RuntimeModes
{
	private static readonly string[] Manifests = ["package.json", "pubspec.yaml", "pom.xml"];

	/// <summary>
	/// The files differ only in the runtime. A file of the units has the same lines but its imports, and as many imports.
	/// The published manifest holds each line of the vendored one, in order, and names <paramref name="runtime"/>.
	/// </summary>
	public static void ShouldDifferOnlyInTheRuntime(IReadOnlyDictionary<string, string> vendored, IReadOnlyDictionary<string, string> published, string runtime)
	{
		var runtimeFiles = vendored.Keys.Where(path => path.Split('/').Contains("runtime")).ToList();
		runtimeFiles.Should().NotBeEmpty();
		published.Keys.Order(StringComparer.Ordinal).Should().Equal(vendored.Keys.Except(runtimeFiles).Order(StringComparer.Ordinal));
		var changed = 0;
		foreach (var (path, text) in published)
		{
			var before = vendored[path];
			if (text != before)
				changed++;
			if (Manifests.Contains(path))
			{
				text.Should().Contain(runtime, path);
				before.Should().NotContain(runtime, path);
				IsWithin(Lines(before), Lines(text)).Should().BeTrue($"{path} holds each line of the vendored manifest");
				continue;
			}

			Lines(text).Where(line => !IsImport(line)).Should().Equal(Lines(before).Where(line => !IsImport(line)), path);
			Lines(text).Count(IsImport).Should().Be(Lines(before).Count(IsImport), path);
		}

		(changed > 1).Should().BeTrue("the manifest and a file that imports the runtime differ");
	}

	/// <summary>The lines that are not blank. Dart writes the imports of packages apart from its own, with a blank line between.</summary>
	private static string[] Lines(string text) => [.. text.Split('\n').Where(line => line.Trim().Length > 0)];

	private static bool IsImport(string line) => line.StartsWith("import ", StringComparison.Ordinal);

	/// <summary>Whether each line of <paramref name="lines"/> is in <paramref name="within"/>, in the same order.</summary>
	private static bool IsWithin(string[] lines, string[] within)
	{
		var at = 0;
		foreach (var line in within)
		{
			if (at < lines.Length && lines[at] == line)
				at++;
		}

		return at == lines.Length;
	}
}
