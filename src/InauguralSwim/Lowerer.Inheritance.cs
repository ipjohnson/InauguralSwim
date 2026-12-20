using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace InauguralSwim;

/// <summary>
/// The front end's part for interfaces and inheritance: what a type extends and implements, the members a derived type
/// may declare, the call of a base constructor, and <c>is</c>, <c>as</c> and casts of the sources' types.
/// docs/subset/interfaces-and-inheritance.md gives the lowering of each and what is refused.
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
	/// .NET but ReadOnlyCollection, ReadOnlyDictionary and IEqualityComparer, a native one, a generic one of a type argument that Java boxes and one for .NET only are refused, and so is an interface's member whose
	/// implementation the targets do not have as a member that the interface's call reaches.
	/// </summary>
	private (TypeReference? Base, List<TypeReference> Interfaces) Hierarchy(INamedTypeSymbol symbol, IReadOnlyList<TypeDeclarationSyntax> parts)
	{
		var at = (SyntaxNode?)parts.Select(part => part.BaseList).FirstOrDefault(list => list is not null) ?? parts[0];
		// A class that extends Exception, or an exception of .NET that IsBaseException gives, is an exception of each target,
		// which IsException marks.
		TypeReference? extended = null;
		if (symbol is { TypeKind: TypeKind.Class, BaseType: { SpecialType: not SpecialType.System_Object } baseType } && !IsBaseException(baseType))
			extended = Inherited(baseType, at, "class");
		// A type that implements IEquatable of itself has its Equals as a method of its own, which a call reaches without the
		// interface, and C# writes it for a record. IDisposable is what using calls Dispose of, and IComparer<T> and
		// IComparable<T> give Compare and CompareTo, each a method of the class or the struct in the targets.
		var declared = symbol.Interfaces.Where(implemented => !IsSelfEquatable(implemented, symbol) && !IsMethodInterface(implemented, symbol)).ToList();
		var interfaces = declared.Select(implemented => Inherited(implemented, at, "interface")).OfType<TypeReference>().ToList();
		if (symbol.TypeKind is not (TypeKind.Class or TypeKind.Struct))
			return (extended, interfaces);

		foreach (var implemented in symbol.AllInterfaces.Where(IsSource))
		{
			foreach (var member in implemented.GetMembers().Where(member => member is IMethodSymbol { MethodKind: MethodKind.Ordinary } or IPropertySymbol))
			{
				var implementation = ImplementationOf(symbol, member);
				if (implementation is IPropertySymbol property && IsAuto(property))
				{
					Report(at, "member", $"The positional property {property.Name} implements {implemented.Name}.{member.Name}. A positional property is a field in the output, which Java does not call as the interface's getter.");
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

	/// <summary>
	/// Whether an interface of .NET is <c>IDisposable</c>, <c>IComparer&lt;T&gt;</c> or <c>IComparable&lt;T&gt;</c> of a class
	/// or a struct that implements its one method with a public method of its own, which the output keeps without the
	/// interface. A value of the interface's type has no lowering.
	/// </summary>
	private static bool IsMethodInterface(INamedTypeSymbol implemented, INamedTypeSymbol type)
	{
		if (type.TypeKind is not (TypeKind.Class or TypeKind.Struct)
			|| !(IsDisposable(implemented) || IsSystemType(implemented.OriginalDefinition, "IComparable") || (implemented.Name == "IComparer" && implemented.ContainingNamespace.ToDisplayString() == "System.Collections.Generic"))
			|| implemented.TypeArguments.Length > 1 || implemented.GetMembers() is not [IMethodSymbol member])
			return false;
		return type.FindImplementationForInterfaceMember(member) is IMethodSymbol { MethodKind: MethodKind.Ordinary, DeclaredAccessibility: Accessibility.Public } implementation
			&& IsSource(implementation.ContainingType);
	}

	/// <summary>Whether an interface is <c>System.IEquatable&lt;T&gt;</c> of the type that implements it.</summary>
	private static bool IsSelfEquatable(INamedTypeSymbol implemented, INamedTypeSymbol type) =>
		implemented is { Name: "IEquatable", TypeArguments: [var self] } && IsSystemType(implemented.OriginalDefinition, "IEquatable") && SymbolEqualityComparer.Default.Equals(self, type);

	/// <summary>Whether a member is the <c>Equals(T)</c> of a class's <c>IEquatable&lt;T&gt;</c> of itself.</summary>
	private static bool IsEquatableEquals(ISymbol member) =>
		member is IMethodSymbol { Name: "Equals", ContainingType: { } type } method
		&& type.Interfaces.FirstOrDefault(implemented => IsSelfEquatable(implemented, type)) is { } equatable
		&& SymbolEqualityComparer.Default.Equals(type.FindImplementationForInterfaceMember(equatable.GetMembers("Equals")[0]), method);

	private TypeReference? Inherited(INamedTypeSymbol type, SyntaxNode at, string what)
	{
		// IEqualityComparer<T> is the interface of the feature key_comparer, whose Equals and GetHashCode the class's own implement.
		if (IsEqualityComparer(type) && FeatureClass(type) is { } comparer)
			type = comparer;
		if (IsReadOnlyBase(type) && what == "class")
			return ReadOnlyBase(type, at);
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
	/// Whether a class of .NET is <c>ReadOnlyCollection&lt;T&gt;</c> or <c>ReadOnlyDictionary&lt;TKey, TValue&gt;</c>, which
	/// a class of the sources may extend.
	/// </summary>
	private static bool IsReadOnlyBase(ITypeSymbol? type) => IsReadOnlyCollection(type) || IsReadOnlyDictionary(type);

	private static bool IsReadOnlyDictionary(ITypeSymbol? type) =>
		type is INamedTypeSymbol { Arity: 2, Name: "ReadOnlyDictionary" } named && InNamespace(named.OriginalDefinition, "System.Collections.ObjectModel");

	/// <summary>
	/// The class of the hand-written feature read_only_list or read_only_map that a class of the sources extends for
	/// <c>ReadOnlyCollection&lt;T&gt;</c> or <c>ReadOnlyDictionary&lt;TKey, TValue&gt;</c>: a view of the list or the map
	/// its constructor takes, which is each target's list or map, so the class converts to a list or a dictionary type as
	/// the value it is, and a type test of such a value finds it. A key of the map is a key of a dictionary.
	/// </summary>
	private TypeReference ReadOnlyBase(INamedTypeSymbol type, SyntaxNode at)
	{
		if (IsReadOnlyCollection(type))
			return new TypeReference("ReadOnlyList", "", false, Feature: "read_only_list") { Arguments = [Map(type.TypeArguments[0], at)] };
		RefuseKey(type.TypeArguments[0], "a key of a dictionary", at);
		return new TypeReference("ReadOnlyMap", "", false, Feature: "read_only_map") { Arguments = [MapKey(type.TypeArguments[0], at), Map(type.TypeArguments[1], at)] };
	}

	/// <summary>
	/// The call of the constructor of <see cref="ReadOnlyBase"/> with the list or the dictionary that C#'s base call gives,
	/// which the view holds without a copy, as .NET's does. Another argument is refused.
	/// </summary>
	private BaseCall ReadOnlyBaseCall(IMethodSymbol called, ArgumentListSyntax? list, SyntaxNode at)
	{
		var owner = ReadOnlyBase(called.ContainingType, at);
		if (list?.Arguments is not [{ NameColon: null, Expression: var given }]
			|| !(IsReadOnlyCollection(called.ContainingType) ? IsList(_model.GetTypeInfo(given).Type) : IsDictionary(_model.GetTypeInfo(given).Type)))
		{
			Report(at, "call", $"The base {called.ContainingType.Name} is made with one {(IsReadOnlyCollection(called.ContainingType) ? "list" : "dictionary")}, which it wraps.");
			return new BaseCall(owner, Signature(called), []);
		}

		return new BaseCall(owner, Signature(called), [LowerValue(given)]);
	}

	/// <summary>
	/// Whether a type test names a class of the sources that extends <c>ReadOnlyCollection&lt;T&gt;</c> on a value of a list
	/// type of <c>T</c>, or one that extends <c>ReadOnlyDictionary&lt;TKey, TValue&gt;</c> on a value of a dictionary type
	/// of the same keys and values, which the class's object is in every target.
	/// </summary>
	private static bool IsViewTest(ITypeSymbol? value, ITypeSymbol? tested) => ReadOnlyBaseOf(tested) switch
	{
		{ } list when IsReadOnlyCollection(list) => IsList(value) && IsOneType(((INamedTypeSymbol)value!).TypeArguments[0], list.TypeArguments[0]),
		{ } map => IsDictionary(value) && ((INamedTypeSymbol)value!).TypeArguments.Zip(map.TypeArguments).All(pair => IsOneType(pair.First, pair.Second)),
		null => false,
	};

	/// <summary>
	/// The <c>ReadOnlyCollection&lt;T&gt;</c> or <c>ReadOnlyDictionary&lt;TKey, TValue&gt;</c> a class of the sources
	/// extends, or null.
	/// </summary>
	private static INamedTypeSymbol? ReadOnlyBaseOf(ITypeSymbol? type)
	{
		for (var at = type as INamedTypeSymbol; at is not null && (IsSource(at) || IsReadOnlyBase(at)); at = at.BaseType)
		{
			if (IsReadOnlyBase(at))
				return at;
		}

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
		IMethodSymbol { OverriddenMethod: { } overridden } => OutputOverridden(overridden) is { } declared && IsSource(declared),
		IPropertySymbol { OverriddenProperty: { } overridden } => IsSource(overridden),
		_ => false,
	};

	/// <summary>
	/// The method that an override overrides in the output: the overridden one, or the one it overrides in its turn when C#
	/// wrote it for a record, as a record's <c>ToString</c>, which the output does not declare.
	/// </summary>
	private static IMethodSymbol? OutputOverridden(IMethodSymbol? overridden)
	{
		while (overridden is { IsImplicitlyDeclared: true })
			overridden = overridden.OverriddenMethod;
		return overridden;
	}

	private static bool Implements(ISymbol member) =>
		member.ContainingType is { } type
		&& type.AllInterfaces.SelectMany(implemented => implemented.GetMembers()).Any(other => Overrides(member, ImplementationOf(type, other)));

	/// <summary>
	/// The member of a type that implements an interface's member in the output: the one C# finds, or the member that an
	/// explicit implementation forwards to, as <see cref="Forwarded"/> gives it.
	/// </summary>
	private static ISymbol? ImplementationOf(INamedTypeSymbol type, ISymbol member)
	{
		var found = type.FindImplementationForInterfaceMember(member);
		return found is not null && Forwarded(found) is { } forwarded ? forwarded : found;
	}

	/// <summary>
	/// The member that an explicit interface implementation forwards to, or null for another member. It forwards when its
	/// body calls a method of this with its own parameters in their order, or reads a property of this, of the interface
	/// member's name, parameters and type, and not private. That member implements the interface's in the output, where a
	/// type has one member of a name.
	/// </summary>
	private static ISymbol? Forwarded(ISymbol implementation)
	{
		if (implementation.DeclaringSyntaxReferences is not [var reference] || implementation.ContainingAssembly is not ISourceAssemblySymbol assembly)
			return null;
		var (implemented, value) = (implementation, reference.GetSyntax()) switch
		{
			(IMethodSymbol { MethodKind: MethodKind.ExplicitInterfaceImplementation, ExplicitInterfaceImplementations: [var method] }, MethodDeclarationSyntax declaration) =>
				((ISymbol)method, declaration.ExpressionBody?.Expression ?? declaration.Body?.Statements switch
				{
					[ReturnStatementSyntax { Expression: { } returned }] => returned,
					[ExpressionStatementSyntax { Expression: var called }] => called,
					_ => null,
				}),
			(IPropertySymbol { ExplicitInterfaceImplementations: [{ SetMethod: null } property] }, PropertyDeclarationSyntax declaration) =>
				(property, declaration.ExpressionBody?.Expression),
			_ => (null, null),
		};
		if (implemented is null || value is null)
			return null;
		var callee = value is InvocationExpressionSyntax invocation ? invocation.Expression : value;
		if (!(callee is IdentifierNameSyntax || callee is MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax }))
			return null;
		var model = assembly.Compilation.GetSemanticModel(reference.SyntaxTree);
		var target = model.GetSymbolInfo(callee).Symbol;
		if (target is null || target.IsStatic || target.Name != implemented.Name || target.DeclaredAccessibility == Accessibility.Private)
			return null;
		return (implementation, target, value) switch
		{
			(IMethodSymbol method, IMethodSymbol { MethodKind: MethodKind.Ordinary, IsGenericMethod: false } called, InvocationExpressionSyntax { ArgumentList.Arguments: var arguments })
				when SymbolEqualityComparer.Default.Equals(method.ReturnType, called.ReturnType) && method.Parameters.Length == called.Parameters.Length && arguments.Count == method.Parameters.Length
				&& method.Parameters.Zip(called.Parameters, arguments).All(each => each.Second.RefKind == RefKind.None && each.Third is { NameColon: null, RefKindKeyword.RawKind: 0 }
					&& SymbolEqualityComparer.Default.Equals(each.First.Type, each.Second.Type)
					&& SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(each.Third.Expression).Symbol, each.First)) => called,
			(IPropertySymbol property, IPropertySymbol { IsIndexer: false, ExplicitInterfaceImplementations: [] } read, not InvocationExpressionSyntax)
				when SymbolEqualityComparer.Default.Equals(property.Type, read.Type) => read,
			_ => null,
		};
	}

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
					? type.TypeKind != TypeKind.Interface && Overrides(member, ImplementationOf(type, other))
					: Overrides(member, other);
				if (isKept)
					continue;
				Report(at, "member", $"{member.Name} is {name} in the output, as {ancestor.Name}.{other.Name} is, and does not override it. Every target looks a member up by its name, so a derived type takes no name of its base's or its interfaces' but by overriding or implementing the member.");
				return;
			}
		}

		if (member is IFieldSymbol && ancestors.Where(ancestor => ancestor.TypeKind != TypeKind.Interface).SelectMany(ancestor => ancestor.GetMembers().OfType<IPropertySymbol>())
			.FirstOrDefault(property => IsBacked(property) && BackingName(property) == name) is { } held)
			Report(at, "member", $"{member.Name} is the field of {held.ContainingType.Name}.{held.Name} in the output. Every target looks a field up by its name, so a derived type's would be its base's.");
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
	/// The base's constructor that C# calls without arguments from a type that declares no call of one, or null: of those
	/// the type may call whose parameters are each optional or <c>params</c>, the one of the fewest parameters.
	/// </summary>
	private IMethodSymbol? DefaultBaseConstructor(INamedTypeSymbol type, INamedTypeSymbol extended) =>
		extended.InstanceConstructors
			.Where(constructor => constructor.Parameters.All(parameter => parameter.IsOptional || parameter.IsParams) && _model.Compilation.IsSymbolAccessibleWithin(constructor, type))
			.OrderBy(constructor => constructor.Parameters.Length)
			.ThenBy(constructor => constructor.Parameters.Any(parameter => parameter.IsParams))
			.FirstOrDefault();

	/// <summary>
	/// The constructor of a class that declares none and whose base is a class of the sources with a constructor of
	/// parameters, which calls the base's with their defaults, or null. The output's class would take the base's
	/// parameters in TypeScript, and Dart and Java would call a base constructor without arguments.
	/// </summary>
	private ConstructorDecl? DefaultConstructor(INamedTypeSymbol symbol, SyntaxNode at)
	{
		if (symbol is not { TypeKind: TypeKind.Class, IsStatic: false, BaseType: { } extended } || !IsSource(extended)
			|| !symbol.InstanceConstructors.All(constructor => constructor.IsImplicitlyDeclared)
			|| DefaultBaseConstructor(symbol, extended) is not { Parameters.Length: > 0 } called)
			return null;
		return new ConstructorDecl([], [], [new BaseCall(Owner(extended, at), Signature(called), Arguments(null, called, at))], PlaceOf(at));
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

			// A property without a setter that the constructor assigns is its field, which no override reaches.
			var written = name.Parent is MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } self && self.Name == name ? self : (ExpressionSyntax)name;
			if (member is IPropertySymbol { SetMethod: null } property && IsBacked(property) && written.Parent is AssignmentExpressionSyntax assignment && assignment.Left == written)
				continue;
			var isOnThis = name.Parent is not MemberAccessExpressionSyntax access || access.Name != name || access.Expression is ThisExpressionSyntax;
			if (isOnThis)
				Report(name, "member", $"The constructor calls {member.Name}, which a derived type may override. C# runs a derived type's field initializers before its base's constructor, and TypeScript and Java run them after it.");
		}
	}

	// Type tests and casts

	/// <summary>
	/// The type a type test, <c>as</c> or a cast names, when it is a class or an interface of the sources and the
	/// operand's type is one too or <c>object</c>, or null after a refusal.
	/// </summary>
	private TypeReference? Tested(ExpressionSyntax value, TypeSyntax type, SyntaxNode at)
	{
		var tested = _model.GetTypeInfo(type).Type;
		var operand = _model.GetTypeInfo(value).Type;
		if (IsHierarchyType(tested) && (IsHierarchyType(operand) || IsObject(operand) || IsViewTest(operand, tested)))
			return Owner((INamedTypeSymbol)tested!, at);
		Report(at, "expression", TypeTestRefusal(operand, tested));
		return null;
	}

	private static bool IsHierarchyType(ITypeSymbol? type) =>
		type is INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Interface, IsStatic: false, IsGenericType: false } named && IsSource(named) && !IsNative(named);

	private Expr LowerTypeTest(ExpressionSyntax value, TypeSyntax type, SyntaxNode at) =>
		LowerPatternValue(value, at, false, false, (tested, _) => TypeOnly(tested, _model.GetTypeInfo(value).Type, type, at));

	/// <summary>
	/// <c>x as T</c>, whose operand each target writes twice. An operand with a side effect is read into a local before
	/// the statement, where that keeps C#'s order.
	/// </summary>
	private Expr LowerTypeAs(ExpressionSyntax value, TypeSyntax type, SyntaxNode at)
	{
		if (IsObject(_model.GetTypeInfo(value).Type) && _model.GetTypeInfo(type).Type is { SpecialType: SpecialType.System_String } text)
		{
			if (!IsPure(value))
				Report(value, "expression", "The object of as is written twice in the output, so it has no side effect.");
			var operand = LowerValue(value);
			var result = IrType.String with { Nullable = true };
			return new Conditional(new Intrinsic(IntrinsicKind.IsString, [operand], IrType.Bool), new Cast(operand, result), new NullLiteral(result), result);
		}

		if (Tested(value, type, at) is not { } tested)
			return new NullLiteral(new IrType(Kind.Object, Nullable: true));
		return new TypeAs(HeldOnce(value, "The object of as"), tested, new IrType(Kind.Object, Reference: tested, Nullable: true), PlaceOf(at));
	}

	/// <summary>
	/// A value that the output writes twice: as it is when it has no side effect, or read into a local before the statement
	/// when that keeps C#'s order. Refused with the rule <c>expression</c> otherwise, as <paramref name="what"/>.
	/// </summary>
	private Expr HeldOnce(ExpressionSyntax value, string what)
	{
		var lowered = LowerValue(value);
		if (IsPure(value))
			return lowered;
		if (_before is not null && Hoists(value))
			return Held(lowered);
		Report(value, "expression", $"{what} is written twice in the output, so it has no side effect, or it is read into a local before its statement, which here would change what runs first.");
		return lowered;
	}

	/// <summary>Whether the member that declares a local names it anywhere after its declaration.</summary>
	private bool IsRead(ILocalSymbol local)
	{
		var declaration = local.DeclaringSyntaxReferences[0].GetSyntax();
		var member = declaration.Ancestors().FirstOrDefault(node => node is MemberDeclarationSyntax or AccessorDeclarationSyntax) ?? declaration;
		var model = Model(declaration.SyntaxTree);
		return member.DescendantNodes().OfType<IdentifierNameSyntax>().Any(name => SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(name).Symbol, local));
	}

	/// <summary>
	/// A cast between classes and interfaces of the sources: none for a cast to a type the operand's converts to, and
	/// otherwise a cast to a type that derives from it, which may be null when the operand may. A cast to <c>object</c> is
	/// none, and one from <c>object</c> to a string, a bool or a double is the output's cast.
	/// </summary>
	private Expr? LowerObjectCast(CastExpressionSyntax cast, Expr operand)
	{
		var target = _model.GetTypeInfo(cast).Type;
		var from = _model.GetTypeInfo(cast.Expression).Type;
		if (IsObject(target) && from is not null)
		{
			if (!IsHeldByObject(from))
				Report(cast, "object", $"An object holds a reference, a string, a double or a bool, and not a {Display(from)}.");
			return operand;
		}

		if (IsObject(from) && ObjectCast(operand, target, cast) is { } unboxed)
			return unboxed;

		// The copy of MemberwiseClone is of its class already, and Java's -Xlint refuses a cast to it.
		if (IsObject(from) && IsHierarchyType(target) && operand.Type is { Kind: Kind.Object, Reference: { } made } && made == Owner((INamedTypeSymbol)target!, cast))
			return operand;
		if (!IsHierarchyType(target) && !IsHierarchyType(from))
			return null;
		if (from is not null && target is not null && Compilation.ClassifyConversion(from, target).IsImplicit && IsHierarchyType(target))
			return operand;
		if (Tested(cast.Expression, cast.Type, cast) is not { } tested)
			return Zero;
		return new Cast(operand, new IrType(Kind.Object, Reference: tested, Nullable: operand.Type.Nullable));
	}

	/// <summary>The object of a field: a field of <c>base</c> is the object's own, because the targets have no field of a base apart.</summary>
	private static Expr? FieldTarget(Expr? target) => target is BaseRef reference ? new ThisRef(reference.Type) : target;
}
