using System.Text.RegularExpressions;

namespace InauguralSwim.Tests;

/// <summary>
/// Holds the names that no member or local takes in the output to what the runtime's files export, because a member of
/// one of those names hides the runtime's function in its class in Dart, and a local does in TypeScript too.
/// </summary>
public sealed partial class RuntimeFunctionsTests
{
	[VerifyTest]
	public void EachFunctionAndVariableTheRuntimeExportsIsReserved()
	{
		var exported = Exported(".ts", TypeScriptExport()).Concat(Exported(".dart", DartDeclaration())).ToHashSet(StringComparer.Ordinal);

		exported.Should().Contain("textOf");
		exported.Should().Contain("stack");
		exported.Should().Contain("hashSetAdd");
		exported.Except(Emitter.RuntimeFunctions).Order(StringComparer.Ordinal).Should().BeEmpty();
	}

	private static IEnumerable<string> Exported(string extension, Regex declaration)
	{
		var assembly = typeof(Target).Assembly;
		foreach (var name in assembly.GetManifestResourceNames().Where(name => name.StartsWith("runtime/", StringComparison.Ordinal) && name.EndsWith(extension, StringComparison.Ordinal)))
		{
			using var reader = new StreamReader(assembly.GetManifestResourceStream(name)!);
			foreach (Match match in declaration.Matches(reader.ReadToEnd()))
				yield return match.Groups["name"].Value;
		}
	}

	[GeneratedRegex(@"^export (?:function|const|let) (?<name>[a-z]\w*)", RegexOptions.Multiline)]
	private static partial Regex TypeScriptExport();

	// A declaration at the start of a line: its type or final, then its name, and ( or = after any type parameters.
	[GeneratedRegex(@"^(?!import |export |part |typedef |return )[A-Za-z(][^\n={]*?[ >](?<name>[a-z]\w*)(?:<[^\n(]*>)?(?:\(| = )", RegexOptions.Multiline)]
	private static partial Regex DartDeclaration();
}
