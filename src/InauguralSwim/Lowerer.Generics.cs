using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

/// <summary>
/// The front end's part for generics: the type parameters of a class, an interface, a method or a delegate of the
/// sources and their constraints, the delegates of .NET that every target writes as its own function type, and what is
/// refused because a target erases a type argument or has no variance. docs/subset/generics.md gives the lowering of each.
/// </summary>
internal sealed partial class Lowerer
{
	/// <summary>
	/// The type parameters of a declaration. A constraint is <c>class</c>, <c>notnull</c>, <c>struct</c> or one interface of
	/// the sources. Variance, <c>unmanaged</c>, <c>new()</c>, a class, a type parameter or an interface of .NET as a
	/// constraint, and two interfaces are refused with the rule <c>type</c>.
	/// </summary>
	private List<TypeParameter> TypeParametersOf(IEnumerable<ITypeParameterSymbol> parameters, SyntaxNode at)
	{
		var lowered = new List<TypeParameter>();
		foreach (var parameter in parameters)
		{
			var place = parameter.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() ?? at;
			if (parameter.Variance != VarianceKind.None)
				Report(place, "type", $"The type parameter {parameter.Name} is {(parameter.Variance == VarianceKind.Out ? "out" : "in")}. Java's generics have no variance, so a type parameter is invariant.");
			if (parameter.HasUnmanagedTypeConstraint || parameter.HasConstructorConstraint || parameter.AllowsRefLikeType)
				Report(place, "type", $"The type parameter {parameter.Name} is constrained to unmanaged, new() or allows ref struct. Its constraint is class, notnull, struct or one interface of the sources.");
			IrType? constraint = null;
			foreach (var type in parameter.ConstraintTypes)
			{
				if (type is not INamedTypeSymbol { TypeKind: TypeKind.Interface } named || !IsSource(named) || IsNative(named) || DotNetOnly(named) is not null)
					Report(place, "type", $"The type parameter {parameter.Name} is constrained to {Display(type)}. Its constraint is class, notnull, struct or one interface of the sources.");
				else if (constraint is not null)
					Report(place, "type", $"The type parameter {parameter.Name} has two interfaces as constraints, and Dart gives a type parameter one bound.");
				else
					constraint = Map(named, place);
			}

			lowered.Add(new TypeParameter(Rename(parameter.Name), constraint));
		}

		return lowered;
	}

	/// <summary>Whether a type is a delegate of .NET that the targets write as their own function type.</summary>
	private static string? FunctionName(ITypeSymbol? type) =>
		type is INamedTypeSymbol { TypeKind: TypeKind.Delegate, Name: "Func" or "Action" or "Predicate" or "Comparison" or "Converter" } named
		&& named.ContainingNamespace is { Name: "System", ContainingNamespace.IsGlobalNamespace: true }
			? named.Name
			: null;

	/// <summary>
	/// Whether a delegate of .NET takes as many parameters as Java's interfaces of <c>java.util.function</c> do: two at
	/// most.
	/// </summary>
	private static bool IsWritableFunction(INamedTypeSymbol function) => function.Name switch
	{
		"Func" => function.Arity is >= 1 and <= 3,
		"Action" => function.Arity <= 2,
		"Converter" => true,
		_ => function.Arity == 1,
	};

	/// <summary>
	/// <c>Func</c>, <c>Action</c>, <c>Predicate</c> or <c>Comparison</c>, with its type arguments, or <c>Converter</c>, which
	/// is the <c>Func</c> of the same type arguments. One of more than two parameters is refused with the rule <c>type</c>.
	/// </summary>
	private IrType MapFunction(INamedTypeSymbol function, bool nullable, SyntaxNode at)
	{
		if (!IsWritableFunction(function))
		{
			Report(at, "type", $"{Display(function)} takes more than two parameters, and Java's java.util.function takes two at most. Declare a delegate of the sources.");
			return IrType.Int;
		}

		var reference = new TypeReference(function.Name == "Converter" ? "Func" : function.Name, "", true) { Arguments = [.. function.TypeArguments.Select(argument => Map(argument, at))] };
		return new IrType(Kind.Function, Reference: reference, Nullable: nullable);
	}

	/// <summary>A type parameter, by its name.</summary>
	private static IrType MapParameter(ITypeParameterSymbol parameter, bool nullable) =>
		new(Kind.Parameter, Reference: new TypeReference(Rename(parameter.Name), "", false), Nullable: nullable);

	/// <summary>The type arguments of a generic type of the sources, or none.</summary>
	private List<IrType> TypeArgumentsOf(INamedTypeSymbol type, SyntaxNode at)
	{
		if (!type.IsGenericType)
			return [];
		RefuseStructArguments(type.TypeParameters, type.TypeArguments, at);
		return [.. type.TypeArguments.Select(argument => Map(argument, at))];
	}

	/// <summary>
	/// The method that declares the parameters of a call or of a declaration: the method's own definition, or the member it
	/// overrides or implements, where a generic base or interface declares a parameter as a type parameter. An override
	/// is named as the method it overrides where a target names overloads.
	/// </summary>
	private static IMethodSymbol Declared(IMethodSymbol method)
	{
		method = method.OriginalDefinition;
		while (method.OverriddenMethod is { } overridden && IsSource(overridden))
			method = overridden.OriginalDefinition;
		if (method is not { MethodKind: MethodKind.Ordinary, ContainingType: { TypeKind: TypeKind.Class } type })
			return method;
		foreach (var member in type.AllInterfaces.Where(IsSource).SelectMany(implemented => implemented.GetMembers(method.Name)).OfType<IMethodSymbol>())
		{
			if (SymbolEqualityComparer.Default.Equals(type.FindImplementationForInterfaceMember(member)?.OriginalDefinition, method))
				return member.OriginalDefinition;
		}

		return method;
	}

	/// <summary>
	/// Whether a value of int, double, char or bool is held where C# declares a type parameter: what a generic method, a
	/// generic type's member or a generic delegate gives, or a parameter of a lambda of a generic delegate. Java holds such a
	/// value boxed. An element of a tuple is held in a local or a field of its own type.
	/// </summary>
	private bool HoldsTypeParameter(ExpressionSyntax syntax) => _model.GetSymbolInfo(syntax).Symbol switch
	{
		IMethodSymbol method when syntax is InvocationExpressionSyntax => method.OriginalDefinition.ReturnType is ITypeParameterSymbol,

		// The key and the value of a foreach's pair are locals of their own types.
		IPropertySymbol property when IsKeyValuePair(property.ContainingType) => false,
		IPropertySymbol property => property.OriginalDefinition.Type is ITypeParameterSymbol,
		IFieldSymbol { ContainingType.IsTupleType: true } => false,
		IFieldSymbol field => field.OriginalDefinition.Type is ITypeParameterSymbol,
		IParameterSymbol { ContainingSymbol: IMethodSymbol { MethodKind: MethodKind.AnonymousFunction } lambda } parameter =>
			lambda.DeclaringSyntaxReferences.FirstOrDefault()?.GetSyntax() is { } function
			&& Model(function.SyntaxTree).GetTypeInfo(function).ConvertedType is INamedTypeSymbol { DelegateInvokeMethod: { } invoke }
			&& invoke.OriginalDefinition.Parameters.ElementAtOrDefault(parameter.Ordinal)?.Type is ITypeParameterSymbol,
		_ => false,
	};

	/// <summary>
	/// Refuses a conversion of a value to another construction of a generic type of the sources or of a delegate of .NET
	/// than its own or one of its bases and interfaces, which C# makes by variance, and Java's generics do not. A list type
	/// is converted by <see cref="ConvertToList"/>.
	/// </summary>
	private void RefuseVariance(TypeInfo info, ExpressionSyntax syntax)
	{
		if (info.ConvertedType is not INamedTypeSymbol { IsGenericType: true, IsTupleType: false } to || info.Type is not INamedTypeSymbol from || SymbolEqualityComparer.Default.Equals(from, to))
			return;
		if ((!IsSource(to) && FunctionName(to) is null) || IsList(to))
			return;
		IEnumerable<INamedTypeSymbol> reached = from.AllInterfaces;
		for (var extended = from.BaseType; extended is not null; extended = extended.BaseType)
			reached = reached.Append(extended);
		if (!reached.Any(type => SymbolEqualityComparer.Default.Equals(type, to)))
			Report(syntax, "type", $"{Display(from)} becomes {Display(to)} by variance, which Java's generics do not have. A generic type is used with its own type arguments.");
	}

	/// <summary>
	/// Refuses a read of a field, a property or a method's return that a type of the sources declares as an array of a type
	/// parameter, where the read's type is an array of another type. Java makes the array as an array of Object, which a cast to the
	/// array of the type argument fails.
	/// </summary>
	private void RefuseErasedArray(TypeInfo info, ExpressionSyntax syntax)
	{
		var declared = _model.GetSymbolInfo(syntax).Symbol switch
		{
			IFieldSymbol field => field.OriginalDefinition.Type,
			IPropertySymbol property => property.OriginalDefinition.Type,
			IMethodSymbol method when syntax is InvocationExpressionSyntax => method.OriginalDefinition.ReturnType,
			_ => null,
		};
		if (declared is IArrayTypeSymbol { ElementType: ITypeParameterSymbol parameter } && IsSource(parameter) && info.Type is IArrayTypeSymbol { ElementType: var element and not ITypeParameterSymbol })
			Report(syntax, "type", $"An array of the type parameter {parameter.Name} is read as an array of {Display(element)}, which Java makes as an array of Object. Read it where its type is the type parameter's.");
	}

	/// <summary>
	/// Refuses a new array of a count, <c>Array.Resize</c> and <c>Array.Clear</c> of an array of a type parameter that is not
	/// constrained to <c>class</c>, each of which gives elements .NET holds as <c>default</c> of the type parameter, the zero
	/// of a type argument that TypeScript and Java erase, where the output holds null.
	/// </summary>
	private void RefuseArrayOfZeros(ITypeSymbol? array, SyntaxNode at, string? what = null)
	{
		if (array is IArrayTypeSymbol { ElementType: ITypeParameterSymbol { IsReferenceType: false } parameter })
			Report(at, "expression", $"{what ?? $"new {parameter.Name}[n]"} writes default of the type parameter {parameter.Name} to elements of its array, the zero of its type argument, which TypeScript and Java erase, where the output writes null. An array of a type parameter is made with a count, resized or cleared when the parameter is constrained to class, which makes those elements null.");
	}

	/// <summary>
	/// <c>default</c> of a type parameter, which is null when the parameter is constrained to <c>class</c>. Any other is
	/// refused: its value is the zero of a type argument that TypeScript and Java erase.
	/// </summary>
	private Expr LowerDefault(ExpressionSyntax syntax, ITypeParameterSymbol parameter)
	{
		if (parameter.IsReferenceType)
			return new NullLiteral(MapParameter(parameter, nullable: true));
		Report(syntax, "expression", $"default of the type parameter {parameter.Name} is the zero of its type argument, which TypeScript and Java erase. A type parameter whose default is read is constrained to class, which makes it null.");
		return Zero;
	}

	/// <summary>Whether a member access reaches a static member through a type parameter, as <c>T.Zero</c>, which is refused.</summary>
	private bool IsThroughTypeParameter(ExpressionSyntax syntax)
	{
		if (syntax is not MemberAccessExpressionSyntax { Expression: var owner } || _model.GetSymbolInfo(owner).Symbol is not ITypeParameterSymbol parameter)
			return false;
		Report(syntax, "member", $"A static member reached through the type parameter {parameter.Name} has no lowering, because TypeScript and Java erase its type argument.");
		return true;
	}

	/// <summary>
	/// Refuses <c>==</c> and <c>!=</c> between values of a type parameter. C# compares their references, and TypeScript and
	/// Dart compare a string's characters. A comparison with null is kept.
	/// </summary>
	private void RefuseTypeParameterEquality(BinaryExpressionSyntax binary)
	{
		if (binary.Kind() is not (SyntaxKind.EqualsExpression or SyntaxKind.NotEqualsExpression))
			return;
		bool IsParameter(ExpressionSyntax side) => _model.GetTypeInfo(side).Type is ITypeParameterSymbol;
		bool IsNull(ExpressionSyntax side) => _model.GetConstantValue(side) is { HasValue: true, Value: null };
		if ((IsParameter(binary.Left) || IsParameter(binary.Right)) && !IsNull(binary.Left) && !IsNull(binary.Right))
			Report(binary, "expression", "== of two values of a type parameter compares their references in C#, and TypeScript and Dart compare a string's characters. A value of a type parameter is compared with null only.");
	}

	/// <summary>Whether a member of a generic type is static, which C# has once per type argument and the targets once.</summary>
	private static bool IsStaticOfGeneric(MemberDeclarationSyntax member) =>
		member is BaseMethodDeclarationSyntax or BasePropertyDeclarationSyntax or BaseFieldDeclarationSyntax
		&& member.Modifiers.Any(SyntaxKind.StaticKeyword)
		&& !member.Modifiers.Any(SyntaxKind.ConstKeyword);

	/// <summary>A value whose statement does not read it, which Java does not unbox.</summary>
	private static Expr Effect(Expr value) => value is Unbox unbox ? unbox.Operand : value;
}
