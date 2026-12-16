using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

/// <summary>
/// The front end's part for <c>System.TimeSpan</c>, which the readonly struct <c>TimeSpan</c> of the feature
/// <c>time_span</c>, C# of the subset, replaces in every target: its type, its zero, its members, which are the struct's
/// members of the same names and parameters, and its operators, which are the struct's static methods named after them.
/// <c>==</c> and <c>!=</c> compare the struct's fields, as of any readonly struct. docs/subset.md gives the lowering of each.
/// </summary>
internal sealed partial class Lowerer
{
	private const string TimeSpanFeatureName = "time_span";

	/// <summary>Whether a type is <c>System.TimeSpan</c>.</summary>
	private static bool IsTimeSpan(ITypeSymbol? type) =>
		type is INamedTypeSymbol { Name: "TimeSpan", Arity: 0, ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } };

	/// <summary>The struct of the feature <c>time_span</c>, or null when the run has no such feature.</summary>
	private INamedTypeSymbol? TimeSpanFeature() =>
		_featureUnits.ContainsKey(TimeSpanFeatureName) ? Compilation.GetTypeByMetadataName($"InauguralSwim.Features.{Feature.ClassName(TimeSpanFeatureName)}") : null;

	/// <summary>The type of a TimeSpan, the feature's struct, or a refusal when the run has no such feature.</summary>
	private IrType MapTimeSpan(SyntaxNode at)
	{
		if (TimeSpanFeature() is { } feature)
			return new IrType(Kind.Object, Reference: Owner(feature, at));
		Report(at, "type", $"The type System.TimeSpan has no lowering, because the run has no feature {TimeSpanFeatureName}.");
		return IrType.Int;
	}

	/// <summary>
	/// The member of the feature's struct that replaces a member of TimeSpan: the one of its name, its parameters and
	/// whether it is static, a property for a field such as <c>Zero</c>, and the static method named after an operator, as
	/// <c>Addition</c> of <c>op_Addition</c>. Null for one the struct does not declare, which is refused as a member of .NET.
	/// </summary>
	private static ISymbol? TimeSpanMember(ISymbol member, INamedTypeSymbol feature)
	{
		var name = member is IMethodSymbol { MethodKind: MethodKind.UserDefinedOperator } ? member.Name["op_".Length..] : member.Name;
		var candidates = feature.GetMembers(name).Where(candidate => candidate.DeclaredAccessibility != Accessibility.Private && candidate.IsStatic == member.IsStatic);
		return member switch
		{
			IMethodSymbol { MethodKind: MethodKind.Ordinary or MethodKind.UserDefinedOperator } method => candidates.OfType<IMethodSymbol>().FirstOrDefault(candidate =>
				candidate.Parameters.Length == method.Parameters.Length
				&& candidate.Parameters.Zip(method.Parameters).All(pair => IsTimeSpan(pair.Second.Type)
					? SymbolEqualityComparer.Default.Equals(pair.First.Type, feature)
					: SymbolEqualityComparer.Default.Equals(pair.First.Type, pair.Second.Type))),
			IPropertySymbol { IsIndexer: false } or IFieldSymbol { IsConst: false } => candidates.OfType<IPropertySymbol>().FirstOrDefault(),
			_ => null,
		};
	}

	/// <summary>The zero of a TimeSpan, as <c>default</c>, a field without a value and an absent out value hold it: a struct of no ticks.</summary>
	private New? TimeSpanZero(SyntaxNode at)
	{
		if (TimeSpanFeature() is not { } feature)
			return null;
		var constructor = feature.InstanceConstructors.First(made => made.Parameters is [{ Type.SpecialType: SpecialType.System_Int64 }]);
		return new New(Owner(feature, at), Signature(constructor), [new Literal(0L, IrType.Long)], MapTimeSpan(at));
	}

	/// <summary>
	/// A binary or a unary operator of TimeSpan other than <c>==</c> and <c>!=</c>, as a call of the feature's static method
	/// named after it, or a refusal when it has none or an operand may be null.
	/// </summary>
	private Expr LowerTimeSpanOperator(IMethodSymbol op, ExpressionSyntax at, params ExpressionSyntax[] operands)
	{
		if (TimeSpanFeature() is not { } feature)
		{
			MapTimeSpan(at);
			return Zero;
		}

		if (TimeSpanMember(op.OriginalDefinition, feature) is not IMethodSymbol method)
		{
			Report(at, "expression", $"The operator {op.Name} of TimeSpan has no lowering.");
			return Zero;
		}

		if (operands.Any(operand => IsNullable(_model.GetTypeInfo(operand).Type)))
			Report(at, "nullable", "An operator of a nullable TimeSpan has no lowering. Read its Value first, or use ?? or GetValueOrDefault.");
		var arguments = operands.Select((operand, index) => Widen(LowerValue(operand), op.Parameters[index].Type, operand));
		return new Call(null, Owner(feature, at), method.Name, [.. arguments], false, Map(method.ReturnType, at), Signature(method));
	}

	/// <summary>The user-defined operator of TimeSpan that an expression calls, or null for any other.</summary>
	private IMethodSymbol? TimeSpanOperator(ExpressionSyntax syntax) =>
		_model.GetSymbolInfo(syntax).Symbol is IMethodSymbol { MethodKind: MethodKind.UserDefinedOperator } op && IsTimeSpan(op.ContainingType) ? op : null;

	/// <summary><c>t += d</c> or <c>t -= d</c> of a TimeSpan, as <c>t = Addition(t, d)</c>, whose target is written twice.</summary>
	private Expr LowerTimeSpanCompound(AssignmentExpressionSyntax assignment, IMethodSymbol op, Expr target, Place? place)
	{
		if (!IsPure(assignment.Left))
			Report(assignment.Left, "expression", "The target of this assignment is written twice in the output, so it has no side effect.");
		var call = LowerTimeSpanOperator(op, assignment, assignment.Left, assignment.Right);
		return new Assign(target, call, target.Type, place);
	}

	/// <summary><c>new TimeSpan[n]</c>, whose elements hold the zero, as the feature's <c>NewArray</c> makes them.</summary>
	private Expr LowerNewTimeSpans(ArrayCreationExpressionSyntax creation, ExpressionSyntax size)
	{
		if (TimeSpanFeature() is not { } feature)
		{
			MapTimeSpan(creation);
			return Zero;
		}

		var method = feature.GetMembers("NewArray").OfType<IMethodSymbol>().First();
		return new Call(null, Owner(feature, creation), method.Name, [LowerValue(size)], false, TypeOf(creation) with { Nullable = false }, Signature(method));
	}

	/// <summary>Whether an array creation makes a one-dimensional array of TimeSpan with a count and no elements.</summary>
	private bool IsNewTimeSpans(ArrayCreationExpressionSyntax creation) =>
		creation is { Initializer: null, Type.RankSpecifiers: [{ Sizes: [not OmittedArraySizeExpressionSyntax] }] }
		&& _model.GetTypeInfo(creation).Type is IArrayTypeSymbol { ElementType: var element } && IsTimeSpan(element);
}
