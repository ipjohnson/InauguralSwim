using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

/// <summary>
/// The front end's part for <c>Queue&lt;T&gt;</c>, <c>Stack&lt;T&gt;</c>, <c>LinkedList&lt;T&gt;</c>,
/// <c>LinkedListNode&lt;T&gt;</c>, <c>ArrayBufferWriter&lt;byte&gt;</c>, <c>Encoding</c>, <c>UTF8Encoding</c>,
/// <c>Ascii</c>, <c>JsonDocument</c>, <c>StringInfo</c> and <c>TextElementEnumerator</c>. Their runtime classes replace
/// these types, their constructors and their members in every target. This part also lowers <c>foreach</c> over a queue,
/// a stack or a linked list.
/// Streams, text readers and writers, <c>Utf8JsonWriter</c> and <c>JavaScriptEncoder</c> use the same replacement, and so
/// do <c>ConcurrentDictionary&lt;TKey, TValue&gt;</c>, <c>ConditionalWeakTable&lt;TKey, TValue&gt;</c> and
/// <c>IEqualityComparer&lt;T&gt;</c>, whose creation and members the part for them gives.
/// </summary>
internal sealed partial class Lowerer
{
	/// <summary>
	/// The feature whose class replaces a type of .NET, as <c>queue</c>, <c>array_buffer_writer</c> or <c>memory_stream</c>,
	/// or null for another type. The buffer writer is of bytes only, because the subset has no span of a type parameter.
	/// Every encoding the class makes is UTF-8, so <c>Encoding</c> is the class too, and a member of another encoding, as
	/// <c>Encoding.ASCII</c>, is one the class does not declare. In the same way the one stream, text writer and text reader
	/// the subset makes are a <c>MemoryStream</c>, a <c>StringWriter</c> and a <c>StringReader</c>, so <c>Stream</c>,
	/// <c>TextWriter</c> and <c>TextReader</c> are their classes.
	/// </summary>
	private static string? ReplacingFeature(ITypeSymbol? type) => type switch
	{
		INamedTypeSymbol { Arity: 1 } named => named.Name switch
		{
			"Queue" when IsCollectionsGeneric(named) => "queue",
			"Stack" when IsCollectionsGeneric(named) => "stack",
			"ArrayBufferWriter" when IsSystemBuffers(named) && named.TypeArguments[0].SpecialType == SpecialType.System_Byte => "array_buffer_writer",
			"SortedSet" when IsCollectionsGeneric(named) => "sorted_set",
			"LinkedList" when IsCollectionsGeneric(named) => "linked_list",
			"LinkedListNode" when IsCollectionsGeneric(named) => "linked_list_node",
			"IEqualityComparer" when IsCollectionsGeneric(named) => "key_comparer",
			_ => null,
		},
		INamedTypeSymbol { Name: "SortedDictionary", Arity: 2 } sorted when IsCollectionsGeneric(sorted) => "sorted_dictionary",
		INamedTypeSymbol { Name: "ConcurrentDictionary", Arity: 2 } concurrent when InNamespace(concurrent, "System.Collections.Concurrent") => "concurrent_dictionary",
		INamedTypeSymbol { Name: "ConditionalWeakTable", Arity: 2 } table when InNamespace(table, "System.Runtime.CompilerServices") => "conditional_weak_table",
		INamedTypeSymbol { Name: "Encoding" or "UTF8Encoding", Arity: 0, ContainingType: null } encoding when IsSystemText(encoding) => "utf8_encoding",
		INamedTypeSymbol { Name: "Ascii", Arity: 0, ContainingType: null } ascii when IsSystemText(ascii) => "ascii",
		INamedTypeSymbol { Name: "CancellationTokenSource", Arity: 0, ContainingType: null } source when IsSystemThreading(source) => "cancellation_token_source",
		INamedTypeSymbol { Name: "Lock", Arity: 0, ContainingType: null } held when IsSystemThreading(held) => "lock",
		INamedTypeSymbol { Name: "OperationCanceledException" } canceled when IsSystemType(canceled, "OperationCanceledException") => "operation_canceled_exception",
		INamedTypeSymbol { Name: "TimeProvider" } clock when IsSystemType(clock, "TimeProvider") => "time_provider",
		INamedTypeSymbol { Name: "JsonDocument", Arity: 0, ContainingType: null } document when IsSystemTextJson(document) => "json_document",
		INamedTypeSymbol { Name: "Stream" or "MemoryStream", Arity: 0 } stream when InNamespace(stream, "System.IO") => "memory_stream",
		INamedTypeSymbol { Name: "TextWriter" or "StringWriter", Arity: 0 } writer when InNamespace(writer, "System.IO") => "string_writer",
		INamedTypeSymbol { Name: "TextReader" or "StringReader", Arity: 0 } reader when InNamespace(reader, "System.IO") => "string_reader",
		INamedTypeSymbol { Name: "Utf8JsonWriter", Arity: 0 } json when IsSystemTextJson(json) => "utf8_json_writer",
		INamedTypeSymbol { Name: "JavaScriptEncoder", Arity: 0 } encoder when InNamespace(encoder, "System.Text.Encodings.Web") => "java_script_encoder",
		INamedTypeSymbol { Name: "StringInfo", Arity: 0 } info when InNamespace(info, "System.Globalization") => "string_info",
		INamedTypeSymbol { Name: "TextElementEnumerator", Arity: 0 } elements when InNamespace(elements, "System.Globalization") => "text_element_enumerator",
		_ => null,
	};

	/// <summary>Whether a type of .NET, not nested in another, is of the namespace of the full name, as <c>System.IO</c>.</summary>
	private static bool InNamespace(INamedTypeSymbol type, string name) => type.ContainingType is null && type.ContainingNamespace?.ToDisplayString() == name;

	private static bool IsSystemThreading(INamedTypeSymbol type) =>
		type.ContainingNamespace is { Name: "Threading", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } };

	private static bool IsSystemBuffers(INamedTypeSymbol type) =>
		type is { ContainingType: null, ContainingNamespace: { Name: "Buffers", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } } };

	/// <summary>
	/// Whether a type of .NET is one a class of a feature replaces, as <c>Queue&lt;T&gt;</c>.
	/// </summary>
	private static bool IsReplaced(ITypeSymbol? type) => ReplacingFeature(type) is not null;

	/// <summary>
	/// The class of the feature that replaces a type, of the type's type argument when the class is generic, or null when
	/// the run has no such feature. Its unit is the feature's, so <see cref="Owner"/> names it as a class of the feature.
	/// </summary>
	private INamedTypeSymbol? FeatureClass(INamedTypeSymbol replaced)
	{
		if (ReplacingFeature(replaced) is not { } name || !_featureUnits.ContainsKey(name))
			return null;
		var className = $"InauguralSwim.Features.{Feature.ClassName(name)}";
		return replaced.Arity > 0 && Compilation.GetTypeByMetadataName($"{className}`{replaced.Arity}") is { } generic
			? generic.Construct([.. replaced.TypeArguments])
			: Compilation.GetTypeByMetadataName(className);
	}

	/// <summary>
	/// The member of the feature's class that replaces a member of a replaced type, the one of its name and kind, and of its
	/// parameters where the class declares more than one method of the name, or null for a member of another type and for
	/// one the class does not declare, which is refused as a member of .NET. A constructor is a public one of the call's
	/// parameters, or of the call's count alone when the class is generic, as <c>Queue(int)</c> of <c>Queue&lt;T&gt;</c>.
	/// So <c>new CancellationTokenSource(500)</c>, whose feature takes only a TimeSpan, is refused.
	/// </summary>
	private ISymbol? FeatureMember(ISymbol member)
	{
		if (IsReplacedStruct(member.ContainingType))
			return StructFeature(member.ContainingType) is { } replaced ? StructMember(member, replaced) : null;
		if (IsSearchValues(member.ContainingType))
			return member is IMethodSymbol { IsStatic: false } searched && SearchValuesFeature() is { } values
				? values.GetMembers(searched.Name).OfType<IMethodSymbol>().FirstOrDefault(candidate => !candidate.IsStatic && candidate.Parameters.Length == searched.Parameters.Length)
				: null;
		if (!IsReplaced(member.ContainingType) || FeatureClass(member.ContainingType) is not { } feature)
			return null;
		if (ReplacingFeature(member.ContainingType) is "linked_list" or "linked_list_node" && member is IMethodSymbol linked)
			return LinkedListMember(linked, feature);
		if (ReplacingFeature(member.ContainingType) == "utf8_encoding" && member is IMethodSymbol { Name: "GetString", Parameters: [{ Type: IArrayTypeSymbol }, _, _] })
			return feature.GetMembers("GetStringOfRun").OfType<IMethodSymbol>().FirstOrDefault();
		if (IsKeyedReplaced(member.ContainingType) && member is IMethodSymbol keyed)
			return keyed.MethodKind == MethodKind.Constructor ? null : KeyedMember(keyed, feature);
		return member switch
		{
			IMethodSymbol { MethodKind: MethodKind.Constructor } constructor => feature.InstanceConstructors.Where(made => made.DeclaredAccessibility == Accessibility.Public && made.Parameters.Length == constructor.Parameters.Length).ToList() is [var made]
				&& (feature.Arity > 0 || SameParameters(made, constructor, feature)) ? made
				: feature.InstanceConstructors.FirstOrDefault(made => made.DeclaredAccessibility == Accessibility.Public && SameParameters(made, constructor, feature)),
			IMethodSymbol method => feature.GetMembers(method.Name).OfType<IMethodSymbol>().ToList() is [var only] ? Fits(only, method) ? only : null
				: feature.GetMembers(method.Name).OfType<IMethodSymbol>().FirstOrDefault(candidate => candidate.IsStatic == method.IsStatic && SameParameters(candidate, method, feature)),
			IPropertySymbol { IsIndexer: false } property => feature.GetMembers(property.Name).OfType<IPropertySymbol>().FirstOrDefault(),
			IPropertySymbol { IsIndexer: true } indexer => feature.GetMembers(WellKnownMemberNames.Indexer).OfType<IPropertySymbol>().FirstOrDefault(made => made.Parameters.Length == indexer.Parameters.Length),
			_ => null,
		};
	}

	/// <summary>
	/// The method of the feature linked_list or linked_list_node that replaces one of <c>LinkedList&lt;T&gt;</c> or
	/// <c>LinkedListNode&lt;T&gt;</c>: the one of its name whose parameters are nodes where the method's are, and values
	/// where the method's are. An overload the class does not declare, as <c>AddFirst(LinkedListNode&lt;T&gt;)</c> and
	/// <c>Remove(T)</c>, is refused as a member of .NET.
	/// </summary>
	private static IMethodSymbol? LinkedListMember(IMethodSymbol method, INamedTypeSymbol feature)
	{
		static bool IsNode(ITypeSymbol type) => type is INamedTypeSymbol { Name: "LinkedListNode", Arity: 1 };
		var candidates = method.MethodKind == MethodKind.Constructor ? feature.InstanceConstructors : feature.GetMembers(method.Name).OfType<IMethodSymbol>();
		return candidates.FirstOrDefault(candidate => candidate.DeclaredAccessibility == Accessibility.Public && candidate.IsStatic == method.IsStatic
			&& candidate.Parameters.Length == method.Parameters.Length
			&& candidate.Parameters.Zip(method.Parameters).All(pair => pair.Second.RefKind == RefKind.None && IsNode(pair.First.Type) == IsNode(pair.Second.Type)));
	}

	/// <summary>
	/// Whether the one method of a name that a feature's class declares takes the arguments of a method of .NET of that
	/// name: as many or more, as an out value's default after it, and a span where the method takes one. Another overload,
	/// as <c>Write(ReadOnlySpan&lt;byte&gt;)</c> of a stream whose class declares <c>Write(byte[], int, int)</c>, is one the
	/// class does not declare.
	/// </summary>
	private static bool Fits(IMethodSymbol candidate, IMethodSymbol method) =>
		candidate.Parameters.Length >= method.Parameters.Length && method.Parameters.Zip(candidate.Parameters).All(pair => IsSpan(pair.First.Type) == IsSpan(pair.Second.Type));

	/// <summary>
	/// <c>w.Write(bytes)</c>, <c>BuffersExtensions.Write</c> of a replaced buffer writer, as a call of the feature's
	/// <c>Write</c>, or null for another call.
	/// </summary>
	private Expr? LowerBufferWrite(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (method is not { MethodKind: MethodKind.ReducedExtension, Name: "Write", ContainingType: { Name: "BuffersExtensions" } extensions } || !IsSystemBuffers(extensions)
			|| invocation.Expression is not MemberAccessExpressionSyntax { Expression: var writer } || _model.GetTypeInfo(writer).Type is not INamedTypeSymbol type
			|| !IsReplaced(type) || FeatureClass(type)?.GetMembers("Write").OfType<IMethodSymbol>().FirstOrDefault() is not { } write)
			return null;
		return CallOf(invocation, write, IrType.Void);
	}

	/// <summary>The member of a feature that replaces a symbol, or the symbol itself.</summary>
	private ISymbol? FeatureSymbol(ISymbol? symbol) => symbol is not null && FeatureMember(symbol) is { } replaced ? replaced : symbol;

	/// <summary>The type of a replaced type, the feature's class, or a refusal when the run has no such feature.</summary>
	private IrType MapReplaced(INamedTypeSymbol collection, bool nullable, SyntaxNode at)
	{
		if (IsSorted(collection))
			RefuseSortedKey(collection, at);
		if (FeatureClass(collection) is { } feature)
			return new IrType(Kind.Object, Reference: Owner(feature, at), Nullable: nullable);
		Report(at, "type", $"The type {Display(collection)} has no lowering, because the run has no feature {ReplacingFeature(collection)}.");
		return IrType.Int;
	}

	/// <summary>
	/// A call of a member of a replaced type, as a call of the feature's member. <c>TryDequeue</c>, <c>TryPop</c>,
	/// <c>TryPeek</c> and <c>TryGetValue</c> take .NET's default of the type of their out value after it, which the feature
	/// writes when the collection holds no such element, because the subset has no default of a type parameter.
	/// </summary>
	private Expr? LowerReplacedCall(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (method is { Name: "Add", IsStatic: false } && IsSystemType(method.ContainingType, "HashCode"))
			return LowerHashAdd(invocation, method);
		if (FeatureMember(method) is not IMethodSymbol member)
			return null;
		if (LowerHostUtf8(invocation, member) is { } converted)
			return converted;
		if (IsSpan(member.ReturnType))
		{
			if (invocation.Parent is ExpressionStatementSyntax)
				return CallOf(invocation, member, IrType.Packed);
			Report(invocation, "span-return", "A call that returns a span is a statement, or a span that the output reads into locals before its statement.");
			return Zero;
		}

		if (method.Parameters is not [.., { RefKind: RefKind.Out } outValue] || member.Parameters.Length != method.Parameters.Length + 1)
			return CallOf(invocation, member, ReturnType(member, invocation));
		var arguments = invocation.ArgumentList.Arguments;
		if (arguments.Count != method.Parameters.Length || arguments.Any(argument => argument.NameColon is not null))
		{
			Report(invocation, "call", $"{member.Name} takes its arguments in order, without names.");
			return Zero;
		}

		var receiver = Receiving(invocation.Expression, Receiver(invocation.Expression), member);
		List<Expr> lowered = [.. arguments.SkipLast(1).Select(argument => LowerCopy(argument.Expression))];
		lowered.Add(OutArgument(arguments[^1].Expression, member.Parameters[^2]));
		lowered.Add(AbsentOf(outValue.Type, invocation));
		return new Call(receiver, Owner(member.ContainingType, invocation), member.Name, lowered, false, IrType.Bool, Signature(member));
	}

	/// <summary>
	/// <c>GetString</c>, <c>GetBytes</c> or <c>GetByteCount</c> of <c>Encoding.UTF8</c> as an intrinsic that each target
	/// writes with its own UTF-8 codec, or null for another member, another receiver and a call with named arguments,
	/// which call the feature utf8_encoding. <paramref name="member"/> is the feature's member that replaces the call's.
	/// </summary>
	private Expr? LowerHostUtf8(InvocationExpressionSyntax invocation, IMethodSymbol member)
	{
		if (invocation.Expression is not MemberAccessExpressionSyntax { Expression: var receiver }
			|| _model.GetSymbolInfo(receiver).Symbol is not IPropertySymbol { Name: "UTF8", IsStatic: true, ContainingType: { Name: "Encoding" } encoding }
			|| !IsSystemText(encoding) || invocation.ArgumentList.Arguments.Any(argument => argument.NameColon is not null))
			return null;
		var given = invocation.ArgumentList.Arguments.Select(argument => argument.Expression).ToList();
		static bool IsText(ITypeSymbol type) => type.SpecialType == SpecialType.System_String;
		switch (member.Name, member.Parameters.Select(parameter => parameter.Type).ToList())
		{
			case ("GetString", [IArrayTypeSymbol]):
			case ("GetString", [var span]) when IsSpan(span):
				{
					var bytes = SpanOf(given[0]);
					return new Intrinsic(IntrinsicKind.Utf8Decode, [bytes.Array, bytes.Offset, bytes.Count], IrType.String);
				}

			case ("GetStringOfRun", [_, _, _]):
				return new Intrinsic(IntrinsicKind.Utf8Decode, [.. given.Select(LowerValue)], IrType.String);
			case ("GetBytes", [var text]) when IsText(text):
				return new Intrinsic(IntrinsicKind.Utf8Encode, [LowerValue(given[0])], IrType.ArrayOf(Kind.Byte));
			case ("GetBytes", [var chars, var bytes]) when IsSpan(chars) && IsSpan(bytes):
				{
					var from = KindedSpanOf(given[0]);
					var into = SpanOf(given[1]);
					return Dispatched(
						[from], [from.Array, from.Offset, from.Count, into.Array, into.Offset, into.Count], (passed, _) => new Intrinsic(IntrinsicKind.Utf8EncodeInto, passed, IrType.Int));
				}

			case ("GetByteCount", [var text]) when IsText(text):
				return new Intrinsic(IntrinsicKind.Utf8ByteCount, [LowerValue(given[0])], IrType.Int);
			case ("GetByteCount", [var chars]) when IsSpan(chars):
				{
					var from = KindedSpanOf(given[0]);
					return Dispatched([from], [from.Array, from.Offset, from.Count], (passed, _) => new Intrinsic(IntrinsicKind.Utf8ByteCount, passed, IrType.Int));
				}

			default:
				return null;
		}
	}

	/// <summary>
	/// <c>foreach</c> over a replaced collection, in .NET's order, as a <c>for</c> over the indexes of the feature's
	/// <c>At</c>: a queue from its head and a stack from its top. The collection is read into a local once, as C# reads it,
	/// and so is its count, because the body does not add or remove elements: .NET throws where it does. An item that is
	/// a tuple is a local for each element.
	/// </summary>
	private void LowerReplacedForEach(ForEachStatementSyntax loop, ILocalSymbol item, INamedTypeSymbol collection, List<Stmt> into)
	{
		if (FeatureClass(collection) is not { } feature)
		{
			MapReplaced(collection, false, loop.Expression);
			return;
		}

		if (IsSortedDictionary(collection))
		{
			LowerSortedPairForEach(loop, item, collection, feature, into);
			return;
		}

		if (IsKeyedReplaced(collection))
		{
			LowerConcurrentPairForEach(loop, item, collection, feature, into);
			return;
		}

		var read = LowerValue(loop.Expression);
		var local = new Name(Fresh("q"), read.Type with { Nullable = false });
		into.Add(new Declare(local.Identifier, local.Type, read));
		var count = new Name(Fresh("n"), IrType.Int);
		var index = new Name(Fresh("i"), IrType.Int);
		var counted = feature.GetMembers("Count").OfType<IPropertySymbol>().First();
		into.Add(new Declare(count.Identifier, IrType.Int, Member(local, counted, loop.Expression)));
		var at = feature.GetMembers("At").OfType<IMethodSymbol>().First();
		var itemType = LocalType(item, loop);
		List<Stmt> body;
		if (IsTuple(item.Type) && itemType.Kind == Kind.Tuple)
		{
			var held = new Name(Fresh("e"), itemType with { Nullable = false });
			body = [new Declare(held.Identifier, held.Type, new Call(local, Owner(feature, loop.Expression), at.Name, [index], false, held.Type, Signature(at)))];
			TupleLocalOf(item, held, body);
		}
		else
		{
			body = [new Declare(Rename(item.Name), itemType, new Call(local, Owner(feature, loop.Expression), at.Name, [index], false, Map(at.ReturnType, loop.Expression), Signature(at)))];
		}

		LowerStatement(loop.Statement, body);
		into.Add(new ForLoop(
			[new Declare(index.Identifier, IrType.Int, Zero)], [], new Binary(BinaryOp.Less, index, count, false, IrType.Bool),
			[new Step(index, true, false, IrType.Int)], new Block(body)));
	}
}
