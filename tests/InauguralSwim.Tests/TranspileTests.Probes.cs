using System.Reflection;
using System.Text;
using InauguralSwim.Tests.Probe;

namespace InauguralSwim.Tests;

/// <summary>
/// The probes of the tests' units, found by name. A probe is a public static method of a type of the samples or the probe
/// unit, with no parameters, that returns <c>int</c> and whose name starts with <c>Probe</c>. Its name is its type's and
/// its own, such as <c>Placed.Probe</c>. The tests add the class <c>Probes</c> to the probe unit, which each target's main
/// loops over, and each line a main prints is a probe's name and its result.
/// </summary>
public sealed partial class TranspileTests
{
	/// <summary>The probe of HashCode.Combine, which .NET seeds at random, so the tests compute it with the feature hash_code_combine.</summary>
	private const string HashProbe = "TranspileProbe.ProbeValueKeyHashes";

	private const string ProbesPath = "Probes.g.cs";

	private static readonly string[] ProbeNamespaces = ["InauguralSwim.Tests.Samples", "InauguralSwim.Tests.Probe"];

	/// <summary>The probes by name, in the ordinal order of their names.</summary>
	private static readonly Lazy<IReadOnlyList<(string Name, MethodInfo Method)>> Probes = new(FindProbes);

	private static IReadOnlyList<(string Name, MethodInfo Method)> FindProbes() =>
	[
		.. typeof(TranspileProbe).Assembly.GetTypes()
			.Where(type => !type.IsNested && ProbeNamespaces.Contains(type.Namespace))
			.SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly))
			.Where(method => method.Name.StartsWith("Probe", StringComparison.Ordinal))
			.Select(method => (Name: $"{method.DeclaringType!.Name}.{method.Name}", Method: method))
			.OrderBy(probe => probe.Name, StringComparer.Ordinal),
	];

	/// <summary>
	/// Each method whose name starts with Probe takes nothing and returns an int, the probes' types have distinct names, and
	/// the probes of the samples' own files are among them.
	/// </summary>
	[VerifyTest]
	public void EachProbeIsFoundByItsName()
	{
		var probes = Probes.Value;

		foreach (var (name, method) in probes)
		{
			method.GetParameters().Should().BeEmpty(name);
			method.ReturnType.Should().Be(typeof(int), name);
			method.IsGenericMethodDefinition.Should().BeFalse(name);
		}

		probes.Select(probe => probe.Method.DeclaringType!).Distinct().GroupBy(type => type.Name).Where(group => group.Count() > 1).Select(group => group.Key).Should().BeEmpty();
		foreach (var name in new[] { "Placed.Probe", "SameNames.Probe", "GenericArrays.Probe", HashProbe })
			probes.Select(probe => probe.Name).Should().Contain(name);
	}

	/// <summary>
	/// The class Probes of the probe unit: its Count, and the Name and the result of the probe of each index, which call
	/// each probe through its type's name.
	/// </summary>
	private static SourceFile ProbesSource()
	{
		var probes = Probes.Value;
		var text = new StringBuilder();
		text.Append("using InauguralSwim.Tests.Samples;\n\nnamespace InauguralSwim.Tests.Probe;\n\ninternal static class Probes\n{\n");
		text.Append($"\tpublic const int Count = {probes.Count};\n\n");
		text.Append("\tpublic static string Name(int index) => index switch\n\t{\n");
		for (var i = 0; i < probes.Count; i++)
			text.Append($"\t\t{(i < probes.Count - 1 ? i.ToString(System.Globalization.CultureInfo.InvariantCulture) : "_")} => \"{probes[i].Name}\",\n");
		text.Append("\t};\n\n\tpublic static int Run(int index) => index switch\n\t{\n");
		for (var i = 0; i < probes.Count; i++)
			text.Append($"\t\t{(i < probes.Count - 1 ? i.ToString(System.Globalization.CultureInfo.InvariantCulture) : "_")} => {probes[i].Name}(),\n");
		text.Append("\t};\n}\n");
		return new SourceFile(Path.Combine(TestsFolder(), "Probe", ProbesPath), text.ToString());
	}

	/// <summary>The line of each probe that every target prints, which is .NET's.</summary>
	private static string[] Expected() =>
		[.. Probes.Value.Select(probe => $"{probe.Name} {(probe.Name == HashProbe ? FeatureHashes() : (int)probe.Method.Invoke(null, null)!)}")];
}
