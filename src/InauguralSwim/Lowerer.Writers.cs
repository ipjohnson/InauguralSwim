using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

/// <summary>
/// The front end's part for writers and pools: <c>new Utf8JsonWriter(...)</c>, which the class of the feature
/// <c>utf8_json_writer</c> makes over an <c>ArrayBufferWriter&lt;byte&gt;</c> or a stream; the object initializer of
/// <c>JsonWriterOptions</c>, a chain of the feature's <c>With</c> methods; and <c>ArrayPool&lt;T&gt;.Shared</c>, whose
/// <c>Rent</c> is a new array of the length .NET's pool gives and whose <c>Return</c> keeps nothing.
/// docs/subset/writers-and-streams.md gives the lowering of each.
/// </summary>
internal sealed partial class Lowerer
{
	private const string ArrayPoolFeature = "array_pool";

	/// <summary>Whether a constructor makes a <c>Utf8JsonWriter</c>.</summary>
	private static bool IsJsonWriterConstructor(IMethodSymbol constructor) => ReplacingFeature(constructor.ContainingType) == "utf8_json_writer";

	private static bool IsJsonWriterOptions(INamedTypeSymbol type) => ReplacingStructFeature(type) == "json_writer_options";

	/// <summary>
	/// <c>new Utf8JsonWriter(output)</c> or <c>new Utf8JsonWriter(output, options)</c>, as the constructor of the feature's
	/// class of the output's type: an <c>ArrayBufferWriter&lt;byte&gt;</c>, which C# passes as the
	/// <c>IBufferWriter&lt;byte&gt;</c> the subset refuses, or a stream. Another output is refused with the rule <c>type</c>.
	/// </summary>
	private Expr LowerNewJsonWriter(BaseObjectCreationExpressionSyntax creation, IMethodSymbol constructor)
	{
		if (FeatureClass(constructor.ContainingType) is not { } feature)
		{
			MapReplaced(constructor.ContainingType, false, creation);
			return Zero;
		}

		if (creation.Initializer is not null)
			Report(creation.Initializer, "initializer", "A Utf8JsonWriter is made without an initializer.");
		var arguments = creation.ArgumentList?.Arguments ?? [];
		if (arguments.Count == 0 || arguments.Any(argument => argument.NameColon is not null))
		{
			Report(creation, "call", "A Utf8JsonWriter takes its output and its options in order, without names.");
			return Zero;
		}

		var output = _model.GetTypeInfo(arguments[0].Expression).Type;
		var destination = output is INamedTypeSymbol named && ReplacingFeature(named) is "array_buffer_writer" or "memory_stream" ? FeatureClass(named) : null;
		var made = destination is null ? null : feature.InstanceConstructors.FirstOrDefault(candidate =>
			candidate.Parameters.Length == arguments.Count && SymbolEqualityComparer.Default.Equals(candidate.Parameters[0].Type, destination));
		if (made is null)
		{
			Report(
				arguments[0], "type",
				$"A Utf8JsonWriter writes into an ArrayBufferWriter<byte> or a MemoryStream. {(output is null ? "This" : Display(output))} has no lowering as its output, and an IBufferWriter<byte> of another class is refused by design.");
			return Zero;
		}

		return LowerNew(creation, made);
	}

	/// <summary>
	/// <c>JsonWriterOptions</c> made with an object initializer, as <c>new JsonWriterOptions { Indented = true }</c>: the struct's
	/// zero, then a call of the feature's <c>With</c> method of each member set, in the initializer's order, each of which
	/// gives a copy with the member set. It is one expression, so a static field's value may be one.
	/// </summary>
	private Expr LowerJsonWriterOptionsInitializer(BaseObjectCreationExpressionSyntax creation, IMethodSymbol constructor)
	{
		Expr made = LowerNew(creation, constructor);
		var feature = constructor.ContainingType;
		var name = _model.GetTypeInfo(creation).Type?.Name ?? feature.Name;
		var initializer = creation.Initializer!;
		if (!initializer.IsKind(SyntaxKind.ObjectInitializerExpression))
		{
			Report(initializer, "initializer", $"A {name} is made with an object initializer, and a collection initializer has no lowering.");
			return made;
		}

		foreach (var expression in initializer.Expressions)
		{
			if (expression is not AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression, Left: IdentifierNameSyntax member } assignment
				|| assignment.Right is InitializerExpressionSyntax)
			{
				Report(expression, "initializer", "An object initializer assigns each member one value with =.");
				continue;
			}

			if (feature.GetMembers("With" + member.Identifier.Text).OfType<IMethodSymbol>().FirstOrDefault(method => method is { IsStatic: false, Parameters.Length: 1 }) is not { } with)
			{
				Report(member, "initializer", $"{name}.{member.Identifier.Text} has no lowering.");
				continue;
			}

			made = new Call(made, Owner(feature, creation), with.Name, [LowerCopy(assignment.Right)], false, made.Type, Signature(with));
		}

		return made;
	}

	/// <summary>
	/// Refuses assignments such as <c>options.Indented = true</c> because the feature's <c>JsonWriterOptions</c> is
	/// readonly and only its object initializer can set its members.
	/// </summary>
	private bool RefuseJsonWriterOptionsAssignment(AssignmentExpressionSyntax assignment)
	{
		if (_model.GetSymbolInfo(assignment.Left).Symbol is not IPropertySymbol { ContainingType: var owner } property || !IsJsonWriterOptions(owner))
			return false;
		Report(assignment, "initializer", $"{owner.Name}.{property.Name} is set in the object initializer that makes the {owner.Name}.");
		return true;
	}

	/// <summary>Whether a type is <c>System.Buffers.ArrayPool&lt;T&gt;</c>.</summary>
	private static bool IsArrayPool(INamedTypeSymbol? type) => type is { Name: "ArrayPool", Arity: 1 } && IsSystemBuffers(type);

	/// <summary>Whether a call is made on <c>ArrayPool&lt;T&gt;.Shared</c>, the one pool the subset takes.</summary>
	private bool OnSharedPool(InvocationExpressionSyntax invocation) =>
		invocation.Expression is MemberAccessExpressionSyntax { Expression: var pool }
		&& _model.GetSymbolInfo(pool).Symbol is IPropertySymbol { Name: "Shared", IsStatic: true, ContainingType: var owner } && IsArrayPool(owner);

	/// <summary>
	/// <c>ArrayPool&lt;T&gt;.Shared.Rent(n)</c>, a new array of the length that <c>RentLength</c> of the feature array_pool
	/// gives, which is the length of .NET's array. Another member of a pool and another pool are refused with the rule
	/// <c>call</c>, and an array of a replaced struct with the rule <c>type</c>.
	/// </summary>
	private Expr LowerArrayPoolCall(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (method.Name != "Rent" || !OnSharedPool(invocation) || invocation.ArgumentList.Arguments is not [{ NameColon: null } length])
		{
			Report(invocation, "call", "An ArrayPool<T> is ArrayPool<T>.Shared, whose Rent of a length makes a new array and whose Return is a statement that keeps nothing.");
			return Zero;
		}

		var element = ((IArrayTypeSymbol)method.ReturnType).ElementType;
		if (IsReplacedStruct(element))
		{
			Report(invocation, "type", $"An array of {Display(element)} is made with new, whose elements the output fills with the struct's zero.");
			return Zero;
		}

		// .NET's rented array may hold what an earlier renter wrote, so a renter reads no element before it writes it, and
		// the zeros of a type parameter, which TypeScript and Java do not write, are not refused as new T[n]'s are.
		if (IsCopiedStruct(element))
			ZeroOrRefuse(element, invocation);
		var count = FeatureMethod(
			ArrayPoolFeature, "ArrayPool<T>.Shared.Rent", "RentLength", Compilation.GetSpecialType(SpecialType.System_Int32),
			[Compilation.GetSpecialType(SpecialType.System_Int32)], [LowerValue(length.Expression)], invocation);
		return new NewArray(count, Map(method.ReturnType, invocation) with { Nullable = false });
	}

	/// <summary>
	/// <c>ArrayPool&lt;T&gt;.Shared.Return(array)</c> and <c>Return(array, clearArray)</c> as a statement: the output keeps no
	/// pool, so it only evaluates the arguments that have an effect, and not <c>RuntimeHelpers.IsReferenceOrContainsReferences</c>,
	/// which has none. Gives whether the call was one.
	/// </summary>
	private bool LowerArrayPoolReturn(InvocationExpressionSyntax invocation, IMethodSymbol method, List<Stmt> into)
	{
		if (method.Name != "Return" || !IsArrayPool(method.ContainingType) || !OnSharedPool(invocation))
			return false;
		foreach (var argument in invocation.ArgumentList.Arguments.Where(argument => !IsReferencesTest(argument.Expression)))
			Discard(LowerValue(argument.Expression), into);
		return true;
	}
}
