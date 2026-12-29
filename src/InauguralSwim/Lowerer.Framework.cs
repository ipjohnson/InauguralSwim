using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

internal sealed partial class Lowerer
{
	private const string ArraySortFeature = "array_sort";
	private const string ArrayIndexOfFeature = "array_index_of";
	private const string ArrayBinarySearchFeature = "array_binary_search";
	private const string SpanIndexOfFeature = "span_index_of";
	private const string SpanTryCopyToFeature = "span_try_copy_to";
	private const string SpanSequenceFeature = "span_sequence";
	private const string HashCodeCombineFeature = "hash_code_combine";
	private const string BinaryPrimitivesFeature = "binary_primitives";

	// The reads of BinaryPrimitives that the feature binary_primitives has.
	private static readonly HashSet<string> BinaryReads =
	[
		"ReadInt16LittleEndian", "ReadInt16BigEndian", "ReadUInt16LittleEndian", "ReadUInt16BigEndian", "ReadUInt32LittleEndian", "ReadUInt32BigEndian",
	];

	// The functions of Math whose results IEEE 754 does not fix, which each engine computes its own way.
	private static readonly HashSet<string> EngineMath =
	[
		"Sin", "Cos", "Tan", "Asin", "Acos", "Atan", "Atan2", "Sinh", "Cosh", "Tanh", "Asinh", "Acosh", "Atanh", "SinCos",
		"Exp", "Log", "Log2", "Log10", "Pow", "Cbrt",
	];

	// The functions of EngineMath that JsMath of InauguralSwim.Portable declares, which give V8's results in every target.
	internal static readonly HashSet<string> PortableMath = ["Sin", "Cos", "Tan", "Asin", "Acos", "Atan", "Atan2", "Log", "Log2", "Log10", "Pow"];

	/// <summary>The refusal of a function of <see cref="EngineMath"/>, which names the function of JsMath that replaces it.</summary>
	internal static string EngineMathText(string name) =>
		$"Math.{name} gives results that differ between the engines of the targets, so it has no lowering. " + (PortableMath.Contains(name)
			? $"Call JsMath.{name} of the package InauguralSwim.Portable, which gives V8's result in every target."
			: $"The package InauguralSwim.Portable has no JsMath.{name}, so call a port of it written in the subset.");

	private static bool IsSystemType(INamedTypeSymbol? type, string name) =>
		type is { ContainingType: null } && type.Name == name && type.ContainingNamespace is { Name: "System", ContainingNamespace.IsGlobalNamespace: true };

	/// <summary>
	/// <c>RuntimeHelpers.GetHashCode</c> of an object of a class, an interface, a delegate, an array or a list, whose
	/// identity every target keeps. The hash is the target's, as .NET's differs from run to run. A string, a value and a
	/// value type, whose boxes have no identity the targets keep, are refused with the rule <c>call</c>.
	/// </summary>
	private Expr IdentityHash(InvocationExpressionSyntax invocation)
	{
		if (invocation.ArgumentList.Arguments is not [{ NameColon: null, Expression: var argument }]
			|| _model.GetTypeInfo(argument).Type is not { IsReferenceType: true, SpecialType: not (SpecialType.System_String or SpecialType.System_Object) } type
			|| type.TypeKind is TypeKind.TypeParameter)
		{
			Report(invocation, "call", "RuntimeHelpers.GetHashCode hashes an object of a class, an interface, a delegate, an array or a list, whose identity every target keeps.");
			return Zero;
		}

		return new Intrinsic(IntrinsicKind.IdentityHash, [LowerValue(argument)], IrType.Int);
	}

	/// <summary>
	/// <c>Enum.GetValues&lt;T&gt;()</c> of an enum of the sources: a new array of the value of each of its names, in the
	/// order of the values as unsigned numbers, as .NET gives them.
	/// </summary>
	private Expr EnumValues(INamedTypeSymbol type, InvocationExpressionSyntax invocation)
	{
		var values = type.GetMembers().OfType<IFieldSymbol>().Where(field => field.HasConstantValue)
			.Select(field => System.Convert.ToInt64(field.ConstantValue, System.Globalization.CultureInfo.InvariantCulture))
			.OrderBy(value => unchecked((ulong)value))
			.Select(value => (Expr)new Literal(unchecked((int)value), IrType.Int));
		return new ArrayLiteral([.. values], Map(_model.GetTypeInfo(invocation).Type, invocation));
	}

	/// <summary>
	/// <c>LazyInitializer.EnsureInitialized(ref x, factory)</c>, which is <c>x ??= factory()</c> and gives <c>x</c>. A
	/// lambda without parameters whose body is an expression is that expression, which runs only when <c>x</c> is null. The
	/// subset has no threads, so the factory runs once, as .NET's does when one thread reads <c>x</c>.
	/// </summary>
	private Expr EnsureInitialized(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (invocation.ArgumentList.Arguments is not [{ NameColon: null, Expression: var target }, { NameColon: null, Expression: var factory }])
		{
			Report(invocation, "call", "LazyInitializer.EnsureInitialized takes its target and its factory in order, without names.");
			return Zero;
		}

		if (!IsPure(target) || (_model.GetSymbolInfo(target).Symbol is IPropertySymbol { IsIndexer: false } property && IsSource(property) && !IsAuto(property)))
			Report(target, "call", "The target of LazyInitializer.EnsureInitialized is read and written in the output, so it has no side effect and is a local, a parameter, a field, an auto-property or an element.");
		var type = Map(method.ReturnType, invocation);
		var place = LowerTarget(target);
		var made = Unwrap(factory) switch
		{
			ParenthesizedLambdaExpressionSyntax { ParameterList.Parameters: [], ExpressionBody: { } body } => LowerCopy(body),
			LambdaExpressionSyntax => null,
			var other => new Invoke(LowerValue(other), [], type),
		};
		if (made is null)
		{
			Report(factory, "call", "The factory of LazyInitializer.EnsureInitialized is a lambda without parameters whose body is an expression, or a delegate.");
			return Zero;
		}

		return new Assign(place, new Coalesce(place, made, type, PlaceOf(invocation)), type, HasPlace(place) ? PlaceOf(invocation) : null);
	}

	/// <summary>
	/// A call of a member of .NET that the lowerer writes itself, because a binding cannot: <c>object.ReferenceEquals</c>,
	/// <c>Array.Empty</c>, <c>RuntimeHelpers.IsReferenceOrContainsReferences</c>, and <c>Array.IndexOf</c>,
	/// <c>Array.BinarySearch</c>, <c>MemoryExtensions.BinarySearch</c>, <c>Array.Sort</c>, <c>MemoryExtensions.Sort</c> and
	/// <c>HashCode.Combine</c>, which are generic and call a method of a feature of C#, and <c>double.Parse</c>,
	/// <c>double.TryParse</c> and the reads of <c>BinaryPrimitives</c>, which take a span, and the members of numbers and
	/// enums of <see cref="LowerNumber"/>. <c>Array.Resize</c>, <c>ArgumentNullException.ThrowIfNull</c>,
	/// <c>Array.Clone</c>, and <c>CollectionExtensions.AddRange</c> and <c>CopyTo</c> of a span are refused here, where they
	/// are not a statement of their own or the operand of a cast. <c>Array.AsReadOnly</c> is a view of the array as a list,
	/// and <c>Array.Exists</c>, <c>TrueForAll</c> and <c>Reverse</c> are the list's members on it. Null for any other
	/// member.
	/// </summary>
	private Expr? LowerFramework(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (LowerNumber(invocation, method) is { } number)
			return number;
		var owner = method.ContainingType;
		var isArray = IsSystemType(owner, "Array");
		switch (method.Name)
		{
			case "ReferenceEquals" when owner.SpecialType == SpecialType.System_Object:
				return ReferenceEquality(invocation);
			case "Equals" when owner.SpecialType == SpecialType.System_Object && method is { IsStatic: true, Parameters.Length: 2 }:
				return LowerObjectEquals(invocation);
			case "MemberwiseClone" when owner.SpecialType == SpecialType.System_Object:
				return LowerMemberwiseClone(invocation);
			case "GetLength" when isArray && LowerMatrixGetLength(invocation) is { } length:
				return length;
			case "Empty" when isArray && method.IsGenericMethod:
				var type = Map(method.ReturnType, invocation);
				return type.Element is Kind.Char or Kind.Int or Kind.Byte or Kind.Double ? new Intrinsic(IntrinsicKind.EmptyArray, [], type) : new NewArray(Zero, type);
			case "IndexOf" or "LastIndexOf" when isArray:
				return IndexOf(invocation, method);
			case "Exists" or "TrueForAll" or "Reverse" when isArray:
				return ArrayAsListCall(invocation, method);
			case "BinarySearch" when isArray:
				return BinarySearch(invocation, method);
			case "IsReferenceOrContainsReferences" when IsRuntimeHelpers(owner) && method is { IsGenericMethod: true, TypeArguments: [var held] }:
				return ReferencesTest(held, invocation);
			case "GetHashCode" when owner is { Name: "RuntimeHelpers", ContainingNamespace.Name: "CompilerServices" } && method.Parameters is [{ Type.SpecialType: SpecialType.System_Object }]:
				return IdentityHash(invocation);
			case "GetValues" when IsSystemType(owner, "Enum") && method is { IsGenericMethod: true, Parameters: [], TypeArguments: [INamedTypeSymbol { TypeKind: TypeKind.Enum } enumType] }
				&& IsSource(enumType):
				return EnumValues(enumType, invocation);
			case "EnsureInitialized" when owner is { Name: "LazyInitializer", ContainingNamespace: { Name: "Threading", ContainingNamespace.Name: "System" } }
				&& method.Parameters is [{ RefKind: RefKind.Ref }, { Type: INamedTypeSymbol { Name: "Func" } }]:
				return EnsureInitialized(invocation, method);
			case "Concat" when owner.SpecialType == SpecialType.System_String:
				return StringConcat(invocation, method);
			case "Create" when owner is { Name: "SearchValues", Arity: 0, ContainingNamespace: { Name: "Buffers", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } } }:
				return LowerSearchValuesCreate(invocation, method);
			case "ToLowerInvariant" or "ToUpperInvariant" when IsSystemType(owner, "MemoryExtensions"):
				return SpanCase(invocation, method);
			case var _ when IsSystemType(owner, "MemoryExtensions") && CharSpanMember(method) is { } member:
				return CharSpanCall(invocation, method, member, null, null);
			case "IndexOf" or "Contains" when IsSystemType(owner, "MemoryExtensions"):
				return SpanIndexOf(invocation, method);
			case "IndexOfAny" when IsSystemType(owner, "MemoryExtensions"):
				return SpanIndexOfAny(invocation, method);
			case "BinarySearch" when IsSystemType(owner, "MemoryExtensions"):
				return SpanBinarySearch(invocation, method);
			case "StartsWith" or "EndsWith" or "SequenceEqual" when IsSystemType(owner, "MemoryExtensions"):
				return SpanSequence(invocation, method);
			case "AsMemory" when IsSystemType(owner, "MemoryExtensions") && (method.ReducedFrom ?? method).Parameters[0].Type.SpecialType == SpecialType.System_String:
				return LowerAsMemory(invocation, method);
			case "AsMemory" when IsSystemType(owner, "MemoryExtensions"):
				Report(
					invocation, "type",
					"AsMemory of an array makes a Memory<T>, which has no lowering. AsMemory of a string makes a ReadOnlyMemory<char>, the struct of the feature char_memory. A Memory<T> is a span that a field or a collection holds past its statement, and the output's span is the array, offset and length of a local, a parameter or a field of a ref struct. Hold the string or the array, and the offset and length.");
				return Zero;
			case "Sort" when isArray || IsSystemType(owner, "MemoryExtensions"):
				return Sort(invocation, method);
			case "Combine" when IsSystemType(owner, "HashCode"):
				return CombineHashes(invocation, method);
			case var _ when IsBinaryPrimitives(owner):
				return BinaryRead(invocation, method);
			case "Parse" or "TryParse" when owner.SpecialType == SpecialType.System_Double:
				return ParseDouble(invocation, method);
			case "ToString" or "TryFormat" when owner.SpecialType == SpecialType.System_Double:
				return FormatDouble(invocation, method);
			case "Resize" when isArray:
				Report(invocation, "call", "Array.Resize is a statement of its own.");
				return Zero;
			case "ThrowIfNull" when IsSystemType(owner, "ArgumentNullException"):
				Report(invocation, "call", "ArgumentNullException.ThrowIfNull is a statement of its own.");
				return Zero;
			case "AsReadOnly" when isArray && invocation.ArgumentList.Arguments is [{ Expression: var array }]:
				return ArrayAsReadOnly(array, method, invocation);
			case "AddRange" or "CopyTo" when IsSpanListCall(method):
				Report(invocation, "call", $"{method.Name} of a span is a statement of its own.");
				return Zero;
			case var name when ThrowIfTest(method) is not null:
				Report(invocation, "call", $"{owner.Name}.{name} is a statement of its own.");
				return Zero;
			case "Clone" when isArray:
				Report(invocation, "call", "Array.Clone gives an object, so it is the operand of a cast to the array's type, as (int[])values.Clone().");
				return Zero;
			case var name when IsSystemType(owner, "Math") && EngineMath.Contains(name):
				Report(invocation, "call", EngineMathText(name));
				return Zero;
		}

		return null;
	}

	/// <summary>
	/// Lowers framework calls that need statement lowering, including span <c>AddRange</c> and
	/// <c>ArrayPool&lt;T&gt;.Shared.Return</c>. Returns false for other calls.
	/// </summary>
	private bool LowerFrameworkStatement(InvocationExpressionSyntax invocation, List<Stmt> into)
	{
		if (_model.GetSymbolInfo(invocation).Symbol is not IMethodSymbol method || bindings.Of(method) is not null)
			return false;
		if (method.Name == "Resize" && IsSystemType(method.ContainingType, "Array"))
		{
			Resize(invocation, into);
			return true;
		}

		if (IsSpanListCall(method))
		{
			LowerSpanListCall(invocation, method, into);
			return true;
		}

		if (LowerArrayPoolReturn(invocation, method, into))
			return true;

		if (method.Name == "ThrowIfNull" && IsSystemType(method.ContainingType, "ArgumentNullException") && method.Parameters is [{ Type.SpecialType: SpecialType.System_Object }, ..])
		{
			ThrowIfNull(invocation, method, into);
			return true;
		}

		if (ThrowIfTest(method) is { } test)
		{
			ThrowIf(invocation, method, test, into);
			return true;
		}

		return false;
	}

	/// <summary>
	/// <c>(T[])a.Clone()</c>, a new array of the same elements, or null when the cast is not of the clone of an array to its
	/// own type.
	/// </summary>
	private Expr? LowerClone(CastExpressionSyntax cast)
	{
		if (Unwrap(cast.Expression) is not InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Expression: var source }, ArgumentList.Arguments.Count: 0 } call
			|| _model.GetSymbolInfo(call).Symbol is not IMethodSymbol { Name: "Clone" } clone || !IsSystemType(clone.ContainingType, "Array"))
			return null;
		var type = _model.GetTypeInfo(source).Type;
		if (type is not IArrayTypeSymbol || !SymbolEqualityComparer.Default.Equals(type, _model.GetTypeInfo(cast).Type))
		{
			Report(cast, "call", "The clone of an array is cast to the array's own type.");
			return Zero;
		}

		var array = LowerValue(source);
		return new Intrinsic(IntrinsicKind.Clone, [array], array.Type with { Nullable = false });
	}

	/// <summary>
	/// <c>s.ToArray()</c> of a span, a new array of its elements. An element of a struct that is not readonly is refused,
	/// because the new array would share each struct with the span's. A span over a string is copied from the string once.
	/// </summary>
	private Expr LowerSpanToArray(InvocationExpressionSyntax invocation, ExpressionSyntax span, ITypeSymbol element)
	{
		if (IsCopiedElement(element))
		{
			Report(invocation, "struct-copy", $"ToArray of a span of {StructText(element)} has no lowering. Each element is an object of its own in the output, so write a loop that copies each.");
			return Zero;
		}

		return NewArrayOf(KindedSpanOf(span));
	}

	/// <summary>A new array of a span's elements.</summary>
	private Expr NewArrayOf(Triple span) => Dispatched([span], [], (_, kinded) => kinded[0] is var held && IsOverText(held)
		? CharsOf(held).Array
		: new Intrinsic(IntrinsicKind.CopyOfRange, [held.Array, held.Offset, held.Count], held.Array.Type with { Nullable = false }));

	/// <summary>Whether two references are of one object: of a class, an interface, a delegate or an array, or null.</summary>
	private Expr ReferenceEquality(InvocationExpressionSyntax invocation)
	{
		var operands = new List<Expr>();
		foreach (var argument in invocation.ArgumentList.Arguments)
		{
			var type = _model.GetTypeInfo(argument.Expression).Type;
			if (type is not null && (type.IsValueType || type.SpecialType is SpecialType.System_String or SpecialType.System_Object || type is ITypeParameterSymbol))
			{
				Report(
					argument, "call",
					$"object.ReferenceEquals compares objects of classes, interfaces, delegates and arrays. A {type.ToDisplayString()} has no identity that every target keeps.");
				return Zero;
			}

			operands.Add(LowerValue(argument.Expression));
		}

		return new Intrinsic(IntrinsicKind.Same, operands, IrType.Bool);
	}

	/// <summary>
	/// <c>Array.IndexOf</c> and <c>Array.LastIndexOf</c> of an array of int, double, char, string, bool or an enum, which
	/// call the feature array_index_of, an enum's as an array of ints, and <c>Array.IndexOf</c> of a class of the sources that is not a record and does not override
	/// <c>Equals</c>, which .NET compares by reference: <c>FindIndex</c> of the feature with a lambda of whether each element
	/// is the value.
	/// </summary>
	private Expr IndexOf(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (method is { Name: "IndexOf", IsGenericMethod: true, TypeArguments: [INamedTypeSymbol { TypeKind: TypeKind.Class, IsRecord: false } held] } && IsSource(held) && !OverridesEquals(held))
			return ObjectIndexOf(invocation, method, held);
		// An enum is its int in the output, so an array of enums is searched as an array of ints.
		if (method is { IsGenericMethod: true, TypeArguments: [INamedTypeSymbol { TypeKind: TypeKind.Enum } named] })
		{
			var whole = Compilation.GetSpecialType(SpecialType.System_Int32);
			List<ITypeSymbol> types = [Compilation.CreateArrayTypeSymbol(whole), whole, .. method.Parameters.Skip(2).Select(parameter => parameter.Type)];
			return FeatureMethod(ArrayIndexOfFeature, method, types, Arguments(invocation.ArgumentList, method, invocation), invocation);
		}

		if (method is not { IsGenericMethod: true, TypeArguments: [var element] }
			|| element.SpecialType is not (SpecialType.System_Int32 or SpecialType.System_Double or SpecialType.System_Char or SpecialType.System_String or SpecialType.System_Boolean))
		{
			Report(
				invocation, "call",
				$"Array.{method.Name} takes an array of int, double, char, string, bool or an enum, whose Equals every target has, and IndexOf an array of a class of the sources that is not a record and does not override Equals, which .NET compares by reference. "
				+ "Search another array with == in a loop.");
			return Zero;
		}

		return FeatureMethod(ArrayIndexOfFeature, method, [.. method.Parameters.Select(parameter => parameter.Type)], Arguments(invocation.ArgumentList, method, invocation), invocation);
	}

	/// <summary>
	/// <c>Array.IndexOf</c> of an array of objects that .NET compares by reference. The value is read once, before the
	/// statement unless it is a constant, a local or a parameter that does not change, or this, because the lambda reads
	/// it, and the array is read there too when it has a side effect, so the output reads them in C#'s order.
	/// </summary>
	private Expr ObjectIndexOf(InvocationExpressionSyntax invocation, IMethodSymbol method, INamedTypeSymbol element)
	{
		var arguments = Arguments(invocation.ArgumentList, method, invocation);
		var syntax = invocation.ArgumentList.Arguments;
		if (syntax.Any(argument => argument.NameColon is not null))
		{
			Report(invocation, "call", "Array.IndexOf of objects takes its arguments in order, without names.");
			return Zero;
		}

		var value = arguments[1];
		var valueSyntax = syntax[1].Expression;
		if (_model.GetConstantValue(valueSyntax) is not { HasValue: true } && !IsSteady(valueSyntax) && Unwrap(valueSyntax) is not ThisExpressionSyntax)
		{
			if (_before is null || !Hoists(invocation))
			{
				Report(valueSyntax, "call", "The value that Array.IndexOf of objects finds is read into a local before the statement, and here that would change what runs first.");
				return Zero;
			}

			if (!IsPure(syntax[0].Expression))
			{
				var array = new Name(Fresh("a"), arguments[0].Type with { Nullable = false });
				_before.Add(new Declare(array.Identifier, array.Type, arguments[0]));
				arguments[0] = array;
			}

			var local = new Name(Fresh("v"), value.Type);
			_before.Add(new Declare(local.Identifier, local.Type, value));
			value = local;
		}

		var type = Map(element, invocation) with { Nullable = true };
		var each = new Name(Fresh("e"), type);
		var annotated = element.WithNullableAnnotation(NullableAnnotation.Annotated);
		var predicate = Compilation.GetTypeByMetadataName("System.Predicate`1")!.Construct(annotated);
		var match = new Lambda([new Parameter(each.Identifier, type)], IrType.Bool, [new ReturnValue(new Intrinsic(IntrinsicKind.Same, [each, value], IrType.Bool))], Map(predicate, invocation));
		var feature = compilations.Features.GetSymbolsWithName(Feature.ClassName(ArrayIndexOfFeature), SymbolFilter.Type).OfType<INamedTypeSymbol>().First(found => found.ContainingType is null);
		var findIndex = feature.GetMembers("FindIndex").OfType<IMethodSymbol>().First(candidate => candidate.Parameters.Length == arguments.Count);
		return new Call(null, new TypeReference(Joined(feature), ArrayIndexOfFeature, false, Feature: ArrayIndexOfFeature), findIndex.Name, [arguments[0], .. arguments.Skip(2), match], false, IrType.Int, Signature(findIndex))
		{
			TypeArguments = [type with { Nullable = false }],
		};
	}

	/// <summary>
	/// <c>Array.BinarySearch</c> of a whole array or of a run of it, of int, short, ushort, uint or char by their order, or
	/// of strings with <c>StringComparer.Ordinal</c>, which calls the feature array_binary_search. Strings without a
	/// comparer are ordered by the current culture, and another comparer or element type has no lowering.
	/// </summary>
	private Expr BinarySearch(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		var arguments = invocation.ArgumentList.Arguments;
		var parameters = method.Parameters.Select(parameter => parameter.Type).ToList();
		var compared = method.Parameters is [.., { Type: INamedTypeSymbol { Name: "IComparer" } }];
		var isText = method.TypeArguments is [{ SpecialType: SpecialType.System_String }];
		if (method is not { IsGenericMethod: true, TypeArguments: [var element] }
			|| element.SpecialType is not (SpecialType.System_Int32 or SpecialType.System_Int16 or SpecialType.System_UInt16 or SpecialType.System_UInt32 or SpecialType.System_Char or SpecialType.System_String)
			|| arguments.Any(argument => argument.NameColon is not null) || arguments.Count != method.Parameters.Length
			|| (compared && !(isText && IsOrdinalComparerValue(arguments[^1].Expression))) || (isText && !compared))
		{
			Report(
				invocation, "call",
				"Array.BinarySearch searches an array of int, short, ushort, uint or char by their order, or of strings with StringComparer.Ordinal, whole or a run of it.");
			return Zero;
		}

		if (compared)
			parameters.RemoveAt(parameters.Count - 1);

		// A short or a ushort is an int in the output, and so is an array of them.
		if (element.SpecialType is SpecialType.System_Int16 or SpecialType.System_UInt16)
		{
			var number = Compilation.GetSpecialType(SpecialType.System_Int32);
			parameters = [.. parameters.Select(parameter => parameter is IArrayTypeSymbol ? Compilation.CreateArrayTypeSymbol(number) : SymbolEqualityComparer.Default.Equals(parameter, element) ? number : parameter)];
		}

		var lowered = arguments.Take(parameters.Count).Select(argument => LowerValue(argument.Expression)).ToList();

		// Java holds a uint[] as an int[], so the search of one has a name of its own.
		return element.SpecialType == SpecialType.System_UInt32
			? FeatureMethod(ArrayBinarySearchFeature, "Array.BinarySearch", "BinarySearchUInt", method.ReturnType, parameters, lowered, invocation)
			: FeatureMethod(ArrayBinarySearchFeature, method, parameters, lowered, invocation);
	}

	/// <summary>Whether an expression is <c>StringComparer.Ordinal</c>.</summary>
	private bool IsOrdinalComparerValue(ExpressionSyntax comparer) =>
		_model.GetSymbolInfo(comparer).Symbol is IPropertySymbol { Name: "Ordinal", ContainingType: { Name: "StringComparer", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } } };

	/// <summary>
	/// <c>string.Concat</c> of strings, spans of chars or objects, given one by one, which is the <c>+</c> of their texts: a
	/// span's text is <c>new string(span)</c>, an object's is the text of its value as a part of a string is, and a string
	/// that is null is empty, as in .NET. <c>Concat</c> of an array or a list of strings is <c>string.Join</c> of them with
	/// an empty separator, of the feature string_join.
	/// </summary>
	private Expr StringConcat(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		const string Refused = "string.Concat joins strings, spans of chars and the values a string holds, given one by one without names, or an array or a list of strings.";
		var arguments = invocation.ArgumentList.Arguments;
		var parameters = method.Parameters;
		if (arguments.Any(argument => argument.NameColon is not null))
		{
			Report(invocation, "call", Refused);
			return new Literal("", IrType.String);
		}

		var isWhole = parameters is [var only] && arguments is [var whole] && SymbolEqualityComparer.Default.Equals(_model.GetTypeInfo(whole.Expression).ConvertedType, only.Type);
		if (isWhole && (parameters[0].Type is IArrayTypeSymbol { ElementType.SpecialType: SpecialType.System_String }
			|| parameters[0].Type is INamedTypeSymbol { Name: "IEnumerable", TypeArguments: [{ SpecialType: SpecialType.System_String }] }))
		{
			var stringType = Compilation.GetSpecialType(SpecialType.System_String);
			return FeatureMethod(StringJoinFeature, "string.Concat", "Join", stringType, [stringType, parameters[0].Type], [new Literal("", IrType.String), LowerValue(arguments[0].Expression)], invocation);
		}

		List<(ExpressionSyntax Value, ITypeSymbol Type)> given = [];
		if (parameters is [{ IsParams: true, Type: var collection }] && !isWhole)
		{
			var element = collection switch
			{
				IArrayTypeSymbol array => array.ElementType,
				INamedTypeSymbol { TypeArguments: [var argument] } when IsSpan(collection) => argument,
				_ => collection,
			};
			given.AddRange(arguments.Select(argument => (argument.Expression, element)));
		}
		else if (arguments.Count == parameters.Length && !parameters.Any(parameter => parameter.IsParams))
		{
			given.AddRange(arguments.Zip(parameters, (argument, parameter) => (argument.Expression, parameter.Type)));
		}

		if (given.Count == 0 || given.Any(part => !(part.Type.SpecialType is SpecialType.System_String or SpecialType.System_Object || IsCharSpan(part.Type))))
		{
			Report(invocation, "call", Refused);
			return new Literal("", IrType.String);
		}

		var parts = new List<Expr>();
		foreach (var (value, type) in given)
		{
			if (IsCharSpan(type))
				parts.Add(SpanText(value) ?? StringOfSpan(value));
			else if (type.SpecialType == SpecialType.System_String)
				parts.Add(LowerValue(value));
			else
				parts.Add(Part(value));
		}

		return new Concat(parts);
	}

	/// <summary>
	/// The text of a span of chars that is a string's: a string converted to a span is the string, and <c>AsSpan</c> of a
	/// string is its <c>Substring</c>, so no chars are copied. Null for another span.
	/// </summary>
	private Expr? SpanText(ExpressionSyntax value)
	{
		if (IsText(value))
			return LowerValue(value);
		if (Unwrap(value) is not InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.Text: "AsSpan" } access } invocation
			|| !IsText(access.Expression)
			|| invocation.ArgumentList.Arguments.Count > 2
			|| !invocation.ArgumentList.Arguments.All(argument => _model.GetTypeInfo(argument.Expression).ConvertedType?.SpecialType == SpecialType.System_Int32))
			return null;
		var receiver = LowerValue(access.Expression);
		var given = invocation.ArgumentList.Arguments.Count;
		if (given == 0)
			return receiver;
		var substring = Compilation.GetSpecialType(SpecialType.System_String).GetMembers("Substring").OfType<IMethodSymbol>().First(method => method.Parameters.Length == given);
		var arguments = invocation.ArgumentList.Arguments.Select(argument => LowerValue(argument.Expression)).ToList();
		return bindings.Of(substring) is { } bound ? LowerBound(invocation, substring, receiver, arguments, bound, IrType.String) : null;
	}

	/// <summary>
	/// <c>MemoryExtensions.IndexOf</c> of a span of int, double, char or string and one value, which calls the feature
	/// span_index_of with the span, and <c>Contains</c> of one, which is whether that index is 0 or more. A span of sbyte,
	/// short or ushort is an array of ints in every target, so it calls the method of ints, and a span of bytes, which is a
	/// target's own array of bytes where its profile has one, calls the method of bytes. An array that is not a name, as
	/// <c>text.Split(' ').Contains("a")</c>, calls the feature array_index_of with it, which compares the same way.
	/// </summary>
	private Expr SpanIndexOf(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		var plain = method.GetConstructedReducedFrom() ?? method;
		var arguments = invocation.ArgumentList.Arguments.Select(argument => argument.Expression).ToList();
		if (method.ReducedFrom is not null && invocation.Expression is MemberAccessExpressionSyntax access)
			arguments.Insert(0, access.Expression);
		if (plain is { Name: "IndexOf", IsGenericMethod: true, TypeArguments: [var run], Parameters: [_, var values] } && IsSpan(values.Type) && Primitive(run) == Kind.Int && arguments.Count == 2)
		{
			var whole = SpanOf(arguments[0]);
			var found = SpanOf(arguments[1]);
			var isBytes = run.SpecialType == SpecialType.System_Byte;
			var runs = Compilation.GetTypeByMetadataName("System.ReadOnlySpan`1")!.Construct(isBytes ? run : Compilation.GetSpecialType(SpecialType.System_Int32));
			return FeatureMethod(
				SpanSequenceFeature, "MemoryExtensions.IndexOf", isBytes ? "IndexOfBytes" : "IndexOf", Compilation.GetSpecialType(SpecialType.System_Int32), [runs, runs],
				[whole.Array, whole.Offset, whole.Count, found.Array, found.Offset, found.Count], invocation);
		}

		if (plain is not { IsGenericMethod: true, TypeArguments: [var element], Parameters: [_, var value] }
			|| !SymbolEqualityComparer.Default.Equals(value.Type, element) || Primitive(element) is not (Kind.Int or Kind.Double or Kind.Char or Kind.String) || arguments.Count != 2)
		{
			Report(
				invocation, "call",
				$"{plain.Name} of a span finds one int, byte, sbyte, short, ushort, double, char or string in a span of them, or a span of ints, bytes, sbytes, shorts or ushorts in another. Of another element, write a loop that compares each element.");
			return Zero;
		}

		var intType = Compilation.GetSpecialType(SpecialType.System_Int32);
		var isByte = element.SpecialType == SpecialType.System_Byte;
		var held = Primitive(element) == Kind.Int && !isByte ? intType : element;
		var name = isByte ? "IndexOfByte" : "IndexOf";
		Expr index;
		if (_model.GetTypeInfo(arguments[0]).Type is IArrayTypeSymbol && !IsPure(arguments[0]))
		{
			// An array that is not a name is passed whole, so it is evaluated once wherever the call is.
			index = FeatureMethod(
				ArrayIndexOfFeature, $"MemoryExtensions.{plain.Name}", name, intType, [Compilation.CreateArrayTypeSymbol(held), held], [LowerValue(arguments[0]), LowerValue(arguments[1])], invocation);
		}
		else
		{
			var span = KindedSpanOf(arguments[0]);
			var readOnly = Compilation.GetTypeByMetadataName("System.ReadOnlySpan`1")!.Construct(held);
			index = Dispatched(
				[span], [span.Array, span.Offset, span.Count, LowerValue(arguments[1])],
				(given, kinded) => WithTextBody(FeatureMethod(SpanIndexOfFeature, $"MemoryExtensions.{plain.Name}", name, intType, [readOnly, held], given, invocation), kinded));
		}

		return plain.Name == "Contains" ? new Binary(BinaryOp.GreaterOrEqual, index, Zero, false, IrType.Bool) : index;
	}

	/// <summary>
	/// <c>MemoryExtensions.IndexOfAny</c> of a span of int, byte, sbyte, short or ushort and two or three values of its
	/// element, each an int in every target, which calls the feature span_index_of, a span of bytes its method of bytes.
	/// Of chars it calls char_span, as <see cref="CharSpanMember"/> gives.
	/// </summary>
	private Expr SpanIndexOfAny(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		var plain = method.GetConstructedReducedFrom() ?? method;
		var arguments = invocation.ArgumentList.Arguments.Select(argument => argument.Expression).ToList();
		if (method.ReducedFrom is not null && invocation.Expression is MemberAccessExpressionSyntax access)
			arguments.Insert(0, access.Expression);
		if (plain is not { IsGenericMethod: true, TypeArguments: [var element], Parameters: [_, _, ..] parameters } || Primitive(element) != Kind.Int
			|| parameters.Skip(1).Any(parameter => !SymbolEqualityComparer.Default.Equals(parameter.Type, element)) || arguments.Count != parameters.Length
			|| invocation.ArgumentList.Arguments.Any(argument => argument.NameColon is not null))
		{
			Report(invocation, "call", "IndexOfAny of a span finds one of two or three chars, ints, bytes, sbytes, shorts or ushorts in a span of them. Of a span of values or another element, write a loop that compares each element.");
			return Zero;
		}

		var span = SpanOf(arguments[0]);
		var intType = Compilation.GetSpecialType(SpecialType.System_Int32);
		var isByte = element.SpecialType == SpecialType.System_Byte;
		var held = isByte ? element : intType;
		var readOnly = Compilation.GetTypeByMetadataName("System.ReadOnlySpan`1")!.Construct(held);
		return FeatureMethod(
			SpanIndexOfFeature, "MemoryExtensions.IndexOfAny", isByte ? "IndexOfAnyByte" : "IndexOfAny", intType, [readOnly, .. parameters.Skip(1).Select(_ => held)],
			[span.Array, span.Offset, span.Count, .. arguments.Skip(1).Select(LowerValue)], invocation);
	}

	/// <summary>Whether a type is <c>System.Runtime.CompilerServices.RuntimeHelpers</c>.</summary>
	private static bool IsRuntimeHelpers(INamedTypeSymbol? type) =>
		type is { Name: "RuntimeHelpers", ContainingType: null, ContainingNamespace: { Name: "CompilerServices", ContainingNamespace: { Name: "Runtime", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } } } };

	/// <summary>Whether a call is <c>RuntimeHelpers.IsReferenceOrContainsReferences&lt;T&gt;()</c>, which has no effect.</summary>
	private bool IsReferencesTest(ExpressionSyntax syntax) =>
		_model.GetSymbolInfo(Unwrap(syntax)).Symbol is IMethodSymbol { Name: "IsReferenceOrContainsReferences" } method && IsRuntimeHelpers(method.ContainingType);

	/// <summary>
	/// <c>RuntimeHelpers.IsReferenceOrContainsReferences&lt;T&gt;()</c> of a type that C# knows, which is the constant .NET
	/// gives: true for a reference type and a struct with a field that holds one, and false for a number, a char, a bool,
	/// an enum and a struct of them. Of a type parameter it depends on the type argument, which TypeScript and Java erase,
	/// so the rule <c>call</c> refuses it, but where it is the <c>clearArray</c> of <c>ArrayPool&lt;T&gt;.Shared.Return</c>,
	/// whose value the output does not read.
	/// </summary>
	private Expr ReferencesTest(ITypeSymbol type, InvocationExpressionSyntax invocation)
	{
		if (type is ITypeParameterSymbol { HasReferenceTypeConstraint: false } parameter)
		{
			Report(
				invocation, "call",
				$"RuntimeHelpers.IsReferenceOrContainsReferences<{parameter.Name}>() depends on the type argument of {parameter.Name}, which TypeScript and Java erase, so it has no lowering but as the clearArray of ArrayPool<T>.Shared.Return, which the output does not read.");
			return new Literal(false, IrType.Bool);
		}

		return new Literal(HoldsReferences(type, []), IrType.Bool);
	}

	/// <summary>Whether a value of a type is a reference or holds one in a field, as .NET's IsReferenceOrContainsReferences gives.</summary>
	private static bool HoldsReferences(ITypeSymbol type, HashSet<ITypeSymbol> seen)
	{
		if (type.IsReferenceType || type is ITypeParameterSymbol || type.TypeKind == TypeKind.Pointer)
			return type.TypeKind != TypeKind.Pointer;
		if (type.TypeKind == TypeKind.Enum || !seen.Add(type))
			return false;
		return type.GetMembers().OfType<IFieldSymbol>().Any(field => !field.IsStatic && !field.IsConst && HoldsReferences(field.Type, seen));
	}

	/// <summary>
	/// <c>MemoryExtensions.BinarySearch</c> of a sorted span of int, byte, sbyte, short, ushort or char for a value of its
	/// element, which calls the feature array_binary_search with the span, a span of bytes its method of bytes. It gives
	/// the index in the span, as .NET does.
	/// A comparer and an <c>IComparable&lt;T&gt;</c> of another type have no lowering.
	/// </summary>
	private Expr SpanBinarySearch(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		var plain = method.GetConstructedReducedFrom() ?? method;
		var arguments = invocation.ArgumentList.Arguments.Select(argument => argument.Expression).ToList();
		if (method.ReducedFrom is not null && invocation.Expression is MemberAccessExpressionSyntax access)
			arguments.Insert(0, access.Expression);
		if (plain is not { IsGenericMethod: true, TypeArguments: [var element, var comparable], Parameters: [_, _] }
			|| !SymbolEqualityComparer.Default.Equals(comparable, element) || Primitive(element) is not (Kind.Int or Kind.Char) || arguments.Count != 2
			|| invocation.ArgumentList.Arguments.Any(argument => argument.NameColon is not null))
		{
			Report(invocation, "call", "BinarySearch of a span searches a sorted span of int, byte, sbyte, short, ushort or char for a value of its element, by their order. A comparer has no lowering.");
			return Zero;
		}

		var span = KindedSpanOf(arguments[0]);
		var intType = Compilation.GetSpecialType(SpecialType.System_Int32);
		var isByte = element.SpecialType == SpecialType.System_Byte;
		var held = Primitive(element) == Kind.Int && !isByte ? intType : element;
		var readOnly = Compilation.GetTypeByMetadataName("System.ReadOnlySpan`1")!.Construct(held);
		return Dispatched(
			[span], [span.Array, span.Offset, span.Count, LowerValue(arguments[1])],
			(given, kinded) => WithTextBody(
				FeatureMethod(ArrayBinarySearchFeature, "MemoryExtensions.BinarySearch", isByte ? "SearchByteSpan" : "SearchSpan", intType, [readOnly, held], given, invocation), kinded));
	}

	/// <summary>
	/// <c>MemoryExtensions.StartsWith</c>, <c>EndsWith</c> and <c>SequenceEqual</c> of two spans of int, byte, sbyte, short,
	/// ushort, or double, which call the feature span_sequence with both spans: the methods of bytes for spans of bytes,
	/// and those of ints for the others but double, which are arrays of ints in every target.
	/// </summary>
	private Expr SpanSequence(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		var plain = method.GetConstructedReducedFrom() ?? method;
		var arguments = invocation.ArgumentList.Arguments.Select(argument => argument.Expression).ToList();
		if (method.ReducedFrom is not null && invocation.Expression is MemberAccessExpressionSyntax access)
			arguments.Insert(0, access.Expression);
		if (plain is not { IsGenericMethod: true, TypeArguments: [var element], Parameters: [var first, var second] } || Primitive(element) is not (Kind.Int or Kind.Double)
			|| !IsSpan(first.Type) || !IsSpan(second.Type) || arguments.Count != 2)
		{
			Report(invocation, "call", $"{plain.Name} of a span compares two spans of int, byte, sbyte, short, ushort, double or char. A comparer and a span of another element have no lowering.");
			return Zero;
		}

		var span = SpanOf(arguments[0]);
		var other = SpanOf(arguments[1]);
		var isBytes = element.SpecialType == SpecialType.System_Byte;
		var held = isBytes ? element : Compilation.GetSpecialType(Primitive(element) == Kind.Double ? SpecialType.System_Double : SpecialType.System_Int32);
		var readOnly = Compilation.GetTypeByMetadataName("System.ReadOnlySpan`1")!.Construct(held);
		return FeatureMethod(
			SpanSequenceFeature, $"MemoryExtensions.{plain.Name}", isBytes ? plain.Name + "Bytes" : plain.Name, plain.ReturnType, [readOnly, readOnly],
			[span.Array, span.Offset, span.Count, other.Array, other.Offset, other.Count], invocation);
	}

	private static bool IsBinaryPrimitives(INamedTypeSymbol? type) =>
		type is { Name: "BinaryPrimitives", ContainingType: null, ContainingNamespace: { Name: "Binary", ContainingNamespace: { Name: "Buffers", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } } } };

	/// <summary>
	/// A read of <c>BinaryPrimitives</c> of a short, a ushort or a uint from a span of bytes, little-endian or big-endian,
	/// which calls the feature binary_primitives with the span.
	/// </summary>
	private Expr BinaryRead(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (!BinaryReads.Contains(method.Name) || invocation.ArgumentList.Arguments is not [{ Expression: var source }])
		{
			Report(invocation, "call", $"BinaryPrimitives.{method.Name} has no lowering. The subset reads a short, a ushort or a uint from a span of bytes, little-endian or big-endian.");
			return Zero;
		}

		var span = SpanOf(source);
		return FeatureMethod(BinaryPrimitivesFeature, method, [method.Parameters[0].Type], [span.Array, span.Offset, span.Count], invocation);
	}

	/// <summary>
	/// <c>Array.Sort</c> and <c>Sort</c> of a span, which call the feature array_sort as .NET sorts: an array or a span of
	/// int, long or double, whole or a run of an array, by the order of its elements; any of them by a comparison or by
	/// <c>StringComparer.Ordinal</c>; and long or double keys with int items.
	/// </summary>
	private Expr Sort(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		var reduced = method.ReducedFrom is not null;
		var plain = method.GetConstructedReducedFrom() ?? method;
		var arguments = invocation.ArgumentList.Arguments.Select(argument => argument.Expression).ToList();
		if (reduced && invocation.Expression is MemberAccessExpressionSyntax access)
			arguments.Insert(0, access.Expression);
		var span = Compilation.GetTypeByMetadataName("System.Span`1")!;
		if (plain is not { IsGenericMethod: true, TypeArguments: [var element, ..] } || arguments.Count != plain.Parameters.Length)
			return RefusedSort(invocation);
		var isRun = plain.Parameters.Length >= 3 && plain.Parameters[0].Type is IArrayTypeSymbol && plain.Parameters[1].Type.SpecialType == SpecialType.System_Int32;
		var keys = isRun ? Slice(SpanOf(arguments[0]), arguments[1], arguments[2], isEnd: false) : SpanOf(arguments[0]);
		var last = plain.Parameters[^1].Type;
		var takesComparer = plain.OriginalDefinition.Parameters is [_, { Type: ITypeParameterSymbol }];
		if (plain.TypeArguments.Length == 1 && (plain.Parameters.Length == 1 || (plain.Parameters.Length == 3 && isRun)))
		{
			if (Primitive(element) is not (Kind.Int or Kind.Long or Kind.Double))
				return RefusedSort(invocation);
			return FeatureMethod(ArraySortFeature, plain, [span.Construct(element)], [keys.Array, keys.Offset, keys.Count], invocation);
		}

		if (plain.TypeArguments is [var key, var item] && plain.Parameters.Length == 2 && !takesComparer)
		{
			if (Primitive(key) is not (Kind.Long or Kind.Double) || Primitive(item) is not Kind.Int)
			{
				Report(invocation, "call", $"Sort of keys with items sorts long or double keys with int items. Keys of {Display(key)} with items of {Display(item)} have no lowering.");
				return Zero;
			}

			var items = SpanOf(arguments[1]);
			var sameLength = new Literal(plain.Parameters[1].Type is not IArrayTypeSymbol, IrType.Bool);
			return FeatureMethod(
				ArraySortFeature, "Sort", "Sort", plain.ReturnType, [span.Construct(key), span.Construct(item), Compilation.GetSpecialType(SpecialType.System_Boolean)],
				[keys.Array, keys.Offset, keys.Count, items.Array, items.Offset, items.Count, sameLength], invocation);
		}

		// Sort<T>(..., Comparison<T>) and Sort<T>(..., IComparer<T>) take one type argument, and Sort<T, TComparer>(Span<T>,
		// TComparer) two. Any other, as keys with items and a comparer or a run, also moves its items.
		if (plain.TypeArguments.Length != 1 && !takesComparer)
		{
			Report(invocation, "call", "Sort of keys with items sorts long or double keys with int items, whole, by their order. Keys with items by a comparer or of a run have no lowering.");
			return Zero;
		}

		var comparison = Compilation.GetTypeByMetadataName("System.Comparison`1")!.Construct(element);
		Expr? compare = last is INamedTypeSymbol { Name: "Comparison", Arity: 1 } && IsSystemType(((INamedTypeSymbol)last).ConstructedFrom, "Comparison")
			? LowerValue(arguments[^1])
			: ComparerComparison(arguments[^1], element, comparison, invocation, arguments.SkipLast(1));
		if (compare is null)
			return Zero;
		if (Primitive(element) == Kind.Int)
			return FeatureMethod(ArraySortFeature, "Sort", "Sort", plain.ReturnType, [span.Construct(element), comparison], [keys.Array, keys.Offset, keys.Count, compare], invocation);
		if (Primitive(element) != Kind.Object && Primitive(element) != Kind.String)
		{
			Report(invocation, "call", $"Sort by a comparison sorts ints, strings, and classes, records and structs of the sources. An element of {Display(element)} has no lowering.");
			return Zero;
		}

		if (IsCopiedStruct(element))
			Report(invocation, "struct-copy", $"Sort of {Display(element)}, a struct that is not readonly, moves its structs in generic code, which does not copy them where C# does.");
		var feature = compilations.Features.GetSymbolsWithName(Feature.ClassName(ArraySortFeature), SymbolFilter.Type).OfType<INamedTypeSymbol>().First(found => found.ContainingType is null);
		var sort = feature.GetMembers("Sort").OfType<IMethodSymbol>().First(candidate => candidate is { IsGenericMethod: true, Parameters.Length: 2 });
		return new Call(null, new TypeReference(Joined(feature), ArraySortFeature, false, Feature: ArraySortFeature), sort.Name, [keys.Array, keys.Offset, keys.Count, compare], false, IrType.Void, Signature(sort))
		{
			TypeArguments = [Map(element, invocation) with { Nullable = false }],
		};
	}

	private Expr RefusedSort(InvocationExpressionSyntax invocation)
	{
		Report(invocation, "call", "Sort sorts an array or a span of int, long or double, or a run of an array, by the order of its elements, any of them by a comparison or StringComparer.Ordinal, or long or double keys with int items.");
		return Zero;
	}

	/// <summary>
	/// The comparison of <c>StringComparer.Ordinal</c>: a lambda of <c>CompareOrdinal</c> of the feature
	/// string_compare_ordinal, or of a class or a struct of the sources that implements <c>IComparer&lt;T&gt;</c> with a
	/// public <c>Compare</c>: a lambda of its <c>Compare</c>, as .NET sorts by it. The comparer is read once, into a local
	/// before the statement unless it is a name, so the arguments before it have no side effect. Null, with a problem,
	/// for another comparer.
	/// </summary>
	private Lambda? ComparerComparison(ExpressionSyntax comparer, ITypeSymbol element, INamedTypeSymbol comparison, InvocationExpressionSyntax invocation, IEnumerable<ExpressionSyntax> before)
	{
		var type = Map(element, comparer) with { Nullable = false };
		var left = new Name(Fresh("a"), type);
		var right = new Name(Fresh("b"), type);
		Expr compared;
		if (_model.GetSymbolInfo(comparer).Symbol is IPropertySymbol { Name: "Ordinal", ContainingType: var ordinal } && IsSystemType(ordinal, "StringComparer"))
		{
			var text = Compilation.GetSpecialType(SpecialType.System_String);
			compared = FeatureMethod("string_compare_ordinal", "StringComparer.Ordinal", "CompareOrdinal", Compilation.GetSpecialType(SpecialType.System_Int32), [text, text], [left, right], comparer);
		}
		else if (SourceCompare(_model.GetTypeInfo(comparer).Type, element) is { } compare)
		{
			var held = LowerValue(comparer);
			if (!IsName(held))
			{
				if (_before is null || !Hoists(invocation) || !before.All(IsPure))
				{
					Report(comparer, "call", "The comparer of Sort is read into a local before the statement, and here that would change what runs first.");
					return null;
				}

				held = Held(held);
			}

			compared = new Call(held, Owner(compare.ContainingType, comparer), compare.Name, [left, right], false, IrType.Int, Signature(compare));
		}
		else
		{
			Report(comparer, "call", "Sort takes a comparison, StringComparer.Ordinal, or a comparer of a class or a struct of the sources whose Compare is public. Another comparer has no lowering. Pass its Compare as a comparison, as (a, b) => comparer.Compare(a, b).");
			return null;
		}

		return new Lambda([new Parameter(left.Identifier, type), new Parameter(right.Identifier, type)], IrType.Int, [new ReturnValue(compared)], Map(comparison, comparer));
	}

	/// <summary>The public <c>Compare</c> of a class or a struct of the sources that implements <c>IComparer&lt;T&gt;</c> of the element, or null.</summary>
	private static IMethodSymbol? SourceCompare(ITypeSymbol? comparer, ITypeSymbol element)
	{
		if (comparer is not INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct } type || !IsSource(type))
			return null;
		var implemented = type.AllInterfaces.FirstOrDefault(face => face is { Name: "IComparer", Arity: 1 } && IsCollectionsGeneric(face)
			&& SymbolEqualityComparer.Default.Equals(face.TypeArguments[0].WithNullableAnnotation(NullableAnnotation.NotAnnotated), element.WithNullableAnnotation(NullableAnnotation.NotAnnotated)));
		var member = implemented?.GetMembers("Compare").OfType<IMethodSymbol>().FirstOrDefault();
		return member is not null && type.FindImplementationForInterfaceMember(member) is IMethodSymbol { MethodKind: MethodKind.Ordinary, DeclaredAccessibility: Accessibility.Public } found && IsSource(found)
			? found
			: null;
	}

	/// <summary>
	/// <c>MemoryExtensions.ToLowerInvariant</c> and <c>ToUpperInvariant</c> of a span of chars into another, which call the
	/// method of the feature invariant_case of their name with both spans.
	/// </summary>
	private Expr SpanCase(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		var plain = method.ReducedFrom ?? method;
		var arguments = invocation.ArgumentList.Arguments.Select(argument => argument.Expression).ToList();
		if (method.ReducedFrom is not null && invocation.Expression is MemberAccessExpressionSyntax access)
			arguments.Insert(0, access.Expression);
		if (arguments.Count != 2 || invocation.ArgumentList.Arguments.Any(argument => argument.NameColon is not null))
		{
			Report(invocation, "call", $"MemoryExtensions.{method.Name} takes its source and its destination in order, without names.");
			return Zero;
		}

		var from = KindedSpanOf(arguments[0]);
		var to = SpanOf(arguments[1]);
		return Dispatched(
			[from], [from.Array, from.Offset, from.Count, to.Array, to.Offset, to.Count],
			(given, kinded) => WithTextBody(FeatureMethod("invariant_case", plain, [plain.Parameters[0].Type, plain.Parameters[1].Type], given, invocation), kinded));
	}

	/// <summary>
	/// <c>HashCode.Combine</c> of one to eight values, which calls the feature hash_code_combine with the hash of each, so
	/// every target gives the same value. A value is an int, a char, an enum, a bool, a uint, a long, a double, a string,
	/// an object of a class of the sources that overrides GetHashCode, whose hash is its GetHashCode, an object of a sealed
	/// class that keeps object's GetHashCode, whose hash is its identity's, or a record or a readonly struct, whose hash
	/// combines its fields'. A struct that is not readonly and an object of a class that a class may extend have a hash of
	/// their own in each target, and a type parameter has no one hash, so the rule <c>hash</c> refuses them.
	/// </summary>
	private Expr CombineHashes(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		var hashes = new List<Expr>();
		foreach (var argument in invocation.ArgumentList.Arguments)
		{
			if (argument.NameColon is not null)
			{
				Report(argument, "call", "HashCode.Combine takes its values in order, without names.");
				return Zero;
			}

			hashes.Add(HashOf(argument.Expression));
		}

		var parameters = hashes.Select(_ => (ITypeSymbol)Compilation.GetSpecialType(SpecialType.System_Int32)).ToList();
		return FeatureMethod(HashCodeCombineFeature, method, parameters, hashes, invocation);
	}

	/// <summary>
	/// <c>double.Parse</c> and <c>double.TryParse</c> of a string or a span of chars, with a constant style of the white
	/// space, the leading sign, the decimal point, the thousands and the exponent, as <c>NumberStyles.Float</c> is, or
	/// <c>Float | AllowThousands</c> as an overload without a style takes, and <c>CultureInfo.InvariantCulture</c>. They
	/// call the feature double_parse with the bits of the style, and TryParse's out value is an array of one element. A span that is a string, or <c>AsSpan</c> of a string, is passed as that string or its <c>Substring</c>, as
	/// <see cref="SpanText"/> gives it. An overload without a culture reads the current one and is refused with the rule
	/// <c>culture</c>.
	/// </summary>
	private Expr ParseDouble(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		var name = $"double.{method.Name}";
		var parameters = method.Parameters;
		var arguments = invocation.ArgumentList.Arguments;
		if (arguments.Any(argument => argument.NameColon is not null))
		{
			Report(invocation, "call", $"{name} takes its values in order, without names.");
			return Zero;
		}

		var text = parameters[0].Type;
		var isSpan = IsSpan(text);
		if (text.SpecialType != SpecialType.System_String && !(isSpan && text is INamedTypeSymbol { TypeArguments: [{ SpecialType: SpecialType.System_Char }] }))
		{
			Report(invocation, "call", $"{name} parses a string or a span of chars. A span of UTF-8 bytes has no lowering.");
			return Zero;
		}

		ExpressionSyntax? Given(IParameterSymbol parameter) => parameter.Ordinal < arguments.Count ? arguments[parameter.Ordinal].Expression : null;
		if (parameters.FirstOrDefault(parameter => FixedOf(parameter) == Fixed.Provider) is not { } provider)
		{
			Report(invocation, "culture", $"{name} of these parameters reads the current culture. Pass CultureInfo.InvariantCulture, which the subset takes.");
			return Zero;
		}

		CheckFixed(method, provider, Given(provider), invocation);
		var styles = (int)(NumberStyles.Float | NumberStyles.AllowThousands);
		if (parameters.FirstOrDefault(parameter => IsNumberStyles(parameter.Type)) is { } style)
		{
			const int Taken = (int)(NumberStyles.Float | NumberStyles.AllowThousands);
			var value = Given(style);
			var constant = value is null
				? style.HasExplicitDefaultValue ? style.ExplicitDefaultValue : null
				: _model.GetConstantValue(value) is { HasValue: true } given ? given.Value : null;
			if (constant is not int bits || (bits & ~Taken) != 0)
			{
				Report(
					(SyntaxNode?)value ?? invocation, "call",
					$"{name} parses with a constant NumberStyles of AllowLeadingWhite, AllowTrailingWhite, AllowLeadingSign, AllowDecimalPoint, AllowThousands and AllowExponent, as None and Float are. Another style has no lowering.");
				return Zero;
			}

			styles = bits;
		}

		List<Expr> lowered = [];
		if (isSpan && SpanText(arguments[0].Expression) is { } spanText)
		{
			lowered.Add(spanText);
		}
		else if (isSpan)
		{
			// The host's parser takes a string, so a span that may be over one gives its substring and copies no chars to an array.
			var span = KindedSpanOf(arguments[0].Expression);
			lowered.AddRange(span.Array.Type.Kind == Kind.Array ? [span.Array, span.Offset, span.Count] : [TextOf(span)]);
		}
		else
		{
			lowered.Add(LowerValue(arguments[0].Expression));
		}

		lowered.Add(new Literal(styles, IrType.Int));
		if (method.Name == "Parse")
			return new Intrinsic(IntrinsicKind.DoubleParse, lowered, IrType.Double);
		lowered.Add(OutArgument(arguments[^1].Expression, parameters[^1]));
		return new Intrinsic(IntrinsicKind.DoubleTryParse, lowered, IrType.Bool);
	}

	/// <summary>The int that <see cref="CombineHashes"/> combines for a value, which every target computes alike.</summary>
	private Expr HashOf(ExpressionSyntax syntax)
	{
		var type = _model.GetTypeInfo(syntax).Type;
		Expr? lowered = null;
		if (HashOf(() => lowered ??= LowerValue(syntax), type, IsPure(syntax), syntax, ImmutableHashSet.Create<ITypeSymbol>(SymbolEqualityComparer.Default)) is { } hash)
			return hash;
		Report(
			syntax, "hash",
			$"HashCode.Combine and HashCode.Add hash an int, a char, an enum, a bool, a uint, a long, a double, a string, an object of a class of the sources that overrides GetHashCode, an object of a sealed class of the sources that keeps object's GetHashCode, or a record or a readonly struct of the sources whose fields are public fields or auto-properties of such values. A value that may be null is one without a side effect. A {Display(type!)}{(type?.NullableAnnotation == NullableAnnotation.Annotated ? "?" : "")} has a hash of its own in each target.");
		return Zero;
	}

	/// <summary>
	/// The hash of a value of a type, or null when the type has a hash of its own in each target. A value that may be null
	/// hashes to 0 when it is null, as .NET's <c>HashCode</c> hashes null, so it is read twice and has no side effect. A
	/// record or a readonly struct is the combination of the hash of each field that its equality compares, which are
	/// public fields and auto-properties, so values that are equal hash alike. An object of a sealed class that keeps
	/// object's GetHashCode is the hash of its identity, as object's GetHashCode is. <paramref name="records"/> are the
	/// records the value is in.
	/// </summary>
	private Expr? HashOf(Func<Expr> value, ITypeSymbol? type, bool pure, SyntaxNode at, ImmutableHashSet<ITypeSymbol> records)
	{
		var intType = Compilation.GetSpecialType(SpecialType.System_Int32);
		if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [var inner] })
		{
			return pure && HashOf(() => new NonNull(value(), Map(inner, at)), inner, pure, at, records) is { } innerHash ? HashOrZero(value(), innerHash) : null;
		}

		switch (Primitive(type))
		{
			case Kind.Int or Kind.Char:
				return value();
			case Kind.Bool:
				var test = value();
				return test is Literal { Value: bool known } ? new Literal(known ? 1 : 0, IrType.Int) : new Conditional(test, new Literal(1, IrType.Int), Zero, IrType.Int);
			case Kind.UInt:
				return new Convert(Conversion.UIntToInt, value(), IrType.Int);
			case Kind.Long or Kind.Double or Kind.String:
				var hashed = Compilation.GetSpecialType(type!.SpecialType);
				return FeatureMethod(HashCodeCombineFeature, "HashCode.Combine", "Hash", intType, [hashed], [value()], at);
		}

		if (type is not INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct } named || !IsSource(named) || (named.TypeKind == TypeKind.Struct && !IsValueType(named)))
			return null;
		var mayBeNull = named.NullableAnnotation == NullableAnnotation.Annotated;
		if (mayBeNull && !pure)
			return null;
		Expr Present() => mayBeNull ? new NonNull(value(), value().Type with { Nullable = false }) : value();
		Expr? hash = null;
		var isValue = named.IsRecord || named.TypeKind == TypeKind.Struct;
		if (!isValue && HashCodeOverride(named) is { } hashCode)
		{
			hash = new Call(Present(), Owner(hashCode.ContainingType, at), hashCode.Name, [], false, IrType.Int, Signature(hashCode));
		}
		else if (!isValue && named.IsSealed)
		{
			hash = new Intrinsic(IntrinsicKind.IdentityHash, [Present()], IrType.Int);
		}
		else if (isValue && pure && !records.Contains(named.OriginalDefinition) && RecordFields(named) is { } fields)
		{
			var inside = records.Add(named.OriginalDefinition);
			var hashes = new List<Expr>();
			foreach (var (member, memberType) in fields)
			{
				if (HashOf(() => Member(Present(), member, at), memberType, pure, at, inside) is not { } fieldHash)
					return null;
				hashes.Add(fieldHash);
			}

			hash = CombineInts(hashes, at);
		}

		return hash is null ? null : mayBeNull ? HashOrZero(value(), hash) : hash;
	}

	/// <summary>0 where a value is null, and its hash where it is not.</summary>
	private static Conditional HashOrZero(Expr value, Expr hash) =>
		new(new Binary(BinaryOp.Equal, value, new NullLiteral(new IrType(Kind.Object, Nullable: true)), false, IrType.Bool), Zero, hash, IrType.Int);

	/// <summary>The feature hash_code_combine's Combine of ints, eight at a time, and 0 of none.</summary>
	private Expr CombineInts(List<Expr> hashes, SyntaxNode at)
	{
		if (hashes.Count == 0)
			return Zero;
		var intType = Compilation.GetSpecialType(SpecialType.System_Int32);
		while (hashes.Count > 1 || hashes[0] is not Call)
		{
			var taken = hashes.Take(8).ToList();
			hashes = [FeatureMethod(HashCodeCombineFeature, "HashCode.Combine", "Combine", intType, [.. taken.Select(_ => (ITypeSymbol)intType)], taken, at), .. hashes.Skip(8)];
		}

		return hashes[0];
	}

	/// <summary>
	/// The members a record or a readonly struct of the sources reads its fields by, from its first base record on, with their types: each
	/// public or internal field, and each public or internal property whose getter gives its backing field. Null when a
	/// field that the record's equality compares has no such member, or when the record declares its own GetHashCode.
	/// </summary>
	private static List<(ISymbol Member, ITypeSymbol Type)>? RecordFields(INamedTypeSymbol record)
	{
		var chain = new List<INamedTypeSymbol>();
		if (record.TypeKind == TypeKind.Struct)
			chain.Add(record);
		for (var at = record; at is { IsRecord: true, TypeKind: TypeKind.Class } && IsSource(at); at = at.BaseType)
			chain.Insert(0, at);
		if (chain[0].BaseType is { SpecialType: not (SpecialType.System_Object or SpecialType.System_ValueType) })
			return null;
		var members = new List<(ISymbol, ITypeSymbol)>();
		foreach (var type in chain)
		{
			if (type.GetMembers("GetHashCode").OfType<IMethodSymbol>().Any(method => method is { IsOverride: true, Parameters.Length: 0, IsImplicitlyDeclared: false }))
				return null;
			foreach (var field in type.GetMembers().OfType<IFieldSymbol>().Where(field => !field.IsStatic && !field.IsConst))
			{
				ISymbol member = field.AssociatedSymbol is IPropertySymbol property ? property : field;
				if (member.DeclaredAccessibility is not (Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal)
					|| (member is IPropertySymbol { GetMethod: var getter } && (getter is null || !IsAutoGetter(getter))))
					return null;
				members.Add((member, field.Type));
			}
		}

		return members;
	}

	/// <summary>Whether a getter gives its property's backing field: one without a body, or a positional record's.</summary>
	private static bool IsAutoGetter(IMethodSymbol getter) =>
		getter.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal or Accessibility.ProtectedOrInternal
		&& getter.DeclaringSyntaxReferences.All(reference => reference.GetSyntax() is not AccessorDeclarationSyntax { Body: not null } and not AccessorDeclarationSyntax { ExpressionBody: not null });

	/// <summary>
	/// A call of the static method of a feature of C# of the name of <paramref name="method"/>, of the parameter types given
	/// and its return. A feature without one is refused with the rule <c>call</c>.
	/// </summary>
	private Expr FeatureMethod(string feature, IMethodSymbol method, IReadOnlyList<ITypeSymbol> parameters, IReadOnlyList<Expr> arguments, SyntaxNode at) =>
		FeatureMethod(feature, $"{method.ContainingType.Name}.{method.Name}", method.Name, method.ReturnType, parameters, arguments, at);

	/// <summary>
	/// A call of the static method <paramref name="name"/> of a feature of C#, of the parameter types and the return given.
	/// <paramref name="replaced"/> names the member of .NET it replaces in the refusal of a feature without one. A method
	/// that returns a span gives <paramref name="irType"/>, the packed value.
	/// </summary>
	private Expr FeatureMethod(
		string feature, string replaced, string name, ITypeSymbol returned, IReadOnlyList<ITypeSymbol> parameters, IReadOnlyList<Expr> arguments, SyntaxNode at,
		IrType? irType = null)
	{
		var type = compilations.Features.GetSymbolsWithName(Feature.ClassName(feature), SymbolFilter.Type).OfType<INamedTypeSymbol>()
			.FirstOrDefault(found => found.ContainingType is null && found.DeclaringSyntaxReferences.Any(reference => _unitOfPath.GetValueOrDefault(reference.SyntaxTree.FilePath) == feature));
		var found = type?.GetMembers(name).OfType<IMethodSymbol>().FirstOrDefault(candidate =>
			candidate is { IsStatic: true, IsGenericMethod: false }
			&& SymbolEqualityComparer.Default.Equals(candidate.ReturnType, returned)
			&& candidate.Parameters.Length == parameters.Count
			&& candidate.Parameters.Zip(parameters).All(pair => SymbolEqualityComparer.Default.Equals(pair.First.Type, pair.Second)));
		if (type is null || found is null)
		{
			Report(at, "call", $"{replaced} of these parameters has no method in the feature {feature}.");
			return Zero;
		}

		return new Call(null, new TypeReference(Joined(type), feature, false, Feature: feature), found.Name, arguments, false, irType ?? Map(returned, at), Signature(found));
	}

	/// <summary>
	/// <c>Array.Resize(ref a, n)</c> of an array that is a local, a parameter or a field, or a local or a parameter that is
	/// passed as out or ref, which the output holds in an array of one element: a negative size throws as .NET's
	/// does, a null array becomes a new one, and an array of another length becomes a new one that holds the first of its
	/// elements. An array of the size stays the same object, as in .NET.
	/// </summary>
	private void Resize(InvocationExpressionSyntax invocation, List<Stmt> into)
	{
		if (invocation.ArgumentList.Arguments is not [{ Expression: var target }, { Expression: var size }])
		{
			Report(invocation, "call", "Array.Resize takes the array by ref and the new size.");
			return;
		}

		RefuseArrayOfZeros(_model.GetTypeInfo(target).Type, invocation, "Array.Resize");
		var array = LowerTarget(target);
		var isBoxed = _model.GetSymbolInfo(target).Symbol is ILocalSymbol local && IsBoxed(local) || _model.GetSymbolInfo(target).Symbol is IParameterSymbol parameter && IsBoxedParameter(parameter);
		if (array is not (Name or FieldRef { Target: null or ThisRef or Name }) && !(isBoxed && array is Element { Array: Name, Index: Literal }))
		{
			Report(target, "call", "Array.Resize resizes a local, a parameter, or a field of this, of a type, of a local or of a parameter, which the output reads more than once.");
			return;
		}

		var count = LowerValue(size);
		if (!IsName(count))
			count = Held(count);
		var type = array.Type with { Nullable = false };
		var read = array.Type.Nullable ? new NonNull(array, type) : array;
		if (count is not Literal { Value: int known } || known < 0)
		{
			var outOfRange = Compilation.GetTypeByMetadataName("System.ArgumentOutOfRangeException")!;
			into.Add(new IfElse(new Binary(BinaryOp.Less, count, Zero, false, IrType.Bool), new Throw("ArgumentOutOfRangeException: newSize", BoundError(outOfRange)), null));
		}

		var length = new Length(read);
		var resized = new Name(Fresh("resized"), type);
		Stmt resize = new IfElse(
			new Binary(BinaryOp.NotEqual, length, count, false, IrType.Bool),
			new Block(
			[
				new Declare(resized.Identifier, type, new NewArray(count, type)),
				new Evaluate(new Intrinsic(IntrinsicKind.Copy, [read, Zero, resized, Zero, new Conditional(new Binary(BinaryOp.Less, count, length, false, IrType.Bool), count, length, IrType.Int)], IrType.Void)),
				new Evaluate(new Assign(array, resized, array.Type)),
			]),
			null);
		if (FlowState(target) == NullableFlowState.MaybeNull)
			resize = new IfElse(new Binary(BinaryOp.Equal, array, new NullLiteral(array.Type with { Nullable = true }), false, IrType.Bool), new Evaluate(new Assign(array, new NewArray(count, type), array.Type)), resize);
		into.Add(resize);
	}

	/// <summary>
	/// The test of a ThrowIf method of <c>ArgumentException</c> or <c>ArgumentOutOfRangeException</c> that the subset
	/// lowers, or null for another method. The test of a string is null when it is the test of null and of
	/// <c>IsNullOrEmpty</c> or <c>IsNullOrWhiteSpace</c>, and that of a number is the comparison that throws.
	/// </summary>
	private static (string? Of, BinaryOp Op, bool Other)? ThrowIfTest(IMethodSymbol method)
	{
		if (IsSystemType(method.ContainingType, "ArgumentException"))
		{
			return method.Name switch
			{
				"ThrowIfNullOrEmpty" => ("IsNullOrEmpty", BinaryOp.Equal, false),
				"ThrowIfNullOrWhiteSpace" => ("IsNullOrWhiteSpace", BinaryOp.Equal, false),
				_ => null,
			};
		}

		if (!IsSystemType(method.ContainingType, "ArgumentOutOfRangeException"))
			return null;
		return method.Name switch
		{
			"ThrowIfZero" => (null, BinaryOp.Equal, false),
			"ThrowIfNegative" => (null, BinaryOp.Less, false),
			"ThrowIfNegativeOrZero" => (null, BinaryOp.LessOrEqual, false),
			"ThrowIfEqual" => (null, BinaryOp.Equal, true),
			"ThrowIfNotEqual" => (null, BinaryOp.NotEqual, true),
			"ThrowIfGreaterThan" => (null, BinaryOp.Greater, true),
			"ThrowIfGreaterThanOrEqual" => (null, BinaryOp.GreaterOrEqual, true),
			"ThrowIfLessThan" => (null, BinaryOp.Less, true),
			"ThrowIfLessThanOrEqual" => (null, BinaryOp.LessOrEqual, true),
			_ => null,
		};
	}

	/// <summary>
	/// A ThrowIf method of <c>ArgumentException</c> of a string, or of <c>ArgumentOutOfRangeException</c> of an int or a
	/// long, which throws as <see cref="LowerThrow"/> throws a new exception of .NET, with the parameter's name that C#
	/// gives. <c>ThrowIfNullOrEmpty</c> and <c>ThrowIfNullOrWhiteSpace</c> throw ArgumentNullException for null and
	/// ArgumentException for the rest. A double is refused, because .NET tests its sign, so -0.0 is negative, and orders
	/// NaN below every number.
	/// </summary>
	private void ThrowIf(InvocationExpressionSyntax invocation, IMethodSymbol method, (string? Of, BinaryOp Op, bool Other) test, List<Stmt> into)
	{
		var display = $"{method.ContainingType.Name}.{method.Name}";
		var given = new Dictionary<IParameterSymbol, ExpressionSyntax>(SymbolEqualityComparer.Default);
		foreach (var (argument, index) in invocation.ArgumentList.Arguments.Select((argument, index) => (argument, index)))
		{
			var parameter = argument.NameColon is { } named ? method.Parameters.FirstOrDefault(candidate => candidate.Name == named.Name.Identifier.Text) : method.Parameters.ElementAtOrDefault(index);
			if (parameter is not null)
				given[parameter] = argument.Expression;
		}

		if (!given.TryGetValue(method.Parameters[0], out var argumentValue) || (test.Other && !given.ContainsKey(method.Parameters[1])))
		{
			Report(invocation, "call", $"{display} takes the values it tests.");
			return;
		}

		var type = method.Parameters[0].Type;
		if (test.Of is null && type.SpecialType is not (SpecialType.System_Int32 or SpecialType.System_Int64))
		{
			Report(
				invocation, "call",
				$"{display} tests an int or a long. A {Display(type)} has no lowering, because .NET tests a double's sign, so -0.0 is negative, and orders NaN below every number.");
			return;
		}

		var nameParameter = method.Parameters.FirstOrDefault(parameter => parameter.Name == "paramName");
		string? name = argumentValue.ToString();
		if (nameParameter is not null && given.TryGetValue(nameParameter, out var nameValue))
			name = ThrownName(nameValue, display);
		if (name is null)
			return;

		var argumentException = Compilation.GetTypeByMetadataName("System.ArgumentException")!;
		var outOfRange = Compilation.GetTypeByMetadataName("System.ArgumentOutOfRangeException")!;
		if (ConstantThrowIf(test, argumentValue, test.Other ? given[method.Parameters[1]] : null) is { } thrown)
		{
			// tsc refuses a test of constants, as !"", and Java a statement after a throw, so the output throws in an if of true.
			var error = thrown == "ArgumentOutOfRangeException" ? outOfRange : thrown == "ArgumentNullException" ? Compilation.GetTypeByMetadataName("System.ArgumentNullException")! : argumentException;
			into.Add(new IfElse(new Literal(true, IrType.Bool), new Throw(Named(thrown, name), BoundError(error)), null));
			return;
		}

		if (IsConstant(argumentValue) && (!test.Other || IsConstant(given[method.Parameters[1]])))
			return;
		var value = Widen(LowerValue(argumentValue), type, argumentValue);
		if (!IsName(value))
			value = Held(value);
		if (test.Of is { } stringTest)
		{
			var nullException = Compilation.GetTypeByMetadataName("System.ArgumentNullException")!;
			into.Add(new IfElse(
				new Binary(BinaryOp.Equal, value, new NullLiteral(value.Type with { Nullable = true }), false, IrType.Bool),
				new Throw(Named("ArgumentNullException", name), BoundError(nullException)),
				null));
			var tested = Compilation.GetSpecialType(SpecialType.System_String).GetMembers(stringTest).OfType<IMethodSymbol>().First(candidate => candidate.Parameters.Length == 1);
			if (bindings.Of(tested) is not { } bound)
			{
				Report(invocation, "call", $"string.{stringTest}, which {display} calls, has no binding.");
				return;
			}

			into.Add(new IfElse(LowerBound(invocation, tested, null, [value], bound, IrType.Bool), new Throw(Named("ArgumentException", name), BoundError(argumentException)), null));
			return;
		}

		var kind = type.SpecialType == SpecialType.System_Int64 ? IrType.Long : IrType.Int;
		Expr other = test.Other ? Widen(LowerValue(given[method.Parameters[1]]), type, given[method.Parameters[1]]) : kind == IrType.Long ? new Literal(0L, IrType.Long) : Zero;
		into.Add(new IfElse(new Binary(test.Op, value, other, false, IrType.Bool), new Throw(Named("ArgumentOutOfRangeException", name), BoundError(outOfRange)), null));
	}

	private bool IsConstant(ExpressionSyntax value) => _model.GetConstantValue(value).HasValue;

	/// <summary>
	/// The name of the exception a ThrowIf method throws of constants, which C# knows, or null when its values are not
	/// constants or it does not throw.
	/// </summary>
	private string? ConstantThrowIf((string? Of, BinaryOp Op, bool Other) test, ExpressionSyntax value, ExpressionSyntax? other)
	{
		if (_model.GetConstantValue(value) is not { HasValue: true, Value: var tested })
			return null;
		if (test.Of is { } stringTest)
		{
			var text = tested as string;
			if (text is null)
				return "ArgumentNullException";
			return (stringTest == "IsNullOrEmpty" ? text.Length == 0 : string.IsNullOrWhiteSpace(text)) ? "ArgumentException" : null;
		}

		long against = 0;
		if (other is not null)
		{
			if (_model.GetConstantValue(other) is not { HasValue: true, Value: var given })
				return null;
			against = System.Convert.ToInt64(given, CultureInfo.InvariantCulture);
		}

		var number = System.Convert.ToInt64(tested, CultureInfo.InvariantCulture);
		var throws = test.Op switch
		{
			BinaryOp.Equal => number == against,
			BinaryOp.NotEqual => number != against,
			BinaryOp.Less => number < against,
			BinaryOp.LessOrEqual => number <= against,
			BinaryOp.Greater => number > against,
			_ => number >= against,
		};
		return throws ? "ArgumentOutOfRangeException" : null;
	}

	/// <summary>
	/// The parameter's name that a ThrowIf method gives, which the text of its throw names: a constant, or no name for a
	/// value without a side effect, as a parameter that holds the name. The subset reads no message of an exception of .NET,
	/// so the name is in the text only. Null, after a problem, for a value with a side effect.
	/// </summary>
	private string? ThrownName(ExpressionSyntax name, string display)
	{
		if (_model.GetConstantValue(name) is { HasValue: true, Value: string text })
			return text;
		if (IsPure(name))
			return "";
		Report(name, "call", $"The name that {display} gives is a constant, or a value without a side effect, as a parameter. Read it into a local first.");
		return null;
	}

	/// <summary>The text of an exception of .NET that a ThrowIf method throws: its type, and the parameter's name when it has one.</summary>
	private static string Named(string thrown, string name) => name.Length == 0 ? thrown : $"{thrown}: {name}";

	/// <summary>
	/// <c>ArgumentNullException.ThrowIfNull(x)</c>, which throws ArgumentNullException as <see cref="LowerThrow"/> throws a
	/// new exception of .NET, with the text of the argument that C# gives as the parameter's name.
	/// </summary>
	private void ThrowIfNull(InvocationExpressionSyntax invocation, IMethodSymbol method, List<Stmt> into)
	{
		var arguments = invocation.ArgumentList.Arguments;
		var argument = arguments.FirstOrDefault(given => given.NameColon is null || given.NameColon.Name.Identifier.Text == method.Parameters[0].Name)?.Expression;
		if (argument is null)
		{
			Report(invocation, "call", "ArgumentNullException.ThrowIfNull takes the argument it tests.");
			return;
		}

		var type = _model.GetTypeInfo(argument).Type;
		if (type is null || type.IsValueType || type is ITypeParameterSymbol)
		{
			Report(argument, "call", $"ArgumentNullException.ThrowIfNull tests a reference, which may be null. A {type?.ToDisplayString() ?? "value"} has no lowering.");
			return;
		}

		var named = arguments.FirstOrDefault(given => given != arguments.First(first => first.Expression == argument))?.Expression;
		var name = named is null ? argument.ToString() : ThrownName(named, "ArgumentNullException.ThrowIfNull");
		if (name is null)
			return;

		var value = LowerValue(argument);
		if (!IsName(value))
			value = Held(value);
		var thrown = Compilation.GetTypeByMetadataName("System.ArgumentNullException")!;
		into.Add(new IfElse(
			new Binary(BinaryOp.Equal, value, new NullLiteral(value.Type with { Nullable = true }), false, IrType.Bool),
			new Throw(Named("ArgumentNullException", name), BoundError(thrown)),
			null));
	}
}
