using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace InauguralSwim;

/// <summary>
/// The front end's part for interfaces and inheritance: what a type extends and implements, the members a derived type
/// may declare, the call of a base constructor, and <c>is</c>, <c>as</c> and casts of the sources' types.
/// docs/subset.md gives the lowering of each and what is refused.
/// </summary>
internal sealed partial class Lowerer
{
	private static ClassKind KindOf(INamedTypeSymbol symbol) => symbol switch
	{
		{ TypeKind: TypeKind.Interface } => ClassKind.Interface,
		{ IsStatic: true } or { IsSealed: true } or { TypeKind: not TypeKind.Class } => ClassKind.Sealed,
		{ IsAbstract: true } => ClassKind.Abstract,
		_ => ClassKind.Open,
	};

	/// <summary>
	/// The class of the sources a type extends and the interfaces of the sources it implements. A class or an interface of
	/// .NET, a native one, a generic one of a type argument that Java boxes and one for .NET only are refused, and so is an interface's member whose
	/// implementation the targets do not have as a member that the interface's call reaches.
	/// </summary>
	private (TypeReference? Base, List<TypeReference> Interfaces) Hierarchy(INamedTypeSymbol symbol, IReadOnlyList<TypeDeclarationSyntax> parts)
	{
		var at = (SyntaxNode?)parts.Select(part => part.BaseList).FirstOrDefault(list => list is not null) ?? parts[0];
		TypeReference? extended = null;
		if (symbol is { TypeKind: TypeKind.Class, BaseType: { SpecialType: not SpecialType.System_Object } baseType })
			extended = Inherited(baseType, at, "class");
		// A record implements IEquatable of itself, which C# writes for it and its equality replaces.
		var declared = symbol.Interfaces.Where(implemented => !(symbol.IsRecord && implemented is { Name: "IEquatable", TypeArguments: [var self] }
			&& SymbolEqualityComparer.Default.Equals(self, symbol))).ToList();
		var interfaces = declared.Select(implemented => Inherited(implemented, at, "interface")).OfType<TypeReference>().ToList();
		if (symbol.TypeKind == TypeKind.Struct && declared.Count > 0)
			Report(at, "type", "A struct implements no interface, because the targets share one object where C# copies a struct.");
		if (symbol.TypeKind != TypeKind.Class)
			return (extended, interfaces);

		foreach (var implemented in symbol.AllInterfaces.Where(IsSource))
		{
			foreach (var member in implemented.GetMembers().Where(member => member is IMethodSymbol { MethodKind: MethodKind.Ordinary } or IPropertySymbol))
			{
				var implementation = symbol.FindImplementationForInterfaceMember(member);
				if (implementation is IPropertySymbol property && IsAuto(property))
				{
					Report(at, "member", $"The auto-property {property.Name} implements {implemented.Name}.{member.Name}. An auto-property is a field, which Java does not call as the interface's getter. Write a getter over a field.");
				}
				else if (implementation is not null && DotNetOnly(implementation) is not null)
				{
					Report(at, "dotnet-only", $"{implementation.Name} implements {implemented.Name}.{member.Name} and is DotNetOnly, so no target has it.");
				}
				else if (implementation is not null && bindings.Of(implementation) is not null)
				{
					Report(at, "binding", $"{implementation.Name} implements {implemented.Name}.{member.Name} and has a binding, so no target has it as a member.");
				}
			}
		}

		return (extended, interfaces);
	}

	private TypeReference? Inherited(INamedTypeSymbol type, SyntaxNode at, string what)
	{
		if (!IsSource(type))
			Report(at, "type", $"The {what} {Display(type)} is of .NET, which has no lowering as a base or an interface.");
		else if (type.TypeArguments.Any(argument => Primitive(argument) is Kind.Int or Kind.Long or Kind.UInt or Kind.Double or Kind.Char or Kind.Bool))
			Report(at, "type", $"The {what} {Display(type)} has a type argument of int, long, uint, double, char, bool or an enum, which Java boxes, so a member that implements or overrides one of its members would take the box. A type argument of a base or an interface is of a class, an interface, a delegate, a string, an array or a type parameter.");
		else if (IsNative(type))
			Report(at, "type", $"The {what} {type.Name} is native, and a type of the sources extends or implements a type of the sources only.");
		else if (DotNetOnly(type) is not null)
			Report(at, "dotnet-only", $"{type.Name} is DotNetOnly, so no target has it.");
		else
			return Owner(type, at);
		return null;
	}

	/// <summary>
	/// Whether a call of a member through its base type or its interface may reach another type's member: a virtual, an
	/// abstract or an overriding member, an interface's, and a member that implements one.
	/// </summary>
	private static bool Dispatches(ISymbol member) =>
		member.IsVirtual || member.IsAbstract || OverridesSource(member) || member.ContainingType?.TypeKind == TypeKind.Interface || Implements(member);

	/// <summary>
	/// Whether a member overrides a member of the sources. An override of a member of .NET, such as <c>ToString</c>, is a
	/// method of its own in the targets, where the class extends no class of the sources.
	/// </summary>
	private static bool OverridesSource(ISymbol member) => member switch
	{
		IMethodSymbol { OverriddenMethod: { } overridden } => IsSource(overridden),
		IPropertySymbol { OverriddenProperty: { } overridden } => IsSource(overridden),
		_ => false,
	};

	private static bool Implements(ISymbol member) =>
		member.ContainingType is { } type
		&& type.AllInterfaces.SelectMany(implemented => implemented.GetMembers()).Any(other => Overrides(member, type.FindImplementationForInterfaceMember(other)));

	/// <summary>Whether <paramref name="member"/> is <paramref name="other"/> or overrides it, directly or through others.</summary>
	private static bool Overrides(ISymbol member, ISymbol? other)
	{
		for (ISymbol? at = member; at is not null; at = at switch
		{
			IMethodSymbol method => method.OverriddenMethod,
			IPropertySymbol property => property.OverriddenProperty,
			_ => null,
		})
		{
			if (SymbolEqualityComparer.Default.Equals(at, other))
				return true;
		}

		return false;
	}

	/// <summary>
	/// Refuses a member whose name in the output is a member's of a base class or an interface of the sources that it does
	/// not override or implement. Every target looks a member up by its name, so a derived type's field would be its
	/// base's, and a method that hides another of its parameters would override it. A method of other parameters is an
	/// overload, which <see cref="NameMethods"/> names apart in a target without overloads.
	/// </summary>
	private void RefuseHiding(ISymbol member, SyntaxNode at)
	{
		var type = member.ContainingType;
		if (OutputName(member) is not { } name)
			return;
		var ancestors = new List<INamedTypeSymbol>();
		for (var extended = type.BaseType; extended is not null && IsSource(extended); extended = extended.BaseType)
			ancestors.Add(extended);
		ancestors.AddRange(type.AllInterfaces.Where(IsSource));
		foreach (var ancestor in ancestors)
		{
			foreach (var other in ancestor.GetMembers().Where(other => !other.IsImplicitlyDeclared && OutputName(other) == name))
			{
				if (member is IMethodSymbol method && other is IMethodSymbol overload && !Signature(method).SequenceEqual(Signature(overload)))
					continue;
				var isKept = ancestor.TypeKind == TypeKind.Interface
					? type.TypeKind != TypeKind.Interface && Overrides(member, type.FindImplementationForInterfaceMember(other))
					: Overrides(member, other);
				if (isKept)
					continue;
				Report(at, "member", $"{member.Name} is {name} in the output, as {ancestor.Name}.{other.Name} is, and does not override it. Every target looks a member up by its name, so a derived type takes no name of its base's or its interfaces' but by overriding or implementing the member.");
				return;
			}
		}
	}

	/// <summary>An interface's member is abstract: a default body and a static member have no lowering.</summary>
	private bool IsAbstractMember(MemberDeclarationSyntax member) => member switch
	{
		MethodDeclarationSyntax method => method.Body is null && method.ExpressionBody is null && !method.Modifiers.Any(SyntaxKind.StaticKeyword),
		PropertyDeclarationSyntax property => property.ExpressionBody is null && !property.Modifiers.Any(SyntaxKind.StaticKeyword)
			&& property.AccessorList?.Accessors.All(accessor => accessor.Body is null && accessor.ExpressionBody is null) == true,
		_ => false,
	};

	/// <summary>
	/// The call of the base's constructor that a constructor makes without <c>: base(...)</c>, with the defaults of its
	/// optional parameters, when the base is a class of the sources.
	/// </summary>
	private BaseCall? ImplicitBaseCall(ConstructorDeclarationSyntax declaration)
	{
		if (_type.BaseType is not { } extended || !IsSource(extended)
			|| _model.GetOperation(declaration) is not IConstructorBodyOperation { Initializer: IExpressionStatementOperation { Operation: IInvocationOperation invocation } })
			return null;
		return new BaseCall(Owner(extended, declaration), Signature(invocation.TargetMethod), Arguments(null, invocation.TargetMethod, declaration));
	}

	/// <summary>
	/// Refuses a call in a constructor of a type that may be extended of a member on this that a derived type may override.
	/// C# runs a derived type's field initializers before its base's constructor, and TypeScript and Java after it, so
	/// the override would read another value.
	/// </summary>
	private void RefuseVirtualCalls(ConstructorDeclarationSyntax declaration)
	{
		if (_type.IsSealed)
			return;
		foreach (var name in declaration.DescendantNodes().OfType<SimpleNameSyntax>())
		{
			if (_model.GetSymbolInfo(name).Symbol is not { IsStatic: false, Kind: SymbolKind.Method or SymbolKind.Property } member
				|| !(member.IsVirtual || member.IsAbstract || (OverridesSource(member) && !member.IsSealed)))
				continue;
			var isOnThis = name.Parent is not MemberAccessExpressionSyntax access || access.Name != name || access.Expression is ThisExpressionSyntax;
			if (isOnThis)
				Report(name, "member", $"The constructor calls {member.Name}, which a derived type may override. C# runs a derived type's field initializers before its base's constructor, and TypeScript and Java run them after it.");
		}
	}

	// Type tests and casts

	/// <summary>
	/// The type a type test, <c>as</c> or a cast names, when it and the operand's type are each a class or an interface
	/// of the sources, or null after a refusal.
	/// </summary>
	private TypeReference? Tested(ExpressionSyntax value, TypeSyntax type, SyntaxNode at)
	{
		var tested = _model.GetTypeInfo(type).Type;
		var operand = _model.GetTypeInfo(value).Type;
		if (IsHierarchyType(tested) && IsHierarchyType(operand))
			return Owner((INamedTypeSymbol)tested!, at);
		Report(at, "expression", "A type test, as and a cast of an object are from a class or an interface of the sources to another.");
		return null;
	}

	private static bool IsHierarchyType(ITypeSymbol? type) =>
		type is INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Interface, IsStatic: false, IsGenericType: false } named && IsSource(named) && !IsNative(named);

	private Expr LowerTypeTest(ExpressionSyntax value, TypeSyntax type, SyntaxNode at) =>
		Tested(value, type, at) is { } tested ? new TypeTest(LowerValue(value), tested, PlaceOf(at)) : new Literal(false, IrType.Bool);

	/// <summary><c>x as T</c>, whose operand each target writes twice, so it has no side effect.</summary>
	private Expr LowerTypeAs(ExpressionSyntax value, TypeSyntax type, SyntaxNode at)
	{
		if (Tested(value, type, at) is not { } tested)
			return new NullLiteral(new IrType(Kind.Object, Nullable: true));
		if (!IsPure(value))
			Report(value, "expression", "The object of as is written twice in the output, so it has no side effect.");
		return new TypeAs(LowerValue(value), tested, new IrType(Kind.Object, Reference: tested, Nullable: true), PlaceOf(at));
	}

	/// <summary>
	/// <c>x is T</c>, <c>x is T t</c>, and either with <c>not</c>. A local the pattern declares is declared before the
	/// statement, as one <c>out var</c> declares is, and the test assigns it the object or null.
	/// </summary>
	private Expr LowerPattern(IsPatternExpressionSyntax test)
	{
		var (pattern, negated) = test.Pattern is UnaryPatternSyntax { RawKind: (int)SyntaxKind.NotPattern } not ? (not.Pattern, true) : (test.Pattern, false);
		Expr result;
		switch (pattern)
		{
			case TypePatternSyntax typed:
				result = LowerTypeTest(test.Expression, typed.Type, test);
				break;
			case DeclarationPatternSyntax { Designation: SingleVariableDesignationSyntax single } declared
				when _model.GetDeclaredSymbol(single) is ILocalSymbol local && IsRead(local):
				if (!_hoisted.Contains(local))
					Report(declared, "expression", "A pattern declares its local in a statement of a method's body, which the output declares it before.");
				var type = LocalType(local, single);
				var held = new Name(Rename(local.Name), type);
				var value = LowerTypeAs(test.Expression, declared.Type, test);
				return new Binary(negated ? BinaryOp.Equal : BinaryOp.NotEqual, new Assign(held, value, type), new NullLiteral(type), false, IrType.Bool);
			case DeclarationPatternSyntax declared:
				result = LowerTypeTest(test.Expression, declared.Type, test);
				break;
			default:
				Report(test.Pattern, "expression", "A pattern of is is null, a type or a type with a name, or not one of them.");
				return new Literal(false, IrType.Bool);
		}

		return negated ? new Unary(UnaryOp.Not, result, false, IrType.Bool) : result;
	}

	/// <summary>Whether the member that declares a local names it anywhere after its declaration.</summary>
	private bool IsRead(ILocalSymbol local)
	{
		var declaration = local.DeclaringSyntaxReferences[0].GetSyntax();
		var member = declaration.Ancestors().FirstOrDefault(node => node is MemberDeclarationSyntax or AccessorDeclarationSyntax) ?? declaration;
		var model = compilation.GetSemanticModel(declaration.SyntaxTree);
		return member.DescendantNodes().OfType<IdentifierNameSyntax>().Any(name => SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(name).Symbol, local));
	}

	/// <summary>
	/// A cast between classes and interfaces of the sources: none for a cast to a type the operand's converts to, and
	/// otherwise a cast to a type that derives from it, which may be null when the operand may.
	/// </summary>
	private Expr? LowerObjectCast(CastExpressionSyntax cast, Expr operand)
	{
		var target = _model.GetTypeInfo(cast).Type;
		var from = _model.GetTypeInfo(cast.Expression).Type;
		if (!IsHierarchyType(target) && !IsHierarchyType(from))
			return null;
		if (from is not null && target is not null && compilation.ClassifyConversion(from, target).IsImplicit && IsHierarchyType(target))
			return operand;
		if (Tested(cast.Expression, cast.Type, cast) is not { } tested)
			return Zero;
		return new Cast(operand, new IrType(Kind.Object, Reference: tested, Nullable: operand.Type.Nullable));
	}

	/// <summary>The object of a field: a field of <c>base</c> is the object's own, because the targets have no field of a base apart.</summary>
	private static Expr? FieldTarget(Expr? target) => target is BaseRef reference ? new ThisRef(reference.Type) : target;
}
