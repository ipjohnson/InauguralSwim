using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

internal sealed partial class Lowerer
{
	// Spans

	// The span locals of CollectionsMarshal.AsSpan of a list, and the type of the list their array is.
	private readonly Dictionary<ILocalSymbol, IrType> _listSpans = new(SymbolEqualityComparer.Default);

	/// <summary>
	/// The array, offset and length of a span expression, for a place that takes an array: a span of chars over a string or
	/// of either kind is copied to one, as <see cref="CharsOf"/> gives.
	/// </summary>
	private Triple SpanOf(ExpressionSyntax syntax) => CharsOf(KindedSpanOf(syntax));

	/// <summary>
	/// The array, offset and length of a span expression. The array of a span of chars is of the kind the body being lowered
	/// holds it as: a string, an array of chars, or <see cref="Kind.TextOrChars"/>. Each part may be written more than once in the output, so the
	/// expression is made of names, fields and slices whose arguments have no side effect. An array that is not a name, a
	/// string with a side effect and a call that returns a span are read into locals before the statement.
	/// </summary>
	private Triple KindedSpanOf(ExpressionSyntax syntax)
	{
		syntax = Unwrap(syntax);
		if (_before is not null && _heldSpans.TryGetValue(syntax, out var held) && ReferenceEquals(held.Before, _before))
			return held.Span;
		return HoldHoisted(syntax, _before?.Count, MadeSpan(syntax));
	}

	private Triple MadeSpan(ExpressionSyntax syntax)
	{
		if (syntax is CastExpressionSyntax { Expression: var cast } && Unwrap(cast) is CollectionExpressionSyntax castCollection && IsSpan(_model.GetTypeInfo(syntax).Type))
			return SpanData(castCollection, _model.GetTypeInfo(syntax).Type);
		if (syntax is CollectionExpressionSyntax collection)
			return SpanData(collection, _model.GetTypeInfo(collection).ConvertedType);
		if (syntax is SwitchExpressionSyntax switching && _model.GetTypeInfo(switching).ConvertedType is { } switched && IsSpan(switched))
			return SwitchSpan(switching, SpanArray(switched, syntax));
		var type = _model.GetTypeInfo(syntax).Type;
		if (syntax is CastExpressionSyntax { Expression: var operand } && IsSpan(type)
			&& _model.GetTypeInfo(operand).Type is { } from && (IsSpan(from) || from is IArrayTypeSymbol || from.SpecialType == SpecialType.System_String))
			return KindedSpanOf(operand);
		if (type is IArrayTypeSymbol)
		{
			if (IsPure(syntax))
			{
				var lowered = LowerValue(syntax);
				return new Triple(lowered, Zero, new Length(lowered));
			}

			if (_before is null || !Hoists(syntax))
			{
				Report(syntax, "span", "An array that becomes a span here is not a name. The output writes it twice, and a local before the statement would change what runs first. Assign the array to a local first.");
				return Empty(Map(type, syntax));
			}

			var value = LowerValue(syntax);
			var array = new Name(Fresh("a"), value.Type with { Nullable = false });
			_before.Add(new Declare(array.Identifier, array.Type, value));
			return Hold(syntax, new Triple(array, Zero, new Length(array)));
		}

		if (type?.SpecialType == SpecialType.System_String)
			return TextOfString(syntax);

		if (!IsSpan(type))
		{
			Report(syntax, "span", $"{syntax.Kind()} is not a span.");
			return Empty(IrType.ArrayOf(Kind.Int));
		}

		var arrayType = SpanArray(type!, syntax);
		if (syntax.IsKind(SyntaxKind.DefaultLiteralExpression) || syntax is DefaultExpressionSyntax)
			return Empty(arrayType);
		if (syntax is LiteralExpressionSyntax { RawKind: (int)SyntaxKind.Utf8StringLiteralExpression } utf8)
			return Utf8Literal(utf8, arrayType);

		if (syntax is ConditionalExpressionSyntax conditional)
			return ConditionalSpan(conditional, arrayType);
		if (syntax is StackAllocArrayCreationExpressionSyntax stack)
			return StackArray(stack, arrayType);
		if (syntax is ElementAccessExpressionSyntax { ArgumentList.Arguments: [{ Expression: var partIndex }] } partAccess && SplitRange(partIndex) is { } part)
			return SplitPart(KindedSpanOf(partAccess.Expression), part);
		if (syntax is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.Text: "AsSpan" } partOf, ArgumentList.Arguments: [{ Expression: var partRange }] }
			&& SplitRange(partRange) is { } asSpanPart)
			return SplitPart(KindedSpanOf(partOf.Expression), asSpanPart);
		if (syntax is ElementAccessExpressionSyntax { ArgumentList.Arguments: [{ Expression: RangeExpressionSyntax range }] } ranged)
			return Slice(KindedSpanOf(ranged.Expression), range.LeftOperand, range.RightOperand, isEnd: true, ranged.Expression);
		if (syntax is ElementAccessExpressionSyntax { ArgumentList.Arguments: [{ Expression: var byRange }] } rangedBy && IsSystemRange(_model.GetTypeInfo(byRange).Type))
			return SliceByRange(KindedSpanOf(rangedBy.Expression), byRange);
		if (syntax is BinaryExpressionSyntax { RawKind: (int)SyntaxKind.CoalesceExpression } coalesce)
			return CoalesceSpan(coalesce, arrayType);
		var symbol = FeatureSymbol(_model.GetSymbolInfo(syntax).Symbol);
		switch (symbol)
		{
			case ILocalSymbol local when IsBoxed(local):
				return Unboxed(SpanBoxes(local, syntax));
			case IParameterSymbol parameter when IsBoxedSpan(parameter) || IsBoxedValueSpan(parameter):
				return Unboxed(SpanBoxes(parameter, syntax));
			case ILocalSymbol or IParameterSymbol:
				var name = Rename(symbol.Name);
				if (symbol is ILocalSymbol spanLocal && _listSpans.TryGetValue(spanLocal, out var listType))
					return new Triple(new Name(name + "_a", listType), Zero, new Name(name + "_n", IrType.Int));
				return new Triple(new Name(name + "_a", KindedArray(symbol, type!, syntax)), new Name(name + "_o", IrType.Int), new Name(name + "_n", IrType.Int));
			case IFieldSymbol or IPropertySymbol when IsHeldMember(symbol):
				return FieldSpan(syntax, symbol);
			case IMethodSymbol { Name: "Slice" } method when IsSpan(method.ContainingType)
				&& syntax is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access, ArgumentList.Arguments: { Count: 1 or 2 } arguments }:
				return Slice(KindedSpanOf(access.Expression), arguments[0].Expression, arguments.Count == 2 ? arguments[1].Expression : null, isEnd: false, access.Expression);
			case IMethodSymbol { Name: "AsSpan" } asSpan when IsSystemType(asSpan.ContainingType, "MemoryExtensions")
				&& syntax is InvocationExpressionSyntax { ArgumentList.Arguments.Count: 0, Expression: MemberAccessExpressionSyntax access }:
				return KindedSpanOf(access.Expression);
			case IMethodSymbol { Name: "AsSpan" } when syntax is InvocationExpressionSyntax
			{
				ArgumentList.Arguments: { Count: 1 or 2 } arguments, Expression: MemberAccessExpressionSyntax access,
			} && _model.GetTypeInfo(access.Expression).Type is IArrayTypeSymbol or { SpecialType: SpecialType.System_String }:
				return Slice(KindedSpanOf(access.Expression), arguments[0].Expression, arguments.Count == 2 ? arguments[1].Expression : null, isEnd: false, access.Expression);
			case IMethodSymbol trim when IsSystemType(trim.ContainingType, "MemoryExtensions") && trim.Name is "Trim" or "TrimStart" or "TrimEnd"
				&& syntax is InvocationExpressionSyntax trimmed:
				return TrimmedSpan(trimmed, trim, arrayType);
			case IPropertySymbol { Name: "Empty", IsStatic: true } empty when IsSpan(empty.ContainingType):
				return Empty(arrayType);
			case IMethodSymbol { Name: "AsSpan", ContainingType: var marshal } when IsCollectionsMarshal(marshal)
				&& syntax is InvocationExpressionSyntax { ArgumentList.Arguments: [{ Expression: var list }] } listSpan:
				return ListSpan(listSpan, list, arrayType);
			case IPropertySymbol property when StaticData(property) is not null:
				var data = new FieldRef(null, Owner(property.ContainingType, syntax), property.Name, IsCharSpan(type) ? ArrayOfKind(MemberKind(property, KindIn)) : arrayType);
				return new Triple(data, Zero, new Length(data));
			case IMethodSymbol or IPropertySymbol when IsSource(symbol):
				if (_before is null || !Hoists(syntax) || SpanCall(syntax, _before) is not { } call)
				{
					if (InPlaceSpanCall(syntax) is { } inPlace)
						return inPlace;
					Report(
						syntax, "span-return",
						"A call that returns a span is read into locals before its statement, and here that would change what runs first. Assign the span to a local before the statement, or call a member that only reads fields and slices them.");
					return Empty(arrayType);
				}

				return HoldSpanCall(call, SpanCallArray(call, arrayType), _before);
		}

		Report(syntax, "span", $"This span expression has no lowering: {syntax.Kind()}. A span is a local, a parameter, a field, a slice, an array, a string or a call of the sources that returns one.");
		return Empty(arrayType);
	}

	/// <summary>The type of the array of a span field or a span auto-property: a string, either kind, or an array of its elements.</summary>
	private IrType HeldArrayType(ISymbol member, ITypeSymbol span, SyntaxNode at) => GlobalKind(member) switch
	{
		SpanKind.Text => IrType.String,
		SpanKind.Either => IrType.TextOrChars,
		_ => SpanArray(span, at),
	};

	/// <summary>The three fields of a span field of a ref struct, or of a span auto-property, which the output writes as a span field of its name.</summary>
	private Triple HeldSpan(Expr? target, ISymbol member, SyntaxNode at)
	{
		var name = HeldName(member);
		var owner = Owner(member.ContainingType, at);
		var type = member is IPropertySymbol auto ? auto.Type : ((IFieldSymbol)member).Type;
		return new Triple(
			new FieldRef(target, owner, ArrayField(name), HeldArrayType(member, type, at)), new FieldRef(target, owner, name + "_o", IrType.Int), new FieldRef(target, owner, name + "_n", IrType.Int));
	}

	private static bool IsCollectionsMarshal(INamedTypeSymbol? type) =>
		type is { Name: "CollectionsMarshal", ContainingType: null, ContainingNamespace: { Name: "InteropServices", ContainingNamespace: { Name: "Runtime", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } } } };

	/// <summary>
	/// <c>CollectionsMarshal.AsSpan(list)</c> where C# converts it to a <c>ReadOnlySpan</c>: a new array of the list's
	/// elements, of the list's length. A list that is not a name is read into a local before the statement, as an array
	/// that is not a name. The array shares the list's
	/// objects, as .NET's span views them. A <c>Span</c> that writes the list, and a list of numbers other than ints and
	/// doubles, of chars or of bools, which Java's lists hold boxed, are refused.
	/// </summary>
	private Triple ListSpan(InvocationExpressionSyntax invocation, ExpressionSyntax list, IrType arrayType)
	{
		var converted = _model.GetTypeInfo(invocation).ConvertedType;
		var element = ((INamedTypeSymbol)_model.GetTypeInfo(invocation).Type!).TypeArguments[0];
		if (converted is not INamedTypeSymbol { Name: "ReadOnlySpan" })
		{
			Report(invocation, "span", "CollectionsMarshal.AsSpan here is a Span that writes the list, which has no lowering here, because a list is not an array in every target. Make it the initializer of a span local, whose array is the list, or pass it where a ReadOnlySpan is taken, which reads a copy of the list.");
			return Empty(arrayType);
		}

		if (Primitive(element) is not (Kind.Int or Kind.Double or Kind.String or Kind.Object))
		{
			Report(invocation, "span", $"CollectionsMarshal.AsSpan of a List<{Display(element)}> has no lowering, because Java holds its elements boxed and has no stream to unbox them. Hold the values in an array.");
			return Empty(arrayType);
		}

		// The copy of a list that is a name is written in place, and its length is the list's.
		if (IsPure(list))
			return new Triple(new Intrinsic(IntrinsicKind.ListToArray, [LowerValue(list)], arrayType), Zero, new Length(LowerValue(list)));
		if (_before is null || !Hoists(invocation))
		{
			Report(invocation, "span", "CollectionsMarshal.AsSpan of a list with a side effect is a copy of the list before its statement, and here a local there would change what runs first. Assign the list to a local first.");
			return Empty(arrayType);
		}

		var array = new Name(Fresh("a"), arrayType);
		_before.Add(new Declare(array.Identifier, arrayType, new Intrinsic(IntrinsicKind.ListToArray, [LowerValue(list)], arrayType)));
		return Hold(invocation, new Triple(array, Zero, new Length(array)));
	}

	/// <summary>The part of a span from the start to the end of a part of a loop over Split.</summary>
	private static Triple SplitPart(Triple whole, (Name Start, Name End) part) =>
		new(whole.Array, Add(whole.Offset, part.Start), Subtract(part.End, part.Start));

	/// <summary>
	/// A span of a conditional, as <c>end &lt; 0 ? rest : rest[..end]</c>. When no branch reads values into locals, each of
	/// the span's three parts is a conditional of the test, and a part that both branches share is written once. A test with
	/// a side effect is then read into a local before the statement, because each part writes it. When a branch reads values
	/// into locals, as <c>c ? Trim(text) : text</c>, three locals are declared before the statement, which an if statement
	/// assigns from the branch C# takes after that branch's locals. Where neither can be read before the statement, a test
	/// with a side effect or a branch that reads locals is refused with the rule <c>span</c>.
	/// </summary>
	private Triple ConditionalSpan(ConditionalExpressionSyntax conditional, IrType arrayType) =>
		ChosenSpan(conditional, LowerValue(conditional.Condition), conditional.Condition, conditional.WhenTrue, conditional.WhenFalse, arrayType);

	/// <summary>
	/// A span of <c>text ?? span</c>, whose left is a string or an array that may be null: the span of the left when it is
	/// not null, and the right's otherwise, as a conditional of that test. The left is written in the test and in the
	/// span, so one with a side effect is refused with the rule <c>span</c>.
	/// </summary>
	private Triple CoalesceSpan(BinaryExpressionSyntax coalesce, IrType arrayType)
	{
		if (!IsPure(coalesce.Left))
		{
			Report(coalesce.Left, "span", "The left of ?? of a span is written in its test and in the span, so it is a name, a field or another value without a side effect.");
			return Empty(arrayType);
		}

		var test = new Binary(BinaryOp.NotEqual, LowerValue(coalesce.Left), new NullLiteral(new IrType(Kind.Object, Nullable: true)), false, IrType.Bool);
		return ChosenSpan(coalesce, test, null, coalesce.Left, coalesce.Right, arrayType);
	}

	/// <summary>
	/// The span of one of two expressions by a test, which <paramref name="condition"/> is the syntax of when it may have a
	/// side effect, as <see cref="ConditionalSpan"/> gives. It is of the kind that <see cref="Joined"/> gives.
	/// </summary>
	private Triple ChosenSpan(ExpressionSyntax chosen, Expr test, ExpressionSyntax? condition, ExpressionSyntax trueSpan, ExpressionSyntax falseSpan, IrType arrayType)
	{
		var branching = _before is not null && Hoists(chosen);
		var whenTrue = new List<Stmt>();
		var whenFalse = new List<Stmt>();
		var first = branching ? Branch(trueSpan, whenTrue, KindedSpanOf) : KindedSpanOf(trueSpan);
		var second = branching ? Branch(falseSpan, whenFalse, KindedSpanOf) : KindedSpanOf(falseSpan);
		(arrayType, var joined) = Joined([first, second], arrayType);
		(first, second) = (joined[0], joined[1]);
		if (whenTrue.Count == 0 && whenFalse.Count == 0)
		{
			if (condition is not null && !IsPure(condition))
			{
				if (!branching)
				{
					Report(condition, "span", "The test of a conditional span with a side effect is read into a local before its statement, and here that would change what runs first.");
				}
				else
				{
					var held = new Name(Fresh("t"), IrType.Bool);
					_before!.Add(new Declare(held.Identifier, IrType.Bool, test));
					test = held;
				}
			}

			return new Triple(Choose(test, first.Array, second.Array, arrayType), Choose(test, first.Offset, second.Offset, IrType.Int), Choose(test, first.Count, second.Count, IrType.Int));
		}

		var array = new Name(Fresh("a"), arrayType);
		var offset = new Name(Fresh("o"), IrType.Int);
		var count = new Name(Fresh("n"), IrType.Int);
		foreach (var (branch, span) in new[] { (whenTrue, first), (whenFalse, second) })
		{
			branch.Add(new Evaluate(new Assign(array, span.Array, arrayType)));
			branch.Add(new Evaluate(new Assign(offset, span.Offset, IrType.Int)));
			branch.Add(new Evaluate(new Assign(count, span.Count, IrType.Int)));
		}

		_before!.Add(new Declare(array.Identifier, arrayType, null));
		_before.Add(new Declare(offset.Identifier, IrType.Int, null));
		_before.Add(new Declare(count.Identifier, IrType.Int, null));
		_before.Add(new IfElse(test, new Block(whenTrue), new Block(whenFalse)));
		return Hold(chosen, new Triple(array, offset, count));
	}

	/// <summary>
	/// A span of a switch expression, as <c>kind switch { 1 =&gt; a, _ =&gt; b[1..] }</c>. When no arm reads values into
	/// locals and no <c>when</c> has a side effect, each of the span's three parts is a conditional of the arms' tests, and
	/// a part that the arms share is written once. When an arm reads values into locals, three locals are declared before
	/// the statement, which an if statement of each arm's test assigns from the arm C# takes after that arm's locals.
	/// Where neither can be read before the statement, the arm or the <c>when</c> is refused with the rule <c>span</c>.
	/// </summary>
	private Triple SwitchSpan(SwitchExpressionSyntax switching, IrType arrayType)
	{
		var input = _model.GetTypeInfo(switching.GoverningExpression).Type;
		var isSpan = input is not null && IsCharSpan(input);
		if (!isSpan && !IsPure(switching.GoverningExpression))
			Report(switching.GoverningExpression, "switch", "The value a switch expression tests is written once per arm in the output, so it has no side effect.");
		if (switching.Arms is not [.., { Pattern: DiscardPatternSyntax, WhenClause: null } last])
		{
			Report(switching, "switch", "A switch expression ends with the arm _, which the output takes when no other arm matches.");
			return Empty(arrayType);
		}

		var branching = _before is not null && Hoists(switching);
		var tested = isSpan ? KindedSpanOf(switching.GoverningExpression) : (Triple?)null;
		var value = tested is null ? LowerValue(switching.GoverningExpression) : Zero;
		var arms = new List<(Expr Test, List<Stmt> Before, Triple Span)>();
		var quiet = true;
		foreach (var arm in switching.Arms)
		{
			Expr test = True;
			if (arm != last)
			{
				test = ArmTest(value, tested, input, arm.Pattern, switching.GoverningExpression);
				if (arm.WhenClause is { } when)
				{
					quiet &= IsPure(when.Condition);
					test = And(test, LowerValue(when.Condition));
				}
			}

			var before = new List<Stmt>();
			arms.Add((test, before, branching ? Branch(arm.Expression, before, KindedSpanOf) : KindedSpanOf(arm.Expression)));
		}

		(arrayType, var joined) = Joined([.. arms.Select(arm => arm.Span)], arrayType);
		arms = [.. arms.Zip(joined, (arm, span) => (arm.Test, arm.Before, span))];
		if (quiet && arms.All(arm => arm.Before.Count == 0))
		{
			var chosen = arms[^1].Span;
			for (var i = arms.Count - 2; i >= 0; i--)
			{
				var (test, _, span) = arms[i];
				chosen = new Triple(Choose(test, span.Array, chosen.Array, arrayType), Choose(test, span.Offset, chosen.Offset, IrType.Int), Choose(test, span.Count, chosen.Count, IrType.Int));
			}

			return chosen;
		}

		if (!branching)
		{
			Report(switching, "span", "A span of a switch expression whose when has a side effect is read into locals before its statement, and here that would change what runs first.");
			return Empty(arrayType);
		}

		var array = new Name(Fresh("a"), arrayType);
		var offset = new Name(Fresh("o"), IrType.Int);
		var count = new Name(Fresh("n"), IrType.Int);
		_before!.Add(new Declare(array.Identifier, arrayType, null));
		_before.Add(new Declare(offset.Identifier, IrType.Int, null));
		_before.Add(new Declare(count.Identifier, IrType.Int, null));
		Stmt? chain = null;
		for (var i = arms.Count - 1; i >= 0; i--)
		{
			var (test, before, span) = arms[i];
			before.Add(new Evaluate(new Assign(array, span.Array, arrayType)));
			before.Add(new Evaluate(new Assign(offset, span.Offset, IrType.Int)));
			before.Add(new Evaluate(new Assign(count, span.Count, IrType.Int)));
			chain = chain is null ? new Block(before) : new IfElse(test, new Block(before), chain);
		}

		_before.Add(chain!);
		return Hold(switching, new Triple(array, offset, count));
	}

	private static Expr Choose(Expr test, Expr whenTrue, Expr whenFalse, IrType type) =>
		whenTrue == whenFalse ? whenTrue : new Conditional(test, whenTrue, whenFalse, type);

	private Triple Hold(ExpressionSyntax syntax, Triple span)
	{
		_heldSpans[syntax] = (_before!, span);
		return span;
	}

	/// <summary>Holds a slice whose argument was read into a local before the statement, so a second read of it reads the local.</summary>
	private Triple HoldHoisted(ExpressionSyntax syntax, int? before, Triple span) =>
		_before is not null && _before.Count != before ? Hold(syntax, span) : span;

	/// <summary>
	/// A span of a collection expression's elements, a new array of them. A cast names its type, as
	/// <c>(ReadOnlySpan&lt;int&gt;)[a, b]</c>. Its length is the number of elements, so the output writes the array once.
	/// </summary>
	private Triple SpanData(CollectionExpressionSyntax collection, ITypeSymbol? type)
	{
		if (!IsSpan(type))
		{
			Report(collection, "span", $"A collection expression of {type?.ToDisplayString() ?? "?"} is not a span.");
			return Empty(IrType.ArrayOf(Kind.Int));
		}

		var arrayType = SpanArray(type!, collection);
		if (collection.Elements.Any(element => element is not ExpressionElementSyntax))
		{
			if (_before is null || !Hoists(collection))
			{
				Report(collection, "span", "A span's collection expression with a spread is a new array before its statement, and a local there would change what runs first.");
				return Empty(arrayType);
			}

			var made = LowerSpreadData(collection, Compilation.CreateArrayTypeSymbol(((INamedTypeSymbol)type!).TypeArguments[0]));
			var array = new Name(Fresh("a"), arrayType);
			_before.Add(new Declare(array.Identifier, arrayType, made));
			return Hold(collection, new Triple(array, Zero, new Length(array)));
		}

		var elements = collection.Elements.Cast<ExpressionElementSyntax>().Select(element => LowerCopy(element.Expression)).ToList();
		return new Triple(ArrayWith(elements, arrayType), Zero, new Literal(elements.Count, IrType.Int));
	}

	/// <summary>
	/// <c>stackalloc</c> that the arena of <see cref="StackAllocate"/> does not take, of another element or outside the
	/// initializer of a span local: a new array of zeroed elements, read into a local before its statement.
	/// </summary>
	private Triple StackArray(StackAllocArrayCreationExpressionSyntax creation, IrType arrayType)
	{
		if (creation.Type is not ArrayTypeSyntax { RankSpecifiers: [{ Sizes: [{ } size] }] } || creation.Initializer is not null)
		{
			Report(creation, "span", "stackalloc gives one length and no initializer.");
			return Empty(arrayType);
		}

		if (_before is null || !Hoists(creation))
		{
			Report(creation, "span", "stackalloc here is a new array before its statement, and a local there would change what runs first.");
			return Empty(arrayType);
		}

		if (((INamedTypeSymbol)_model.GetTypeInfo(creation).ConvertedType!).TypeArguments[0] is var element && IsCopiedStruct(element))
			ZeroOrRefuse(element, creation);
		var array = new Name(Fresh("a"), arrayType);
		var count = LowerValue(size);
		_before.Add(new Declare(array.Identifier, arrayType, NewReplacedStructArray(element, count, creation, arrayType) ?? new NewArray(count, arrayType)));
		return Hold(creation, new Triple(array, Zero, new Length(array)));
	}

	private static Triple Empty(IrType arrayType) =>
		new(new Intrinsic(IntrinsicKind.EmptyArray, [], arrayType), Zero, Zero);

	/// <summary><paramref name="second"/> is a length for <c>Slice</c> and an end for a range.</summary>
	private Triple Slice(Triple span, ExpressionSyntax? first, ExpressionSyntax? second, bool isEnd, ExpressionSyntax? source = null)
	{
		if (new[] { first, second }.Any(argument => argument is not null && _before is not null && !IsPure(argument) && Hoists(argument) && MayReplaceSource(argument, source)))
			span = new Triple(HoldField(span.Array), HoldField(span.Offset), HoldField(span.Count));
		var start = first is null ? Zero : SliceArgument(first, span, isEnd);
		Expr count;
		if (second is null)
			count = Subtract(span.Count, start);
		else if (isEnd)
			count = Subtract(SliceArgument(second, span, isEnd), start);
		else
			count = SliceArgument(second, span, isEnd);
		return new Triple(span.Array, Add(span.Offset, start), count);
	}

	/// <summary>An argument of a slice. <c>^n</c> of a range is the span's length less n.</summary>
	private Expr SliceArgument(ExpressionSyntax syntax, Triple span, bool isRange)
	{
		if (syntax is PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.IndexExpression } fromEnd)
		{
			if (isRange)
				return Subtract(span.Count, SliceArgument(fromEnd.Operand, span, isRange));
			Report(syntax, "span", "An index from the end has no lowering.");
		}
		else if (!IsPure(syntax))
		{
			if (_before is null || !Hoists(syntax))
			{
				Report(syntax, "span", "The argument of a slice with a side effect is read into a local before its statement, and here that would change what runs first.");
				return LowerValue(syntax);
			}

			var held = new Name(Fresh("s"), IrType.Int);
			_before.Add(new Declare(held.Identifier, IrType.Int, LowerValue(syntax)));
			return held;
		}

		return LowerValue(syntax);
	}

	private static bool IsPure(ExpressionSyntax syntax) => syntax switch
	{
		LiteralExpressionSyntax or IdentifierNameSyntax or ThisExpressionSyntax or PredefinedTypeSyntax or FieldExpressionSyntax => true,
		ParenthesizedExpressionSyntax inner => IsPure(inner.Expression),
		MemberAccessExpressionSyntax access => IsPure(access.Expression),
		MemberBindingExpressionSyntax => true,
		ElementBindingExpressionSyntax binding => binding.ArgumentList.Arguments.All(argument => IsPure(argument.Expression)),
		ConditionalAccessExpressionSyntax access => IsPure(access.Expression) && IsPure(access.WhenNotNull),
		CastExpressionSyntax cast => IsPure(cast.Expression),
		PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression } suppressed => IsPure(suppressed.Operand),
		CheckedExpressionSyntax inner => IsPure(inner.Expression),
		BinaryExpressionSyntax binary => IsPure(binary.Left) && IsPure(binary.Right),
		PrefixUnaryExpressionSyntax unary => !unary.IsKind(SyntaxKind.PreIncrementExpression) && !unary.IsKind(SyntaxKind.PreDecrementExpression) && IsPure(unary.Operand),
		ElementAccessExpressionSyntax element => IsPure(element.Expression) && element.ArgumentList.Arguments.All(argument => IsPure(argument.Expression)),
		TupleExpressionSyntax tuple => tuple.Arguments.All(argument => IsPure(argument.Expression)),
		_ => false,
	};

	private static Expr Add(Expr left, Expr right)
	{
		if (left is Literal { Value: 0 })
			return right;
		if (right is Literal { Value: 0 })
			return left;
		return new Binary(BinaryOp.Add, left, right, false, IrType.Int);
	}

	private static Expr Subtract(Expr left, Expr right) =>
		right is Literal { Value: 0 } ? left : new Binary(BinaryOp.Subtract, left, right, false, IrType.Int);

	/// <summary>
	/// A call of a method, a local function, a getter or an indexer of the sources that returns a span: the packed value
	/// and the array it views, or the tuple of a member that carries its array, as <see cref="Carries"/> gives, and no
	/// array. The array of a call that returns a slice of a span parameter is what its caller passes there, a string or an
	/// array. A receiver that the output would read twice is read into a local in <paramref name="into"/>.
	/// </summary>
	private (Expr Value, Expr? Array)? SpanCall(ExpressionSyntax syntax, List<Stmt>? into = null)
	{
		syntax = Unwrap(syntax);
		var call = SpanCallOn(syntax, into);
		if (ReceiverOf(syntax) is { } receiver)
			_heldReceivers.Remove(receiver);
		return call;
	}

	private (Expr Value, Expr? Array)? SpanCallOn(ExpressionSyntax syntax, List<Stmt>? into)
	{
		var symbol = FeatureSymbol(_model.GetSymbolInfo(syntax).Symbol);
		if (symbol is null || !IsSource(symbol))
			return null;
		if (syntax is InvocationExpressionSyntax invocation && symbol is IMethodSymbol { MethodKind: MethodKind.Ordinary } method && IsSpan(method.ReturnType))
		{
			RefuseErasedRoot(method, syntax);
			if (Carries(method))
				return (CallOf(invocation, method, CarriedType(method.ReturnType, method, syntax)), null);
			var arrayType = SpanArray(method.ReturnType, syntax);
			var root = RootOf(method);
			HoldReceiver(syntax, method, root, into);
			Expr array = root.Kind switch
			{
				RootKind.Parameter => ArgumentSpan(invocation.ArgumentList.Arguments[root.Index].Expression, method.Parameters[root.Index]).Array,
				RootKind.Field or RootKind.ArrayField => FieldRootArray(Receiver(invocation.Expression), Owner(method.ContainingType, syntax), root, arrayType, method.ContainingType),
				_ => new Intrinsic(IntrinsicKind.EmptyArray, [], arrayType),
			};
			return (CallOf(invocation, method, IrType.Packed), array);
		}

		if (syntax is InvocationExpressionSyntax local && symbol is IMethodSymbol { MethodKind: MethodKind.LocalFunction } function && IsSpan(function.ReturnType))
		{
			RefuseErasedRoot(function, syntax);
			if (Carries(function))
				return (new LocalCall(LocalFunctionName(function), Arguments(local.ArgumentList, function, local), CarriedType(function.ReturnType, function, syntax)), null);
			var arrayType = SpanArray(function.ReturnType, syntax);
			var root = RootOf(function);
			Expr array = root.Kind == RootKind.Parameter
				? ArgumentSpan(local.ArgumentList.Arguments[root.Index].Expression, function.Parameters[root.Index]).Array
				: new Intrinsic(IntrinsicKind.EmptyArray, [], arrayType);
			return (new LocalCall(LocalFunctionName(function), Arguments(local.ArgumentList, function, local), IrType.Packed), array);
		}

		if (syntax is ElementAccessExpressionSyntax element && symbol is IPropertySymbol { IsIndexer: true, GetMethod: { } get } indexer && IsSpan(indexer.Type)
			&& SourceIndexer(element) is not null)
		{
			var arrayType = SpanArray(indexer.Type, syntax);
			var root = RootOf(indexer);
			RefuseErasedRoot(indexer, syntax);
			HoldReceiver(syntax, indexer, root, into);
			var target = Receiving(element, LowerReceiver(element.Expression), indexer);
			var owner = Owner(indexer.ContainingType, syntax);
			if (Carries(indexer))
				return (new Call(target, owner, GetItem, Arguments(element.ArgumentList, get, element), false, CarriedType(indexer.Type, indexer, syntax), Signature(get)), null);
			Expr array = root.Kind is RootKind.Field or RootKind.ArrayField ? FieldRootArray(target, owner, root, arrayType, indexer.ContainingType) : new Intrinsic(IntrinsicKind.EmptyArray, [], arrayType);
			return (new Call(target, owner, GetItem, Arguments(element.ArgumentList, get, element), false, IrType.Packed, Signature(get)), array);
		}

		if (syntax is IdentifierNameSyntax or MemberAccessExpressionSyntax && symbol is IPropertySymbol property && IsSpan(property.Type) && StaticData(property) is null && !IsAuto(property))
		{
			var arrayType = SpanArray(property.Type, syntax);
			var root = RootOf(property);
			RefuseErasedRoot(property, syntax);
			HoldReceiver(syntax, property, root, into);
			var target = property.IsStatic ? null : Receiver(syntax);
			if (Carries(property))
				return (new Call(target, Owner(property.ContainingType, syntax), property.Name, [], true, CarriedType(property.Type, property, syntax)), null);
			Expr array = root.Kind is RootKind.Field or RootKind.ArrayField
				? FieldRootArray(target, Owner(property.ContainingType, syntax), root, arrayType, property.ContainingType)
				: new Intrinsic(IntrinsicKind.EmptyArray, [], arrayType);
			return (new Call(target, Owner(property.ContainingType, syntax), property.Name, [], true, IrType.Packed), array);
		}

		return null;
	}

	/// <summary>The type of the array of what <see cref="SpanCall"/> gives, which for a span of chars is a string where the span is over one.</summary>
	private static IrType SpanCallArray((Expr Value, Expr? Array) call, IrType arrayType) =>
		(call.Array?.Type ?? call.Value.Type.Elements![0]) is { Kind: Kind.String or Kind.TextOrChars } kinded ? kinded with { Nullable = false } : arrayType;

	/// <summary>
	/// The span a call passes to a span parameter of the sources: over a string to one that holds a string, of the kind
	/// of the value to one that holds either kind, and an array to another.
	/// </summary>
	private Triple ArgumentSpan(ExpressionSyntax value, IParameterSymbol parameter) =>
		IsCharSpan(parameter.Type) ? SpanFor(ArrayOfKind(GlobalKind(parameter)), value) : SpanOf(value);

	/// <summary>
	/// The collection expression of a static property that returns a <c>ReadOnlySpan</c> of constant ints, longs, doubles,
	/// chars or bools, as <c>static ReadOnlySpan&lt;double&gt; Table =&gt; [1.0, 0.5];</c>, or the constant string of one of
	/// chars, as <c>static ReadOnlySpan&lt;char&gt; Stops =&gt; " -";</c>, or null for another property. C#
	/// reads such a span from the assembly's data, and the output holds it as a static readonly array, or the string, of the
	/// property's name.
	/// </summary>
	private ExpressionSyntax? StaticData(ISymbol member)
	{
		if (member is not IPropertySymbol { IsStatic: true, Type: INamedTypeSymbol { Name: "ReadOnlySpan", TypeArguments: [var element] } type } || !IsSpan(type)
			|| Primitive(element) is not (Kind.Int or Kind.Long or Kind.Double or Kind.Char or Kind.Bool)
			|| member.DeclaringSyntaxReferences is not [var reference] || reference.GetSyntax() is not PropertyDeclarationSyntax declaration)
			return null;
		var arrow = declaration.ExpressionBody
			?? (declaration.AccessorList?.Accessors is [{ RawKind: (int)SyntaxKind.GetAccessorDeclaration, ExpressionBody: { } getter }] ? getter : null);
		var model = Model(declaration.SyntaxTree);
		if (arrow?.Expression is { } text && element.SpecialType == SpecialType.System_Char && model.GetConstantValue(text) is { HasValue: true, Value: string })
			return text;
		return arrow?.Expression is CollectionExpressionSyntax collection
			&& collection.Elements.All(item => item is ExpressionElementSyntax { Expression: var value } && model.GetConstantValue(value).HasValue)
				? collection
				: null;
	}

	/// <summary>
	/// A UTF-8 string literal, <c>"&lt;a"u8</c>: a private static readonly field of the type being lowered that holds its
	/// bytes, made once, as .NET reads the literal from the assembly's data. C# gives the literal as a ReadOnlySpan, which
	/// nothing writes through, so every evaluation shares the field's array, and so do the literals of one text in the
	/// type. In an interface, whose output has no field, it is a new array each time. A type without a base names its
	/// fields <c>U8_1</c> and on, and a type with bases <c>U8_d_1</c> and on, d the number of its bases, because
	/// TypeScript refuses a private static field of a derived class that its base class declares too.
	/// </summary>
	private Triple Utf8Literal(LiteralExpressionSyntax literal, IrType arrayType)
	{
		var text = literal.Token.ValueText;
		var bytes = System.Text.Encoding.UTF8.GetBytes(text);
		var length = new Literal(bytes.Length, IrType.Int);
		var array = new ArrayLiteral([.. bytes.Select(value => (Expr)new Literal((int)value, IrType.Int))], arrayType);
		if (_utf8Fields is not { } fields || _type.TypeKind == TypeKind.Interface)
			return new Triple(array, Zero, length);
		var field = fields.FirstOrDefault(held => held.Text == text).Field;
		if (field is null)
		{
			var depth = 0;
			for (var based = _type.BaseType; based is { SpecialType: not (SpecialType.System_Object or SpecialType.System_ValueType) }; based = based.BaseType)
				depth++;
			var prefix = depth == 0 ? "U8_" : $"U8_{depth}_";
			var count = fields.Count + 1;
			while (_type.MemberNames.Contains(prefix + count))
				count++;
			field = new FieldDecl(prefix + count, arrayType, true, true, true, array, PlaceOf(literal));
			fields.Add((text, field));
		}

		return new Triple(new FieldRef(null, Owner(_type, literal).Erased(), field.Identifier, arrayType), Zero, length);
	}

	/// <summary>
	/// An element of a span that a call returns, where the call cannot be read into locals before its statement, as in a
	/// loop's condition: <c>t.Low[i]</c> is the array field it views, at the call's offset plus i. The output reads the field
	/// before the call, so the call is a getter or a method that assigns nothing and calls nothing but AsSpan and Slice,
	/// and its object has no side effect. Null when the element is read otherwise.
	/// </summary>
	private Expr? SpanCallElement(ExpressionSyntax span, ExpressionSyntax index)
	{
		span = Unwrap(span);
		if ((_before is not null && Hoists(span)) || IsFromEnd(index))
			return null;
		var symbol = FeatureSymbol(_model.GetSymbolInfo(span).Symbol);
		var receiver = span switch
		{
			InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access } => access.Expression,
			MemberAccessExpressionSyntax access => access.Expression,
			ElementAccessExpressionSyntax access => access.Expression,
			_ => null,
		};
		if (symbol is not (IMethodSymbol or IPropertySymbol) || !IsSource(symbol) || (receiver is not null && !IsPure(receiver))
			|| RootOf(symbol).Kind is not (RootKind.Field or RootKind.ArrayField) || Carries(symbol) || !ReadsOnly(symbol) || SpanCall(span) is not { Array: { } array } call)
			return null;
		var at = new Intrinsic(IntrinsicKind.PackedOffset, [call.Value], IrType.Int);
		return CharOfSpan(new Triple(array, at, Zero), LowerValue(index)) ?? new Element(array, Add(at, LowerValue(index)), array.Type.ElementType());
	}

	/// <summary>
	/// A call that returns a span where it cannot be read into locals before its statement, as in a loop's condition or a
	/// <c>when</c>, written in place for each part of the span: <c>t.Low</c> is the field's array, the offset of the call
	/// and the length of the call. So the call is a getter or a method that assigns nothing and calls nothing but AsSpan
	/// and Slice, and its object and arguments have no side effect. Null when it is not such a call.
	/// </summary>
	private Triple? InPlaceSpanCall(ExpressionSyntax syntax)
	{
		syntax = Unwrap(syntax);
		var symbol = FeatureSymbol(_model.GetSymbolInfo(syntax).Symbol);
		var receiver = syntax switch
		{
			InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access } => access.Expression,
			MemberAccessExpressionSyntax access => access.Expression,
			ElementAccessExpressionSyntax access => access.Expression,
			_ => null,
		};
		var arguments = syntax switch
		{
			InvocationExpressionSyntax invocation => invocation.ArgumentList.Arguments,
			ElementAccessExpressionSyntax access => access.ArgumentList.Arguments,
			_ => default,
		};
		if (symbol is not (IMethodSymbol or IPropertySymbol) || !IsSource(symbol) || (receiver is not null && !IsPure(receiver))
			|| arguments.Any(argument => !argument.RefKindKeyword.IsKind(SyntaxKind.None) || !IsPure(argument.Expression)) || !ReadsOnly(symbol) || SpanCall(syntax) is not { } call)
			return null;
		if (call.Array is not { } array)
			return new Triple(new TupleItem(call.Value, 0, call.Value.Type.Elements![0]), new TupleItem(call.Value, 1, IrType.Int), new TupleItem(call.Value, 2, IrType.Int));
		return new Triple(array, new Intrinsic(IntrinsicKind.PackedOffset, [call.Value], IrType.Int), new Intrinsic(IntrinsicKind.PackedLength, [call.Value], IrType.Int));
	}

	/// <summary>Whether a member's body assigns nothing and calls nothing but AsSpan and Slice.</summary>
	private static bool ReadsOnly(ISymbol member) =>
		member.DeclaringSyntaxReferences is [var reference]
		&& !reference.GetSyntax().DescendantNodes().Any(node => node is AssignmentExpressionSyntax
			|| node.Kind() is SyntaxKind.PreIncrementExpression or SyntaxKind.PreDecrementExpression or SyntaxKind.PostIncrementExpression or SyntaxKind.PostDecrementExpression
			|| node is InvocationExpressionSyntax { Expression: not MemberAccessExpressionSyntax { Name.Identifier.Text: "AsSpan" or "Slice" } });

	/// <summary>
	/// Refuses a call of a member that returns a span of an array field of a type parameter, or a span of a type parameter
	/// with its array, where the type argument is a number, a bool or a struct of the sources that is not readonly. The
	/// member holds an array of its type parameter, which is not the array of that type argument in the output: TypeScript
	/// and Dart hold an int or a char in a typed array, and a bool or such a struct in an array without null.
	/// </summary>
	private void RefuseErasedRoot(ISymbol member, SyntaxNode at)
	{
		var root = RootOf(member);
		var declared = Carries(member) ? SpanElement(member.OriginalDefinition)
			: root.Kind == RootKind.ArrayField && member.ContainingType.OriginalDefinition is var type
				&& type.GetMembers(root.Field!).OfType<IFieldSymbol>().FirstOrDefault() is { Type: IArrayTypeSymbol { ElementType: ITypeParameterSymbol held } }
				&& SymbolEqualityComparer.Default.Equals(held.ContainingSymbol, type) ? held : null;
		if (declared is not ITypeParameterSymbol parameter)
			return;
		var argument = SpanElement(member);
		if (argument is ITypeParameterSymbol || (Primitive(argument) is Kind.Object or Kind.String && !IsCopiedStruct(argument)))
			return;
		var owner = parameter.ContainingSymbol.Name;
		Report(at, "type", $"The span is of the array of the type parameter {parameter.Name} of {owner}, which is not an array of {Display(argument)} in the output. Read the elements through a member of {owner}, or hold {Display(argument)} in a type of its own that is not generic.");
	}

	/// <summary>The type of the elements of the span that a method, a getter or an indexer returns.</summary>
	private static ITypeSymbol SpanElement(ISymbol member) =>
		((INamedTypeSymbol)(member is IMethodSymbol method ? method.ReturnType : ((IPropertySymbol)member).Type)).TypeArguments[0];

	/// <summary>
	/// The array of the span field whose slice a member returns, as <see cref="RootArray"/> gives it, of the kind the field
	/// holds. A field of this that the body being lowered binds to one kind is cast to it.
	/// </summary>
	private Expr FieldRootArray(Expr? target, TypeReference owner, Root root, IrType arrayType, INamedTypeSymbol type)
	{
		// An object has one field of a name, which JavaScript does not read through super.
		if (target is BaseRef)
			target = This();
		if (root.Kind != RootKind.Field || HeldMember(type, root.Field!) is not { } field || GlobalKind(field) is not (SpanKind.Text or SpanKind.Either))
			return RootArray(target, owner, root, arrayType);
		var global = GlobalKind(field);
		Expr array = new FieldRef(target, owner, ArrayField(root.Field!), global == SpanKind.Text ? IrType.String : IrType.TextOrChars);
		if (global == SpanKind.Either && target is ThisRef && _boundKinds.TryGetValue(field, out var bound) && bound != SpanKind.Either)
			array = new Cast(array, bound == SpanKind.Text ? IrType.String : IrType.ArrayOf(Kind.Char));
		return array;
	}

	/// <summary>
	/// The array of a span field of an object, or the array or string field itself. A field of a nullable type is null where
	/// its member returns the empty span, so it is read as the empty array or string then.
	/// </summary>
	private static Expr RootArray(Expr? target, TypeReference owner, Root root, IrType arrayType)
	{
		if (root.IsText)
			arrayType = IrType.String;
		if (!root.IsNullable)
			return new FieldRef(target, owner, root.Kind == RootKind.Field ? ArrayField(root.Field!) : root.Field!, arrayType);
		var field = new FieldRef(target, owner, root.Field!, arrayType with { Nullable = true });
		return new Coalesce(field, root.IsText ? EmptyText.Array : new Intrinsic(IntrinsicKind.EmptyArray, [], arrayType), arrayType, new Place("", 0));
	}

	private Root RootOf(ISymbol member)
	{
		if (_roots.TryGetValue(member, out var known))
			return known;
		if (StaticData(member) is not null)
			return new Root(RootKind.Unknown);
		_roots[member] = new Root(RootKind.Any);
		var syntax = member.DeclaringSyntaxReferences[0].GetSyntax();
		var model = Model(syntax.SyntaxTree);
		var root = new Root(RootKind.Any);
		// The returns of a local function or a lambda inside the member are their own.
		bool IsOwn(SyntaxNode node) =>
			node.Ancestors().TakeWhile(ancestor => ancestor != syntax).All(ancestor => ancestor is not (LocalFunctionStatementSyntax or AnonymousFunctionExpressionSyntax));
		var returned = syntax.DescendantNodes().OfType<ArrowExpressionClauseSyntax>().Where(IsOwn).Select(arrow => arrow.Expression)
			.Concat(syntax.DescendantNodes().OfType<ReturnStatementSyntax>().Where(statement => statement.Expression is not null && IsOwn(statement)).Select(statement => statement.Expression!));
		foreach (var value in returned)
			root = Merge(root, RootOfExpression(value, model, syntax, new HashSet<ISymbol>(SymbolEqualityComparer.Default)));

		// The members of a family share the type they return, and one may return a span over another string than a field's.
		if (root.IsText && (member.IsVirtual || Overridden(member) is not null || member.IsOverride))
			root = new Root(RootKind.Unknown);
		if (root.Kind is RootKind.Field or RootKind.ArrayField && MayReplaceRoot(member, root))
			root = new Root(RootKind.Unknown);
		_roots[member] = root;
		return root;
	}

	/// <summary>
	/// Whether a member that returns a span returns its array with it, as a tuple of the array, the offset and the length,
	/// because the caller cannot take the array from what it passed: the span is not a slice of one span parameter, one
	/// span field of <c>this</c> or one array or string field of <c>this</c>, the member may replace the field after it takes the
	/// slice, or it is a local function's slice of a field, which Java
	/// writes as a method of the class.
	/// </summary>
	private bool Carries(ISymbol member) =>
		(member is IMethodSymbol { ReturnType: var returned } ? IsSpan(returned) : member is IPropertySymbol { Type: var type } && IsSpan(type))
		&& StaticData(member) is null
		&& member.DeclaringSyntaxReferences.Length > 0
		&& RootOf(member).Kind switch
		{
			RootKind.Unknown => true,
			RootKind.Field or RootKind.ArrayField => member is IMethodSymbol { MethodKind: MethodKind.LocalFunction },
			_ => false,
		};

	/// <summary>
	/// The tuple that a member of <see cref="Carries"/> returns: the span's array, of the kind of the spans it returns, its
	/// offset and its length. An array of references is of one shape whatever its elements are, whose reference has the type
	/// of the elements as its argument, because the member may return a <c>T[]</c> that a caller reads as a <c>string[]</c>.
	/// </summary>
	private IrType CarriedType(ITypeSymbol span, ISymbol member, SyntaxNode at)
	{
		var array = IsCharSpan(span) && GlobalKind(member) is (SpanKind.Text or SpanKind.Either) and var kind ? ArrayOfKind(kind) : SpanArray(span, at);
		// The members of a family return one type, which is the first one's.
		while (Overridden(member) is { } overridden)
			member = overridden;
		var isReference = array is { Kind: Kind.Array, Element: Kind.Object or Kind.String or Kind.Array };
		var intType = Compilation.GetSpecialType(SpecialType.System_Int32);
		var element = isReference ? Compilation.GetSpecialType(SpecialType.System_Object) : ((INamedTypeSymbol)span).TypeArguments[0];
		var tuple = Compilation.CreateTupleTypeSymbol([Compilation.CreateArrayTypeSymbol(element), intType, intType]);
		var unit = member.ContainingType is { } owner && IsSource(owner) ? UnitOf(owner) : _unit.Name;
		unit = TupleUnit(tuple, unit) ?? unit;
		var name = isReference ? "TupleArrayIntInt" : array.Kind switch
		{
			Kind.String => "TupleStringIntInt",
			Kind.TextOrChars => "TupleTextOrCharsIntInt",
			_ => TypeWord(tuple, unit),
		};
		var reference = new TypeReference(name, unit, false) { Arguments = isReference ? [array.ElementType() with { Nullable = false }] : [] };
		return new IrType(Kind.Tuple, Reference: reference, Elements: [array, IrType.Int, IrType.Int]);
	}

	/// <summary>The expressions that a method, a local function, a getter or an indexer returns, outside its lambdas and local functions.</summary>
	private static IEnumerable<ExpressionSyntax> ReturnedSpans(SyntaxNode declaration)
	{
		var (arrow, body) = declaration switch
		{
			BaseMethodDeclarationSyntax method => (method.ExpressionBody, (SyntaxNode?)method.Body),
			LocalFunctionStatementSyntax function => (function.ExpressionBody, function.Body),
			BasePropertyDeclarationSyntax property => (property is PropertyDeclarationSyntax { ExpressionBody: { } own } ? own : property is IndexerDeclarationSyntax { ExpressionBody: { } indexed } ? indexed : null,
				property.AccessorList?.Accessors.FirstOrDefault(accessor => accessor.IsKind(SyntaxKind.GetAccessorDeclaration)) is { } get ? (SyntaxNode?)get.Body ?? get.ExpressionBody : null),
			_ => (null, null),
		};
		if (arrow is not null)
			return [arrow.Expression];
		if (body is ArrowExpressionClauseSyntax getArrow)
			return [getArrow.Expression];
		return body?.DescendantNodes(node => node is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax)).OfType<ReturnStatementSyntax>()
			.Select(statement => statement.Expression).OfType<ExpressionSyntax>() ?? [];
	}

	/// <summary>The type a member that returns a span gives in the output: the tuple of <see cref="CarriedType"/>, or the packed number.</summary>
	private IrType SpanReturnType(ITypeSymbol span, ISymbol member, SyntaxNode at)
	{
		_carried = Carries(member) ? CarriedType(span, member, at) : null;
		if (Overridden(member) is { } overridden && Carries(overridden) != (_carried is not null))
			Report(at, "span-return", $"{member.Name} returns a span that is not a slice of one span parameter or of one span field of this, and {overridden.Name}, which it overrides or implements, returns such a slice, or the other way. Return the same kind of span from both.");
		return _carried ?? IrType.Packed;
	}

	/// <summary>The member of the sources that a member overrides, or the first member of an interface of the sources it implements.</summary>
	private static ISymbol? Overridden(ISymbol member)
	{
		ISymbol? overridden = member switch
		{
			IMethodSymbol method => method.OverriddenMethod,
			IPropertySymbol property => property.OverriddenProperty,
			_ => null,
		};
		if (overridden is not null && IsSource(overridden))
			return overridden;
		var type = member.ContainingType;
		return type?.AllInterfaces.SelectMany(face => face.GetMembers()).FirstOrDefault(candidate =>
			IsSource(candidate) && SymbolEqualityComparer.Default.Equals(type.FindImplementationForInterfaceMember(candidate), member));
	}

	/// <summary>
	/// The locals of a call that returns a span, declared in <paramref name="into"/>: the packed number and the array the
	/// caller takes from what it passed, or the tuple of a member that carries its array.
	/// </summary>
	private Triple HoldSpanCall((Expr Value, Expr? Array) call, IrType arrayType, List<Stmt> into, string? name = null)
	{
		var spanArray = new Name(name is null ? Fresh("a") : name + "_a", arrayType);
		var offset = new Name(name is null ? Fresh("o") : name + "_o", IrType.Int);
		var count = new Name(name is null ? Fresh("n") : name + "_n", IrType.Int);
		var value = new Name(name is null ? Fresh(call.Array is null ? "r" : "p") : name + (call.Array is null ? "_r" : "_p"), call.Value.Type);
		into.Add(new Declare(value.Identifier, value.Type, call.Value));
		if (call.Array is null)
		{
			into.Add(new Declare(spanArray.Identifier, arrayType, new TupleItem(value, 0, value.Type.Elements![0])));
			into.Add(new Declare(offset.Identifier, IrType.Int, new TupleItem(value, 1, IrType.Int)));
			into.Add(new Declare(count.Identifier, IrType.Int, new TupleItem(value, 2, IrType.Int)));
		}
		else
		{
			into.Add(new Declare(spanArray.Identifier, arrayType, call.Array));
			into.Add(new Declare(offset.Identifier, IrType.Int, new Intrinsic(IntrinsicKind.PackedOffset, [value], IrType.Int)));
			into.Add(new Declare(count.Identifier, IrType.Int, new Intrinsic(IntrinsicKind.PackedLength, [value], IrType.Int)));
		}

		return new Triple(spanArray, offset, count);
	}

	private Root RootOfExpression(ExpressionSyntax syntax, SemanticModel model, SyntaxNode member, HashSet<ISymbol> visiting)
	{
		syntax = Unwrap(syntax);
		if (syntax.IsKind(SyntaxKind.DefaultLiteralExpression) || syntax is DefaultExpressionSyntax)
			return new Root(RootKind.Any);
		if (syntax is ElementAccessExpressionSyntax element && model.GetSymbolInfo(element).Symbol is IPropertySymbol { IsIndexer: true } indexer && IsSource(indexer) && IsSpan(indexer.Type))
		{
			var called = RootOf(indexer);
			return called.Kind == RootKind.Any || (called.Kind is RootKind.Field or RootKind.ArrayField && element.Expression is ThisExpressionSyntax) ? called : new Root(RootKind.Unknown);
		}

		if (syntax is ElementAccessExpressionSyntax slice)
			return RootOfExpression(slice.Expression, model, member, visiting);
		if (syntax is CollectionExpressionSyntax { Elements.Count: 0 })
			return new Root(RootKind.Any);
		if (syntax is ConditionalExpressionSyntax conditional)
			return Merge(RootOfExpression(conditional.WhenTrue, model, member, visiting), RootOfExpression(conditional.WhenFalse, model, member, visiting));
		if (syntax is SwitchExpressionSyntax switching)
			return switching.Arms.Aggregate(new Root(RootKind.Any), (root, arm) => Merge(root, RootOfExpression(arm.Expression, model, member, visiting)));
		var symbol = model.GetSymbolInfo(syntax).Symbol;
		switch (symbol)
		{
			case IParameterSymbol parameter when parameter.RefKind is RefKind.Out or RefKind.Ref || IsBoxedValueSpan(parameter):
				return new Root(RootKind.Unknown);
			case IParameterSymbol parameter when IsSpan(parameter.Type):
				return IsParameterOf(parameter, model.GetDeclaredSymbol(member)) ? new Root(RootKind.Parameter, parameter.Ordinal) : new Root(RootKind.Unknown);
			case IFieldSymbol { IsStatic: false } field when IsSpan(field.Type) && IsOnThis(syntax):
				return new Root(RootKind.Field, Field: field.Name);
			case IFieldSymbol { IsStatic: false, Type: IArrayTypeSymbol } field when IsOnThis(syntax):
				return new Root(RootKind.ArrayField, Field: field.Name) { IsNullable = field.Type.NullableAnnotation == NullableAnnotation.Annotated };
			case IFieldSymbol { IsStatic: false, Type.SpecialType: SpecialType.System_String } field when IsOnThis(syntax):
				return new Root(RootKind.ArrayField, Field: field.Name) { IsNullable = field.Type.NullableAnnotation == NullableAnnotation.Annotated, IsText = true };
			case IPropertySymbol { IsStatic: false } auto when IsSource(auto) && IsAuto(auto) && IsSpan(auto.Type) && IsOnThis(syntax):
				return new Root(RootKind.Field, Field: AutoName(auto));
			case IMethodSymbol { Name: "AsSpan" } when syntax is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access }
				&& model.GetTypeInfo(access.Expression).Type is IArrayTypeSymbol or { SpecialType: SpecialType.System_String }:
				return RootOfExpression(access.Expression, model, member, visiting);
			case ILocalSymbol local when IsSpan(local.Type) && IsBoxed(local):
				return new Root(RootKind.Unknown);
			case ILocalSymbol local when IsSpan(local.Type):
				if (!local.DeclaringSyntaxReferences.All(reference => member.Span.Contains(reference.Span)))
					return new Root(RootKind.Unknown);
				if (!visiting.Add(local))
					return new Root(RootKind.Any);
				var root = new Root(RootKind.Any);
				if (local.DeclaringSyntaxReferences[0].GetSyntax() is VariableDeclaratorSyntax { Initializer.Value: { } initializer })
					root = Merge(root, RootOfExpression(initializer, model, member, visiting));
				foreach (var assignment in member.DescendantNodes().OfType<AssignmentExpressionSyntax>())
				{
					if (SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(assignment.Left).Symbol, local))
						root = Merge(root, RootOfExpression(assignment.Right, model, member, visiting));
				}

				visiting.Remove(local);
				return root;
			case IMethodSymbol { Name: "Slice" } method when IsSpan(method.ContainingType)
				&& syntax is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access }:
				return RootOfExpression(access.Expression, model, member, visiting);
			case IMethodSymbol { Name: "Trim" or "TrimStart" or "TrimEnd", ReducedFrom: not null } trim when IsSystemType(trim.ContainingType, "MemoryExtensions")
				&& syntax is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access }:
				return RootOfExpression(access.Expression, model, member, visiting);
			case IMethodSymbol method when IsSource(method) && IsSpan(method.ReturnType) && syntax is InvocationExpressionSyntax call:
				if (Carries(method))
					return new Root(RootKind.Unknown);
				var callee = RootOf(method);
				return callee.Kind switch
				{
					RootKind.Parameter => RootOfExpression(call.ArgumentList.Arguments[callee.Index].Expression, model, member, visiting),
					RootKind.Field or RootKind.ArrayField when IsOnThis(call.Expression) => callee,
					RootKind.Any => callee,
					_ => new Root(RootKind.Unknown),
				};
			case IPropertySymbol property when IsSource(property) && IsSpan(property.Type):
				var getter = RootOf(property);
				return getter.Kind == RootKind.Any || (getter.Kind is RootKind.Field or RootKind.ArrayField && IsOnThis(syntax)) ? getter : new Root(RootKind.Unknown);
		}

		return new Root(RootKind.Unknown);
	}

	/// <summary>Whether a parameter is one of a member's own, or of its accessor's, and not of a member around it.</summary>
	private static bool IsParameterOf(IParameterSymbol parameter, ISymbol? member) =>
		SymbolEqualityComparer.Default.Equals(parameter.ContainingSymbol, member)
		|| (parameter.ContainingSymbol is IMethodSymbol { AssociatedSymbol: { } associated } && SymbolEqualityComparer.Default.Equals(associated, member));

	private static bool IsOnThis(ExpressionSyntax syntax) =>
		syntax is IdentifierNameSyntax or MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax };

	private static Root Merge(Root left, Root right)
	{
		if (left.Kind == RootKind.Any)
			return right;
		if (right.Kind == RootKind.Any || left == right)
			return left;
		return new Root(RootKind.Unknown);
	}

	// Values

	private Expr LowerValue(ExpressionSyntax syntax)
	{
		var info = _model.GetTypeInfo(syntax);
		if (CopiedCollection(syntax, info) is { } copied)
			return copied;
		Expr result = _model.GetConstantValue(syntax) switch
		{
			{ HasValue: true, Value: int value } => new Literal(value, IrType.Int),
			{ HasValue: true, Value: sbyte value } => new Literal((int)value, IrType.Int),
			{ HasValue: true, Value: byte value } => new Literal((int)value, IrType.Int),
			{ HasValue: true, Value: short value } => new Literal((int)value, IrType.Int),
			{ HasValue: true, Value: ushort value } => new Literal((int)value, IrType.Int),
			{ HasValue: true, Value: long value } => new Literal(value, IrType.Long),
			{ HasValue: true, Value: uint value } => new Literal(value, IrType.UInt),
			{ HasValue: true, Value: ulong value } => new Literal(value, IrType.ULong),
			{ HasValue: true, Value: double value } => new Literal(value, IrType.Double),
			{ HasValue: true, Value: bool value } => new Literal(value, IrType.Bool),
			{ HasValue: true, Value: char value } => new Literal(value, IrType.Char),
			{ HasValue: true, Value: string value } => new Literal(value, IrType.String),
			{ HasValue: true, Value: decimal value } => DecimalConstant(value, syntax),
			{ HasValue: true, Value: null } => new NullLiteral(new IrType(Kind.Object, Nullable: true)),
			_ => LowerCore(syntax),
		};

		// C# knows this reference is not null here, and its type in the output may be null. A nullable value is read with Value.
		if (result is Name or FieldRef or Call or BoundCall or Element or Invoke or Cast or Atomic or Coalesce && result.Type.Nullable && !result.Type.IsNullableValue
			&& (FlowState(syntax) == NullableFlowState.NotNull || (result is Element && IsTuple(info.Type))
				|| (result is Element && FlowState(syntax) == NullableFlowState.None && IsElementDeclaredNotNull(syntax))))
			result = new NonNull(result, result.Type with { Nullable = false });
		if (result is Name or FieldRef or Call or Invoke or Element { Array.Type.Kind: Kind.List } or Intrinsic { Function: IntrinsicKind.DictionaryGet or IntrinsicKind.DictionaryGetValueOrDefault }
			&& result.Type.IsPrimitive && HoldsTypeParameter(syntax))
			result = new Unbox(result, result.Type);

		// The array of a value of a type parameter holds null until it is written, and the value is of the type parameter, which
		// may be a type that holds null. A T? of a T : class may be null in C# too.
		if (result is Element { Array.Type: { Kind: Kind.Array, Element: Kind.Array, Elements: [{ Kind: Kind.Parameter }] } } && result.Type.Nullable
			&& !(info.Type is ITypeParameterSymbol { HasReferenceTypeConstraint: true } && FlowState(syntax) != NullableFlowState.NotNull))
			result = new NonNull(result, result.Type with { Nullable = false });

		// A local passed to an out parameter of a type parameter holds an int, a long, a double, a char or a bool boxed in Java.
		if (result is Element { Array.Type: { Kind: Kind.Array, Element: Kind.Array } } && result.Type.IsPrimitive)
			result = new Unbox(result, result.Type);
		RefuseVariance(info, syntax);
		RefuseErasedArray(info, syntax);
		RefuseBoxing(info, syntax);
		result = ConvertToIndex(result, info, syntax);
		result = ConvertToList(result, info, syntax);
		RefuseSetConversion(info, syntax);
		return Widen(result, info.ConvertedType, syntax);
	}

	/// <summary>
	/// Whether the element an array access reads is of a reference type that C# annotates not null, as <c>xss[a]</c> of a
	/// <c>double[][]</c>. Roslyn gives no flow state to a value in the right side of a deconstruction, so the annotation of
	/// the array's element type stands for it there.
	/// </summary>
	private bool IsElementDeclaredNotNull(ExpressionSyntax syntax) =>
		syntax is ElementAccessExpressionSyntax access
		&& _model.GetTypeInfo(access.Expression).Type is IArrayTypeSymbol { ElementType: { IsReferenceType: true } and not ITypeParameterSymbol, ElementNullableAnnotation: NullableAnnotation.NotAnnotated };

	/// <summary>The type of an expression, or the type C# gives one without a type of its own, as <c>b ? null : 1.5</c>.</summary>
	private IrType TypeOf(ExpressionSyntax syntax) => Map(_model.GetTypeInfo(syntax) is var info && info.Type is null or IErrorTypeSymbol ? info.ConvertedType : info.Type, syntax);

	private Expr LowerCore(ExpressionSyntax syntax)
	{
		switch (syntax)
		{
			case ParenthesizedExpressionSyntax inner:
				return LowerValue(inner.Expression);
			case InvocationExpressionSyntax or MemberAccessExpressionSyntax when SplitRangePart(syntax) is { } part:
				return part;
			case MemberAccessExpressionSyntax access when LowerDictionaryView(access) is { } view:
				return view;
			case IdentifierNameSyntax when SplitRange(syntax) is not null:
				Report(syntax, "expression", "The Range of a loop over Split of a span is the index of a span or a string, the argument of AsSpan, or the GetOffset or Value of its Start or End.");
				return Zero;
			case TupleExpressionSyntax or IdentifierNameSyntax or InvocationExpressionSyntax or MemberAccessExpressionSyntax
				when syntax != _convertingTuple && NullableTupleOf(syntax) is { } converted:
				return converted;
			case CheckedExpressionSyntax { RawKind: (int)SyntaxKind.UncheckedExpression } inner:
				var wasChecked = _checked;
				(_checked, _unchecked) = (false, _unchecked + 1);
				var wrapped = LowerValue(inner.Expression);
				(_checked, _unchecked) = (wasChecked, _unchecked - 1);
				return wrapped;
			case CheckedExpressionSyntax inner:
				return LowerChecked(inner);
			case BaseObjectCreationExpressionSyntax creation when _model.GetTypeInfo(creation).Type is ITypeParameterSymbol parameter:
				Report(creation, "expression", $"new {parameter.Name}() has no lowering, because TypeScript and Java erase the type argument it makes.");
				return Zero;
			case DefaultExpressionSyntax or LiteralExpressionSyntax { RawKind: (int)SyntaxKind.DefaultLiteralExpression }
				when _model.GetTypeInfo(syntax).ConvertedType is ITypeParameterSymbol parameter:
				return LowerDefault(syntax, parameter);
			case DefaultExpressionSyntax or LiteralExpressionSyntax { RawKind: (int)SyntaxKind.DefaultLiteralExpression }
				when _model.GetTypeInfo(syntax).ConvertedType is { } type && IsSourceStruct(type):
				return ZeroOrRefuse(type, syntax);
			case DefaultExpressionSyntax or LiteralExpressionSyntax { RawKind: (int)SyntaxKind.DefaultLiteralExpression }
				when _model.GetTypeInfo(syntax).ConvertedType is INamedTypeSymbol { IsTupleType: true } tuple && Lowers(tuple):
				if (TupleZero(tuple, syntax) is { } zero)
					return zero;
				Report(syntax, "tuple", "default of a tuple with an element of a reference that is not null has no lowering, because Dart's tuple type does not let the element hold null.");
				return Zero;
			case RefExpressionSyntax { Parent: ReturnStatementSyntax or ArrowExpressionClauseSyntax, Expression: var referenced } when IsRefIndexerGetter(syntax):
				return LowerValue(referenced);
			case ThisExpressionSyntax:
				return new ThisRef(TypeOf(syntax));
			case BaseExpressionSyntax:
				return new BaseRef(TypeOf(syntax));
			case IdentifierNameSyntax or GenericNameSyntax or MemberAccessExpressionSyntax or MemberBindingExpressionSyntax or FieldExpressionSyntax:
				return LowerName(syntax);
			case ConditionalAccessExpressionSyntax access:
				return LowerConditionalAccess(access, null);
			case ElementBindingExpressionSyntax binding:
				return LowerElementBinding(binding);
			case InterpolatedStringExpressionSyntax interpolation:
				return LowerInterpolation(interpolation);
			case ElementAccessExpressionSyntax element:
				return LowerElement(element);
			case InvocationExpressionSyntax invocation:
				return LowerWritingBack(invocation);
			case BaseObjectCreationExpressionSyntax creation when DotNetOnly(_model.GetSymbolInfo(creation).Symbol) is not null:
				return Zero;
			case BaseObjectCreationExpressionSyntax creation when _model.GetSymbolInfo(creation).Symbol is IMethodSymbol { ContainingType.SpecialType: SpecialType.System_String } constructor:
				return LowerNewString(creation, constructor);
			case BaseObjectCreationExpressionSyntax creation when IsSourceCreation(creation):
				if (creation.Initializer is null)
					return LowerNew(creation);
				return HoistedInitializer(creation);
			case BaseObjectCreationExpressionSyntax creation when creation != _madeBeforeInitializer && IsDictionaryInitializer(creation):
				return HoistedInitializer(creation);
			case BaseObjectCreationExpressionSyntax creation when _model.GetSymbolInfo(creation).Symbol is IMethodSymbol { MethodKind: MethodKind.Constructor } sorted && IsSorted(sorted.ContainingType):
				return LowerNewSorted(creation, sorted);
			case BaseObjectCreationExpressionSyntax { Initializer: not null } creation when ReplacedStructConstructor(creation) is not null:
				return HoistedInitializer(creation);
			case BaseObjectCreationExpressionSyntax creation when _model.GetSymbolInfo(creation).Symbol is IMethodSymbol { MethodKind: MethodKind.Constructor } writer && IsJsonWriterConstructor(writer):
				return LowerNewJsonWriter(creation, writer);
			case BaseObjectCreationExpressionSyntax creation when _model.GetSymbolInfo(creation).Symbol is IMethodSymbol { MethodKind: MethodKind.Constructor } keyed && IsKeyedReplaced(keyed.ContainingType):
				return LowerNewKeyed(creation, keyed);
			case BaseObjectCreationExpressionSyntax creation when _model.GetSymbolInfo(creation).Symbol is IMethodSymbol dotNet && FeatureMember(dotNet) is IMethodSymbol constructor:
				if (creation.Initializer is not null && IsJsonWriterOptions(dotNet.ContainingType))
					return LowerJsonWriterOptionsInitializer(creation, constructor);
				if (creation.Initializer is not null)
					Report(creation, "initializer", $"A {dotNet.ContainingType.Name} is made without an initializer.");
				return LowerNew(creation, constructor);
			case ArrayCreationExpressionSyntax { Type.RankSpecifiers: [{ Sizes: [var rows, var columns] }] } creation:
				return LowerNewMatrix(creation, rows, columns);
			case ArrayCreationExpressionSyntax { Type.RankSpecifiers: [{ Sizes: [var count] }] } creation when NewReplacedStructs(creation) is { } element:
				return LowerNewReplacedStructs(creation, element, count);
			// An array of arrays gives its own length, and its elements are null until they are written.
			case ArrayCreationExpressionSyntax { Initializer: null, Type.RankSpecifiers: [{ Sizes: [{ } size] }, ..] } creation
				when creation.Type.RankSpecifiers.Skip(1).All(rank => rank.Sizes is [OmittedArraySizeExpressionSyntax]):
				if (_model.GetTypeInfo(creation).Type is IArrayTypeSymbol { ElementType: var made } && IsCopiedStruct(made))
					ZeroOrRefuse(made, creation);
				RefuseArrayOfZeros(_model.GetTypeInfo(creation).Type, creation);
				return new NewArray(LowerValue(size), TypeOf(creation));
			case ArrayCreationExpressionSyntax { Initializer: { } initializer }:
				return LowerArrayData(syntax, initializer.Expressions);
			case ImplicitArrayCreationExpressionSyntax creation:
				return LowerArrayData(syntax, creation.Initializer.Expressions);
			case InitializerExpressionSyntax { RawKind: (int)SyntaxKind.ArrayInitializerExpression } initializer:
				return LowerArrayData(syntax, initializer.Expressions);
			case CollectionExpressionSyntax collection when collection.Elements.All(element => element is ExpressionElementSyntax):
				return LowerArrayData(syntax, [.. collection.Elements.Cast<ExpressionElementSyntax>().Select(element => element.Expression)]);
			case CollectionExpressionSyntax collection:
				return LowerSpreadData(collection);
			case SwitchExpressionSyntax switching:
				return LowerSwitchExpression(switching);
			case WithExpressionSyntax:
				return HoistedInitializer(syntax);
			case LambdaExpressionSyntax lambda:
				return LowerLambda(lambda);
			case ThrowExpressionSyntax thrown:
				return LowerThrowExpression(thrown);
			case IsPatternExpressionSyntax { Pattern: ConstantPatternSyntax { Expression: var constant } } test when constant.IsKind(SyntaxKind.NullLiteralExpression):
				return new Binary(BinaryOp.Equal, LowerValue(test.Expression), new NullLiteral(new IrType(Kind.Object, Nullable: true)), false, IrType.Bool);
			case IsPatternExpressionSyntax { Pattern: UnaryPatternSyntax { Pattern: ConstantPatternSyntax { Expression: var constant } } } test
				when constant.IsKind(SyntaxKind.NullLiteralExpression):
				return new Binary(BinaryOp.NotEqual, LowerValue(test.Expression), new NullLiteral(new IrType(Kind.Object, Nullable: true)), false, IrType.Bool);
			case IsPatternExpressionSyntax test:
				return LowerPattern(test);
			case BinaryExpressionSyntax { RawKind: (int)SyntaxKind.IsExpression, Right: TypeSyntax constant } test
				when _model.GetSymbolInfo(constant).Symbol is IFieldSymbol { HasConstantValue: true } or ILocalSymbol { HasConstantValue: true }:
				return LowerConstantIs(test.Left, constant);
			case BinaryExpressionSyntax { RawKind: (int)SyntaxKind.IsExpression, Right: TypeSyntax type } test:
				return LowerTypeTest(test.Left, type, test);
			case BinaryExpressionSyntax { RawKind: (int)SyntaxKind.AsExpression, Right: TypeSyntax type } test:
				return LowerTypeAs(test.Left, type, test);
			case BinaryExpressionSyntax binary:
				return LowerBinary(binary);
			case PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.IndexExpression } fromEnd:
				return LowerFromEnd(fromEnd);
			case PrefixUnaryExpressionSyntax unary:
				return LowerUnary(unary, unary.Operand, isPrefix: true);
			case PostfixUnaryExpressionSyntax unary:
				return LowerUnary(unary, unary.Operand, isPrefix: false);
			case AssignmentExpressionSyntax assignment:
				return LowerAssignment(assignment);
			case TupleExpressionSyntax tuple:
				return TupleOf(tuple);
			case ConditionalExpressionSyntax conditional when _model.GetTypeInfo(conditional).ConvertedType is INamedTypeSymbol { IsTupleType: true } tuple:
				return new Conditional(LowerValue(conditional.Condition), LowerValue(conditional.WhenTrue), LowerValue(conditional.WhenFalse), TupleType(tuple, _unit.Name, conditional));
			case ConditionalExpressionSyntax conditional when (Initialized(conditional.WhenTrue) ?? Initialized(conditional.WhenFalse)) is not null && _before is not null && Hoists(conditional):
				return HoistedConditional(conditional, _before);
			case ConditionalExpressionSyntax conditional when !IsSpan(_model.GetTypeInfo(conditional).Type) && _before is not null && Hoists(conditional):
				return BranchedConditional(conditional);
			case ConditionalExpressionSyntax conditional when !IsSpan(_model.GetTypeInfo(conditional).Type):
				return new Conditional(LowerValue(conditional.Condition), LowerValue(conditional.WhenTrue), LowerValue(conditional.WhenFalse), TypeOf(conditional));
			case CastExpressionSyntax cast:
				return LowerCast(cast);
			case StackAllocArrayCreationExpressionSyntax:
				Report(syntax, "span", "stackalloc is the initializer of a span local.");
				return Zero;
			case RangeExpressionSyntax range:
				return LowerRangeValue(range);
			case QueryExpressionSyntax:
				Report(syntax, "linq", "A query expression is LINQ, which is not in the subset. Write a loop.");
				return Zero;
			case BaseObjectCreationExpressionSyntax creation when _model.GetSymbolInfo(creation).Symbol is IMethodSymbol { Parameters: [] or [{ Type.SpecialType: SpecialType.System_Int32 }] } constructor
				&& IsListClass(constructor.ContainingType):
				return LowerNewList(creation, constructor);
			case BaseObjectCreationExpressionSyntax creation when _model.GetSymbolInfo(creation).Symbol is IMethodSymbol { Parameters: [] } constructor
				&& (IsDictionaryClass(constructor.ContainingType) || IsSet(constructor.ContainingType)):
				return LowerNewCollection(creation);
			case BaseObjectCreationExpressionSyntax creation when _model.GetSymbolInfo(creation).Symbol is IMethodSymbol constructor
				&& (IsDictionaryClass(constructor.ContainingType) || IsSet(constructor.ContainingType)) && IsOrdinalComparer(creation, constructor):
				return LowerNewCollection(creation);
			case BaseObjectCreationExpressionSyntax creation when _model.GetSymbolInfo(creation).Symbol is IMethodSymbol constructor
				&& (IsDictionaryClass(constructor.ContainingType) || IsSet(constructor.ContainingType)) && LowerNewCollectionOf(creation, constructor) is { } collection:
				return collection;
			case BaseObjectCreationExpressionSyntax creation when _model.GetSymbolInfo(creation).Symbol is IMethodSymbol { Parameters.Length: 2 } constructor
				&& IsKeyValuePair(constructor.ContainingType):
				return LowerNewPair(creation.ArgumentList, constructor.ContainingType, creation);
			case BaseObjectCreationExpressionSyntax { ArgumentList.Arguments: [{ NameColon: null, Expression: var collection }], Initializer: null } creation
				when _model.GetSymbolInfo(creation).Symbol is IMethodSymbol { Parameters.Length: 1 } constructor && IsReadOnlyCollection(constructor.ContainingType):
				return LowerValue(collection);
			case BaseObjectCreationExpressionSyntax { ArgumentList.Arguments: [{ NameColon: null, Expression: var items }], Initializer: { } initializer } creation
				when _model.GetSymbolInfo(creation).Symbol is IMethodSymbol { Parameters: [{ Type.SpecialType: not SpecialType.System_Int32 }] } constructor && IsListClass(constructor.ContainingType):
				return LowerListCopy(creation, constructor, items, initializer);
			case BaseObjectCreationExpressionSyntax creation when _model.GetSymbolInfo(creation).Symbol is IMethodSymbol constructor && bindings.Of(constructor) is { } bound:
				if (creation.Initializer is not null)
					Report(creation, "initializer", "An object made by a constructor with a binding has no initializer.");
				return LowerBound(creation, constructor, null, Arguments(creation.ArgumentList, constructor, creation), bound, TypeOf(creation) with { Nullable = false });
			case BaseObjectCreationExpressionSyntax creation when _model.GetSymbolInfo(creation).Symbol is IMethodSymbol constructor
				&& (IsDictionaryClass(constructor.ContainingType) || IsSet(constructor.ContainingType)):
				Report(
					creation, "call",
					"A dictionary is made with new(), [], new(capacity) or new(dictionary), and a set with new(), [a, b], new(capacity) or new(collection), each with or without StringComparer.Ordinal of string keys or ReferenceEqualityComparer.Instance of keys of a class compared by reference. Another constructor has no lowering.");
				return Zero;
			case BaseObjectCreationExpressionSyntax creation when BoundExceptionOf(creation) is { } exception:
				return exception;
			case BaseObjectCreationExpressionSyntax creation when RefuseTypeOf(creation, creation):
				return Zero;
		}

		Report(syntax, "expression", $"{syntax.Kind()} has no lowering.");
		return Zero;
	}

	/// <summary>
	/// An object with an initializer, or a with expression, inside another expression: the object is made into a local
	/// before the statement, which then reads the local. That keeps C#'s order only where the statement evaluates the
	/// creation once and nothing with a side effect before it, or where the creation is inert, as
	/// <see cref="IsInert"/> gives.
	/// </summary>
	private Expr HoistedInitializer(ExpressionSyntax creation)
	{
		if (_before is not null && (Hoists(creation) || IsInert(creation)))
			return Made(creation, _before);
		Report(
			creation, "initializer",
			"An object with an initializer is made into a local before its statement, which here would change what runs first, or the statement is a loop's condition. Make the object into a local first.");
		return creation is BaseObjectCreationExpressionSyntax made && IsSourceCreation(made) ? LowerNew(made) : Zero;
	}

	/// <summary>
	/// Whether an object with an initializer is the same wherever the statement makes it: a struct of a feature that
	/// replaces one of .NET, as <c>new JsonReaderOptions { MaxDepth = 64 }</c>, made of constants. It reads nothing that
	/// the statement may change and changes nothing, so it may be made before what the statement evaluates first.
	/// </summary>
	private bool IsInert(ExpressionSyntax creation) =>
		creation is BaseObjectCreationExpressionSyntax { Initializer: { } initializer } made && ReplacedStructConstructor(made) is not null
		&& (made.ArgumentList?.Arguments.All(argument => _model.GetConstantValue(argument.Expression).HasValue) ?? true)
		&& initializer.Expressions.All(value => value is AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression, Left: IdentifierNameSyntax, Right: var assigned }
			&& _model.GetConstantValue(assigned).HasValue);

	/// <summary>
	/// A conditional whose branch is an object with an initializer or a with expression, as <c>c ? a with { X = 1 } : b</c>,
	/// inside another expression: a local declared before the statement, which an if statement assigns from the branch C#
	/// takes, and which the statement then reads. The branch's object is made into a local of its own inside the if.
	/// </summary>
	private Name HoistedConditional(ConditionalExpressionSyntax conditional, List<Stmt> before)
	{
		var type = TypeOf(conditional);
		var holder = new Name(Fresh("c"), type);
		before.Add(new Declare(holder.Identifier, type, null));
		var test = LowerValue(conditional.Condition);
		var outer = _outer;
		_outer ??= before;
		var branches = new[] { conditional.WhenTrue, conditional.WhenFalse }.Select(branch =>
		{
			var statements = new List<Stmt>();
			_before = statements;
			var value = Initialized(branch) is { } creation ? Made(creation, statements) : LowerCopy(branch);
			statements.Add(new Evaluate(new Assign(holder, value, type)));
			return new Block(statements);
		}).ToList();
		(_before, _outer) = (before, outer);
		before.Add(new IfElse(test, branches[0], branches[1]));
		return holder;
	}

	/// <summary>
	/// Lowers a branch of a conditional or the right operand of <c>&amp;&amp;</c> or <c>||</c> into <paramref name="into"/>,
	/// the statements of an if statement before the statement, where a call in the branch reads its values into locals, so
	/// they are read only when C# evaluates the branch.
	/// </summary>
	private T Branch<T>(ExpressionSyntax branch, List<Stmt> into, Func<ExpressionSyntax, T> lower)
	{
		var (before, outer) = (_before, _outer);
		_outer ??= _before;
		_before = into;
		_branches.Add(branch);
		try
		{
			return lower(branch);
		}
		finally
		{
			_branches.Remove(branch);
			(_before, _outer) = (before, outer);
		}
	}

	/// <summary>
	/// A conditional that its statement can read into a local before it. When a branch reads values into locals, as
	/// <c>c ? Trim(text).Length : 0</c>, a local is declared before the statement, which an if statement assigns from the
	/// branch C# takes after that branch's locals, and the statement reads the local. Otherwise it is a conditional.
	/// </summary>
	private Expr BranchedConditional(ConditionalExpressionSyntax conditional)
	{
		var test = LowerValue(conditional.Condition);
		var whenTrue = new List<Stmt>();
		var whenFalse = new List<Stmt>();
		var first = Branch(conditional.WhenTrue, whenTrue, LowerValue);
		var second = Branch(conditional.WhenFalse, whenFalse, LowerValue);
		var type = TypeOf(conditional);
		if (whenTrue.Count == 0 && whenFalse.Count == 0)
			return new Conditional(test, first, second, type);
		var holder = new Name(Fresh("c"), type);
		_before!.Add(new Declare(holder.Identifier, type, null));
		whenTrue.Add(new Evaluate(new Assign(holder, first, type)));
		whenFalse.Add(new Evaluate(new Assign(holder, second, type)));
		_before.Add(new IfElse(test, new Block(whenTrue), new Block(whenFalse)));
		return holder;
	}

	/// <summary>
	/// <c>a &amp;&amp; b</c> or <c>a || b</c> that its statement can read into a local before it. When <c>b</c> reads values
	/// into locals, as <c>a &amp;&amp; Trim(text).IsEmpty</c>, a bool is declared before the statement from <c>a</c>, an if
	/// statement that tests it assigns it <c>b</c> after <c>b</c>'s locals, and the statement reads the bool. Otherwise it
	/// is the operator.
	/// </summary>
	private Expr ShortCircuit(BinaryExpressionSyntax binary, BinaryOp op)
	{
		var left = LowerValue(binary.Left);
		var then = new List<Stmt>();
		var right = Branch(binary.Right, then, LowerValue);
		if (then.Count == 0)
			return op == BinaryOp.And ? And(left, right) : new Binary(op, left, right, false, IrType.Bool);
		var held = new Name(Fresh("b"), IrType.Bool);
		_before!.Add(new Declare(held.Identifier, IrType.Bool, left));
		then.Add(new Evaluate(new Assign(held, right, IrType.Bool)));
		_before.Add(new IfElse(op == BinaryOp.And ? held : new Unary(UnaryOp.Not, held, false, IrType.Bool), new Block(then), null));
		return held;
	}

	/// <summary>Whether this creates an object of a class of the sources, with <c>new T(...)</c> or a target-typed <c>new(...)</c>.</summary>
	private bool IsSourceCreation(BaseObjectCreationExpressionSyntax creation) =>
		_model.GetSymbolInfo(creation).Symbol is IMethodSymbol constructor && IsSource(constructor.ContainingType);

	/// <summary>
	/// The constructor of the feature's struct that a creation of a replaced struct calls, as <c>new JsonReaderOptions()</c>,
	/// when its initializer is written as statements. <c>JsonWriterOptions</c> uses an expression so a static field can
	/// hold the initialized options.
	/// </summary>
	private IMethodSymbol? ReplacedStructConstructor(BaseObjectCreationExpressionSyntax creation) =>
		_model.GetSymbolInfo(creation).Symbol is IMethodSymbol { MethodKind: MethodKind.Constructor } constructor
			&& IsReplacedStruct(constructor.ContainingType) && !IsJsonWriterOptions(constructor.ContainingType)
			? FeatureMember(constructor) as IMethodSymbol
			: null;

	/// <summary>
	/// The object a creation makes, without its initializer, with <paramref name="replaced"/>, the constructor of a feature's
	/// class, in place of a constructor of .NET.
	/// </summary>
	private New LowerNew(BaseObjectCreationExpressionSyntax creation, IMethodSymbol? replaced = null)
	{
		var constructor = replaced ?? (IMethodSymbol)_model.GetSymbolInfo(creation).Symbol!;
		return new New(Owner(constructor.ContainingType, creation), Signature(constructor), Arguments(creation.ArgumentList, constructor, creation), replaced is null ? TypeOf(creation) with { Nullable = false } : Map(constructor.ContainingType, creation));
	}

	/// <summary>A field or a property of the sources on an object, or a static one without it.</summary>
	private Expr Member(Expr? receiver, ISymbol symbol, SyntaxNode at)
	{
		switch (symbol)
		{
			case IFieldSymbol field when IsSource(field) && !IsSpan(field.Type):
				return new FieldRef(field.IsStatic ? null : receiver, Owner(field.ContainingType, at), field.Name, Map(field.Type, at));
			case IPropertySymbol property when IsSource(property) && !IsSpan(property.Type):
				var target = property.IsStatic ? null : receiver;
				return IsAuto(property)
					? new FieldRef(FieldTarget(target), Owner(property.ContainingType, at), AutoName(property), Map(property.Type, at))
					: new Call(target, Owner(property.ContainingType, at), property.Name, [], true, Map(property.Type, at));
		}

		Report(at, "initializer", $"{symbol.ToDisplayString()} has no lowering as a member that an object initializer assigns.");
		return Zero;
	}

	/// <summary>The object of a member: what is before its dot, the object of the <c>?.</c> around a member binding, or <c>this</c>.</summary>
	private Expr Receiver(ExpressionSyntax syntax) => Unwrap(syntax) switch
	{
		MemberAccessExpressionSyntax access => LowerReceiver(access.Expression),
		MemberBindingExpressionSyntax => _conditional!,
		_ => This(),
	};

	private ThisRef This() => new(new IrType(Kind.Object, Reference: new TypeReference(Joined(_type), _unit.Name, false, IsValue: IsValueType(_type), IsEquatable: OverridesEquals(_type))));

	private Expr LowerName(ExpressionSyntax syntax)
	{
		if (syntax is FieldExpressionSyntax && _model.GetSymbolInfo(syntax).Symbol is IFieldSymbol { AssociatedSymbol: IPropertySymbol backed })
			return new FieldRef(backed.IsStatic ? null : This(), Owner(backed.ContainingType, syntax), BackingName(backed), Map(BackingType(backed), syntax));
		if (syntax is MemberAccessExpressionSyntax { Name.Identifier.Text: var member } access)
		{
			var receiver = _model.GetTypeInfo(access.Expression).Type;
			if (IsSpan(receiver) && member == "Length")
				return KindedSpanOf(access.Expression).Count;
			if (IsSpan(receiver) && member == "IsEmpty")
				return new Binary(BinaryOp.Equal, KindedSpanOf(access.Expression).Count, Zero, false, IrType.Bool);
			if (receiver is IArrayTypeSymbol { Rank: > 1 } && member is "Length" or "Rank")
				return LowerMatrixProperty(access, member);

			// The size of a pointer of the 64-bit hosts that .NET and the targets run on.
			if (member == "Size" && receiver?.SpecialType is SpecialType.System_IntPtr or SpecialType.System_UIntPtr)
				return new Literal(8, IrType.Int);
			if ((receiver is IArrayTypeSymbol || receiver?.SpecialType == SpecialType.System_String) && member == "Length")
				return new Length(LowerValue(access.Expression));
			if (IsNullable(receiver) && member is "HasValue" or "Value")
				return NullableMember(access, member);
			if ((IsDictionary(receiver) || IsSet(receiver)) && member == "Count")
				return new Length(LowerValue(access.Expression));
			if (IsDictionaryView(receiver) && member == "Count" && Unwrap(access.Expression) is MemberAccessExpressionSyntax { Expression: var viewed })
				return new Length(LowerValue(viewed));
			if (IsAlternateLookup(receiver) && member is "Dictionary" or "Set")
				return LowerValue(access.Expression);
			if (IsKeyValuePair(receiver) && member is "Key" or "Value" && PairPart(access, member) is { } part)
				return part;
			if (IsKeyValuePair(receiver) && member is "Key" or "Value")
			{
				// A pair that is not a tuple here was refused where it was made.
				return LowerValue(access.Expression) is { Type: { Kind: Kind.Tuple, Elements: [var key, var value] } } pair
					? new TupleItem(pair, member == "Key" ? 0 : 1, member == "Key" ? key : value)
					: Zero;
			}
		}

		if (IsThroughTypeParameter(syntax))
			return Zero;
		if (syntax is MemberBindingExpressionSyntax { Name.Identifier.Text: "Length" } && (_conditionalType is IArrayTypeSymbol || _conditionalType?.SpecialType == SpecialType.System_String))
			return new Length(_conditional!);
		if (syntax is MemberBindingExpressionSyntax { Name.Identifier.Text: "Key" or "Value" } binding && NullablePair(_conditionalType) is not null
			&& _conditional is { Type: { Kind: Kind.Tuple, Elements: [var pairKey, var pairValue] } })
			return binding.Name.Identifier.Text == "Key" ? new TupleItem(_conditional, 0, pairKey) : new TupleItem(_conditional, 1, pairValue);

		var symbol = _model.GetSymbolInfo(syntax).Symbol;
		if (DotNetOnly(symbol) is not null)
			return Zero;
		if (symbol is not null && FeatureMember(symbol) is { } replaced)
			symbol = replaced;
		switch (symbol)
		{
			case IFieldSymbol { Name: "Empty", ContainingType.SpecialType: SpecialType.System_String }:
				return new Literal("", IrType.String);
			case IPropertySymbol { Name: "Message" } message when IsSystemException(message.ContainingType):
				return LowerMessage(syntax);
			case IMethodSymbol { MethodKind: MethodKind.LocalFunction } function:
				if (DelegateOf(syntax, function, arguments => new LocalCall(LocalFunctionName(function), arguments, Map(function.ReturnType, syntax))) is { } wrapped)
					return wrapped;
				Report(syntax, "local-function", "A local function of a generic parameter or a ref, out, span or tuple value is called, and a delegate of one has no lowering. Write a lambda.");
				return Zero;
			case IPropertySymbol { Name: "ProcessorCount" } count when IsSystemType(count.ContainingType, "Environment") && bindings.Of(count) is null:
				Report(
					syntax, "member",
					"Environment.ProcessorCount is the count of processors of the host, which .NET and each target's host count differently, so no target gives .NET's value. Pass the count in, or use a constant.");
				return Zero;
			case IPropertySymbol { Name: "Capacity" } capacity when !IsSource(capacity) && bindings.Of(capacity) is null:
				RefuseCapacity(syntax, capacity);
				return Zero;
			case IPropertySymbol property when bindings.Of(property) is { } bound:
				return LowerBound(syntax, property, property.IsStatic ? null : Receiver(syntax), [], bound, Map(property.Type, syntax));
			case IMethodSymbol { IsStatic: true } method when bindings.Of(method) is { } bound
				&& DelegateOf(syntax, method, arguments => LowerBound(syntax, method, null, arguments, bound, Map(method.ReturnType, syntax))) is { } made:
				return made;
			case IMethodSymbol { IsStatic: false } method when bindings.Of(method) is { } bound && IsSearchDelegate(syntax, method)
				&& DelegateOf(syntax, method, arguments => LowerBound(syntax, method, Receiver(syntax), arguments, bound, Map(method.ReturnType, syntax))) is { } search:
				return search;
			case IMethodSymbol { IsStatic: false } method when bindings.Of(method) is { } bound && syntax is MemberAccessExpressionSyntax && IsDelegable(syntax, method)
				&& !ComparesElements(method):
				return DelegateTarget(syntax, everyObject: true) is { } target
					? DelegateOf(syntax, method, arguments => LowerBound(syntax, method, target, arguments, bound, Map(method.ReturnType, syntax)))!
					: Zero;
			case IMethodSymbol method when bindings.Of(method) is not null:
				Report(
					syntax, "binding",
					$"{method.Name} has a binding, so it is called, or made a delegate of a method of no generic parameter and no ref, out, span or tuple value. Contains, IndexOf, LastIndexOf and Remove of a list or a set are made delegates only of ints, chars, strings, bools, longs, enums or objects compared by reference, of a local or a parameter that does not change or of this. Write a lambda.");
				return Zero;
			case ILocalSymbol local when _aliases.TryGetValue(local, out var alias):
				return alias;
			case IFieldSymbol { ContainingType.IsTupleType: true } element:
				return TupleElement(syntax, element);
			case ILocalSymbol local when IsTuple(local.Type) && !IsBoxed(local) && syntax is ExpressionSyntax read:
				return TupleOf(read);
			case IParameterSymbol { Type: var type } when IsPrimaryParameter(symbol) && !InInitializer(syntax):
				return new FieldRef(This(), Owner(_type, syntax), CaptureName((IParameterSymbol)symbol), Map(type, syntax));
			case ILocalSymbol local when _refLocals.TryGetValue(local, out var element):
				return element;
			case ILocalSymbol local when IsBoxed(local):
				return Unboxed(new Name(Rename(symbol.Name), LocalBox(local, syntax)));
			case ILocalSymbol { DeclaringSyntaxReferences: [var caught] } local when caught.GetSyntax() is CatchDeclarationSyntax && IsSystemException(local.Type):
				Report(syntax, "exception", $"{local.Name} is the exception a catch clause of Exception catches, which is read only to throw it again, because each target catches an exception of its own there.");
				return Zero;
			case ILocalSymbol local:
				return new Name(LocalName(local), LocalType(local, syntax)) { Held = IsHeld(local) };
			case IParameterSymbol { Type: var type } parameter when IsBoxedParameter(parameter):
				return Unboxed(new Name(Rename(symbol.Name), BoxOf(type, syntax)));
			case IParameterSymbol { Type: var type } parameter:
				return new Name(Rename(symbol.Name), Map(type, syntax)) { Held = IsHeld(parameter) };
			case IFieldSymbol field when IsSource(field):
				return new FieldRef(field.IsStatic ? null : FieldTarget(Receiver(syntax)), Owner(field.ContainingType, syntax), field.Name, Map(field.Type, syntax));
			case IPropertySymbol property when IsSource(property):
				if (IsSpan(property.Type))
					break;
				return Member(property.IsStatic ? null : Receiving(syntax, Receiver(syntax), property), property, syntax);
			case IMethodSymbol { MethodKind: MethodKind.Ordinary } method when IsSource(method):
				if (syntax is MemberAccessExpressionSyntax { Expression: BaseExpressionSyntax })
					Report(syntax, "expression", "A method of base as a delegate has no lowering.");
				else if (method.IsGenericMethod)
					Report(syntax, "expression", $"The generic method {method.Name} as a delegate has no lowering. A lambda that calls it is one.");
				else if (!method.IsStatic && syntax is MemberAccessExpressionSyntax { Expression: var receiver } && !IsPure(receiver))
					return DelegateTarget(syntax, everyObject: false) is { } sourceTarget
						? new MethodReference(sourceTarget, Owner(method.ContainingType, syntax), method.Name, Map(_model.GetTypeInfo(syntax).ConvertedType, syntax), Signature(method))
						: Zero;
				return new MethodReference(
					method.IsStatic ? null : Receiver(syntax), Owner(method.ContainingType, syntax), method.Name, Map(_model.GetTypeInfo(syntax).ConvertedType, syntax),
					Signature(method));
		}

		if (symbol is IPropertySymbol && IsSource(symbol))
			Report(syntax, "span-return", "A property of a span is a span that the output reads into locals before its statement.");
		else if (syntax is not MemberAccessExpressionSyntax { Expression: var value } || !RefuseTypeOf(value, syntax))
			Report(syntax, "member", $"{symbol?.ToDisplayString() ?? syntax.ToString()} has no lowering.");
		return Zero;
	}

	/// <summary>
	/// The object of a method that becomes a delegate, which C# reads once, where it makes the delegate. TypeScript writes
	/// the object of a method of the sources twice, and the lambda of a method with a binding reads it where the delegate
	/// is called, so an object with a side effect, and with <paramref name="everyObject"/> one other than <c>this</c> or a
	/// local or a parameter that does not change, is read into a local before the statement. Null, after a problem, where
	/// that would change what runs first.
	/// </summary>
	private Expr? DelegateTarget(ExpressionSyntax syntax, bool everyObject)
	{
		var receiver = Receiver(syntax);
		var given = ((MemberAccessExpressionSyntax)syntax).Expression;
		if (receiver is ThisRef || (everyObject && _model.GetSymbolInfo(given).Symbol is ILocalSymbol or IParameterSymbol && IsName(receiver)
			&& !Changes(_model.GetSymbolInfo(given).Symbol!)))
			return receiver;
		if (_before is null || !Hoists(syntax))
		{
			Report(
				syntax, "expression",
				"C# reads the object of a method that becomes a delegate once, where it makes the delegate, so the output reads it into a local before its statement, and here that would change what runs first. Read the object into a local first.");
			return null;
		}

		var held = new Name(Fresh("d"), receiver.Type);
		_before.Add(new Declare(held.Identifier, held.Type, receiver));
		return held;
	}

	/// <summary>
	/// Whether a method group is <c>Contains</c> of a list or a set whose elements every target compares as .NET does, of
	/// a local or a parameter that does not change or of this, which the lambda of its delegate reads at each call.
	/// </summary>
	private bool IsSearchDelegate(ExpressionSyntax syntax, IMethodSymbol method)
	{
		if (method is not { Name: "Contains", Parameters.Length: 1 } || !(IsListClass(method.ContainingType) || IsSet(method.ContainingType))
			|| syntax is not MemberAccessExpressionSyntax { Expression: var receiver } || !(IsSteady(receiver) || Unwrap(receiver) is ThisExpressionSyntax))
			return false;
		var element = method.ContainingType.TypeArguments[0];
		return element.SpecialType is SpecialType.System_Int32 or SpecialType.System_Char or SpecialType.System_String or SpecialType.System_Boolean or SpecialType.System_Int64
			|| element.TypeKind == TypeKind.Enum
			|| (element is INamedTypeSymbol { TypeKind: TypeKind.Class, IsRecord: false } named && IsSource(named) && !OverridesEquals(named));
	}

	/// <summary>
	/// Whether a member with a binding compares the elements of a list or a set, which the lambda of a delegate of it would
	/// compare as the binding does, so <see cref="IsSearchDelegate"/> alone makes it a delegate.
	/// </summary>
	private bool ComparesElements(IMethodSymbol method) =>
		method.Name is "Contains" or "IndexOf" or "LastIndexOf" or "Remove" && (IsListClass(method.ContainingType) || IsSet(method.ContainingType));

	/// <summary>The value an out or ref parameter or a local passed as one holds, the one element of its array.</summary>
	private static Element Unboxed(Name box) => new(box, Zero, box.Type.ElementType());

	private Expr LowerElement(ElementAccessExpressionSyntax element)
	{
		var receiver = _model.GetTypeInfo(element.Expression).Type;
		if (SourceIndexer(element) is { GetMethod: { } get } indexer)
		{
			if (indexer.SetMethod is null && (indexer.ReturnsByRef || indexer.ReturnsByRefReadonly) && IsWrittenThrough(element))
			{
				Report(element, "expression", $"The indexer of {indexer.ContainingType.Name} gives a ref, which the output reads as the element's value. An element of it is not passed by ref or out, and a ref local of it holds a struct that is not readonly.");
				return Zero;
			}

			var indexed = Receiving(element, LowerValue(element.Expression), indexer);
			return new Call(indexed, Owner(indexer.ContainingType, element), GetItem, IndexerArguments(element, indexer, indexed), false, Map(indexer.Type, element), Signature(get));
		}
		if (receiver?.SpecialType == SpecialType.System_String && element.ArgumentList.Arguments is [{ Expression: var partIndex }] && SplitRange(partIndex) is { } part)
			return new Intrinsic(IntrinsicKind.Substring, [LowerValue(element.Expression), part.Start, Subtract(part.End, part.Start)], IrType.String);
		if (IsRangeCopy(element))
			return LowerRangeCopy(element, (RangeExpressionSyntax)element.ArgumentList.Arguments[0].Expression, receiver!);
		if (InlineArrayElement(receiver) is { } inline && element.ArgumentList.Arguments is [{ Expression: var slot }] && !IsFromEnd(slot) && slot is not RangeExpressionSyntax)
			return new Element(LowerValue(element.Expression), LowerValue(slot), Map(inline.Element, element));
		if (receiver?.SpecialType == SpecialType.System_String && element.ArgumentList.Arguments is [{ Expression: not RangeExpressionSyntax and var ranged }]
			&& IsSystemRange(_model.GetTypeInfo(ranged).Type))
			return RangeOfString(element.Expression, ranged, "SliceOf", element);
		if (element.ArgumentList.Arguments is not [{ Expression: { } index }])
		{
			if (!RefuseTypeOf(element.Expression, element))
				Report(element, "expression", "An element access of more than one index has no lowering.");
			return Zero;
		}

		if (index is not RangeExpressionSyntax && IsSystemRange(_model.GetTypeInfo(index).Type) && receiver is IArrayTypeSymbol)
			return LowerRangeValueCopy(element, index, receiver);
		if (index is RangeExpressionSyntax)
		{
			if (IsSpan(receiver))
				Report(element, "span", "A span is a local, a parameter, a field of a ref struct or a return value. Hold it in a span local, or copy it with ToArray where an object holds it.");
			else if (!RefuseTypeOf(element.Expression, element))
				Report(element, "expression", $"A range of {receiver?.ToDisplayString() ?? "?"} has no lowering.");
			return Zero;
		}

		if (IsSpan(receiver))
		{
			if (SpanCallElement(element.Expression, index) is { } read)
				return read;
			var span = KindedSpanOf(element.Expression);
			if (CharOfSpan(span, IndexOf(element, index, span.Count)) is { } character)
				return character;
			return new Element(span.Array, Add(span.Offset, IndexOf(element, index, span.Count)), span.Array.Type.ElementType());
		}

		if (receiver is IArrayTypeSymbol)
		{
			var lowered = LowerValue(element.Expression);
			return new Element(lowered, IndexOf(element, index, new Length(lowered)), lowered.Type.ElementType());
		}
		if (receiver?.SpecialType == SpecialType.System_String)
		{
			var text = LowerValue(element.Expression);
			return new CharAt(text, IndexOf(element, index, new Length(text)));
		}
		if (_model.GetSymbolInfo(element).Symbol is IPropertySymbol { IsIndexer: true } bound && !IsSource(bound) && bindings.Of(bound) is { } boundRead)
			return LowerBoundIndexer(element, bound, index, boundRead);
		if (IsList(receiver) && _model.GetSymbolInfo(element).Symbol is IPropertySymbol { IsIndexer: true })
		{
			var list = LowerValue(element.Expression);
			return new Element(list, IndexOf(element, index, new Length(list)), list.Type.ElementType());
		}

		if (IsDictionary(receiver) && _model.GetSymbolInfo(element).Symbol is IPropertySymbol { IsIndexer: true })
			return LowerDictionaryGet(element.Expression, index);
		if (IsAlternateLookup(receiver) && _model.GetSymbolInfo(element).Symbol is IPropertySymbol { IsIndexer: true })
		{
			if (!IsTextLookup((INamedTypeSymbol)receiver!))
			{
				Map(receiver, element);
				return Zero;
			}

			var map = LowerValue(element.Expression);
			return new Intrinsic(IntrinsicKind.DictionaryGet, [map, LookupKey(index)], ValueOf(map));
		}

		if (!RefuseTypeOf(element.Expression, element))
			Report(element, "expression", $"An index into {receiver?.ToDisplayString() ?? "?"} has no lowering.");
		return Zero;
	}

	/// <summary>
	/// A new bound exception of .NET made as a value by a constructor without a binding, as
	/// <c>new ArgumentException(message, paramName)</c>: the bound constructor of a message, with the text of its type and
	/// its constant message, as a throw of it gives. Its values are not evaluated, as in that throw, and its Message is not
	/// read. Null for another creation.
	/// </summary>
	private Expr? BoundExceptionOf(BaseObjectCreationExpressionSyntax creation)
	{
		if (_model.GetTypeInfo(creation).Type is not INamedTypeSymbol type || IsSource(type) || !IsException(type) || bindings.TypeOf(type) is null
			|| _model.GetSymbolInfo(creation).Symbol is not IMethodSymbol constructor || bindings.Of(constructor) is not null || creation.Initializer is not null)
			return null;
		if (type.InstanceConstructors.FirstOrDefault(other => other.Parameters is [{ Type.SpecialType: SpecialType.System_String }]) is not { } ofMessage
			|| bindings.Of(ofMessage) is not { } bound)
			return null;
		var message = type.Name;
		if (creation.ArgumentList is { Arguments: [{ Expression: { } first }, ..] } && _model.GetConstantValue(first) is { HasValue: true, Value: string text })
			message += ": " + text;
		return LowerBound(creation, ofMessage, null, [new Literal(message, IrType.String)], bound, Map(type, creation) with { Nullable = false });
	}

	/// <summary>
	/// Whether an expression is in the getter of an indexer that gives a ref, which returns <c>ref</c> of an element that the
	/// output's getter returns the value of.
	/// </summary>
	private bool IsRefIndexerGetter(SyntaxNode at) =>
		_model.GetEnclosingSymbol(at.SpanStart) is IMethodSymbol { MethodKind: MethodKind.PropertyGet, AssociatedSymbol: IPropertySymbol { IsIndexer: true } indexer }
		&& (indexer.ReturnsByRef || indexer.ReturnsByRefReadonly) && IsLoweredIndexer(indexer);

	/// <summary>Whether an element is taken by ref, as <c>ref s[i]</c> or an argument passed by ref, out or in.</summary>
	private bool IsWrittenThrough(ElementAccessExpressionSyntax element) =>
		element.Parent is RefExpressionSyntax { Parent: not EqualsValueClauseSyntax } or ArgumentSyntax { RefKindKeyword.RawKind: (int)SyntaxKind.RefKeyword or (int)SyntaxKind.OutKeyword or (int)SyntaxKind.InKeyword }
		|| (element.Parent is RefExpressionSyntax && !IsCopiedStruct(_model.GetTypeInfo(element).Type));

	/// <summary>
	/// The indexer of the sources that an element access reads or writes, or the one of a feature's class that replaces an
	/// indexer of .NET, when it is written as methods and the access gives no index from the end and no range, or null.
	/// </summary>
	private IPropertySymbol? SourceIndexer(ElementAccessExpressionSyntax element) =>
		(FeatureSymbol(_model.GetSymbolInfo(element).Symbol) ?? MatrixIndexer(element)) is IPropertySymbol { IsIndexer: true } indexer && IsSource(indexer) && IsLoweredIndexer(indexer)
		&& (element.ArgumentList.Arguments.All(argument => argument.Expression is not (RangeExpressionSyntax or PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.IndexExpression }))
			|| (element.ArgumentList.Arguments is [{ Expression: PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.IndexExpression } }] && CountOf(indexer) is not null))
			? indexer
			: null;

	/// <summary>
	/// The property <c>Count</c> or <c>Length</c> of an int of the sources of the type of an indexer of one int, which C#
	/// reads for an index from the end, as <c>items[^1]</c> is <c>items[items.Count - 1]</c>, or null.
	/// </summary>
	private static IPropertySymbol? CountOf(IPropertySymbol indexer) =>
		indexer.Parameters is [{ Type.SpecialType: SpecialType.System_Int32 }]
			? indexer.ContainingType.GetMembers("Count").Concat(indexer.ContainingType.GetMembers("Length")).OfType<IPropertySymbol>()
				.FirstOrDefault(count => count is { IsStatic: false, IsIndexer: false, Type.SpecialType: SpecialType.System_Int32, GetMethod: not null } && IsSource(count))
			: null;

	/// <summary>
	/// The indexes of an element of an indexer of the sources. An index from the end, <c>^n</c>, is the property Count or
	/// Length of <paramref name="receiver"/> less n, which writes the object twice, so it has no side effect.
	/// </summary>
	private List<Expr> IndexerArguments(ElementAccessExpressionSyntax element, IPropertySymbol indexer, Expr receiver)
	{
		if (element.ArgumentList.Arguments is not [{ Expression: PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.IndexExpression } fromEnd }] || CountOf(indexer) is not { } count)
			return Arguments(element.ArgumentList, indexer.GetMethod!, element);
		if (!IsPure(element.Expression))
			Report(element.Expression, "expression", "The collection of an index from the end is written twice in the output, so it has no side effect.");
		return [Subtract(Member(receiver, count, element), LowerValue(fromEnd.Operand))];
	}

	/// <summary>
	/// An assignment, a compound assignment, <c>++</c> or <c>--</c> of an element of an indexer of the sources: a call of
	/// its setter's method, a statement of its own, because the method gives no value. A compound assignment and a step read
	/// the element with the getter's method first, so the object and the indexes are written twice and have no side effect.
	/// <paramref name="op"/> is null for an assignment, and <paramref name="right"/> is null for a step.
	/// </summary>
	private Expr LowerIndexerWrite(ExpressionSyntax syntax, ElementAccessExpressionSyntax element, IPropertySymbol indexer, BinaryOp? op, ExpressionSyntax? right, Expr? made)
	{
		if (indexer is not { GetMethod: { } get } || (indexer.SetMethod is null && !indexer.ReturnsByRef))
		{
			Report(syntax, "expression", "An indexer that is assigned has a getter, and a setter or a ref that is not readonly.");
			return Zero;
		}

		if (!IsEffect(syntax))
		{
			if (op is null && made is null && right is not null && _before is not null && Hoists(syntax))
				return LowerIndexerAssignmentValue(element, indexer, right);
			Report(syntax, "expression", "An assignment to an indexer whose value is read is an assignment of a value, which the output makes before its statement, as here it cannot, because the method of its setter gives no value.");
			return Zero;
		}

		var receiver = LowerValue(element.Expression);
		var owner = Owner(indexer.ContainingType, element);
		var indexes = IndexerArguments(element, indexer, receiver);
		var type = Map(indexer.Type, element);
		Expr value;
		if (op is not { } compound)
		{
			value = made ?? LowerCopy(right!);
		}
		else
		{
			if (!IsPure(element))
				Report(element, "expression", "The element of this assignment is read and written in the output, so its object and its indexes have no side effect.");
			var read = new Call(receiver, owner, GetItem, indexes, false, type, Signature(get));
			Expr one = type.Kind switch
			{
				Kind.Long => new Literal(1L, IrType.Long),
				Kind.Double => new Literal(1.0, IrType.Double),
				_ => new Literal(1, IrType.Int),
			};
			value = right is not null && compound == BinaryOp.Add && type.Kind == Kind.String
				? new Concat([read, Part(right)])
				: new Binary(compound, read, right is null ? one : LowerValue(right), Wraps(compound, type), type);
			if (Narrowing(Underlying(indexer.Type)) is { } narrowing)
				value = new Convert(narrowing, value, IrType.Int);
		}

		return new Call(receiver, owner, SetItem, [.. indexes, value], false, IrType.Void, SetterSignature(indexer));
	}

	/// <summary>
	/// <c>a[i] = v</c> of an indexer of the sources whose value is read, as <c>x = a[i] = v</c>: the object, the indexes and
	/// the value are read into locals before the statement in C#'s order, the setter is called there, and the expression is
	/// the local of the value.
	/// </summary>
	private Expr LowerIndexerAssignmentValue(ElementAccessExpressionSyntax element, IPropertySymbol indexer, ExpressionSyntax right)
	{
		var receiver = Fixed(LowerValue(element.Expression));
		var indexes = IndexerArguments(element, indexer, receiver).Select(Fixed).ToList();
		var value = Fixed(LowerCopy(right));
		_before!.Add(new Evaluate(new Call(receiver, Owner(indexer.ContainingType, element), SetItem, [.. indexes, value], false, IrType.Void, SetterSignature(indexer))));
		return IsCopiedStruct(indexer.Type) ? StructCopy(indexer.Type, value, element) : value;

		Expr Fixed(Expr read)
		{
			if (read is Literal or NullLiteral or ThisRef)
				return read;
			var held = new Name(Fresh("v"), read.Type);
			_before!.Add(new Declare(held.Identifier, held.Type, read));
			return held;
		}
	}

	/// <summary>
	/// Whether an element access is a range of an array, a string or a <c>List&lt;T&gt;</c>, whose collection
	/// <see cref="LowerRangeCopy"/> reads into a local before the statement when a bound is read into one.
	/// </summary>
	private bool IsRangeCopy(ElementAccessExpressionSyntax element) =>
		element.ArgumentList.Arguments is [{ Expression: RangeExpressionSyntax }]
		&& _model.GetTypeInfo(element.Expression).Type switch
		{
			IArrayTypeSymbol or { SpecialType: SpecialType.System_String } => true,
			var type => IsListClass(type),
		};

	/// <summary>
	/// <c>a[x..y]</c> of an array, a new array of the run, of a string, a new string of it, and of a <c>List&lt;T&gt;</c>, a
	/// new list of it, which C#'s <c>Slice</c> and <c>GetRange</c> make alike. A bound with a side effect
	/// is read into a local before the statement, because the output writes the start twice. A collection with a side
	/// effect is too, when the range reads its length, as a range without an end or with an index from the end does, or
	/// when a bound is read before it. An array of structs that are not readonly is refused, because the new array would
	/// share each struct with the old. A list's is too.
	/// </summary>
	private Expr LowerRangeCopy(ElementAccessExpressionSyntax element, RangeExpressionSyntax range, ITypeSymbol receiver)
	{
		var list = receiver as INamedTypeSymbol is { Name: "List" } named ? named : null;
		var item = receiver is IArrayTypeSymbol array ? array.ElementType : list?.TypeArguments[0];
		if (item is not null && IsCopiedElement(item))
		{
			Report(element, "struct-copy", $"A range of a collection of {StructText(item)} has no lowering. Each element is an object of its own in the output, so write a loop that copies each.");
			return Zero;
		}

		var collection = LowerValue(element.Expression);
		var readsLength = range.RightOperand is null or PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.IndexExpression }
			|| range.LeftOperand is PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.IndexExpression };
		var heldBounds = range.LeftOperand is { } left && !IsPure(left) || range.RightOperand is { } right && !IsPure(right);
		if ((readsLength || heldBounds) && !IsPure(element.Expression))
		{
			if (_before is null || !Hoists(element))
			{
				Report(element.Expression, "expression", "The collection of this range is read into a local before its statement, because the output writes it twice or reads the range's bounds first, and here that would change what runs first.");
			}
			else
			{
				var held = new Name(Fresh("r"), collection.Type with { Nullable = false });
				_before.Add(new Declare(held.Identifier, held.Type, collection));
				collection = held;
			}
		}

		var run = Slice(new Triple(collection, Zero, new Length(collection)), range.LeftOperand, range.RightOperand, isEnd: true);
		if (list is not null)
		{
			var getRange = list.GetMembers("GetRange").OfType<IMethodSymbol>().Single();
			return LowerBound(element, getRange, run.Array, [run.Offset, run.Count], bindings.Of(getRange)!, Map(receiver, element));
		}

		var isText = receiver.SpecialType == SpecialType.System_String;
		return new Intrinsic(isText ? IntrinsicKind.Substring : IntrinsicKind.CopyOfRange, [run.Array, run.Offset, run.Count], isText ? IrType.String : collection.Type with { Nullable = false });
	}

	/// <summary>
	/// <c>text[range]</c> of a string or an array by a <c>Range</c> value, a new string or array of the run that
	/// <see cref="SliceByRange"/> gives. The collection is written for its length too, so one with a side effect is refused.
	/// An array of structs that are not readonly is refused, as a range of one is.
	/// </summary>
	private Expr LowerRangeValueCopy(ElementAccessExpressionSyntax element, ExpressionSyntax range, ITypeSymbol receiver)
	{
		if (receiver is IArrayTypeSymbol { ElementType: var item } && IsCopiedStruct(item))
		{
			Report(element, "struct-copy", $"A range of an array of the struct {item.Name} has no lowering. Each element is an object of its own in the output, so write a loop that copies each.");
			return Zero;
		}

		if (!IsPure(element.Expression))
			Report(element.Expression, "expression", "The collection of a range is written twice in the output, so it has no side effect.");
		var collection = LowerValue(element.Expression);
		var run = SliceByRange(new Triple(collection, Zero, new Length(collection)), range);
		var isText = receiver.SpecialType == SpecialType.System_String;
		return new Intrinsic(isText ? IntrinsicKind.Substring : IntrinsicKind.CopyOfRange, [run.Array, run.Offset, run.Count], isText ? IrType.String : collection.Type with { Nullable = false });
	}

	/// <summary>
	/// The index of an element access: its value, or the length less n of <c>^n</c>, which reads the collection twice, so
	/// it has no side effect.
	/// </summary>
	private Expr IndexOf(ElementAccessExpressionSyntax element, ExpressionSyntax index, Expr length)
	{
		if (!IsFromEnd(index))
			return LowerValue(index);
		if (!IsPure(element.Expression))
			Report(element.Expression, "expression", "The collection of an index from the end is written twice in the output, so it has no side effect.");
		return FromStart(index, length);
	}

	/// <summary>Whether an index is a <c>System.Index</c>, as <c>^n</c> or <c>c ? 0 : ^1</c>, which may count from the end.</summary>
	private bool IsFromEnd(ExpressionSyntax index) =>
		index is PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.IndexExpression } || IsSystemType(_model.GetTypeInfo(index).Type as INamedTypeSymbol, "Index");

	/// <summary>
	/// The position from the start of a <c>System.Index</c> of a collection of <paramref name="length"/>: the length less
	/// n of <c>^n</c>, an int as it is, a conditional of the positions of its branches, and the <c>GetOffset</c> of an Index
	/// that is a value.
	/// </summary>
	private Expr FromStart(ExpressionSyntax index, Expr length)
	{
		index = Unwrap(index);
		if (index is PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.IndexExpression } fromEnd)
			return Subtract(length, LowerValue(fromEnd.Operand));
		if (index is ConditionalExpressionSyntax conditional && IsFromEnd(conditional))
			return new Conditional(LowerValue(conditional.Condition), FromStart(conditional.WhenTrue, length), FromStart(conditional.WhenFalse, length), IrType.Int);
		if (IsSystemType(_model.GetTypeInfo(index).Type as INamedTypeSymbol, "Index"))
			return OffsetOfIndex(index, length);
		return LowerValue(index);
	}

	private Expr LowerInvocation(InvocationExpressionSyntax invocation)
	{
		if (IsThroughTypeParameter(invocation.Expression))
			return Zero;
		if (_model.GetSymbolInfo(invocation).Symbol is not IMethodSymbol method)
		{
			Report(invocation, "call", "This call does not bind to a method.");
			return Zero;
		}

		if (method.Name == "Equals" && invocation is { Expression: MemberAccessExpressionSyntax { Expression: var compared }, ArgumentList.Arguments: [{ Expression: var other }] }
			&& _model.GetTypeInfo(compared).Type is { } owner && IsValueType(owner) && SymbolEqualityComparer.Default.Equals(_model.GetTypeInfo(other).Type, owner))
			return ValueEquality(compared, other, equal: true, invocation);
		if (method is { Name: "Equals", IsStatic: true, ContainingType.SpecialType: SpecialType.System_Object } && invocation.ArgumentList.Arguments is [{ Expression: var first }, { Expression: var second }]
			&& _model.GetTypeInfo(first).Type is { } equated && (IsValueType(equated) || OverridesEquals(equated))
			&& SymbolEqualityComparer.Default.Equals(_model.GetTypeInfo(second).Type?.WithNullableAnnotation(NullableAnnotation.NotAnnotated), equated.WithNullableAnnotation(NullableAnnotation.NotAnnotated)))
			return ValueEquality(first, second, equal: true, invocation);
		if (LowerDefaultEquals(invocation, method) is { } defaultEquals)
			return defaultEquals;
		if (LowerCreateBuilder(invocation, method) is { } builder)
			return builder;
		if (method is { Name: "Equals", IsStatic: true, TypeArguments: [var held], ContainingType: { Name: "Nullable", IsGenericType: false, ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } } }
			&& invocation.ArgumentList.Arguments is [{ Expression: var one }, { Expression: var another }] && IsValueType(held))
			return ValueEquality(one, another, equal: true, invocation);
		if (method is { IsImplicitlyDeclared: true, ContainingType.IsRecord: true })
		{
			Report(invocation, "record", $"{method.Name} of a record is written by C#, and has no lowering. A record is compared with ==, != and Equals.");
			return Zero;
		}

		if (IsNullable(method.ContainingType) && method.Name == "GetValueOrDefault" && invocation.Expression is MemberAccessExpressionSyntax { Expression: var nullable })
			return ValueOrDefault(invocation, nullable);
		if (DotNetOnly(method) is not null)
			return Zero;
		if (bindings.Of(method) is null && HandlerOverload(method) is { } plain)
			method = plain;
		if (method is { Name: "ToString", Parameters.Length: 0, ContainingType.TypeArguments: [{ SpecialType: SpecialType.System_Char }] } && IsSpan(method.ContainingType)
			&& invocation.Expression is MemberAccessExpressionSyntax { Expression: var chars })
		{
			return TextOf(KindedSpanOf(chars));
		}

		if (method.MethodKind == MethodKind.LocalFunction)
			return new LocalCall(
				LocalFunctionName(method), Arguments(invocation.ArgumentList, method, invocation),
				IsSpan(method.ReturnType) ? IrType.Packed : method.ReturnType is INamedTypeSymbol { IsTupleType: true } tuple ? TupleType(tuple, _unit.Name, invocation) : Map(method.ReturnType, invocation));
		if (method is { Name: "ToArray", Parameters: [] } && IsListClass(method.ContainingType))
			return LowerListToArray(invocation, method);
		if (method is { Name: "ToArray", Parameters: [] } && IsSpan(method.ContainingType) && invocation.Expression is MemberAccessExpressionSyntax { Expression: var copied })
			return LowerSpanToArray(invocation, copied, method.ContainingType.TypeArguments[0]);
		if (LowerListValueSearch(invocation, method) is { } search)
			return search;
		if (LowerDoubleListSearch(invocation, method) is { } doubles)
			return doubles;
		if (LowerListFindValue(invocation, method) is { } found)
			return found;
		if (LowerListSort(invocation, method) is { } sorted)
			return sorted;
		if (RefuseListSearch(invocation, method) || RefuseListCall(invocation, method) || RefuseValueSearch(invocation, method))
			return Zero;
		if (LowerSetEquals(invocation, method) is { } same)
			return same;
		if (LowerSortedTryAdd(invocation, method) is { } added)
			return added;
		if (LowerAlternateLookup(invocation, method) is { } alternate)
			return alternate;
		if (method is { Name: "TryGetValue", Parameters.Length: 2 } && IsDictionary(method.ContainingType))
			return LowerTryGetValue(invocation, method);
		if (method is { Name: "Remove", Parameters.Length: 2 } && IsDictionaryClass(method.ContainingType))
			return LowerRemoveValue(invocation, method);
		if (LowerOrderedMember(invocation, method) is { } ordered)
			return ordered;
		if (IsPairCreate(method))
			return LowerNewPair(invocation.ArgumentList, method.ReturnType, invocation);
		if (method is { Name: "AsReadOnly", Parameters: [] } && IsListClass(method.ContainingType))
			return Receiver(invocation.Expression);
		if (method.Name == "GetValueOrDefault" && IsDictionaryExtension(method))
			return LowerGetValueOrDefault(invocation, method);
		if (LowerFrozen(invocation, method) is { } frozen)
			return frozen;
		if (LowerAtomic(invocation, method) is { } atomic)
			return atomic;
		if (IsArrayPool(method.ContainingType))
			return LowerArrayPoolCall(invocation, method);
		if (LowerDecimalCall(invocation, method) is { } decimalCall)
			return decimalCall;
		if ((IsReplaced(method.ContainingType) || IsReplacedStruct(method.ContainingType) || IsSearchValues(method.ContainingType)) && LowerReplacedCall(invocation, method) is { } queued)
			return queued;
		if (LowerBufferWrite(invocation, method) is { } written)
			return written;
		if (method.MethodKind == MethodKind.DelegateInvoke)
		{
			// d.Invoke() and d?.Invoke() call the delegate d, as d() does.
			var function = invocation.Expression is MemberAccessExpressionSyntax or MemberBindingExpressionSyntax
				&& SymbolEqualityComparer.Default.Equals(_model.GetSymbolInfo(invocation.Expression).Symbol, method)
					? Receiver(invocation.Expression)
					: LowerValue(invocation.Expression);
			return new Invoke(function, Arguments(invocation.ArgumentList, method, invocation), Map(method.ReturnType, invocation));
		}
		if (LowerStringMember(invocation, method) is { } text)
			return text;
		if (bindings.Of(method) is { } bound)
		{
			var receiver = method.IsStatic ? null : Receiver(invocation.Expression);
			return LowerBound(invocation, method, receiver, Arguments(invocation.ArgumentList, method, invocation), bound, Map(method.ReturnType, invocation));
		}
		if (Bulk(invocation, method) is { } bulk)
			return bulk;
		if (LowerFramework(invocation, method) is { } framework)
			return framework;
		if (IsSource(method) && method.MethodKind == MethodKind.Ordinary)
		{
			if (!IsSpan(method.ReturnType))
				return CallOf(invocation, method, ReturnType(method, invocation));
			if (invocation.Parent is ExpressionStatementSyntax)
				return CallOf(invocation, method, IrType.Packed);
			Report(invocation, "span-return", "A call that returns a span is a statement, or a span that the output reads into locals before its statement.");
			return Zero;
		}

		if (method.ContainingNamespace?.ToDisplayString() == "System.Linq")
			Report(invocation, "linq", $"{method.ContainingType.Name}.{method.Name} is LINQ, which is not in the subset. Write a loop.");
		else if (CultureOverload(method) is { } culture)
			Report(invocation, "culture", culture);
		else if (invocation.Expression is not MemberAccessExpressionSyntax { Expression: var value } || !RefuseTypeOf(value, invocation))
			Report(invocation, "call", $"{method.ContainingType.ToDisplayString()}.{method.Name} has no lowering.");
		return Zero;
	}

	private Expr CallOf(InvocationExpressionSyntax invocation, IMethodSymbol method, IrType type)
	{
		var receiver = method.IsStatic ? null : Receiving(invocation.Expression, Receiver(invocation.Expression), method);
		var spans = new List<Triple>();
		var arguments = KindedArguments(invocation, method, HasTextBodies(method) ? spans : null);
		var call = new Call(receiver, Owner(method.ContainingType, invocation), method.Name, arguments, false, type, Signature(method))
		{
			TypeArguments = method.IsGenericMethod ? [.. method.TypeArguments.Select(argument => Map(argument, invocation))] : [],
		};
		return Dispatched(spans, arguments, (given, kinded) => WithTextBody(call with { Arguments = given }, kinded));
	}

	/// <summary>The arguments of a call, where a span of chars is of the kind it is and is added to <paramref name="spans"/>, unless that is null.</summary>
	private List<Expr> KindedArguments(InvocationExpressionSyntax invocation, IMethodSymbol method, List<Triple>? spans)
	{
		_spanArguments = spans;
		return Arguments(invocation.ArgumentList, method, invocation);
	}

	/// <summary>
	/// The arguments of a call in the order of the parameters. The arguments are written in that order too, named or not,
	/// so the output evaluates them in C#'s order. The value of each optional parameter that the call leaves out is
	/// written as a literal, as C# compiles it. A parameter of a member of .NET whose one value the subset takes, as
	/// <see cref="FixedOf"/> gives it, is checked and left out.
	/// </summary>
	private List<Expr> Arguments(BaseArgumentListSyntax? list, IMethodSymbol method, SyntaxNode at)
	{
		// An array that a call takes is the call's, not the table of constants of a static readonly field.
		var arrayData = _arrayData;
		_arrayData = false;
		var spans = _spanArguments;
		_spanArguments = null;
		var arguments = CallArguments(list, method, at, spans);
		_arrayData = arrayData;
		return arguments;
	}

	private List<Expr> CallArguments(BaseArgumentListSyntax? list, IMethodSymbol method, SyntaxNode at, List<Triple>? spans)
	{
		var arguments = new List<Expr>();
		var given = new ArgumentSyntax?[method.Parameters.Length];
		var spread = new List<ExpressionSyntax>();
		var last = -1;
		var outOfOrder = false;
		foreach (var (argument, index) in (list?.Arguments ?? []).Select((argument, index) => (argument, index)))
		{
			var ordinal = argument.NameColon is { } named ? method.Parameters.FirstOrDefault(parameter => parameter.Name == named.Name.Identifier.Text)?.Ordinal ?? -1 : index;
			if (ordinal >= given.Length && method.Parameters is [.., { IsParams: true }] && argument.NameColon is null)
			{
				spread.Add(argument.Expression);
				continue;
			}

			if (ordinal >= given.Length)
			{
				Report(argument, "call", "A call gives no more arguments than its method has parameters.");
				return arguments;
			}

			if (ordinal <= last && given[ordinal] is not null)
			{
				Report(argument, "call", "A call gives no more than one argument of a parameter.");
				return arguments;
			}

			outOfOrder |= ordinal <= last;
			given[ordinal] = argument;
			last = Math.Max(last, ordinal);
		}

		// The output writes the arguments in the order of the parameters, so when names put them in another order, each
		// argument that is not a constant is read into a local before the statement, in C#'s order.
		var held = new Dictionary<ArgumentSyntax, Expr>();
		if (outOfOrder)
		{
			var read = list!.Arguments.Where(argument => !_model.GetConstantValue(argument.Expression).HasValue).ToList();
			var holds = read.Count == 0 || (_before is not null && Hoists(read[0].Expression));
			foreach (var argument in read)
			{
				var parameter = method.Parameters[Array.IndexOf(given, argument)];
				if (!holds || parameter.RefKind != RefKind.None || parameter.IsParams || IsSpan(parameter.Type)
					|| FixedOf(parameter) != Fixed.None || IsBoxedParameter(parameter))
				{
					Report(argument, "call", "Named arguments out of the order of the parameters are read into locals before the statement, in C#'s order, each a value passed by value, which here would change what runs first.");
					return arguments;
				}

				var value = LowerCopy(argument.Expression);
				var local = new Name(Fresh("arg"), value.Type);
				_before!.Add(new Declare(local.Identifier, local.Type, value));
				held[argument] = local;
			}
		}

		for (var i = 0; i < method.Parameters.Length; i++)
		{
			var parameter = method.Parameters[i];
			if (FixedOf(parameter) != Fixed.None)
			{
				CheckFixed(method, parameter, given[i]?.Expression, list ?? at);
				continue;
			}

			if (parameter.IsParams && ParamsElements(parameter, given[i], spread) is { } elements)
			{
				var made = ParamsArgument(parameter, elements, list ?? at);
				if (spans is not null && IsReadOnlyCharSpan(parameter.Type))
					spans.Add(new Triple(made[0], made[1], made[2]));
				arguments.AddRange(made);
				continue;
			}

			if (given[i] is null && IsSpan(parameter.Type) && parameter.HasExplicitDefaultValue)
			{
				// The one default a span parameter takes is default, the empty span.
				var empty = GlobalKind(parameter) is SpanKind.Text or SpanKind.Either ? EmptyText : Empty(SpanArray(parameter.Type, list ?? at));
				arguments.AddRange([empty.Array, empty.Offset, empty.Count]);
				continue;
			}

			if (given[i] is not { } argument)
			{
				arguments.Add(DefaultOf(parameter, list ?? at));
				continue;
			}

			if (held.TryGetValue(argument, out var heldValue))
			{
				arguments.Add(heldValue);
				continue;
			}

			var value = argument.Expression;
			if (HandlerArgument(argument, list!, at) is { } handler)
			{
				arguments.Add(handler);
				continue;
			}

			if (IsBoxedSpan(parameter))
			{
				var boxes = OutSpanArgument(value, parameter);
				arguments.Add(boxes.Array);
				arguments.Add(boxes.Offset);
				arguments.Add(boxes.Count);
				continue;
			}

			if (IsBoxedParameter(parameter))
			{
				arguments.Add(OutArgument(value, parameter));
				continue;
			}

			if (IsSpan(parameter.Type))
			{
				var isKinded = spans is not null && IsReadOnlyCharSpan(parameter.Type);
				var span = isKinded ? KindedSpanOf(value) : ArgumentSpan(value, parameter);
				if (isKinded)
					spans!.Add(span);
				arguments.Add(span.Array);
				arguments.Add(span.Offset);
				arguments.Add(span.Count);
				continue;
			}

			if (parameter.OriginalDefinition.Type is IArrayTypeSymbol { ElementType: ITypeParameterSymbol erased } && IsSource(erased)
				&& _model.GetTypeInfo(value).Type is IArrayTypeSymbol { ElementType: var element } && Primitive(element) is not (Kind.Object or Kind.String))
				Report(value, "type", $"An array of {Display(element)} is passed as an array of the type parameter {erased.Name}, which Java holds as an array of boxes. Pass an array of a class or a list.");
			var lowered = parameter.RefKind == RefKind.None ? LowerCopy(value) : LowerValue(value);
			if (parameter.RefKind == RefKind.None && list is not null && HoldsBeforeLater(list, argument))
			{
				lowered = Held(lowered);
				_heldArguments.Add(value);
			}

			arguments.Add(lowered);
		}

		return arguments;
	}

	/// <summary>
	/// Whether an argument with a side effect is read into a local before the statement, because a later argument reads a
	/// call that returns a span, or an array or a string that becomes a span, into locals there, and reading it before this
	/// argument would change what runs first.
	/// </summary>
	private bool HoldsBeforeLater(BaseArgumentListSyntax list, ArgumentSyntax argument)
	{
		if (_before is null || IsQuiet(argument.Expression) || !Hoists(argument.Expression))
			return false;
		return list.Arguments.SkipWhile(other => other != argument).Skip(1)
			.Any(later => later.Expression.DescendantNodesAndSelf().OfType<ExpressionSyntax>().Any(ReadsSpanCall) || IsHeldAsSpan(later.Expression));
	}

	/// <summary>Whether an array or a string that is not a name becomes a span, which is read into a local before its statement.</summary>
	private bool IsHeldAsSpan(ExpressionSyntax syntax) =>
		!IsPure(syntax) && _model.GetTypeInfo(syntax) is { Type: IArrayTypeSymbol or { SpecialType: SpecialType.System_String }, ConvertedType: var converted } && IsSpan(converted);

	/// <summary>Whether an expression is a call that returns a span, which is read into locals before its statement.</summary>
	private bool ReadsSpanCall(ExpressionSyntax syntax) =>
		syntax is InvocationExpressionSyntax or MemberAccessExpressionSyntax or IdentifierNameSyntax or ElementAccessExpressionSyntax
		&& FeatureSymbol(_model.GetSymbolInfo(syntax).Symbol) switch
		{
			IMethodSymbol { Name: "Trim" or "TrimStart" or "TrimEnd" } trim when IsSystemType(trim.ContainingType, "MemoryExtensions") => true,
			IMethodSymbol method => IsSource(method) && IsSpan(method.ReturnType),
			IPropertySymbol property => IsSource(property) && IsSpan(property.Type) && !IsAuto(property) && StaticData(property) is null,
			_ => false,
		};

	/// <summary>
	/// The elements of a call of a params parameter in its expanded form, which passes the elements one by one or none, or
	/// null for its normal form, which passes one value of the parameter's type whole. C# converts that one value to the
	/// parameter's type and each element to the element type.
	/// </summary>
	private List<ExpressionSyntax>? ParamsElements(IParameterSymbol parameter, ArgumentSyntax? first, List<ExpressionSyntax> spread)
	{
		if (first is null)
			return [];
		if (spread.Count == 0 && SymbolEqualityComparer.Default.Equals(_model.GetTypeInfo(first.Expression).ConvertedType, parameter.Type))
			return null;
		return [first.Expression, .. spread];
	}

	/// <summary>
	/// The collection that a call of a params parameter in its expanded form makes at the call site: an array with its
	/// elements, a list with its elements, or the array, offset and length of a span.
	/// </summary>
	private List<Expr> ParamsArgument(IParameterSymbol parameter, List<ExpressionSyntax> elements, SyntaxNode at)
	{
		if (!IsParamsCollection(parameter.Type))
		{
			Report(at, "call", $"The params parameter {parameter.Name} is of {Display(parameter.Type)}. A params parameter is an array, a span or a list.");
			return [Zero];
		}

		var values = elements.Select(LowerCopy).ToList();
		if (IsSpan(parameter.Type))
			return [ArrayWith(values, SpanArray(parameter.Type, at)), Zero, new Literal(values.Count, IrType.Int)];
		var type = Map(parameter.Type, at) with { Nullable = false };
		if (type.Kind == Kind.Array && type.ElementType().IsPrimitive && parameter.OriginalDefinition.Type is IArrayTypeSymbol { ElementType: ITypeParameterSymbol })
		{
			Report(at, "call", $"The params parameter {parameter.Name} is an array of a type parameter, which Java and TypeScript hold as an array of objects, and an array of {Display(((IArrayTypeSymbol)parameter.Type).ElementType)} is not one.");
			return [Zero];
		}

		return [ArrayWith(values, type)];
	}

	/// <summary>Whether a params parameter's type is an array, a span or a list, the collections whose params the subset lowers.</summary>
	private static bool IsParamsCollection(ITypeSymbol type) => type is IArrayTypeSymbol || IsSpan(type) || IsList(type);

	/// <summary>The value of an optional parameter that a call leaves out, a constant of the parameter's type.</summary>
	private Expr DefaultOf(IParameterSymbol parameter, SyntaxNode at)
	{
		if (!parameter.HasExplicitDefaultValue || IsSpan(parameter.Type))
		{
			Report(at, "call", $"The call gives no argument for {parameter.Name}, which has no default.");
			return Zero;
		}

		var kind = Primitive(parameter.Type);
		switch (parameter.ExplicitDefaultValue)
		{
			case decimal or int or long when IsDecimal(parameter.Type):
				return DecimalConstant(System.Convert.ToDecimal(parameter.ExplicitDefaultValue, System.Globalization.CultureInfo.InvariantCulture), at);
			case null when IsReplacedStruct(parameter.Type) || (parameter.Type is INamedTypeSymbol { TypeKind: TypeKind.Struct } made && (IsSource(made) || _featureUnits.ContainsKey(UnitOf(made)))):
				return ZeroOrRefuse(parameter.Type, at);
			case null:
				return new NullLiteral(Map(parameter.Type, at) with { Nullable = true });
			case int value when kind == Kind.Double:
				return new Literal((double)value, IrType.Double);
			case long value:
				return new Literal(value, IrType.Long);
			case uint value:
				return new Literal(value, IrType.UInt);
			case byte value:
				return new Literal((int)value, IrType.Int);
			case sbyte value:
				return new Literal((int)value, IrType.Int);
			case short value:
				return new Literal((int)value, IrType.Int);
			case ushort value:
				return new Literal((int)value, IrType.Int);
			case int or double or bool or char or string:
				return new Literal(parameter.ExplicitDefaultValue, kind switch
				{
					Kind.Int => IrType.Int,
					Kind.Double => IrType.Double,
					Kind.Bool => IrType.Bool,
					Kind.Char => IrType.Char,
					_ => IrType.String,
				});
		}

		Report(at, "call", $"The default {parameter.ExplicitDefaultValue} of {parameter.Name} has no lowering.");
		return Zero;
	}

	/// <summary>
	/// The array that an out argument or a ref one of <see cref="IsBoxedParameter"/> passes: of a local that <c>out var</c>
	/// declares or that is passed as out or ref, of an out or ref parameter of the method, or a new one for a discard. An out parameter of a type parameter takes an int, a long, a
	/// double, a char or a bool in a <see cref="IrType.BoxOf"/>, which a local passed to it is, and which a local passed to
	/// another out parameter and an out parameter of the method are not, so those are refused with the rule <c>out</c>.
	/// </summary>
	private Expr OutArgument(ExpressionSyntax value, IParameterSymbol parameter)
	{
		var generic = TakesGenericBox(parameter);
		switch (value)
		{
			case DeclarationExpressionSyntax { Designation: SingleVariableDesignationSyntax single }:
				var local = (ILocalSymbol)_model.GetDeclaredSymbol(single)!;
				if (_hoisted.Contains(local))
					return OutLocal(local, value, generic);
				Report(value, "out", "out var declares its local in a statement of a body or in a lambda's expression, which the output declares it before.");
				return Zero;
			case DeclarationExpressionSyntax { Designation: DiscardDesignationSyntax }:
			case IdentifierNameSyntax when _model.GetSymbolInfo(value).Symbol is IDiscardSymbol:
				return NewBox(BoxOf(parameter.Type, value, generic), parameter.Type, value);
		}

		switch (_model.GetSymbolInfo(value).Symbol)
		{
			case ILocalSymbol local:
				return OutLocal(local, value, generic);
			case IParameterSymbol outer when IsBoxedParameter(outer):
				if (generic && Primitive(outer.Type) is Kind.Int or Kind.Long or Kind.Double or Kind.Char or Kind.Bool)
					Report(value, "out", $"The {outer.RefKind.ToString().ToLowerInvariant()} parameter {outer.Name} of {Display(outer.Type)} is passed to an out or ref parameter of a type parameter, whose array holds the value boxed in Java. Pass a local, and assign {outer.Name} from it.");
				return new Name(Rename(outer.Name), BoxOf(outer.Type, value));
		}

		return CopiedRef(value, parameter);
	}

	/// <summary>
	/// The array of one element of an out or ref argument that is a field, an element of an array or a span or a parameter
	/// passed by value, none of which an array holds for its whole life. The place is read into the array before the statement, after the
	/// values that name it, as an object or an array and an index, are read into locals. The call is read into a local
	/// before the statement too, in a <c>try</c> whose <c>finally</c> writes the array's element back to the place, as
	/// <see cref="LowerWritingBack"/> gives.
	/// </summary>
	private Expr CopiedRef(ExpressionSyntax value, IParameterSymbol parameter)
	{
		if (!IsCopiedPlace(value))
		{
			Report(value, "out", "An out or ref argument is a local, a parameter, a field, an element of an array or a span, or a discard.");
			return Zero;
		}

		if (_writeBacks is null || _before is null || value.Parent?.Parent?.Parent is not InvocationExpressionSyntax call || !Hoists(call)
			|| (call.Expression is MemberAccessExpressionSyntax access && !IsQuiet(access.Expression))
			|| call.ArgumentList.Arguments.Any(argument => argument.RefKindKeyword.IsKind(SyntaxKind.None) && argument.Expression is not AnonymousFunctionExpressionSyntax && !IsQuiet(argument.Expression)))
		{
			Report(value, "out", "An out or ref argument of a field, an element or a parameter passed by value is copied into an array of one element before its call and back after it, so the call is read into a local before its statement, and its object and its other arguments have no side effect. Here that would change what runs first. Copy the place to a local, pass the local, and assign it back.");
			return Zero;
		}

		var place = LowerValue(value);
		while (place is NonNull nonNull)
			place = nonNull.Operand;
		place = place switch
		{
			FieldRef field when field.Target is not null => field with { Target = Held(field.Target) },
			Element item => item with { Array = Held(item.Array), Index = Held(item.Index) },
			_ => place,
		};
		if (place is not (FieldRef or Element or Name))
		{
			Report(value, "out", "An out or ref argument is a local, a parameter, a field, an element of an array or a span, or a discard.");
			return Zero;
		}

		var type = BoxOf(parameter.Type, value, TakesGenericBox(parameter));
		var box = new Name(Fresh("r"), type);
		_before.Add(new Declare(box.Identifier, type, NewBox(type, parameter.Type, value)));
		_before.Add(new Evaluate(new Assign(Unboxed(box), place, type.ElementType())));
		_writeBacks.Add((place, box));
		return box;
	}

	/// <summary>
	/// Whether an out or ref argument is a place that <see cref="CopiedRef"/> copies: a field, an element of an array or a
	/// span, or a parameter passed by value.
	/// </summary>
	private bool IsCopiedPlace(ExpressionSyntax value)
	{
		var symbol = _model.GetSymbolInfo(value).Symbol;
		var isPlace = symbol is IFieldSymbol or IParameterSymbol { RefKind: RefKind.None }
			|| (Unwrap(value) is ElementAccessExpressionSyntax element && _model.GetTypeInfo(element.Expression).Type is var type && (type is IArrayTypeSymbol || IsSpan(type)));
		return isPlace && !IsPrimaryParameter(symbol);
	}

	/// <summary>What a void call that writes back its ref arguments leaves for its statement, which writes nothing more.</summary>
	private static readonly Expr WrittenBackVoid = new NullLiteral(IrType.Void);

	/// <summary>
	/// A call. When it takes a field, an element or a parameter by ref, as <see cref="CopiedRef"/> gives, it runs in a
	/// <c>try</c> before its statement whose <c>finally</c> writes each array's element back to its place, so the place
	/// holds what the callee wrote when the call returns or throws. Its value is read into a local, which the statement
	/// reads, and a void call is the statement.
	/// </summary>
	private Expr LowerWritingBack(InvocationExpressionSyntax invocation)
	{
		var outer = _writeBacks;
		_writeBacks = [];
		var call = LowerInvocation(invocation);
		var writeBacks = _writeBacks;
		_writeBacks = outer;
		if (writeBacks.Count == 0)
			return call;

		List<Stmt> back = [.. writeBacks.Select(written => (Stmt)new Evaluate(new Assign(written.Place, Unboxed(written.Box), written.Place.Type)))];
		if (call.Type.Kind == Kind.Void)
		{
			_before!.Add(new TryStatement([new Evaluate(call)], [], back, Fresh("e")));
			return WrittenBackVoid;
		}

		var result = new Name(Fresh("v"), call.Type);
		_before!.Add(new Declare(result.Identifier, call.Type, null));
		_before.Add(new TryStatement([new Evaluate(new Assign(result, call, call.Type))], [], back, Fresh("e")));
		return result;
	}

	/// <summary>
	/// The three arrays that an out or ref argument of a span passes: of a local that <c>out var</c> declares or that is
	/// passed as out or ref, of an out or ref span parameter of the method, or new ones for a discard.
	/// </summary>
	private Triple OutSpanArgument(ExpressionSyntax value, IParameterSymbol parameter)
	{
		switch (value)
		{
			case DeclarationExpressionSyntax { Designation: SingleVariableDesignationSyntax single }:
				var local = (ILocalSymbol)_model.GetDeclaredSymbol(single)!;
				if (_hoisted.Contains(local))
					return SpanBoxes(local, value);
				Report(value, "out", "out var declares its local in a statement of a method's body, which the output declares it before.");
				return SpanBoxes(parameter, value);
			case DeclarationExpressionSyntax { Designation: DiscardDesignationSyntax }:
			case IdentifierNameSyntax when _model.GetSymbolInfo(value).Symbol is IDiscardSymbol:
				var boxes = SpanBoxes(parameter, value);
				return new Triple(NewOf(boxes.Array), NewOf(boxes.Offset), NewOf(boxes.Count));
		}

		switch (_model.GetSymbolInfo(value).Symbol)
		{
			case ILocalSymbol local:
				return SpanBoxes(local, value);
			case IParameterSymbol outer when IsBoxedSpan(outer) || IsBoxedValueSpan(outer):
				return SpanBoxes(outer, value);
		}

		Report(value, "out", "An out or ref argument of a span is a local, a span parameter of a method, or a discard. A span field, an element and a parameter of a lambda or a local function are not.");
		return SpanBoxes(parameter, value);

		static Expr NewOf(Expr box) => new NewArray(new Literal(1, IrType.Int), box.Type);
	}

	/// <summary>The array of a local passed as an out argument, which is the array of a type parameter's out where <paramref name="generic"/>.</summary>
	private Name OutLocal(ILocalSymbol local, ExpressionSyntax value, bool generic)
	{
		if (!generic && PassesToTypeParameter(local) && Primitive(local.Type) is Kind.Int or Kind.Long or Kind.Double or Kind.Char or Kind.Bool)
			Report(value, "out", $"{local.Name} is passed to an out or ref parameter of a type parameter and to this one of {Display(local.Type)}, whose arrays differ in Java. Pass a local of its own to each.");
		return new Name(Rename(local.Name), LocalBox(local, value));
	}

	/// <summary>Fill, Clear and CopyTo of a span or an array, and Array's Fill, Clear and Copy, none of which allocates.</summary>
	private Expr? Bulk(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		var arguments = invocation.ArgumentList.Arguments.Select(argument => argument.Expression).ToList();
		var receiver = invocation.Expression is MemberAccessExpressionSyntax access ? access.Expression : null;
		var receiverType = receiver is null ? null : _model.GetTypeInfo(receiver).Type;
		var isArrayClass = method.ContainingType is { Name: "Array", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } };
		if ((isArrayClass || receiverType is IArrayTypeSymbol) && method.Name is "Fill" or "Clear" or "Copy" or "CopyTo"
			&& (arguments.Count > 0 ? arguments[0] : receiver) is { } first && _model.GetTypeInfo(first).Type is IArrayTypeSymbol { ElementType: var element } && IsCopiedElement(element))
		{
			Report(invocation, "struct-copy", $"{method.Name} of an array of {StructText(element)} has no lowering. Each element is an object of its own in the output, so write a loop that copies each.");
			return Zero;
		}

		// The methods of a span, Array's CopyTo, and MemoryExtensions' CopyTo of an array to a span.
		if (receiver is not null && (IsSpan(receiverType) || receiverType is IArrayTypeSymbol))
		{
			switch (method.Name, arguments.Count)
			{
				case ("Fill", 1) when IsSpan(receiverType) && MayHoldStruct(SpanElement(receiverType)):
					Report(invocation, "struct-copy", $"Fill of a span of {StructText(SpanElement(receiverType)!)} has no lowering. Each element is an object of its own in the output, so write a loop that copies each.");
					return Zero;
				case ("Fill", 1) when IsSpan(receiverType):
					return Fill(SpanOf(receiver), arguments[0]);
				case ("CopyTo", 1) when MayHoldStruct(SpanElement(receiverType)):
					return CopyValues(SpanOf(receiver), SpanOf(arguments[0]));
				case ("Clear", 0) when IsSpan(receiverType):
					return Fill(SpanOf(receiver), null);
				case ("CopyTo", 1):
					return Copy(KindedSpanOf(receiver), SpanOf(arguments[0]));
				case ("CopyTo", 2) when receiverType is IArrayTypeSymbol:
					return Copy(SpanOf(receiver), Slice(SpanOf(arguments[0]), arguments[1], null, isEnd: false));
				case ("TryCopyTo", 1) when IsSpan(receiverType):
					return TryCopy(invocation, method, receiverType!, receiver, arguments[0]);
			}
		}

		if (!isArrayClass)
			return null;
		switch (method.Name, arguments.Count)
		{
			case ("Fill", 2):
				return Fill(SpanOf(arguments[0]), arguments[1]);
			case ("Fill", 4):
				return Fill(Slice(SpanOf(arguments[0]), arguments[2], arguments[3], isEnd: false), arguments[1]);
			case ("Clear", 1):
				RefuseArrayOfZeros(_model.GetTypeInfo(arguments[0]).Type, invocation, "Array.Clear");
				return Fill(SpanOf(arguments[0]), null);
			case ("Clear", 3):
				RefuseArrayOfZeros(_model.GetTypeInfo(arguments[0]).Type, invocation, "Array.Clear");
				return Fill(Slice(SpanOf(arguments[0]), arguments[1], arguments[2], isEnd: false), null);
			case ("Copy", 3):
				return Copy(Slice(SpanOf(arguments[0]), null, arguments[2], isEnd: false), SpanOf(arguments[1]));
			case ("Copy", 5):
				return Copy(Slice(SpanOf(arguments[0]), arguments[1], arguments[4], isEnd: false), Slice(SpanOf(arguments[2]), arguments[3], null, isEnd: false));
		}

		return null;
	}

	/// <summary><c>TryCopyTo</c> of a span of int, double or char, which calls the feature span_try_copy_to with both spans.</summary>
	private Expr TryCopy(InvocationExpressionSyntax invocation, IMethodSymbol method, ITypeSymbol receiverType, ExpressionSyntax source, ExpressionSyntax destination)
	{
		var element = ((INamedTypeSymbol)receiverType).TypeArguments[0];
		if (Primitive(element) is not (Kind.Int or Kind.Double or Kind.Char))
		{
			Report(invocation, "call", "TryCopyTo copies a span of int, double or char.");
			return Zero;
		}

		var from = KindedSpanOf(source);
		var to = SpanOf(destination);
		var readOnly = Compilation.GetTypeByMetadataName("System.ReadOnlySpan`1")!.Construct(element);
		var span = Compilation.GetTypeByMetadataName("System.Span`1")!.Construct(element);
		return Dispatched(
			[from], [from.Array, from.Offset, from.Count, to.Array, to.Offset, to.Count],
			(given, kinded) => WithTextBody(FeatureMethod(SpanTryCopyToFeature, method, [readOnly, span], given, invocation), kinded));
	}

	/// <summary>Writes <paramref name="value"/> to each element of a span, or the element's zero when it is null, as Clear does.</summary>
	private Intrinsic Fill(Triple target, ExpressionSyntax? value)
	{
		var element = target.Array.Type.Element;
		Expr written = value is not null ? LowerValue(value) : element switch
		{
			Kind.Double => new Literal(0.0, IrType.Double),
			Kind.Char => new Literal('\0', IrType.Char),
			Kind.Bool => new Literal(false, IrType.Bool),
			Kind.Long => new Literal(0L, IrType.Long),
			Kind.Object or Kind.String or Kind.Array => new NullLiteral(new IrType(element, Nullable: true)),
			_ => Zero,
		};
		return new Intrinsic(IntrinsicKind.Fill, [target.Array, target.Offset, target.Count, written], IrType.Void);
	}

	/// <summary>The element of a span or an array, or null of another type.</summary>
	private static ITypeSymbol? SpanElement(ITypeSymbol? type) => type switch
	{
		IArrayTypeSymbol array => array.ElementType,
		INamedTypeSymbol { TypeArguments: [var element] } named when IsSpan(named) => element,
		_ => null,
	};

	/// <summary>Copies the whole source to the start of the target, with a copy of each struct that a type parameter holds.</summary>
	private static Intrinsic CopyValues(Triple source, Triple target) =>
		new(IntrinsicKind.CopyValues, [source.Array, source.Offset, target.Array, target.Offset, source.Count], IrType.Void);

	/// <summary>Copies the whole source to the start of the target. A source of chars may be over a string or of either kind.</summary>
	private static Intrinsic Copy(Triple source, Triple target) =>
		new(source.Array.Type.Kind is Kind.String or Kind.TextOrChars ? IntrinsicKind.CopyChars : IntrinsicKind.Copy, [source.Array, source.Offset, target.Array, target.Offset, source.Count], IrType.Void);

	/// <summary>
	/// An array with its elements. A static readonly field's is a table of constants, which each target makes once, when
	/// the class is loaded.
	/// </summary>
	private Expr LowerArrayData(ExpressionSyntax syntax, IReadOnlyList<ExpressionSyntax> elements)
	{
		var target = MadeType(syntax);
		if (IsList(target) && syntax is CollectionExpressionSyntax)
			return LowerListData(syntax, elements, target!);
		if ((IsDictionary(target) || IsSet(target)) && syntax is CollectionExpressionSyntax)
			return LowerCollectionData(syntax, elements, target!);
		if (target is not IArrayTypeSymbol)
		{
			Report(syntax, "expression", $"An array with elements is an array. A collection of {target?.ToDisplayString() ?? "?"} has no lowering.");
			return Zero;
		}

		var type = Map(target, syntax);
		if (_arrayData)
		{
			if (type.Element is Kind.Object or Kind.String)
				Report(syntax, "expression", "A static readonly field's array with elements holds ints, longs, doubles, chars or bools.");
			foreach (var element in elements.Where(element => !_model.GetConstantValue(element).HasValue))
				Report(element, "expression", "An element of a static readonly field's array is a constant.");
		}

		// An array creation of no elements, as new int[] { }, is a new array in .NET, where [] is Array.Empty<int>().
		return syntax is CollectionExpressionSyntax ? ArrayWith([.. elements.Select(LowerCopy)], type) : new ArrayLiteral([.. elements.Select(LowerCopy)], type);
	}

	/// <summary>
	/// The array that a collection expression or the elements of a params parameter make. With no elements it is
	/// <c>Array.Empty</c> in .NET, so an array of <see cref="IsSharedWhenEmpty"/> is the one empty array of its element type.
	/// </summary>
	private static Expr ArrayWith(IReadOnlyList<Expr> elements, IrType type) =>
		elements.Count == 0 && IsSharedWhenEmpty(type) ? new Intrinsic(IntrinsicKind.EmptyArray, [], type) : new ArrayLiteral(elements, type);

	/// <summary>Whether the type is an array, which a list is not, of chars, ints, bytes, doubles or longs, whose empty array every target shares.</summary>
	private static bool IsSharedWhenEmpty(IrType type) =>
		type is { Kind: Kind.Array, Element: Kind.Char or Kind.Int or Kind.Byte or Kind.Double or Kind.Long };

	/// <summary>
	/// The type an array or a collection expression makes: an array creation's own type, a collection expression's type
	/// that C# converts it to, or the array type of the cast around a collection expression, which has no type of its own.
	/// </summary>
	private ITypeSymbol? MadeType(ExpressionSyntax syntax)
	{
		var info = _model.GetTypeInfo(syntax);
		if (syntax is ArrayCreationExpressionSyntax or ImplicitArrayCreationExpressionSyntax)
			return info.Type;
		if (info.ConvertedType is not (null or { SpecialType: SpecialType.System_Collections_IEnumerable }))
			return info.ConvertedType;
		if (info.Type is IArrayTypeSymbol own)
			return own;
		var outer = syntax.Parent;
		while (outer is ParenthesizedExpressionSyntax)
			outer = outer.Parent;
		return outer is CastExpressionSyntax cast && _model.GetTypeInfo(cast).Type is IArrayTypeSymbol castType ? castType : info.ConvertedType;
	}

	/// <summary>
	/// A lambda, which every target writes as a function of its own. It captures <c>this</c> and the locals and parameters
	/// of the member around it, as <see cref="CheckCaptures"/> allows.
	/// </summary>
	private Expr LowerLambda(LambdaExpressionSyntax lambda)
	{
		if (_model.GetSymbolInfo(lambda).Symbol is not IMethodSymbol symbol)
		{
			Report(lambda, "lambda", "This lambda does not bind to a delegate.");
			return Zero;
		}

		var type = Map(_model.GetTypeInfo(lambda).ConvertedType, lambda);
		CheckCaptures(lambda, "lambda");
		var (returnsSpan, tupleReturn, before, outer) = (_returnsSpan, _tupleReturn, _before, _outer);
		(_returnsSpan, _tupleReturn, _outer) = (false, null, null);
		var parameters = Parameters(symbol, lambda);

		// C# names no discard, so each discard after the first takes a name of its own, which no target reads.
		if (symbol.Parameters.Count(parameter => parameter.IsDiscard) > 1 && parameters.Count == symbol.Parameters.Length)
		{
			var discards = 0;
			for (var i = 0; i < parameters.Count; i++)
			{
				if (symbol.Parameters[i].IsDiscard && ++discards > 1)
					parameters[i] = parameters[i] with { Identifier = parameters[i].Identifier + discards.ToString(System.Globalization.CultureInfo.InvariantCulture) };
			}
		}

		var returnType = Map(symbol.ReturnType, lambda);
		var body = new List<Stmt>();
		if (lambda.Block is { } block)
		{
			body = LowerBlock(block.Statements, 0);
		}
		else if (lambda.ExpressionBody is ThrowExpressionSyntax thrown)
		{
			LowerThrow(thrown.Expression, thrown, body);
		}
		else
		{
			_before = body;
			Hoist(lambda.ExpressionBody!, body, patterns: false);
			HoistPatterns(lambda.ExpressionBody!, body);
			if (symbol.ReturnsVoid)
				LowerEffect(lambda.ExpressionBody!, body);
			else
				body.Add(new ReturnValue(IsOwned(lambda.ExpressionBody!) ? LowerValue(lambda.ExpressionBody!) : LowerCopy(lambda.ExpressionBody!)));
		}

		(_returnsSpan, _tupleReturn, _before, _outer) = (returnsSpan, tupleReturn, before, outer);
		return new Lambda(parameters, returnType, body, type);
	}

	private Expr LowerBinary(BinaryExpressionSyntax binary)
	{
		if (binary.IsKind(SyntaxKind.CoalesceExpression))
			return LowerCoalesce(binary);
		if (binary.Kind() is SyntaxKind.EqualsExpression or SyntaxKind.NotEqualsExpression)
			RefuseObjectEquality(binary);
		BinaryOp? found = binary.Kind() switch
		{
			SyntaxKind.AddExpression => BinaryOp.Add,
			SyntaxKind.SubtractExpression => BinaryOp.Subtract,
			SyntaxKind.MultiplyExpression => BinaryOp.Multiply,
			SyntaxKind.DivideExpression => BinaryOp.Divide,
			SyntaxKind.ModuloExpression => BinaryOp.Remainder,
			SyntaxKind.LeftShiftExpression => BinaryOp.ShiftLeft,
			SyntaxKind.RightShiftExpression or SyntaxKind.UnsignedRightShiftExpression => BinaryOp.ShiftRight,
			SyntaxKind.BitwiseAndExpression => BinaryOp.BitAnd,
			SyntaxKind.BitwiseOrExpression => BinaryOp.BitOr,
			SyntaxKind.ExclusiveOrExpression => BinaryOp.BitXor,
			SyntaxKind.LogicalAndExpression => BinaryOp.And,
			SyntaxKind.LogicalOrExpression => BinaryOp.Or,
			SyntaxKind.EqualsExpression => BinaryOp.Equal,
			SyntaxKind.NotEqualsExpression => BinaryOp.NotEqual,
			SyntaxKind.LessThanExpression => BinaryOp.Less,
			SyntaxKind.LessThanOrEqualExpression => BinaryOp.LessOrEqual,
			SyntaxKind.GreaterThanExpression => BinaryOp.Greater,
			SyntaxKind.GreaterThanOrEqualExpression => BinaryOp.GreaterOrEqual,
			_ => null,
		};
		if (binary.IsKind(SyntaxKind.AddExpression) && IsText(binary))
			return LowerConcat(binary);
		if (found is not { } op)
		{
			Report(binary, "expression", $"{binary.Kind()} has no lowering.");
			return Zero;
		}

		if (op is BinaryOp.Equal or BinaryOp.NotEqual && LiftedEquality(binary, op == BinaryOp.Equal) is { } liftedEquality)
			return liftedEquality;
		if (IsLiftable(op) && (IsLifted(binary.Left) || IsLifted(binary.Right)))
			return LowerLifted(binary, op);
		if (op == BinaryOp.ShiftRight && binary.IsKind(SyntaxKind.UnsignedRightShiftExpression))
			return LowerUnsignedShift(binary);
		RefuseTypeParameterEquality(binary);
		if (StructOperator(binary) is { } structOperator && (op is not (BinaryOp.Equal or BinaryOp.NotEqual)
			|| (structOperator.MethodKind == MethodKind.BuiltinOperator && !IsNullConstant(binary.Left) && !IsNullConstant(binary.Right))))
			return LowerStructOperator(structOperator, binary, binary.Left, binary.Right);
		if (op is BinaryOp.Equal or BinaryOp.NotEqual && IsTuple(_model.GetTypeInfo(binary.Left).Type) && IsTuple(_model.GetTypeInfo(binary.Right).Type))
			return TupleEquality(binary, op == BinaryOp.Equal);
		if (op is BinaryOp.Equal or BinaryOp.NotEqual && _model.GetSymbolInfo(binary).Symbol is IMethodSymbol { MethodKind: MethodKind.UserDefinedOperator } equality
			&& IsValueType(equality.ContainingType) && !IsNullConstant(binary.Left) && !IsNullConstant(binary.Right))
			return ValueEquality(binary.Left, binary.Right, op == BinaryOp.Equal, binary);
		if (op is BinaryOp.Equal or BinaryOp.NotEqual && _model.GetSymbolInfo(binary).Symbol is IMethodSymbol { MethodKind: MethodKind.BuiltinOperator }
			&& !IsNullConstant(binary.Left) && !IsNullConstant(binary.Right) && (OverridesEquals(_model.GetTypeInfo(binary.Left).Type) || OverridesEquals(_model.GetTypeInfo(binary.Right).Type)))
		{
			// C# compares such objects by reference, and Dart's == would call the class's ==, which calls its Equals.
			Expr same = new Intrinsic(IntrinsicKind.Same, [LowerValue(binary.Left), LowerValue(binary.Right)], IrType.Bool);
			return op == BinaryOp.Equal ? same : new Unary(UnaryOp.Not, same, false, IrType.Bool);
		}

		if (op is BinaryOp.And or BinaryOp.Or && _before is not null && Hoists(binary))
			return ShortCircuit(binary, op);
		var left = LowerValue(binary.Left);
		var right = LowerValue(binary.Right);
		var type = TypeOf(binary);

		// BigInteger's operators of a long or a ulong, as its compares are, take the number as a BigInteger.
		if (op is not (BinaryOp.ShiftLeft or BinaryOp.ShiftRight) && (left.Type.Kind == Kind.BigInteger) != (right.Type.Kind == Kind.BigInteger))
		{
			left = AsBigInteger(left);
			right = AsBigInteger(right);
		}

		if ((left.Type.IsNullableValue && right is not NullLiteral) || (right.Type.IsNullableValue && left is not NullLiteral))
			Report(binary, "nullable", "An operator of a nullable value other than a test against null has no lowering. Read its Value first, or use ?? or GetValueOrDefault.");
		if ((left.Type.Kind == Kind.String || right.Type.Kind == Kind.String) && op is not (BinaryOp.Equal or BinaryOp.NotEqual))
			Report(binary, "expression", "An operator on strings other than ==, != and + has no lowering.");

		// A pattern that matches every value, as var, is true.
		if (op == BinaryOp.And)
			return And(left, right);
		if (_checked && ((type.Kind == Kind.Int && op is BinaryOp.Add or BinaryOp.Subtract or BinaryOp.Multiply) || (type.Kind == Kind.Long && op is BinaryOp.Add or BinaryOp.Subtract)))
			return CheckedArithmetic(op, left, right, binary);
		return new Binary(op, left, right, Wraps(op, type), type);
	}

	private static Expr AsBigInteger(Expr value) => value.Type.Kind switch
	{
		Kind.Int or Kind.Char => new Convert(Conversion.IntToBigInteger, value, IrType.BigInteger),
		Kind.Long => new Convert(Conversion.LongToBigInteger, value, IrType.BigInteger),
		Kind.UInt => new Convert(Conversion.UIntToBigInteger, value, IrType.BigInteger),
		Kind.ULong => new Convert(Conversion.ULongToBigInteger, value, IrType.BigInteger),
		_ => value,
	};

	/// <summary>
	/// <c>a &gt;&gt;&gt; n</c>: of a uint, <c>a &gt;&gt; n</c>, and of an int, the int of the uint of <c>a</c> shifted right,
	/// which fills the left with zeros as C# does. A long and a ulong are refused.
	/// </summary>
	private Expr LowerUnsignedShift(BinaryExpressionSyntax binary)
	{
		var type = TypeOf(binary);
		var left = LowerValue(binary.Left);
		var count = LowerValue(binary.Right);
		switch (type.Kind)
		{
			case Kind.UInt:
				return new Binary(BinaryOp.ShiftRight, left, count, false, type);
			case Kind.Int:
				var shifted = new Binary(BinaryOp.ShiftRight, new Convert(Conversion.IntToUInt, left, IrType.UInt), count, false, IrType.UInt);
				return new Convert(Conversion.UIntToInt, shifted, IrType.Int);
			default:
				Report(binary, "expression", ">>> shifts an int or a uint.");
				return Zero;
		}
	}

	private bool Wraps(BinaryOp op, IrType type) =>
		(type.Kind is Kind.Long or Kind.UInt or Kind.ULong && op == BinaryOp.ShiftLeft)
		|| (_unchecked > 0 && type.Kind is Kind.Int or Kind.Long or Kind.UInt or Kind.ULong && op is BinaryOp.Add or BinaryOp.Subtract or BinaryOp.Multiply or BinaryOp.ShiftLeft);

	private Expr LowerUnary(ExpressionSyntax unary, ExpressionSyntax operand, bool isPrefix)
	{
		if (StructOperator(unary) is { } structOperator)
		{
			if (unary.Kind() is SyntaxKind.PreIncrementExpression or SyntaxKind.PostIncrementExpression or SyntaxKind.PreDecrementExpression or SyntaxKind.PostDecrementExpression)
			{
				Report(unary, "expression", $"++ and -- of a {Display(structOperator.ContainingType)} have no lowering. Write += 1 or -= 1.");
				return Zero;
			}

			return LowerStructOperator(structOperator, unary, operand);
		}

		var type = TypeOf(unary);
		if (type.IsNullableValue && !unary.IsKind(SyntaxKind.SuppressNullableWarningExpression))
			Report(unary, "nullable", "An operator of a nullable value other than a test against null has no lowering. Read its Value first, or use ?? or GetValueOrDefault.");
		switch (unary.Kind())
		{
			case SyntaxKind.UnaryMinusExpression:
				return new Unary(UnaryOp.Negate, LowerValue(operand), _unchecked > 0 && type.Kind is Kind.Int or Kind.Long, type);
			case SyntaxKind.UnaryPlusExpression or SyntaxKind.SuppressNullableWarningExpression:
				return LowerValue(operand);
			case SyntaxKind.LogicalNotExpression:
				return new Unary(UnaryOp.Not, LowerValue(operand), false, type);
			case SyntaxKind.BitwiseNotExpression:
				return new Unary(UnaryOp.BitNot, LowerValue(operand), false, type);
			case SyntaxKind.PreIncrementExpression or SyntaxKind.PostIncrementExpression or SyntaxKind.PreDecrementExpression or SyntaxKind.PostDecrementExpression:
				var increment = unary.Kind() is SyntaxKind.PreIncrementExpression or SyntaxKind.PostIncrementExpression;
				if (Unwrap(operand) is ElementAccessExpressionSyntax stepElement && SourceIndexer(stepElement) is { } steppedIndexer)
					return LowerIndexerWrite(unary, stepElement, steppedIndexer, increment ? BinaryOp.Add : BinaryOp.Subtract, null, null);
				if (Narrowing(operand) is not null)
					return Narrowed(unary, operand, LowerTarget(operand), increment ? BinaryOp.Add : BinaryOp.Subtract, new Literal(1, IrType.Int), isPrefix);
				if (_unchecked > 0)
					Report(unary, "expression", "++ and -- are not wrapped to 32 bits, so they stay outside unchecked.");
				if (type.Kind == Kind.BigInteger)
				{
					Report(unary, "expression", "++ and -- of a BigInteger have no lowering, because Java's BigInteger has no operators. Write x += 1.");
					return Zero;
				}

				if (IsBuilderLength(operand))
					return LowerBuilderLengthWrite(unary, operand, increment ? BinaryOp.Add : BinaryOp.Subtract, () => new Literal(1, IrType.Int), !isPrefix);
				var stepped = LowerTarget(operand);
				if (stepped is Intrinsic { Function: IntrinsicKind.DictionaryGet } entry)
					return LowerEntryStep(unary, operand, entry, increment);
				return new Step(stepped, increment, isPrefix, type, HasPlace(stepped) ? PlaceOf(unary) : null);
		}

		Report(unary, "expression", $"{unary.Kind()} has no lowering.");
		return Zero;
	}

	private Expr LowerTarget(ExpressionSyntax syntax)
	{
		syntax = Unwrap(syntax);
		var target = syntax is ElementAccessExpressionSyntax element ? LowerElement(element) : LowerName(syntax);

		// A property without a setter is written only where C# writes its field, in its type's constructors.
		if (target is Call { IsGetter: true } getter && _model.GetSymbolInfo(syntax).Symbol is IPropertySymbol { SetMethod: null } property && IsSource(property) && IsBacked(property))
			target = new FieldRef(FieldTarget(getter.Target), getter.Owner, BackingName(property), getter.Type);
		if (target is BoundCall)
			Report(syntax, "binding", "A property with a binding is read, and an assignment to it has no lowering.");
		else if (target is TupleItem)
			Report(syntax, "tuple", "An element of a tuple is written in a tuple local. A tuple held anywhere else is assigned whole.");
		else if (target is not (Name or FieldRef or Element or Call { IsGetter: true }) && !IsEntry(target))
			Report(syntax, "expression", "An assignment writes a local, a parameter, a field, a property or an element.");
		return target;
	}

	/// <summary>
	/// Whether an assignment to the target keeps its place in the C#, for a pass that writes it as a call: a property with
	/// a setter, and an element of a list.
	/// </summary>
	private static bool HasPlace(Expr target) => target is Call or Element { Array.Type.Kind: Kind.List };

	/// <summary><paramref name="made"/> is the value when the statement around the assignment has lowered it already.</summary>
	private Expr LowerAssignment(AssignmentExpressionSyntax assignment, Expr? made = null)
	{
		if (RefuseJsonWriterOptionsAssignment(assignment))
			return Zero;
		if (LowerCapacityWrite(assignment) is { } capacity)
			return capacity;
		if (IsSpan(_model.GetTypeInfo(assignment.Left).Type))
		{
			Report(assignment, "span", "A span is assigned in a statement of its own.");
			return Zero;
		}

		if (Unwrap(assignment.Left) is ElementAccessExpressionSyntax element && SourceIndexer(element) is { } indexer)
		{
			if (assignment.IsKind(SyntaxKind.SimpleAssignmentExpression))
				return LowerIndexerWrite(assignment, element, indexer, null, assignment.Right, made);
			if (CompoundOperator(assignment.Kind()) is { } compound)
				return LowerIndexerWrite(assignment, element, indexer, compound, assignment.Right, made);
			Report(assignment, "expression", $"{assignment.Kind()} of an indexer has no lowering.");
			return Zero;
		}

		if (IsBuilderLength(assignment.Left) && (assignment.IsKind(SyntaxKind.SimpleAssignmentExpression) || CompoundOperator(assignment.Kind()) is not null))
			return LowerBuilderLengthWrite(assignment, assignment.Left, CompoundOperator(assignment.Kind()), () => made ?? LowerValue(assignment.Right), givesOld: false);
		var target = LowerTarget(assignment.Left);
		if (target is Intrinsic { Function: IntrinsicKind.DictionaryGet } entry)
			return LowerEntryAssignment(assignment, entry, made);
		if (assignment.IsKind(SyntaxKind.AddAssignmentExpression) && target.Type.Kind == Kind.String)
		{
			if (!IsPure(assignment.Left))
				Report(assignment.Left, "expression", "The target of this assignment is written twice in the output, so it has no side effect.");
			return new Assign(target, new Concat([target, Part(assignment.Right)]), target.Type, HasPlace(target) ? PlaceOf(assignment) : null);
		}

		var place = HasPlace(target) ? PlaceOf(assignment) : null;
		if (assignment.IsKind(SyntaxKind.SimpleAssignmentExpression))
		{
			RefuseRefAssignment(assignment);
			return new Assign(target, made ?? LowerCopy(assignment.Right), target.Type, place);
		}

		// x ??= y is x = x ?? y, which writes x again when it is not null, so x is a place without a setter that runs code.
		if (assignment.IsKind(SyntaxKind.CoalesceAssignmentExpression))
		{
			if (!IsPure(assignment.Left) || (_model.GetSymbolInfo(assignment.Left).Symbol is IPropertySymbol { IsIndexer: false } property && IsSource(property) && !IsAuto(property)))
				Report(assignment.Left, "expression", "The target of ??= is read and written in the output, so it has no side effect and is a local, a parameter, a field, an auto-property or an element.");
			var type = TypeOf(assignment);
			return new Assign(target, new Coalesce(target, made ?? LowerCopy(assignment.Right), type, PlaceOf(assignment)), type, place);
		}

		if (StructOperator(assignment) is { } structOperator)
			return LowerStructCompound(assignment, structOperator, target, place);
		var value = made ?? LowerValue(assignment.Right);

		if (CompoundOperator(assignment.Kind()) is not { } op)
		{
			Report(assignment, "expression", $"{assignment.Kind()} has no lowering.");
			return Zero;
		}

		if (Narrowing(assignment.Left) is not null)
			return Narrowed(assignment, assignment.Left, target, op, value, isPrefix: true);
		if (target.Type.IsNullableValue)
			Report(assignment, "nullable", "An operator of a nullable value other than a test against null has no lowering. Read its Value first, or use ?? or GetValueOrDefault.");

		// A target writes these differently from the operator alone, so the assignment is written out in full.
		// A target without the operators of bools writes a compound assignment of one in full, and refuses it at its place.
		if (target.Type.Kind == Kind.Bool)
			place = PlaceOf(assignment);
		var wraps = Wraps(op, target.Type);
		// Java's BigInteger has no operators, so a compound assignment of one is written in full.
		var plain = target.Type.Kind == Kind.BigInteger ? false
			: target.Type.Kind is Kind.Long or Kind.UInt or Kind.ULong
			? op is BinaryOp.Add or BinaryOp.Subtract or BinaryOp.Multiply
			: op != BinaryOp.Remainder && !(op == BinaryOp.Divide && target.Type.Kind == Kind.Int);
		if (!wraps && plain)
			return new CompoundAssign(op, target, value, target.Type, place);
		if (!IsPure(assignment.Left))
			Report(assignment.Left, "expression", "The target of this assignment is written twice in the output, so it has no side effect.");
		return new Assign(target, new Binary(op, target, value, wraps, target.Type), target.Type, place);
	}
}
