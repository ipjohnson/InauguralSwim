using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace InauguralSwim;

/// <summary>
/// The compilations of a run, as .NET compiles each project as an assembly of its own: one of each unit, which references
/// the compilations of the units it uses, directly or through another, and one of the features of C#, which every unit
/// references. <see cref="Top"/> references them all and declares nothing, so an id of a binding file finds a member of
/// any of them.
/// </summary>
internal sealed class Compilations
{
	private readonly Dictionary<string, CSharpCompilation> _units;
	private readonly Dictionary<SyntaxTree, CSharpCompilation> _ofTree = [];
	private readonly Dictionary<SyntaxTree, SemanticModel> _models = [];

	public Compilations(CSharpCompilation features, IReadOnlyDictionary<string, CSharpCompilation> units, IReadOnlyList<MetadataReference> references)
	{
		Features = features;
		_units = new Dictionary<string, CSharpCompilation>(units, StringComparer.Ordinal);
		Top = CSharpCompilation.Create(
			"InauguralSwim.Top", [], [.. references, features.ToMetadataReference(), .. units.Values.Select(unit => unit.ToMetadataReference())], features.Options);
		foreach (var compilation in units.Values.Prepend(features))
		{
			foreach (var tree in compilation.SyntaxTrees)
				_ofTree[tree] = compilation;
		}
	}

	/// <summary>The compilation of the sources of the features of C#.</summary>
	public CSharpCompilation Features { get; }

	/// <summary>The compilation that references every other and declares nothing.</summary>
	public CSharpCompilation Top { get; }

	/// <summary>The compilation of a unit, or of the features for the unit of a feature of C#.</summary>
	public CSharpCompilation Of(string unit) => _units.GetValueOrDefault(unit, Features);

	/// <summary>Every syntax tree of the compilations, each once.</summary>
	public IEnumerable<SyntaxTree> Trees => _ofTree.Keys;

	/// <summary>
	/// The semantic model of a tree, from the compilation that holds it, made once. Roslyn analyzes the nullability of a
	/// member once for each model, so a new model for each question analyzes a large member again each time.
	/// </summary>
	public SemanticModel Model(SyntaxTree tree)
	{
		if (!_models.TryGetValue(tree, out var model))
		{
			model = _ofTree[tree].GetSemanticModel(tree);
			_models[tree] = model;
		}

		return model;
	}
}
