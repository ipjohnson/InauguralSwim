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

	private static bool IsSystemType(INamedTypeSymbol? type, string name) =>
		type is { ContainingType: null } && type.Name == name && type.ContainingNamespace is { Name: "System", ContainingNamespace.IsGlobalNamespace: true };

	/// <summary>
	/// A call of a member of .NET that the lowerer writes itself, because a binding cannot: <c>object.ReferenceEquals</c>,
	/// <c>Array.Empty</c>, <c>RuntimeHelpers.IsReferenceOrContainsReferences</c>, and <c>Array.IndexOf</c>,
	/// <c>Array.BinarySearch</c>, <c>MemoryExtensions.BinarySearch</c>, <c>Array.Sort</c>, <c>MemoryExtensions.Sort</c> and
	/// <c>HashCode.Combine</c>, which are generic and call a method of a feature of C#, and <c>double.Parse</c>,
	/// <c>double.TryParse</c> and the reads of <c>BinaryPrimitives</c>, which take a span, and the members of numbers and
	/// enums of <see cref="LowerNumber"/>. <c>Array.Resize</c>, <c>ArgumentNullException.ThrowIfNull</c> and
	/// <c>Array.Clone</c> and <c>CollectionExtensions.AddRange</c> of a span are refused here, where they are not a statement
	/// of their own or the operand of a cast. <c>Array.AsReadOnly</c> is a view of the array as a list. Null for any other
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
			case "Empty" when isArray && method.IsGenericMethod:
				var type = Map(method.ReturnType, invocation);
				return type.Element is Kind.Char or Kind.Int or Kind.Double ? new Intrinsic(IntrinsicKind.EmptyArray, [], type) : new NewArray(Zero, type);
			case "IndexOf" when isArray:
				return IndexOf(invocation, method);
			case "BinarySearch" when isArray:
				return BinarySearch(invocation, method);
			case "IsReferenceOrContainsReferences" when IsRuntimeHelpers(owner) && method is { IsGenericMethod: true, TypeArguments: [var held] }:
				return ReferencesTest(held, invocation);
			case "Concat" when owner.SpecialType == SpecialType.System_String:
				return StringConcat(invocation, method);
			case "Create" when owner is { Name: "SearchValues", Arity: 0, ContainingNamespace: { Name: "Buffers", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } } }:
				return LowerSearchValuesCreate(invocation, method);
			case var _ when IsSystemType(owner, "MemoryExtensions") && CharSpanMember(method) is { } member:
				return CharSpanCall(invocation, method, member, null, null);
			case "IndexOf" or "Contains" when IsSystemType(owner, "MemoryExtensions"):
				return SpanIndexOf(invocation, method);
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
			case "AddRange" when IsSpanAddRange(method):
				Report(invocation, "call", "AddRange of a span is a statement of its own.");
				return Zero;
			case var name when ThrowIfTest(method) is not null:
				Report(invocation, "call", $"{owner.Name}.{name} is a statement of its own.");
				return Zero;
			case "Clone" when isArray:
				Report(invocation, "call", "Array.Clone gives an object, so it is the operand of a cast to the array's type, as (int[])values.Clone().");
				return Zero;
			case var name when IsSystemType(owner, "Math") && EngineMath.Contains(name):
				Report(
					invocation, "call",
					$"Math.{name} gives results that differ between the engines of the targets, so it has no lowering. Call a port of it written in the subset, as SplashTheMusical's JsMath is.");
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

		if (IsSpanAddRange(method))
		{
			LowerSpanAddRange(invocation, method, into);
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
	/// because the new array would share each struct with the span's.
	/// </summary>
	private Expr LowerSpanToArray(InvocationExpressionSyntax invocation, ExpressionSyntax span, ITypeSymbol element)
	{
		if (IsCopiedElement(element))
		{
			Report(invocation, "struct-copy", $"ToArray of a span of {StructText(element)} has no lowering. Each element is an object of its own in the output, so write a loop that copies each.");
			return Zero;
		}

		var copied = SpanOf(span);
		return new Intrinsic(IntrinsicKind.CopyOfRange, [copied.Array, copied.Offset, copied.Count], copied.Array.Type with { Nullable = false });
	}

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

	/// <summary><c>Array.IndexOf</c> of an array of int, double, char or string, which calls the feature array_index_of.</summary>
	private Expr IndexOf(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (method is not { IsGenericMethod: true, TypeArguments: [var element] } || !(Primitive(element) is Kind.Int or Kind.Double or Kind.Char || element.SpecialType == SpecialType.System_String))
		{
			Report(invocation, "call", "Array.IndexOf takes an array of int, double, char or string, whose Equals every target has.");
			return Zero;
		}

		return FeatureMethod(ArrayIndexOfFeature, method, [.. method.Parameters.Select(parameter => parameter.Type)], Arguments(invocation.ArgumentList, method, invocation), invocation);
	}

	/// <summary>
	/// <c>Array.BinarySearch</c> of a whole array or of a run of it, of int, short, ushort or char by their order, or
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
			|| element.SpecialType is not (SpecialType.System_Int32 or SpecialType.System_Int16 or SpecialType.System_UInt16 or SpecialType.System_Char or SpecialType.System_String)
			|| arguments.Any(argument => argument.NameColon is not null) || arguments.Count != method.Parameters.Length
			|| (compared && !(isText && IsOrdinalComparerValue(arguments[^1].Expression))) || (isText && !compared))
		{
			Report(
				invocation, "call",
				"Array.BinarySearch searches an array of int, short, ushort or char by their order, or of strings with StringComparer.Ordinal, whole or a run of it.");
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
		return FeatureMethod(ArrayBinarySearchFeature, method, parameters, lowered, invocation);
	}

	/// <summary>Whether an expression is <c>StringComparer.Ordinal</c>.</summary>
	private bool IsOrdinalComparerValue(ExpressionSyntax comparer) =>
		_model.GetSymbolInfo(comparer).Symbol is IPropertySymbol { Name: "Ordinal", ContainingType: { Name: "StringComparer", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } } };

	/// <summary>
	/// <c>string.Concat</c> of two to four strings or spans of chars, which is the <c>+</c> of their texts: a span's text
	/// is <c>new string(span)</c>, and a string that is null is empty, as in .NET.
	/// </summary>
	private Expr StringConcat(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		var arguments = invocation.ArgumentList.Arguments;
		if (method.Parameters.Length is < 2 or > 4 || arguments.Count != method.Parameters.Length
			|| !method.Parameters.All(parameter => parameter.Type.SpecialType == SpecialType.System_String || (IsSpan(parameter.Type) && ((INamedTypeSymbol)parameter.Type).TypeArguments[0].SpecialType == SpecialType.System_Char)))
		{
			Report(invocation, "call", "string.Concat joins two to four strings or spans of chars. Join more with +, or with string.Join of an array.");
			return new Literal("", IrType.String);
		}

		var parts = new List<Expr>();
		foreach (var (argument, parameter) in arguments.Zip(method.Parameters))
		{
			if (IsSpan(parameter.Type) && SpanText(argument.Expression) is { } text)
			{
				parts.Add(text);
			}
			else if (IsSpan(parameter.Type))
			{
				var run = SpanOf(argument.Expression);
				parts.Add(new Intrinsic(IntrinsicKind.StringOf, [run.Array, run.Offset, run.Count], IrType.String));
			}
			else
			{
				parts.Add(LowerValue(argument.Expression));
			}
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
	/// span_index_of with the span, and <c>Contains</c> of one, which is whether that index is 0 or more. A span of byte,
	/// sbyte, short or ushort is an array of ints in every target, so it calls the method of ints.
	/// </summary>
	private Expr SpanIndexOf(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		var plain = method.GetConstructedReducedFrom() ?? method;
		var arguments = invocation.ArgumentList.Arguments.Select(argument => argument.Expression).ToList();
		if (method.ReducedFrom is not null && invocation.Expression is MemberAccessExpressionSyntax access)
			arguments.Insert(0, access.Expression);
		if (plain is not { IsGenericMethod: true, TypeArguments: [var element], Parameters: [_, var value] }
			|| !SymbolEqualityComparer.Default.Equals(value.Type, element) || Primitive(element) is not (Kind.Int or Kind.Double or Kind.Char or Kind.String) || arguments.Count != 2)
		{
			Report(invocation, "call", $"{plain.Name} of a span finds one int, byte, sbyte, short, ushort, double, char or string in a span of them.");
			return Zero;
		}

		var span = SpanOf(arguments[0]);
		var intType = Compilation.GetSpecialType(SpecialType.System_Int32);
		var held = Primitive(element) == Kind.Int ? intType : element;
		var readOnly = Compilation.GetTypeByMetadataName("System.ReadOnlySpan`1")!.Construct(held);
		var index = FeatureMethod(
			SpanIndexOfFeature, $"MemoryExtensions.{plain.Name}", "IndexOf", intType, [readOnly, held], [span.Array, span.Offset, span.Count, LowerValue(arguments[1])], invocation);
		return plain.Name == "Contains" ? new Binary(BinaryOp.GreaterOrEqual, index, Zero, false, IrType.Bool) : index;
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
	/// element, which calls the feature array_binary_search with the span. It gives the index in the span, as .NET does.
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

		var span = SpanOf(arguments[0]);
		var intType = Compilation.GetSpecialType(SpecialType.System_Int32);
		var held = Primitive(element) == Kind.Int ? intType : element;
		var readOnly = Compilation.GetTypeByMetadataName("System.ReadOnlySpan`1")!.Construct(held);
		return FeatureMethod(
			ArrayBinarySearchFeature, "MemoryExtensions.BinarySearch", "SearchSpan", intType, [readOnly, held], [span.Array, span.Offset, span.Count, LowerValue(arguments[1])], invocation);
	}

	/// <summary>
	/// <c>MemoryExtensions.StartsWith</c>, <c>EndsWith</c> and <c>SequenceEqual</c> of two spans of int, byte, sbyte, short
	/// or ushort, each an array of ints in every target, which call the feature span_sequence with both spans.
	/// </summary>
	private Expr SpanSequence(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		var plain = method.GetConstructedReducedFrom() ?? method;
		var arguments = invocation.ArgumentList.Arguments.Select(argument => argument.Expression).ToList();
		if (method.ReducedFrom is not null && invocation.Expression is MemberAccessExpressionSyntax access)
			arguments.Insert(0, access.Expression);
		if (plain is not { IsGenericMethod: true, TypeArguments: [var element], Parameters: [var first, var second] } || Primitive(element) != Kind.Int
			|| !IsSpan(first.Type) || !IsSpan(second.Type) || arguments.Count != 2)
		{
			Report(invocation, "call", $"{plain.Name} of a span compares two spans of int, byte, sbyte, short, ushort or char. A comparer and a span of another element have no lowering.");
			return Zero;
		}

		var span = SpanOf(arguments[0]);
		var other = SpanOf(arguments[1]);
		var readOnly = Compilation.GetTypeByMetadataName("System.ReadOnlySpan`1")!.Construct(Compilation.GetSpecialType(SpecialType.System_Int32));
		return FeatureMethod(SpanSequenceFeature, plain, [readOnly, readOnly], [span.Array, span.Offset, span.Count, other.Array, other.Offset, other.Count], invocation);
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
	/// <c>Array.Sort</c> of an array of int or double, whole or a run of it, and <c>Sort</c> of a span of int or double,
	/// which call the feature array_sort with a span.
	/// </summary>
	private Expr Sort(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		var reduced = method.ReducedFrom is not null;
		var plain = method.GetConstructedReducedFrom() ?? method;
		var arguments = invocation.ArgumentList.Arguments.Select(argument => argument.Expression).ToList();
		if (reduced && invocation.Expression is MemberAccessExpressionSyntax access)
			arguments.Insert(0, access.Expression);
		if (plain is not { IsGenericMethod: true, TypeArguments: [var element] } || Primitive(element) is not (Kind.Int or Kind.Double)
			|| !(plain.Parameters.Length == 1 || (plain.Parameters.Length == 3 && plain.Parameters[0].Type is IArrayTypeSymbol && plain.Parameters[1].Type.SpecialType == SpecialType.System_Int32)))
		{
			Report(invocation, "call", "Sort sorts an array or a span of int or double, or a run of an array, by the order of its elements. A comparer and a second array have no lowering.");
			return Zero;
		}

		var keys = plain.Parameters.Length == 3 ? Slice(SpanOf(arguments[0]), arguments[1], arguments[2], isEnd: false) : SpanOf(arguments[0]);
		var span = Compilation.GetTypeByMetadataName("System.Span`1")!.Construct(element);
		return FeatureMethod(ArraySortFeature, plain, [span], [keys.Array, keys.Offset, keys.Count], invocation);
	}

	/// <summary>
	/// <c>HashCode.Combine</c> of one to eight values, which calls the feature hash_code_combine with the hash of each, so
	/// every target gives the same value. A value is an int, a char, an enum, a bool, a uint, a long, a double, a string,
	/// or an object of a class of the sources that overrides GetHashCode, whose hash is its GetHashCode. A record, a
	/// struct and an object that keeps object's GetHashCode have a hash of their own in each target, and a nullable value
	/// and a type parameter have no one hash, so the rule <c>hash</c> refuses them.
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
	/// <c>double.Parse</c> and <c>double.TryParse</c> of a string or a span of chars, with <c>NumberStyles.Float</c>, or
	/// with <c>AllowThousands</c> too as an overload without a style takes it, and <c>CultureInfo.InvariantCulture</c>. They
	/// call the feature double_parse with whether the style takes thousands, and TryParse's out value is an array of one
	/// element. A span that is a string, or <c>AsSpan</c> of a string, is passed as that string or its <c>Substring</c>, as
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
		var thousands = true;
		if (parameters.FirstOrDefault(parameter => parameter.Type is { Name: "NumberStyles", ContainingNamespace: { Name: "Globalization", ContainingNamespace.Name: "System" } }) is { } style)
		{
			var value = Given(style);
			var constant = value is null
				? style.HasExplicitDefaultValue ? style.ExplicitDefaultValue : null
				: _model.GetConstantValue(value) is { HasValue: true } given ? given.Value : null;
			if (constant is (int)NumberStyles.Float)
			{
				thousands = false;
			}
			else if (constant is not (int)(NumberStyles.Float | NumberStyles.AllowThousands))
			{
				Report(
					(SyntaxNode?)value ?? invocation, "call",
					$"{name} parses with NumberStyles.Float, or with NumberStyles.Float | NumberStyles.AllowThousands as an overload without a style does. Another style has no lowering.");
				return Zero;
			}
		}

		List<Expr> lowered = [];
		if (isSpan && SpanText(arguments[0].Expression) is { } spanText)
		{
			lowered.Add(spanText);
		}
		else if (isSpan)
		{
			var span = SpanOf(arguments[0].Expression);
			lowered.AddRange([span.Array, span.Offset, span.Count]);
		}
		else
		{
			lowered.Add(LowerValue(arguments[0].Expression));
		}

		lowered.Add(new Literal(thousands, IrType.Bool));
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
			$"HashCode.Combine and HashCode.Add hash an int, a char, an enum, a bool, a uint, a long, a double, a string, an object of a class of the sources that overrides GetHashCode, or a record of the sources whose fields are public fields or auto-properties of such values, which every target hashes alike. A value that may be null is one without a side effect. A {Display(type!)}{(type?.NullableAnnotation == NullableAnnotation.Annotated ? "?" : "")} has a hash of its own in each target.");
		return Zero;
	}

	/// <summary>
	/// The hash of a value of a type, or null when the type has a hash of its own in each target. A value that may be null
	/// hashes to 0 when it is null, as .NET's <c>HashCode</c> hashes null, so it is read twice and has no side effect. A
	/// record is the combination of the hash of each field that its equality compares, which are public fields and
	/// auto-properties, so records that are equal hash alike. <paramref name="records"/> are the records the value is in.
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

		if (type is not INamedTypeSymbol { TypeKind: TypeKind.Class } named || !IsSource(named))
			return null;
		var mayBeNull = named.NullableAnnotation == NullableAnnotation.Annotated;
		if (mayBeNull && !pure)
			return null;
		Expr Present() => mayBeNull ? new NonNull(value(), value().Type with { Nullable = false }) : value();
		Expr? hash = null;
		if (!named.IsRecord && HashCodeOverride(named) is { } hashCode)
		{
			hash = new Call(Present(), Owner(hashCode.ContainingType, at), hashCode.Name, [], false, IrType.Int, Signature(hashCode));
		}
		else if (named.IsRecord && pure && !records.Contains(named.OriginalDefinition) && RecordFields(named) is { } fields)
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
	/// The members a record of the sources reads its fields by, from its first base record on, with their types: each
	/// public or internal field, and each public or internal property whose getter gives its backing field. Null when a
	/// field that the record's equality compares has no such member, or when the record declares its own GetHashCode.
	/// </summary>
	private static List<(ISymbol Member, ITypeSymbol Type)>? RecordFields(INamedTypeSymbol record)
	{
		var chain = new List<INamedTypeSymbol>();
		for (var at = record; at is { IsRecord: true } && IsSource(at); at = at.BaseType)
			chain.Insert(0, at);
		if (chain[0].BaseType is { SpecialType: not SpecialType.System_Object })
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
	/// <c>Array.Resize(ref a, n)</c> of an array that is a local, a parameter or a field: a negative size throws as .NET's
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
		if (array is not (Name or FieldRef { Target: null or ThisRef or Name }))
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
		if (_model.GetTypeInfo(target).Nullability.FlowState == NullableFlowState.MaybeNull)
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
			name = _model.GetConstantValue(nameValue) is { HasValue: true, Value: string text } ? text : null;
		if (name is null)
		{
			Report(given[nameParameter!], "call", $"The name that {display} gives is a constant.");
			return;
		}

		var argumentException = Compilation.GetTypeByMetadataName("System.ArgumentException")!;
		var outOfRange = Compilation.GetTypeByMetadataName("System.ArgumentOutOfRangeException")!;
		if (ConstantThrowIf(test, argumentValue, test.Other ? given[method.Parameters[1]] : null) is { } thrown)
		{
			// tsc refuses a test of constants, as !"", and Java a statement after a throw, so the output throws in an if of true.
			var error = thrown == "ArgumentOutOfRangeException" ? outOfRange : thrown == "ArgumentNullException" ? Compilation.GetTypeByMetadataName("System.ArgumentNullException")! : argumentException;
			into.Add(new IfElse(new Literal(true, IrType.Bool), new Throw($"{thrown}: {name}", BoundError(error)), null));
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
				new Throw("ArgumentNullException: " + name, BoundError(nullException)),
				null));
			var tested = Compilation.GetSpecialType(SpecialType.System_String).GetMembers(stringTest).OfType<IMethodSymbol>().First(candidate => candidate.Parameters.Length == 1);
			if (bindings.Of(tested) is not { } bound)
			{
				Report(invocation, "call", $"string.{stringTest}, which {display} calls, has no binding.");
				return;
			}

			into.Add(new IfElse(LowerBound(invocation, tested, null, [value], bound, IrType.Bool), new Throw("ArgumentException: " + name, BoundError(argumentException)), null));
			return;
		}

		var kind = type.SpecialType == SpecialType.System_Int64 ? IrType.Long : IrType.Int;
		Expr other = test.Other ? Widen(LowerValue(given[method.Parameters[1]]), type, given[method.Parameters[1]]) : kind == IrType.Long ? new Literal(0L, IrType.Long) : Zero;
		into.Add(new IfElse(new Binary(test.Op, value, other, false, IrType.Bool), new Throw("ArgumentOutOfRangeException: " + name, BoundError(outOfRange)), null));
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
		var name = named is null ? argument.ToString() : _model.GetConstantValue(named) is { HasValue: true, Value: string text } ? text : null;
		if (name is null)
		{
			Report(named!, "call", "The name that ArgumentNullException.ThrowIfNull gives is a constant.");
			return;
		}

		var value = LowerValue(argument);
		if (!IsName(value))
			value = Held(value);
		var thrown = Compilation.GetTypeByMetadataName("System.ArgumentNullException")!;
		into.Add(new IfElse(
			new Binary(BinaryOp.Equal, value, new NullLiteral(value.Type with { Nullable = true }), false, IrType.Bool),
			new Throw("ArgumentNullException: " + name, BoundError(thrown)),
			null));
	}
}
