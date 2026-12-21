using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim.Tests;

/// <summary>Holds the compilations of a run, which give the front end the semantic model of each syntax tree.</summary>
public sealed class CompilationsTests
{
	/// <summary>
	/// Each question about a tree goes to one model, from the compilation that holds the tree. Roslyn analyzes the
	/// nullability of a member once for each model, so a new model for each question analyzes a large member again.
	/// </summary>
	[VerifyTest]
	public void EachTreeHasOneSemanticModel()
	{
		var tree = CSharpSyntaxTree.ParseText(
			"""
			internal static class Sample
			{
				public static int Sum(int[] values)
				{
					var total = 0;
					void Add(int value) => total += value;
					foreach (var value in values)
						Add(value);
					return total;
				}
			}
			""");
		var other = CSharpSyntaxTree.ParseText("internal static class Other\n{\n}\n");
		var references = new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) };
		var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary);
		var unit = CSharpCompilation.Create("Unit", [tree], references, options);
		var features = CSharpCompilation.Create("Features", [other], references, options);
		var compilations = new Compilations(features, new Dictionary<string, CSharpCompilation> { ["unit"] = unit }, references);

		var first = compilations.Model(tree);
		var name = tree.GetRoot().DescendantNodes().OfType<IdentifierNameSyntax>().First(identifier => identifier.Identifier.Text == "total");

		ReferenceEquals(compilations.Model(tree), first).Should().BeTrue();
		ReferenceEquals(compilations.Model(other), compilations.Model(tree)).Should().BeFalse();
		ReferenceEquals(compilations.Model(other), compilations.Model(other)).Should().BeTrue();
		first.Compilation.Should().BeSameAs(unit);
		compilations.Model(other).Compilation.Should().BeSameAs(features);
		(first.GetSymbolInfo(name).Symbol is ILocalSymbol { Name: "total" }).Should().BeTrue();
	}
}
