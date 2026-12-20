using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace InauguralSwim;

/// <summary>
/// The front end's part for <c>object</c> as a type: what an object may hold, the tests of its type for a string, a bool
/// and a double, the casts from it to those, <c>object.Equals(a, b)</c> and <c>MemberwiseClone</c>. The tests and casts
/// of a class or an interface of the sources are those of <see cref="Tested"/>. docs/subset/types-members-and-statements.md
/// gives the lowering of each.
/// </summary>
internal sealed partial class Lowerer
{
	private static bool IsObject(ITypeSymbol? type) => type?.SpecialType == SpecialType.System_Object;

	/// <summary>The test of an object for a string, a bool or a double, or null for another type.</summary>
	private static IntrinsicKind? ObjectTestOf(ITypeSymbol? tested) => tested?.SpecialType switch
	{
		SpecialType.System_String => IntrinsicKind.IsString,
		SpecialType.System_Boolean => IntrinsicKind.IsBool,
		SpecialType.System_Double => IntrinsicKind.IsDouble,
		_ => null,
	};

	/// <summary>
	/// Whether an object may hold a value of the type: a reference, a string, a double or a bool, or a nullable double or
	/// bool. TypeScript holds every number as one, so an object holds no number but the double, which its test then tells
	/// apart. A struct converts to an object by a copy, which the output does not make. A type parameter is held only when
	/// its constraints make it a reference type, because another may be an int.
	/// </summary>
	private static bool IsHeldByObject(ITypeSymbol type) => type is ITypeParameterSymbol
		? type.IsReferenceType
		: !type.IsValueType || ObjectTestOf(type) is not null || NullableValue(type) is Kind.Double or Kind.Bool;

	private static bool IsNumber(ITypeSymbol type) =>
		type.SpecialType is SpecialType.System_SByte or SpecialType.System_Byte or SpecialType.System_Int16 or SpecialType.System_UInt16 or SpecialType.System_Int32
			or SpecialType.System_UInt32 or SpecialType.System_Int64 or SpecialType.System_UInt64 or SpecialType.System_Single or SpecialType.System_Decimal;

	/// <summary>
	/// Refuses a value converted to <c>object</c> that an object does not hold, as <see cref="IsHeldByObject"/> says. A
	/// hole of an interpolated string, an operand of a string's <c>+</c> or <c>+=</c> and an argument of
	/// <c>string.Concat</c> convert to object in C#, and the output writes their text. The argument of <c>a.Equals(b)</c> of a record or a readonly struct of its own type
	/// converts to object too, and the output compares the two by their fields.
	/// </summary>
	private void RefuseBoxing(TypeInfo info, ExpressionSyntax syntax)
	{
		if (!IsObject(info.ConvertedType) || info.Type is null or IErrorTypeSymbol || IsObject(info.Type) || IsHeldByObject(info.Type))
			return;
		var parent = syntax.Parent;
		while (parent is ParenthesizedExpressionSyntax)
			parent = parent.Parent;
		if (parent is InterpolationSyntax
			|| (parent is BinaryExpressionSyntax { RawKind: (int)SyntaxKind.AddExpression } add && _model.GetTypeInfo(add).Type?.SpecialType == SpecialType.System_String)
			|| (parent is AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.AddAssignmentExpression } addTo && _model.GetTypeInfo(addTo.Left).Type?.SpecialType == SpecialType.System_String)
			|| (parent is ArgumentSyntax { NameColon: null, Parent: ArgumentListSyntax { Parent: InvocationExpressionSyntax concat } }
				&& _model.GetSymbolInfo(concat).Symbol is IMethodSymbol { Name: "Concat", ContainingType.SpecialType: SpecialType.System_String })
			|| (parent is ArgumentSyntax { Parent: ArgumentListSyntax { Parent: InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.Text: "Equals", Expression: var compared } } } }
				&& IsValueType(info.Type) && SymbolEqualityComparer.Default.Equals(_model.GetTypeInfo(compared).Type, info.Type)))
			return;
		Report(
			syntax, "object",
			$"An object holds a reference, a string, a double or a bool, and not a {Display(info.Type)}. TypeScript holds every number as one, so an object's test tells only a double from the rest, and a struct converts to an object by a copy that the output does not make. {(IsNumber(info.Type) ? "Convert the number to a double, as 1.0, or write its text." : "Hold the value in a class of the sources.")}");
	}

	/// <summary>
	/// Refuses <c>==</c> and <c>!=</c> of an object other than with null. C# compares the references, where Dart's
	/// <c>==</c> calls an override of Equals and TypeScript's <c>===</c> compares numbers and strings by value.
	/// </summary>
	private void RefuseObjectEquality(BinaryExpressionSyntax binary)
	{
		if ((IsObject(_model.GetTypeInfo(binary.Left).Type) || IsObject(_model.GetTypeInfo(binary.Right).Type)) && !IsNullConstant(binary.Left) && !IsNullConstant(binary.Right))
			Report(binary, "expression", "An object is compared with null by == and !=. Another comparison of objects is ReferenceEquals of objects of classes, or object.Equals.");
	}

	/// <summary>
	/// The test of an object for a string, a bool or a double, or for a class or an interface of the sources, or null
	/// after a refusal.
	/// </summary>
	private Expr? ObjectTest(Expr value, ITypeSymbol? tested, SyntaxNode at)
	{
		if (ObjectTestOf(tested) is { } kind)
			return new Intrinsic(kind, [value], IrType.Bool);
		if (IsHierarchyType(tested))
			return new TypeTest(value, Owner((INamedTypeSymbol)tested!, at), PlaceOf(at));
		Report(at, "expression", TypeTestRefusal(Compilation.GetSpecialType(SpecialType.System_Object), tested));
		return null;
	}

	/// <summary>
	/// The refusal of a type test, a type pattern, <c>as</c> or a cast from <paramref name="input"/> to
	/// <paramref name="tested"/>, which says what to write instead.
	/// </summary>
	private string TypeTestRefusal(ITypeSymbol? input, ITypeSymbol? tested) => (input, tested) switch
	{
		(_, ITypeParameterSymbol parameter) =>
			$"A type test, as and a cast to the type parameter {parameter.Name} have no lowering, because Java and TypeScript erase its type argument. Test a class of the sources, or pass the test in as a delegate.",
		_ when IsObject(input) && tested is INamedTypeSymbol { IsGenericType: true } generic =>
			$"A type test, as and a cast of an object to {generic.ToDisplayString(SymbolDisplayFormat.MinimallyQualifiedFormat)} have no lowering, because Java and TypeScript erase its type arguments. Hold the value in a class of the sources that is not generic, and test that class.",
		_ when IsObject(input) && tested is { IsValueType: true } && ObjectTestOf(tested) is null =>
			$"An object holds a reference, a string, a double or a bool, and not a {Display(tested)}. TypeScript holds every number as one, so an object's test tells only a double from the rest. Hold the number as a double.",
		_ when IsObject(input) =>
			"A type test, as and a cast of an object are of a string, a bool, a double, or a class or an interface of the sources that is not generic.",
		_ when IsList(input) =>
			$"A {Display(input!)} is the target's own list in the output, which no type test tells apart from another list. Hold the value as a class of the sources that does not extend a collection of .NET.",
		_ => "A type test, as and a cast are from a class or an interface of the sources to another, or from an object.",
	};

	/// <summary>The cast of an object to a string, a bool or a double, which C# unboxes, or null for another type.</summary>
	private Expr? ObjectCast(Expr value, ITypeSymbol? target, SyntaxNode at) =>
		ObjectTestOf(target) is null ? null : new Cast(value, Map(target, at) with { Nullable = value.Type.Nullable && target!.SpecialType == SpecialType.System_String });

	/// <summary>
	/// <c>object.Equals(a, b)</c> of two objects of a class of the sources that overrides <c>Equals(object)</c>: whether
	/// they are the same object, or neither is null and the override says they are equal, as .NET compares them. Each
	/// argument is written twice, so it has no side effect. Of a sealed class that keeps object's <c>Equals</c>, it is
	/// whether they are the same object, as object's <c>Equals</c> gives.
	/// </summary>
	private Expr LowerObjectEquals(InvocationExpressionSyntax invocation)
	{
		if (invocation.ArgumentList.Arguments is not [{ NameColon: null, Expression: var left }, { NameColon: null, Expression: var right }]
			|| _model.GetTypeInfo(left).Type?.WithNullableAnnotation(NullableAnnotation.None) is not INamedTypeSymbol { TypeKind: TypeKind.Class, IsRecord: false } type
			|| !SymbolEqualityComparer.Default.Equals(type, _model.GetTypeInfo(right).Type?.WithNullableAnnotation(NullableAnnotation.None))
			|| !IsSource(type) || (EqualsOverride(type) is null && !type.IsSealed))
		{
			Report(invocation, "call", "object.Equals(a, b) compares two objects of one class of the sources that overrides Equals(object), or of one sealed class that keeps object's Equals, which compares their references.");
			return Zero;
		}

		if (EqualsOverride(type) is not { } equals)
			return new Intrinsic(IntrinsicKind.Same, [LowerValue(left), LowerValue(right)], IrType.Bool);

		foreach (var argument in (ExpressionSyntax[])[left, right])
		{
			if (!IsPure(argument))
				Report(argument, "expression", "An argument of object.Equals is written twice in the output, so it has no side effect.");
		}

		var one = LowerValue(left);
		var other = LowerValue(right);
		var nullOne = new Binary(BinaryOp.NotEqual, one, new NullLiteral(one.Type with { Nullable = true }), false, IrType.Bool);
		var nullOther = new Binary(BinaryOp.NotEqual, other, new NullLiteral(other.Type with { Nullable = true }), false, IrType.Bool);
		var compared = new Call(new NonNull(one, one.Type with { Nullable = false }), Owner(equals.ContainingType, invocation), equals.Name, [other], false, IrType.Bool, Signature(equals));
		return Or(new Intrinsic(IntrinsicKind.Same, [one, other], IrType.Bool), And(nullOne, And(nullOther, compared)));
	}

	/// <summary>The local of a pattern of a string on an object, which the output reads as the object's cast, as <see cref="ObjectDeclared"/> gives it.</summary>
	private bool IsObjectPatternLocal(SingleVariableDesignationSyntax single) =>
		single.Parent is DeclarationPatternSyntax pattern && ObjectTestOf(_model.GetTypeInfo(pattern.Type).Type) is not null
		&& _model.GetOperation(pattern) is IPatternOperation { InputType: var input } && IsObject(input);

	/// <summary>The override of <c>Equals(object)</c> of a class of the sources or of its nearest base of the sources that has one, or null.</summary>
	private static IMethodSymbol? EqualsOverride(INamedTypeSymbol type)
	{
		for (var at = type; at is not null && IsSource(at); at = at.BaseType)
		{
			if (at.GetMembers("Equals").OfType<IMethodSymbol>().FirstOrDefault(IsEqualsOverride) is { } found)
				return found;
		}

		return null;
	}

	// MemberwiseClone

	/// <summary>Whether a class of the sources calls <c>MemberwiseClone</c>, so the output gives it the member <c>copy</c> that a struct has.</summary>
	private bool IsCloned(INamedTypeSymbol type) =>
		type.TypeKind == TypeKind.Class && type.DeclaringSyntaxReferences.Any(reference =>
		{
			var declaration = reference.GetSyntax();
			var model = Model(reference.SyntaxTree);
			return declaration.DescendantNodes().OfType<IdentifierNameSyntax>().Any(name => name.Identifier.Text == "MemberwiseClone"
				&& name.Ancestors().OfType<TypeDeclarationSyntax>().First() == declaration
				&& model.GetSymbolInfo(name).Symbol is IMethodSymbol { ContainingType.SpecialType: SpecialType.System_Object });
		});

	/// <summary>
	/// <c>MemberwiseClone()</c> in a sealed class of the sources that extends no class, as the member <c>copy</c> that the
	/// output gives the class, which copies each field as a struct's copy does: TypeScript's assigns them to an object of
	/// the class's prototype, Java's clones the object, and Dart's is a constructor that assigns them.
	/// </summary>
	private Expr LowerMemberwiseClone(InvocationExpressionSyntax invocation)
	{
		if (_type is not { TypeKind: TypeKind.Class, IsSealed: true, IsRecord: false, BaseType.SpecialType: SpecialType.System_Object }
			|| invocation.Expression is MemberAccessExpressionSyntax { Expression: not (ThisExpressionSyntax or BaseExpressionSyntax) })
		{
			Report(invocation, "call", "MemberwiseClone is called on this, in a sealed class of the sources that extends no class, whose fields the output's copy copies.");
			return Zero;
		}

		var type = Map(_type, invocation) with { Nullable = false };
		return new Call(new ThisRef(type), type.Reference!, "Copy", [], false, type);
	}

	/// <summary>
	/// Refuses a member of a class that calls <c>MemberwiseClone</c> that the output's copy does not keep: one named as
	/// the member <c>copy</c>, and a readonly field or a property without a setter whose initializer is not a constant,
	/// which Dart's copy runs again where .NET copies the value.
	/// </summary>
	private void RefuseClonedMember(MemberDeclarationSyntax member)
	{
		var symbol = member switch
		{
			FieldDeclarationSyntax field => field.Declaration.Variables.Select(variable => _model.GetDeclaredSymbol(variable)).FirstOrDefault(),
			_ => _model.GetDeclaredSymbol(member),
		};
		if (symbol is null || symbol.IsStatic)
			return;
		if (OutputName(symbol) == "copy")
			Report(member, "member", $"The output gives a class that calls MemberwiseClone the member copy, so the class declares no {symbol.Name}.");
		var initializers = member switch
		{
			FieldDeclarationSyntax field when symbol is IFieldSymbol { IsReadOnly: true } => field.Declaration.Variables.Select(variable => variable.Initializer?.Value),
			PropertyDeclarationSyntax property when symbol is IPropertySymbol { SetMethod: null } => [property.Initializer?.Value],
			_ => [],
		};
		foreach (var initializer in initializers)
		{
			if (initializer is not null && !_model.GetConstantValue(initializer).HasValue && !ReadsPrimary(initializer))
				Report(initializer, "member", "A class that calls MemberwiseClone gives a readonly field or a property without a setter a constant, or a parameter of its primary constructor, because Dart's copy runs another initializer again.");
		}
	}
}
