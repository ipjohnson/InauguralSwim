using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

/// <summary>
/// The front end's part for arrays of two dimensions, <c>int[,]</c> and <c>double[,]</c>, which the classes of the
/// features <c>int_matrix</c> and <c>double_matrix</c>, C# of the subset, replace in every target: their type, their
/// creation with two lengths, their element, which is the class's indexer, and <c>Length</c>, <c>Rank</c> and
/// <c>GetLength</c>. docs/subset/lists.md gives the lowering of each.
/// </summary>
internal sealed partial class Lowerer
{
	/// <summary>The feature whose class replaces an array of two dimensions of int or double, or null for another type.</summary>
	private static string? MatrixFeatureName(ITypeSymbol? type) => type switch
	{
		IArrayTypeSymbol { Rank: 2, ElementType.SpecialType: SpecialType.System_Int32 } => "int_matrix",
		IArrayTypeSymbol { Rank: 2, ElementType.SpecialType: SpecialType.System_Double } => "double_matrix",
		_ => null,
	};

	/// <summary>The class of the feature that replaces an array of two dimensions, or null for another type or when the run has no such feature.</summary>
	private INamedTypeSymbol? MatrixFeature(ITypeSymbol? type) =>
		MatrixFeatureName(type) is { } name && _featureUnits.ContainsKey(name) ? Compilation.GetTypeByMetadataName($"InauguralSwim.Features.{Feature.ClassName(name)}") : null;

	/// <summary>The type of an array of more than one dimension, the feature's class, or a refusal.</summary>
	private IrType MapMatrix(IArrayTypeSymbol array, bool nullable, SyntaxNode at)
	{
		if (MatrixFeature(array) is { } feature)
			return new IrType(Kind.Object, Reference: Owner(feature, at), Nullable: nullable);
		Report(at, "type", MatrixFeatureName(array) is { } name
			? $"The type {Display(array)} has no lowering, because the run has no feature {name}."
			: $"The type {Display(array)} has no lowering. An array of two dimensions is of int or double.");
		return IrType.Int;
	}

	/// <summary><c>new T[rows, columns]</c>, as the feature's constructor of the two lengths. An initializer is refused.</summary>
	private Expr LowerNewMatrix(ArrayCreationExpressionSyntax creation, ExpressionSyntax rows, ExpressionSyntax columns)
	{
		var type = _model.GetTypeInfo(creation).Type;
		if (MatrixFeature(type) is not { } feature)
		{
			MapMatrix((IArrayTypeSymbol)type!, false, creation);
			return Zero;
		}

		if (creation.Initializer is not null || rows is OmittedArraySizeExpressionSyntax || columns is OmittedArraySizeExpressionSyntax)
		{
			Report(creation, "expression", "An array of two dimensions is made with its two lengths, without elements.");
			return Zero;
		}

		var constructor = feature.InstanceConstructors.First(made => made.Parameters.Length == 2);
		return new New(Owner(feature, creation), Signature(constructor), [LowerValue(rows), LowerValue(columns)], new IrType(Kind.Object, Reference: Owner(feature, creation)));
	}

	/// <summary>The indexer of the feature's class that an element of an array of two dimensions is, or null for another element access.</summary>
	private IPropertySymbol? MatrixIndexer(ElementAccessExpressionSyntax element) =>
		element.ArgumentList.Arguments.Count == 2 && MatrixFeature(_model.GetTypeInfo(element.Expression).Type) is { } feature
			? feature.GetMembers(WellKnownMemberNames.Indexer).OfType<IPropertySymbol>().First()
			: null;

	/// <summary><c>Length</c> or <c>Rank</c> of an array of two dimensions, as the feature's property.</summary>
	private Expr LowerMatrixProperty(MemberAccessExpressionSyntax access, string member)
	{
		var type = _model.GetTypeInfo(access.Expression).Type;
		if (MatrixFeature(type) is not { } feature)
		{
			MapMatrix((IArrayTypeSymbol)type!, false, access);
			return Zero;
		}

		return Member(LowerValue(access.Expression), feature.GetMembers(member).OfType<IPropertySymbol>().First(), access);
	}

	/// <summary><c>GetLength(dimension)</c> of an array of two dimensions, as the feature's method, or null for another call.</summary>
	private Expr? LowerMatrixGetLength(InvocationExpressionSyntax invocation)
	{
		if (invocation.Expression is not MemberAccessExpressionSyntax { Expression: var array } || MatrixFeatureName(_model.GetTypeInfo(array).Type) is null)
			return null;
		if (MatrixFeature(_model.GetTypeInfo(array).Type) is not { } feature)
		{
			MapMatrix((IArrayTypeSymbol)_model.GetTypeInfo(array).Type!, false, invocation);
			return Zero;
		}

		var method = feature.GetMembers("GetLength").OfType<IMethodSymbol>().First();
		return CallOf(invocation, method, IrType.Int);
	}
}
