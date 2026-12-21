using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

/// <summary>
/// The escape hatches of docs/escape-hatches.md, which the front end finds by the full names of the attributes of
/// InauguralSwim.Annotations, in the namespace InauguralSwim: a native type, a type or a member for .NET only, and a name in the output.
/// </summary>
internal sealed partial class Lowerer
{
	private const string NativeAttribute = "InauguralSwim.NativeAttribute";
	private const string DotNetOnlyAttribute = "InauguralSwim.DotNetOnlyAttribute";
	private const string TargetNameAttribute = "InauguralSwim.TargetNameAttribute";

	private static bool Has(ISymbol symbol, string attribute) => symbol.GetAttributes().Any(data => data.AttributeClass?.ToDisplayString() == attribute);

	private static bool IsNative(ISymbol symbol) => symbol is INamedTypeSymbol && Has(symbol, NativeAttribute);

	/// <summary>
	/// The type or member marked DotNetOnly that <paramref name="symbol"/> is, or is a member of, or null. A getter is its
	/// property's.
	/// </summary>
	private static ISymbol? DotNetOnly(ISymbol? symbol)
	{
		if (symbol is ILocalSymbol or IParameterSymbol or IRangeVariableSymbol or ILabelSymbol or INamespaceSymbol)
			return null;
		for (var at = symbol?.OriginalDefinition; at is not null; at = at.ContainingType)
		{
			if (at is IMethodSymbol { AssociatedSymbol: { } property } && Has(property, DotNetOnlyAttribute))
				return property;
			if (Has(at, DotNetOnlyAttribute))
				return at;
		}

		return null;
	}

	/// <summary>Whether a member of a type is marked DotNetOnly, which every variable of a field declaration is when one is.</summary>
	private bool IsDotNetOnly(MemberDeclarationSyntax member) => member switch
	{
		BaseFieldDeclarationSyntax field => field.Declaration.Variables.Any(variable => _model.GetDeclaredSymbol(variable) is { } symbol && Has(symbol, DotNetOnlyAttribute)),
		_ => _model.GetDeclaredSymbol(member) is { } symbol && Has(symbol, DotNetOnlyAttribute),
	};

	/// <summary>Whether the front end leaves a type's syntax alone: a native type, or a type for .NET only.</summary>
	private bool IsEscaped(SyntaxNode node) =>
		node is BaseTypeDeclarationSyntax or DelegateDeclarationSyntax && _model.GetDeclaredSymbol(node) is { } symbol && (Has(symbol, DotNetOnlyAttribute) || IsNative(symbol));

	/// <summary>
	/// Refuses each name in a member that the targets write which binds to a type or a member for .NET only. A name of a
	/// member of such a type is refused as the type, so a line that names both holds one refusal.
	/// </summary>
	private void RefuseDotNetOnly(SyntaxNode member)
	{
		foreach (var node in member.DescendantNodesAndSelf().Where(node => node is SimpleNameSyntax or BaseObjectCreationExpressionSyntax))
		{
			if (DotNetOnly(_model.GetSymbolInfo(node).Symbol) is { } marked)
			{
				var name = marked is IMethodSymbol { MethodKind: MethodKind.Constructor } ? $"This constructor of {marked.ContainingType.Name}" : marked.Name;
				Report(node, "dotnet-only", $"{name} is DotNetOnly, so no target has it.");
			}
		}
	}

	/// <summary>
	/// A native type: each target takes it from its native folder, so its body is not lowered. The members other types
	/// call are the ones the hand-written files give, so they take and give types of the subset.
	/// </summary>
	private NativeType LowerNative(INamedTypeSymbol symbol)
	{
		var parts = symbol.DeclaringSyntaxReferences.Select(reference => (BaseTypeDeclarationSyntax)reference.GetSyntax()).ToList();
		var at = parts[0].Identifier.GetLocation();
		if (parts[0] is not ClassDeclarationSyntax)
			Report(at, "native", "A native type is a class or a static class.");
		if (symbol.IsGenericType)
			Report(at, "native", "A native type is not generic, because the files of a native type are not checked against its type parameters.");

		var callable = symbol.GetMembers()
			.Where(member => !member.IsImplicitlyDeclared && member.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal)
			.Where(member => !Has(member, DotNetOnlyAttribute))
			.ToList();
		var constructors = 0;
		var methods = new HashSet<string>(StringComparer.Ordinal);
		foreach (var member in callable)
		{
			var place = member.Locations[0];
			switch (member)
			{
				case IMethodSymbol { MethodKind: MethodKind.Constructor } constructor:
					if (++constructors == 2)
						Report(place, "native", $"{symbol.Name} has two constructors that other types call. A native type has one, because TypeScript and Dart have one.");
					NativeParameters(symbol, constructor);
					break;
				case IMethodSymbol { MethodKind: MethodKind.Ordinary } method:
					if (!methods.Add(method.Name))
						Report(place, "native", $"{symbol.Name}.{method.Name} is overloaded, and TypeScript and Dart have no overloads.");
					if (method.IsGenericMethod)
						Report(place, "native", $"{symbol.Name}.{method.Name} is generic, and a member of a native type that other types call is not generic.");
					NativeParameters(symbol, method);
					if (IsSpan(method.ReturnType))
						Report(place, "native", $"{symbol.Name}.{method.Name} returns a span, which a native type does not.");
					else if (!method.ReturnsVoid)
						NativeType(symbol, method, method.ReturnType, "gives");
					break;
				case IMethodSymbol { MethodKind: MethodKind.PropertyGet or MethodKind.PropertySet }:
					break;
				case IPropertySymbol { IsIndexer: true }:
					Report(place, "native", $"{symbol.Name} has an indexer, which has no lowering.");
					break;
				case IPropertySymbol property when IsSpan(property.Type):
					Report(place, "native", $"{symbol.Name}.{property.Name} gives a span, which a native type does not.");
					break;
				case IPropertySymbol property:
					NativeType(symbol, property, property.Type, "gives");
					break;
				case IFieldSymbol field:
					NativeType(symbol, field, field.Type, "holds");
					break;
				default:
					Report(place, "native", $"{symbol.Name}.{member.Name} is a {member.Kind.ToString().ToLowerInvariant()} that other types use, which has no lowering.");
					break;
			}
		}

		var span = at.GetLineSpan();
		return new NativeType(Joined(symbol), new Place(span.Path, span.StartLinePosition.Line + 1));
	}

	private void NativeParameters(INamedTypeSymbol type, IMethodSymbol method)
	{
		var name = method.MethodKind == MethodKind.Constructor ? $"The constructor of {type.Name}" : $"{type.Name}.{method.Name}";
		foreach (var parameter in method.Parameters)
		{
			var place = parameter.Locations.FirstOrDefault() ?? method.Locations[0];
			if (parameter.RefKind != RefKind.None || parameter.IsParams || parameter.HasExplicitDefaultValue)
				Report(place, "native", $"{name} has the parameter {parameter.Name}, which is ref, out, in, params or has a default, and has no lowering.");
			else if (IsSpan(parameter.Type))
				SpanArray(parameter.Type, parameter.DeclaringSyntaxReferences[0].GetSyntax());
			else if (!Lowers(parameter.Type) || DotNetOnly(parameter.Type) is not null)
				Report(place, "native", $"{name} takes {Display(parameter.Type)}, which has no lowering. The members of a native type that other types call take and give types of the subset.");
		}
	}

	private void NativeType(INamedTypeSymbol type, ISymbol member, ITypeSymbol value, string verb)
	{
		if (!Lowers(value) || DotNetOnly(value) is not null)
			Report(member.Locations[0], "native", $"{type.Name}.{member.Name} {verb} {Display(value)}, which has no lowering. The members of a native type that other types call take and give types of the subset.");
	}

	private static string Display(ITypeSymbol type) => type.WithNullableAnnotation(NullableAnnotation.None).ToDisplayString();

	/// <summary>
	/// The names TargetName gives a type of the unit and its members, other than those for .NET only. A type is by its
	/// name in the tree, and an auto-property by the name of the field it is in the tree.
	/// </summary>
	private void NamesOf(INamedTypeSymbol type)
	{
		Names(type, Joined(type), null);
		foreach (var member in type.GetMembers().Where(member => !member.IsImplicitlyDeclared && !Has(member, DotNetOnlyAttribute)))
		{
			if (member is IFieldSymbol or IPropertySymbol or IMethodSymbol { MethodKind: MethodKind.Ordinary })
				Names(member, Joined(type), member is IPropertySymbol property && IsAuto(property) ? AutoName(property) : member.Name);

			// A field named as a type of the sources that its class names, as a constant FlowchartElk in a class that makes a
			// FlowchartElk, hides the type in its class in Dart, so it takes a _ in every target, unless TargetName names it.
			if (member is IFieldSymbol { Name: var field } && !IsSpan(((IFieldSymbol)member).Type) && TopLevelNames.GetValue(type.ContainingAssembly, NamesOfTypes).Contains(field)
				&& !_names.Any(name => name.Type == Joined(type) && name.Member == field) && NamesType(type, field))
				_names.Add(new OutputName(Joined(type), field, null, field + "_"));

			// The map and the set of Java and of the feature value_keys call hashCode. Dart's hashCode is a getter of every
			// object, so its override there is getHashCode, which the getter hashCode calls.
			if (member is IMethodSymbol { Name: "GetHashCode", IsOverride: true, Parameters.Length: 0 } && (type is { TypeKind: TypeKind.Class, IsRecord: false } || IsValueType(type)))
			{
				_names.Add(new OutputName(Joined(type), member.Name, "ts", "hashCode"));
				_names.Add(new OutputName(Joined(type), member.Name, "java", "hashCode"));
			}
		}
	}

	/// <summary>Whether a declaration of a type names a type by a simple name.</summary>
	private bool NamesType(INamedTypeSymbol type, string name) =>
		type.DeclaringSyntaxReferences.Any(reference => reference.GetSyntax().DescendantNodes().OfType<SimpleNameSyntax>()
			.Any(simple => simple.Identifier.Text == name && Model(simple.SyntaxTree).GetSymbolInfo(simple).Symbol is INamedTypeSymbol or IMethodSymbol { MethodKind: MethodKind.Constructor }));

	private void Names(ISymbol symbol, string type, string? member)
	{
		var targets = new HashSet<string>(StringComparer.Ordinal);
		foreach (var data in symbol.GetAttributes().Where(data => data.AttributeClass?.ToDisplayString() == TargetNameAttribute))
		{
			var at = data.ApplicationSyntaxReference?.GetSyntax().GetLocation() ?? symbol.Locations[0];
			var name = data.ConstructorArguments is [{ Value: string given }] ? given : null;
			var target = data.NamedArguments.FirstOrDefault(pair => pair.Key == "Target").Value.Value as string;
			if (name is null || !Identifier().IsMatch(name))
				Report(at, "target-name", $"The name {name} is not a name every target takes: letters, digits and _, not starting with a digit.");
			else if (target is not null && !Target.ByName.ContainsKey(target))
				Report(at, "target-name", $"The target {target} is not one InauguralSwim writes. The targets are {string.Join(", ", Target.All.SkipLast(1).Select(known => known.Name))} and {Target.All[^1].Name}.");
			else if (symbol is IFieldSymbol field && IsSpan(field.Type))
				Report(at, "target-name", $"The span field {field.Name} is three fields in the output, so it takes no TargetName.");
			else if (symbol is IMethodSymbol or IPropertySymbol && Dispatches(symbol))
				Report(at, "target-name", $"{symbol.Name} is virtual, abstract, an override or an interface's, and a call through another type of its hierarchy names it as that type does, so it takes no TargetName.");
			else if (symbol is IMethodSymbol method
				&& method.ContainingType.GetMembers(method.Name).Count(member => member is IMethodSymbol { MethodKind: MethodKind.Ordinary } && !Has(member, DotNetOnlyAttribute)) > 1)
				Report(at, "target-name", $"{method.Name} is overloaded, and a target without overloads names each overload by its parameters, so it takes no TargetName.");
			else if (!targets.Add(target ?? ""))
				Report(at, "target-name", target is null ? $"{symbol.Name} has two names for every target." : $"{symbol.Name} has two names for the target {target}.");
			else
				_names.Add(new OutputName(type, member, target, name));
		}
	}

	[GeneratedRegex("^[A-Za-z_][A-Za-z0-9_]*$")]
	private static partial Regex Identifier();
}
