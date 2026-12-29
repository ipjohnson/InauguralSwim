using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

/// <summary>
/// The front end's part for what the other members of a type mean for a method that takes a span of either kind: the names
/// that its bodies per kind may not take, and the overloads that Java would call in its place.
/// </summary>
internal sealed partial class Lowerer
{
	// The types of the sources joined by extending and implementing, for each type by the place of its declaration.
	private Dictionary<(string Path, int Start), List<INamedTypeSymbol>>? _families;

	// The names that the members of a family have in the output of any target, by the family.
	private readonly Dictionary<List<INamedTypeSymbol>, HashSet<string>> _familyNames = [];

	/// <summary>
	/// The types of the sources that share their members' names with a type, as <see cref="NameMethods"/> joins them: those
	/// it extends and implements, those that extend or implement it, and theirs in turn.
	/// </summary>
	private List<INamedTypeSymbol> FamilyOf(INamedTypeSymbol type) =>
		DeclarationKey(type) is { } key && (_families ??= FindFamilies()).TryGetValue(key, out var family) ? family : [type.OriginalDefinition];

	private Dictionary<(string Path, int Start), List<INamedTypeSymbol>> FindFamilies()
	{
		var families = new Dictionary<(string, int), List<INamedTypeSymbol>>();
		foreach (var tree in compilations.Trees.Where(tree => _unitOfPath.TryGetValue(tree.FilePath, out var unit) && !_featureUnits.ContainsKey(unit)))
		{
			var model = Model(tree);
			foreach (var node in tree.GetRoot().DescendantNodes().OfType<TypeDeclarationSyntax>())
			{
				if (model.GetDeclaredSymbol(node) is INamedTypeSymbol type && DeclarationKey(type) is { } key)
					families.TryAdd(key, [type]);
			}
		}

		foreach (var type in families.Values.Select(family => family[0]).ToList())
		{
			foreach (var related in type.Interfaces.Append(type.BaseType).OfType<INamedTypeSymbol>())
			{
				if (DeclarationKey(related) is not { } key || !families.TryGetValue(key, out var from) || families[DeclarationKey(type)!.Value] is var into && into == from)
					continue;
				into.AddRange(from);
				foreach (var moved in from)
					families[DeclarationKey(moved)!.Value] = into;
			}
		}

		return families;
	}

	/// <summary>
	/// The names in the output of the members of a type's family, in every target: of its methods, alone and as
	/// <see cref="NameMethods"/> names an overload, its fields, its properties with the field and the setter of each, its
	/// constructors as <see cref="NameConstructors"/> names them, the getters of <see cref="InterfaceTestsAsMarks"/>, and
	/// each name that TargetName gives.
	/// </summary>
	private HashSet<string> NamesOfFamily(INamedTypeSymbol type)
	{
		var family = FamilyOf(type);
		if (_familyNames.TryGetValue(family, out var names))
			return names;
		_familyNames[family] = names = new HashSet<string>(StringComparer.Ordinal);
		foreach (var one in family)
		{
			if (one.TypeKind == TypeKind.Interface)
				names.Add("is" + Joined(one));
			foreach (var member in one.GetMembers().Where(member => !member.IsImplicitlyDeclared && !Has(member, DotNetOnlyAttribute)))
			{
				if (OutputName(member) is { } name)
					names.Add(name);
				names.UnionWith(member.GetAttributes().Where(data => data.AttributeClass?.ToDisplayString() == TargetNameAttribute)
					.Select(data => data.ConstructorArguments is [{ Value: string given }] ? given : null).OfType<string>());
				switch (member)
				{
					case IPropertySymbol { IsIndexer: false } property:
						if (IsBacked(property))
							names.Add(BackingName(property));
						if (property.SetMethod is not null)
							names.Add("set" + property.Name);
						break;
					case IMethodSymbol { MethodKind: MethodKind.Ordinary } method:
						names.Add(OverloadName(method.Name, method));
						break;
					case IMethodSymbol { MethodKind: MethodKind.Constructor } constructor:
						names.Add(OverloadName("of", constructor));
						names.Add(OverloadName("of" + Joined(one), constructor));
						break;
				}
			}
		}

		return names;
	}

	private string OverloadName(string name, IMethodSymbol method) => Emitter.Camel(name + string.Concat(Signature(method)));

	/// <summary>
	/// The entry with the first number, none and then from 2, for which no body has a name that is taken: for a method, by a
	/// member of <see cref="NamesOfFamily"/>, and for a local function, by a local, a parameter or a local function of the
	/// member around it. The declaration of each body, the dispatch of the entry and the pass <see cref="SpanBodies"/> read
	/// the names from the entry.
	/// </summary>
	private SpanEntry WithFreeNames(SpanEntry entry, IMethodSymbol method, int places)
	{
		var isLocal = method.MethodKind == MethodKind.LocalFunction;
		var taken = isLocal ? [.. VariableNames(method), .. LocalFunctionNames(method)] : NamesOfFamily(method.ContainingType);
		while (KindSets(places).Select(entry.BodyName).Any(name => isLocal ? taken.Contains(name) : taken.Contains(Emitter.Camel(name)) || taken.Contains(OverloadName(name, method))))
			entry = entry with { Number = Math.Max(entry.Number + 1, 2) };
		return entry;
	}

	/// <summary>The names in the output of the local functions of the member around a local function.</summary>
	private IEnumerable<string> LocalFunctionNames(IMethodSymbol function)
	{
		var syntax = function.DeclaringSyntaxReferences[0].GetSyntax();
		var member = syntax.Ancestors().FirstOrDefault(node => node is MemberDeclarationSyntax or AccessorDeclarationSyntax) ?? syntax;
		var model = Model(syntax.SyntaxTree);
		return member.DescendantNodes().OfType<LocalFunctionStatementSyntax>().Select(other => model.GetDeclaredSymbol(other)).OfType<IMethodSymbol>().Select(LocalFunctionName);
	}

	/// <summary>
	/// Whether an overload of a method or a constructor could take its place in Java when a span parameter is an
	/// <c>Object</c>: one of the same number of parameters in the output, each of which may take what the method's takes,
	/// where one takes a string, an array of chars or an object in the place of a span. Java calls the overload of the
	/// narrowest types, so a call that passes a string would be the overload's, and two that take an <c>Object</c> would be
	/// one method.
	/// </summary>
	private bool HasRival(IMethodSymbol method)
	{
		var others = method.MethodKind switch
		{
			MethodKind.Constructor => method.ContainingType.InstanceConstructors,
			MethodKind.Ordinary => FamilyOf(method.ContainingType).SelectMany(type => type.GetMembers().OfType<IMethodSymbol>())
				.Where(other => other.MethodKind == MethodKind.Ordinary && Emitter.Camel(other.Name) == Emitter.Camel(method.Name)),
			_ => (IEnumerable<IMethodSymbol>)[],
		};
		var taken = TakenBy(method);
		return others.Where(other => !other.IsImplicitlyDeclared && DeclarationKey(other) != DeclarationKey(method) && !Has(other, DotNetOnlyAttribute))
			.Select(TakenBy).Any(other => other.Count == taken.Count
				&& taken.Zip(other).All(pair => pair.First == pair.Second || (IsReference(pair.First) && IsReference(pair.Second)))
				&& taken.Zip(other).Any(pair => (pair.First, pair.Second) is (Taken.Span, Taken.TextOrArray)));
	}

	private static bool IsReference(Taken taken) => taken is Taken.Span or Taken.TextOrArray or Taken.Reference;

	/// <summary>What a parameter of the output takes, as Java chooses an overload.</summary>
	private enum Taken
	{
		/// <summary>The array of a <c>ReadOnlySpan&lt;char&gt;</c>, which may be an <c>Object</c>.</summary>
		Span,

		/// <summary>A string, an array of chars or any object.</summary>
		TextOrArray,
		Reference,

		/// <summary>A number or an enum, which Java widens.</summary>
		Number,
		Char,
		Bool,
	}

	private static List<Taken> TakenBy(IMethodSymbol method)
	{
		var taken = new List<Taken>();
		foreach (var parameter in method.OriginalDefinition.Parameters)
		{
			var type = parameter.Type;
			if (IsSpan(type))
			{
				var byValue = parameter.RefKind == RefKind.None;
				taken.Add(!IsCharSpan(type) || !byValue ? Taken.Reference : IsReadOnlyCharSpan(type) ? Taken.Span : Taken.TextOrArray);
				taken.AddRange(Enumerable.Repeat(byValue ? Taken.Number : Taken.Reference, 2));
				continue;
			}

			taken.Add(parameter.RefKind != RefKind.None ? Taken.Reference : type switch
			{
				ITypeParameterSymbol or IArrayTypeSymbol { ElementType.SpecialType: SpecialType.System_Char } => Taken.TextOrArray,
				{ TypeKind: TypeKind.Enum } => Taken.Number,
				_ => type.SpecialType switch
				{
					SpecialType.System_String or SpecialType.System_Object => Taken.TextOrArray,
					SpecialType.System_Char => Taken.Char,
					SpecialType.System_Boolean => Taken.Bool,
					>= SpecialType.System_SByte and <= SpecialType.System_UInt64 or SpecialType.System_Single or SpecialType.System_Double => Taken.Number,
					_ => Taken.Reference,
				},
			});
		}

		return taken;
	}
}
