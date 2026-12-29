using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace InauguralSwim;

/// <summary>
/// The front end's part for patterns, of <c>is</c>, of a switch statement's case and of a switch expression's arm: a
/// constant, a relational pattern, <c>and</c>, <c>or</c> and <c>not</c>, a type with or without a local, <c>var</c> of a
/// local or of a tuple, a property pattern of one level, and a list pattern. Each is a test of the value, which the test
/// may write more than once.
/// docs/subset/patterns.md gives the lowering of each.
/// </summary>
internal sealed partial class Lowerer
{
	// The locals of patterns that are the value they test: a value's of its own type, which the output reads in their place.
	private readonly Dictionary<ILocalSymbol, Expr> _aliases = new(SymbolEqualityComparer.Default);

	/// <summary>
	/// <c>x is pattern</c>. A pattern other than a type writes the value more than once, and a pattern's local of a value
	/// is the value, so a value with a side effect, and a value that a local of the pattern is and that is not a local or a
	/// parameter that does not change, is held in a local declared before the statement, which the test's first read
	/// assigns. A pattern that reads no part of the value, as <c>Next() is var n</c>, assigns before running its test.
	/// </summary>
	private Expr LowerPattern(IsPatternExpressionSyntax test)
	{
		var input = _model.GetTypeInfo(test.Expression).Type;
		if (SpanInput(test.Expression, input) is { } span)
			return SpanPatternTest(span, test.Pattern);
		if (IsSpan(input) && test.Pattern is ListPatternSyntax { Designation: null } list)
		{
			var items = SpanOf(test.Expression);
			return ListElementsTest(items.Count, SpanElementAt(items), ((INamedTypeSymbol)input!).TypeArguments[0], list, MemberPattern);
		}

		return LowerPatternValue(test.Expression, test.Pattern, AliasesValue(test.Pattern), HoldsCaptured(test.Pattern),
			(value, source) => PatternTest(value, input, test.Pattern, source));
	}

	private Expr LowerPatternValue(ExpressionSyntax operand, SyntaxNode at, bool bindsValue, bool captured, Func<Expr, ExpressionSyntax?, Expr> test)
	{
		var input = _model.GetTypeInfo(operand).Type;
		var value = LowerValue(operand);
		if (StablePatternValue(operand) && (!bindsValue || IsSteady(operand)))
			return test(value, operand);
		var held = new Name(Fresh("p"), value.Type) { Held = captured };
		var tested = test(held, null);
		var reads = new FirstRead(held.Identifier, held);
		reads.Expression(tested);
		if (reads.Count == 1 && !bindsValue)
			return new FirstRead(held.Identifier, value).Expression(tested);
		if (_before is null)
		{
			Report(operand, "expression", "The output holds the value a pattern tests in a local, which a field's initializer has no statement to declare.");
			return tested;
		}

		DeclareHeld(held, input, at);
		return FirstReadOfTest(tested, new Assign(held, value, value.Type));
	}

	/// <summary>
	/// The value a switch expression tests, which each arm reads. A value with a side effect, and a value that a local of
	/// an arm's pattern is and that is not a local or a parameter that does not change, is held in a local. The local is
	/// declared from the value before the statement, or, where the statement cannot read it before, declared before the
	/// statement and assigned by the first arm's test, which <see cref="FirstArm"/> writes from <paramref name="first"/>.
	/// <paramref name="source"/> is the expression a pattern's local of a value reads, or null when it reads the local.
	/// </summary>
	private Expr SwitchValue(SwitchExpressionSyntax switching, out ExpressionSyntax? source, out Assign? first)
	{
		var governing = switching.GoverningExpression;
		var value = LowerValue(governing);
		(source, first) = (governing, null);
		if (StablePatternValue(governing) && (IsSteady(governing) || !switching.Arms.Any(arm => AliasesValue(arm.Pattern))))
			return value;
		if (_before is null)
		{
			Report(governing, "switch", "The output holds the value a switch expression tests in a local, which a field's initializer has no statement to declare.");
			return value;
		}

		source = null;
		var held = new Name(Fresh("s"), value.Type) { Held = switching.Arms.Any(arm => HoldsCaptured(arm.Pattern)) };
		if (switching.Arms.Count == 1 && Hoists(switching))
		{
			_before.Add(new Declare(held.Identifier, held.Type, value) { Held = held.Held ? PlaceOf(governing) : null });
			return held;
		}

		DeclareHeld(held, _model.GetTypeInfo(governing).Type, governing);
		first = new Assign(held, value, value.Type);
		return held;
	}

	/// <summary>The first arm's test, which assigns the local that holds the value from <paramref name="first"/> at its first read.</summary>
	private Expr FirstArm(SwitchExpressionSyntax switching, Expr test, Assign? first)
	{
		if (first is null)
			return test;
		if (switching.Arms.Count == 1)
			Report(switching, "switch", "The output holds the value a switch expression tests before taking its only arm, and here that would change what runs first.");
		return FirstReadOfTest(test, first);
	}

	private static Expr FirstReadOfTest(Expr test, Assign assignment)
	{
		var reads = new FirstRead(((Name)assignment.Target).Identifier, assignment);
		var assigned = reads.Expression(test);
		if (reads.Count > 0)
			return assigned;

		// Force the assignment at the pattern's position, even for a pattern such as var that needs no test.
		// The identity comparison has no user-defined behavior and its result is ignored, including for NaN.
		var comparison = new Intrinsic(IntrinsicKind.Same, [assignment, assignment.Target], IrType.Bool);
		return And(Or(comparison, True), test);
	}

	/// <summary>Whether a local or a parameter does not change, so a pattern's local of a value may be it.</summary>
	private bool IsSteady(ExpressionSyntax value) =>
		Unwrap(value) is IdentifierNameSyntax name && _model.GetSymbolInfo(name).Symbol is (ILocalSymbol or IParameterSymbol) and var symbol && !Changes(symbol);

	/// <summary>Whether re-reading a tested value can neither repeat work nor read a different value.</summary>
	private bool StablePatternValue(ExpressionSyntax value) =>
		Unwrap(value) is ThisExpressionSyntax || _model.GetConstantValue(value).HasValue || IsSteady(value);

	/// <summary>
	/// The locals a pattern declares of the value it tests, not of a member's or of an element's, which the output reads
	/// as the value: a value's, and a <c>var</c> local's, as of <c>var text</c> and <c>var (a, b)</c>.
	/// </summary>
	private IEnumerable<ILocalSymbol> ValueLocals(PatternSyntax pattern) =>
		pattern.DescendantNodesAndSelf(node => node == pattern || (node is not SubpatternSyntax && node.Parent is not ListPatternSyntax))
			.OfType<SingleVariableDesignationSyntax>()
			.Where(single => single.Parent is VarPatternSyntax or ParenthesizedVariableDesignationSyntax || _model.GetDeclaredSymbol(single) is ILocalSymbol { Type.IsReferenceType: false })
			.Select(single => _model.GetDeclaredSymbol(single))
			.OfType<ILocalSymbol>()
			.Where(IsRead);

	private bool AliasesValue(PatternSyntax pattern) => ValueLocals(pattern).Any();

	/// <summary>Whether a lambda or a local function captures a local the pattern declares, so the local that holds its value is held too.</summary>
	private bool HoldsCaptured(PatternSyntax pattern) =>
		pattern.DescendantNodesAndSelf().OfType<SingleVariableDesignationSyntax>().Select(single => _model.GetDeclaredSymbol(single)).OfType<ILocalSymbol>().Any(IsHeld);

	/// <summary>
	/// Declares the local that holds a tested value before the statement. Inside a branch that the statement reads into
	/// locals before it, the local is declared before the statement too, where its reads after the branch see it, and it
	/// starts as its type's default, because the targets cannot tell that the branch assigns it before those reads.
	/// </summary>
	private void DeclareHeld(Name held, ITypeSymbol? input, SyntaxNode at)
	{
		var outer = _outer ?? _before!;
		var initial = outer != _before && !held.Held ? InitialOf(input, held.Type, at) : null;
		outer.Add(new Declare(held.Identifier, held.Type, initial) { Held = held.Held ? PlaceOf(at) : null });
	}

	private Expr? InitialOf(ITypeSymbol? type, IrType irType, SyntaxNode at)
	{
		if (irType.Nullable)
			return new NullLiteral(irType);
		return Primitive(type) switch
		{
			Kind.Int when irType.Kind == Kind.Int => Zero,
			Kind.Long => new Literal(0L, IrType.Long),
			Kind.Double => new Literal(0.0, IrType.Double),
			Kind.Char => new Literal('\0', IrType.Char),
			Kind.Bool => new Literal(false, IrType.Bool),
			_ => type is null ? null : ZeroOf(type, at),
		};
	}

	/// <summary>
	/// The span of the value that a pattern, a switch statement or a switch expression tests, when it is a span of chars,
	/// or null for another value. Its parts have no side effect, as <see cref="KindedSpanOf"/> gives them, so each test may write
	/// them again.
	/// </summary>
	private Triple? SpanInput(ExpressionSyntax value, ITypeSymbol? input) => input is not null && IsCharSpan(input) ? KindedSpanOf(value) : null;

	/// <summary>The test of a switch's arm or section: of the span when the switch tests a span of chars, and of the value otherwise.</summary>
	private Expr ArmTest(Expr value, Triple? span, ITypeSymbol? input, PatternSyntax pattern, ExpressionSyntax? source) =>
		span is { } chars ? SpanPatternTest(chars, pattern) : PatternTest(value, input, pattern, source);

	/// <summary>
	/// The test that a span of chars matches a pattern: a constant string, which the span matches when it holds the same
	/// chars, as .NET's pattern tests it, <c>_</c>, <c>and</c>, <c>or</c>, <c>not</c>, parentheses, and a property pattern
	/// of <c>Length</c> or <c>IsEmpty</c>. The constant calls <c>IsText</c> of the feature char_span, which compares the
	/// span with the string without a copy.
	/// </summary>
	private Expr SpanPatternTest(Triple span, PatternSyntax pattern)
	{
		switch (pattern)
		{
			case ParenthesizedPatternSyntax inner:
				return SpanPatternTest(span, inner.Pattern);
			case DiscardPatternSyntax:
				return True;
			case ConstantPatternSyntax { Expression: var constant }:
				return SpanConstantTest(span, constant);
			case BinaryPatternSyntax both when both.IsKind(SyntaxKind.AndPattern):
				return And(SpanPatternTest(span, both.Left), SpanPatternTest(span, both.Right));
			case BinaryPatternSyntax either:
				return Or(SpanPatternTest(span, either.Left), SpanPatternTest(span, either.Right));
			case UnaryPatternSyntax not:
				return Negate(SpanPatternTest(span, not.Pattern));
			case ListPatternSyntax { Designation: null } list when list.Patterns.OfType<SlicePatternSyntax>().Count() <= 1 && list.Patterns.OfType<SlicePatternSyntax>().All(slice => slice.Pattern is null):
				return SpanListTest(span, list);
			case RecursivePatternSyntax { Type: null, Designation: null, PositionalPatternClause: null, PropertyPatternClause.Subpatterns: var subpatterns }
				when subpatterns.All(subpattern => subpattern.NameColon?.Name.Identifier.Text is "Length" or "IsEmpty"):
				Expr test = True;
				foreach (var subpattern in subpatterns)
				{
					var isLength = subpattern.NameColon!.Name.Identifier.Text == "Length";
					var read = isLength ? span.Count : new Binary(BinaryOp.Equal, span.Count, Zero, false, IrType.Bool);
					var type = Compilation.GetSpecialType(isLength ? SpecialType.System_Int32 : SpecialType.System_Boolean);
					test = And(test, PatternTest(read, type, subpattern.Pattern, null));
				}

				return test;
		}

		Report(pattern, "span", "A span of chars is tested by a constant string, by and, or, not and parentheses of them, by a list pattern of chars with at most one .., or by a property pattern of Length or IsEmpty.");
		return False;
	}

	/// <summary>
	/// A list pattern of a span of chars, as <c>['(', '-', ..]</c>: its length is the number of the patterns of chars, or
	/// at least that with <c>..</c>, and each char before the <c>..</c> is tested at its index from the start and each
	/// after it at its index from the end.
	/// </summary>
	private Expr SpanListTest(Triple span, ListPatternSyntax list) =>
		ListElementsTest(span.Count, SpanElementAt(span), Compilation.GetSpecialType(SpecialType.System_Char), list, (read, element, pattern) => PatternTest(read, element, pattern, null));

	private static Func<Expr, Expr> SpanElementAt(Triple span) => index =>
		CharOfSpan(span, index) ?? new Element(span.Array, Add(span.Offset, index), span.Array.Type.ElementType());

	/// <summary>Whether a span of chars holds the chars of a constant string, by <c>IsText</c> of the feature char_span.</summary>
	private Expr SpanConstantTest(Triple span, ExpressionSyntax constant)
	{
		if (_model.GetConstantValue(constant) is not { HasValue: true, Value: string })
		{
			Report(constant, "span", "A constant that tests a span of chars is a string.");
			return False;
		}

		var charSpan = Compilation.GetTypeByMetadataName("System.ReadOnlySpan`1")!.Construct(Compilation.GetSpecialType(SpecialType.System_Char));
		var text = Compilation.GetSpecialType(SpecialType.System_String);
		return Dispatched(
			[span], [span.Array, span.Offset, span.Count, LowerValue(constant)],
			(given, kinded) => WithTextBody(
				FeatureMethod(CharSpanFeature, "A constant pattern of a span of chars", "IsText", Compilation.GetSpecialType(SpecialType.System_Boolean), [charSpan, text], given, constant), kinded));
	}

	/// <summary>
	/// Puts an expression in the place of the first read of a held value's local, which the test evaluates first because
	/// <c>&amp;&amp;</c> and <c>||</c> evaluate their left first, and counts the reads.
	/// </summary>
	private sealed class FirstRead(string identifier, Expr first) : Rewriter
	{
		public int Count { get; private set; }

		public override Expr Rewrite(Name node)
		{
			if (node.Identifier != identifier)
				return node;
			return ++Count == 1 ? first : node;
		}

		public override Expr Rewrite(TypeAs node)
		{
			if (node.Operand is not Name held || held.Identifier != identifier || Count != 0)
				return base.Rewrite(node);

			// TypeAs writes its operand twice. Assign on the type check and cast the saved value.
			var operand = Rewrite(held);
			Count++;
			return new Conditional(new TypeTest(operand, node.Tested, node.Place), new Cast(held, node.Type), new NullLiteral(node.Type), node.Type);
		}
	}

	/// <summary>
	/// The test that a value matches a pattern. <paramref name="source"/> is the expression the value is of, or null when
	/// it is a local the output holds the value in, which a pattern's local of a value may stand for.
	/// </summary>
	private Expr PatternTest(Expr value, ITypeSymbol? input, PatternSyntax pattern, ExpressionSyntax? source)
	{
		switch (pattern)
		{
			case ParenthesizedPatternSyntax inner:
				return PatternTest(value, input, inner.Pattern, source);
			case DiscardPatternSyntax:
				return True;
			case ConstantPatternSyntax { Expression: var constant } when constant.IsKind(SyntaxKind.NullLiteralExpression):
				return new Binary(BinaryOp.Equal, value, new NullLiteral(new IrType(Kind.Object, Nullable: true)), false, IrType.Bool);
			case ConstantPatternSyntax { Expression: TypeSyntax type } when _model.GetSymbolInfo(type).Symbol is ITypeSymbol:
				return TypeOnly(value, input, type, pattern);
			case ConstantPatternSyntax constant:
				return ConstantTest(value, input, constant.Expression);
			case RelationalPatternSyntax relational:
				var op = relational.OperatorToken.Kind() switch
				{
					SyntaxKind.LessThanToken => BinaryOp.Less,
					SyntaxKind.LessThanEqualsToken => BinaryOp.LessOrEqual,
					SyntaxKind.GreaterThanToken => BinaryOp.Greater,
					_ => BinaryOp.GreaterOrEqual,
				};
				return OfValue(value, input, present => DecimalPatternTest(op, present, relational.Expression) ?? new Binary(op, present, LowerValue(relational.Expression), false, IrType.Bool));
			case BinaryPatternSyntax both when both.IsKind(SyntaxKind.AndPattern):
				return And(PatternTest(value, input, both.Left, source), PatternTest(value, NarrowedBy(both.Left) ?? input, both.Right, source));
			case BinaryPatternSyntax either:
				var left = PatternTest(value, input, either.Left, source);
				var right = PatternTest(value, input, either.Right, source);
				return left is Literal { Value: true } ? left : Or(left, right);
			case UnaryPatternSyntax not:
				return Negate(PatternTest(value, input, not.Pattern, source));
			case TypePatternSyntax typed:
				return TypeOnly(value, input, typed.Type, typed);
			case DeclarationPatternSyntax declared:
				return Declared(value, input, declared, declared.Designation, declared.Type, source).Test;
			case VarPatternSyntax { Designation: DiscardDesignationSyntax }:
				return True;
			case VarPatternSyntax { Designation: SingleVariableDesignationSyntax single } named:
				if (_model.GetDeclaredSymbol(single) is ILocalSymbol { Type.IsReferenceType: true } local)
				{
					if (IsRead(local))
						AliasValue(local, value, named, source);
					return True;
				}

				Declared(value, input, named, single, null, source);
				return True;
			case VarPatternSyntax { Designation: ParenthesizedVariableDesignationSyntax parts } named:
				return Deconstructed(value, input, named, parts, source);
			case RecursivePatternSyntax recursive:
				return Recursive(value, input, recursive, source);
			case ListPatternSyntax list:
				return ListPatternTest(value, input, list, source);
		}

		Report(pattern, "expression", $"{pattern.Kind()} has no lowering. A pattern is a constant, a relational pattern, and, or, not, a type with or without a name, var, a property pattern of one level, or a list pattern.");
		return False;
	}

	/// <summary>
	/// A pattern's local that is the value it tests, as <c>var text</c> of a string, which the output reads in its place:
	/// the local that holds the value, or the value itself when it is a local or a parameter that does not change.
	/// </summary>
	private void AliasValue(ILocalSymbol local, Expr value, SyntaxNode pattern, ExpressionSyntax? source)
	{
		RefuseAliasOf(local, pattern, source);
		_aliases[local] = value;
	}

	/// <summary>
	/// <c>var (a, b)</c> of a tuple, which matches every tuple, or of a nullable tuple, which matches one that is not
	/// null. Each local is the element of the value, which is a local the output holds or a local or a parameter that does
	/// not change, and which the local does not change either.
	/// </summary>
	private Expr Deconstructed(Expr value, ITypeSymbol? input, VarPatternSyntax pattern, ParenthesizedVariableDesignationSyntax parts, ExpressionSyntax? source)
	{
		var nullable = IsNullable(input);
		var tuple = (nullable ? ((INamedTypeSymbol)input!).TypeArguments[0] : input) as INamedTypeSymbol;
		if (tuple is not { IsTupleType: true } || tuple.TupleElements.Length != parts.Variables.Count)
		{
			Report(pattern, "expression", "A var pattern of parts deconstructs a tuple or a nullable tuple of as many elements.");
			return False;
		}

		var present = nullable && value.Type.Nullable ? new NonNull(value, value.Type with { Nullable = false }) : value;
		for (var i = 0; i < parts.Variables.Count; i++)
		{
			switch (parts.Variables[i])
			{
				case DiscardDesignationSyntax:
					break;
				case SingleVariableDesignationSyntax single when _model.GetDeclaredSymbol(single) is ILocalSymbol local:
					if (!IsRead(local))
						break;
					RefuseAliasOf(local, pattern, source);
					var type = Map(tuple.TupleElements[i].Type, single);
					_aliases[local] = present is TupleNew made ? made.Elements[i] : new TupleItem(present, i, type);
					break;
				default:
					Report(parts.Variables[i], "expression", "A var pattern of parts declares a local or a discard for each element, without parts of its own.");
					break;
			}
		}

		return nullable ? new Binary(BinaryOp.NotEqual, value, new NullLiteral(value.Type with { Nullable = true }), false, IrType.Bool) : True;
	}

	/// <summary>
	/// A list pattern of an array, a list or a string, as <c>[var first, .., { Length: > 0 }]</c>: the value is not null,
	/// its length is the number of the patterns, or at least that with <c>..</c>, and each element is tested at its index
	/// from the start before the <c>..</c> and from the end after it. An element is read once, as
	/// <see cref="MemberPattern"/> reads a member.
	/// </summary>
	private Expr ListPatternTest(Expr value, ITypeSymbol? input, ListPatternSyntax list, ExpressionSyntax? source)
	{
		var isText = input?.SpecialType == SpecialType.System_String;
		var element = input switch
		{
			IArrayTypeSymbol { Rank: 1 } array => array.ElementType,
			_ when isText => Compilation.GetSpecialType(SpecialType.System_Char),
			INamedTypeSymbol { Name: "List" or "IList" or "IReadOnlyList" or "ImmutableArray" or "ReadOnlyCollection" } named when IsList(named) => named.TypeArguments[0],
			_ => null,
		};
		if (element is null)
		{
			Report(list, "expression", "A list pattern tests an array, a list, a string or a span. Test the Count and the elements of another value.");
			return False;
		}

		var (test, receiver) = Declared(value, input, list, list.Designation, null, source);
		if (test is Literal { Value: true } && input is { IsReferenceType: true })
			test = new Binary(BinaryOp.NotEqual, value, new NullLiteral(value.Type with { Nullable = true }), false, IrType.Bool);
		var elementType = isText ? IrType.Char : receiver.Type.ElementType();
		return And(test, ListElementsTest(
			new Length(receiver), index => isText ? new CharAt(receiver, index) : new Element(receiver, index, elementType), element, list, MemberPattern));
	}

	/// <summary>
	/// The test of the count and of each element of a list pattern, of a sequence of <paramref name="count"/> elements that
	/// <paramref name="elementAt"/> reads. A slice <c>..</c> matches any run, and a pattern of a slice is refused.
	/// </summary>
	private Expr ListElementsTest(Expr count, Func<Expr, Expr> elementAt, ITypeSymbol element, ListPatternSyntax list, Func<Expr, ITypeSymbol?, PatternSyntax, Expr> elementTest)
	{
		var patterns = list.Patterns;
		var slice = patterns.IndexOf(pattern => pattern is SlicePatternSyntax);
		if (slice >= 0 && patterns[slice] is SlicePatternSyntax { Pattern: not (null or DiscardPatternSyntax or VarPatternSyntax { Designation: DiscardDesignationSyntax }) } sliced)
			Report(sliced.Pattern!, "expression", "A slice of a list pattern has no pattern. Test the run after the list pattern, as a range of it such as items[1..].");
		var fixedCount = new Literal(patterns.Count - (slice >= 0 ? 1 : 0), IrType.Int);
		Expr test = new Binary(slice >= 0 ? BinaryOp.GreaterOrEqual : BinaryOp.Equal, count, fixedCount, false, IrType.Bool);
		for (var i = 0; i < patterns.Count; i++)
		{
			if (i == slice)
				continue;
			var index = slice < 0 || i < slice ? new Literal(i, IrType.Int) : Subtract(count, new Literal(patterns.Count - i, IrType.Int));
			test = And(test, elementTest(elementAt(index), element, patterns[i]));
		}

		return test;
	}

	/// <summary>A pattern of NaN, which matches NaN as <c>double.IsNaN</c> does, where the output's <c>==</c> does not.</summary>
	private Expr IsNaN(Expr value, ExpressionSyntax at)
	{
		var method = Compilation.GetSpecialType(SpecialType.System_Double).GetMembers(nameof(double.IsNaN)).OfType<IMethodSymbol>().Single(method => method.Parameters.Length == 1);
		return LowerBound(at, method, null, [value], bindings.Of(method)!, IrType.Bool);
	}

	/// <summary>
	/// <c>x is E.Member</c>, which C# parses as a test of a type and reads as a constant pattern when the name is a constant.
	/// </summary>
	private Expr LowerConstantIs(ExpressionSyntax value, TypeSyntax constant) =>
		LowerPatternValue(value, constant, false, false, (tested, _) => ConstantTest(tested, _model.GetTypeInfo(value).Type, constant));

	private Expr ConstantTest(Expr value, ITypeSymbol? input, ExpressionSyntax constant) =>
		OfValue(value, input, present => _model.GetConstantValue(constant) is { HasValue: true, Value: double number } && double.IsNaN(number)
			? IsNaN(present, constant)
			: DecimalPatternTest(BinaryOp.Equal, present, constant) ?? Equal(present, LowerValue(constant)));

	private static Literal True => new(true, IrType.Bool);

	private static Literal False => new(false, IrType.Bool);

	private static Expr And(Expr left, Expr right) =>
		left is Literal { Value: true } ? right : right is Literal { Value: true } ? left : new Binary(BinaryOp.And, left, right, false, IrType.Bool);

	/// <summary>The negation of a test, which turns a comparison with null around.</summary>
	private static Expr Negate(Expr test) => test switch
	{
		Binary { Op: BinaryOp.Equal } equal when equal.Right is NullLiteral => equal with { Op = BinaryOp.NotEqual },
		Binary { Op: BinaryOp.NotEqual } unequal when unequal.Right is NullLiteral => unequal with { Op = BinaryOp.Equal },
		Unary { Op: UnaryOp.Not } not => not.Operand,
		Literal { Value: bool value } => new Literal(!value, IrType.Bool),
		_ => new Unary(UnaryOp.Not, test, false, IrType.Bool),
	};

	/// <summary>A test of a value that is not null: one of a nullable value tests it against null first, and reads its value.</summary>
	private static Expr OfValue(Expr value, ITypeSymbol? input, Func<Expr, Expr> test) =>
		!value.Type.IsNullableValue ? test(value)
		: IsNullable(input) ? And(new Binary(BinaryOp.NotEqual, value, new NullLiteral(value.Type), false, IrType.Bool), test(new NonNull(value, value.Type with { Nullable = false })))
		// A pattern before it, as { } of an and, tested the value against null.
		: test(new NonNull(value, value.Type with { Nullable = false }));

	/// <summary>The type a pattern narrows its value to, which the right of <c>and</c> takes.</summary>
	private ITypeSymbol? NarrowedBy(PatternSyntax pattern) => (_model.GetOperation(pattern) as IPatternOperation)?.NarrowedType;

	/// <summary>
	/// Whether a pattern of the type is of a type the value has already, which is a test against null for a reference. A
	/// list interface of the element type of a list's is one, as <c>ICollection&lt;T&gt;</c> of an
	/// <c>IReadOnlyCollection&lt;T&gt;</c>, because every list of the subset implements it.
	/// </summary>
	private bool IsSameType(ITypeSymbol? input, ITypeSymbol? tested) =>
		input is not null && tested is not null
		&& (Compilation.ClassifyConversion(input, tested) is { IsIdentity: true } or { IsImplicit: true, IsReference: true } or { IsNullable: true, IsImplicit: false }
			|| (IsList(input) && IsListInterface(tested) && IsOneType(((INamedTypeSymbol)input).TypeArguments[0], ((INamedTypeSymbol)tested).TypeArguments[0])));

	/// <summary><c>T</c> as a pattern: a test of its type, or of null when the value is a <c>T</c> already.</summary>
	private Expr TypeOnly(Expr value, ITypeSymbol? input, TypeSyntax type, SyntaxNode at)
	{
		var tested = _model.GetTypeInfo(type).Type;
		if (IsSameType(input, tested))
			return input!.IsValueType && !IsNullable(input) ? True : new Binary(BinaryOp.NotEqual, value, new NullLiteral(value.Type with { Nullable = true }), false, IrType.Bool);
		if (IsObject(input))
			return ObjectTest(value, tested, at) ?? False;
		return TestedType(input, tested, at) is { } reference ? new TypeTest(value, reference, PlaceOf(at)) : False;
	}

	/// <summary>The class or interface of the sources that a test names, when the value's type is one too or object, or null after a refusal.</summary>
	private TypeReference? TestedType(ITypeSymbol? input, ITypeSymbol? tested, SyntaxNode at)
	{
		if (IsHierarchyType(tested) && (IsHierarchyType(input) || IsObject(input) || IsViewTest(input, tested)))
			return Owner((INamedTypeSymbol)tested!, at);
		Report(at, "expression", TypeTestRefusal(input, tested));
		return null;
	}

	/// <summary>
	/// A pattern that declares a local: its test, and what a property pattern reads its members of. An object's local is
	/// declared before the statement, as the local of <c>out var</c> is, and the test assigns it. A value's local is the
	/// value, which is a local the output holds or a local or a parameter that does not change, and which the local does
	/// not change either.
	/// </summary>
	private (Expr Test, Expr Receiver) Declared(Expr value, ITypeSymbol? input, SyntaxNode pattern, VariableDesignationSyntax? designation, TypeSyntax? type, ExpressionSyntax? source)
	{
		var tested = type is null ? input : _model.GetTypeInfo(type).Type;
		var isSame = type is null || IsSameType(input, tested);
		var local = designation is SingleVariableDesignationSyntax single ? _model.GetDeclaredSymbol(single) as ILocalSymbol : null;
		if (designation is not null and not (SingleVariableDesignationSyntax or DiscardDesignationSyntax))
			Report(designation, "expression", "A pattern declares one local.");
		var nonNull = value.Type.Nullable ? new NonNull(value, value.Type with { Nullable = false }) : value;
		if (!isSame && IsObject(input) && ObjectTestOf(tested) is { } kind)
			return ObjectDeclared(value, kind, tested!, pattern, local, source);
		if (!isSame && IsObject(input) && !IsHierarchyType(tested))
		{
			Report(pattern, "expression", TypeTestRefusal(input, tested));
			return (False, value);
		}

		if (local is null || !IsRead(local))
		{
			if (isSame)
				return (type is null ? True : TypeOnly(value, input, type, pattern), nonNull);
			return TestedType(input, tested, pattern) is { } reference
				? (new TypeTest(value, reference, PlaceOf(pattern)), new Cast(value, new IrType(Kind.Object, Reference: reference)))
				: (False, value);
		}

		if (!local.Type.IsReferenceType)
		{
			if (!isSame)
				Report(pattern, "expression", "A pattern's local of a value is of the type of the value it tests.");
			else
				RefuseAliasOf(local, pattern, source);
			_aliases[local] = value.Type.Nullable && !IsNullable(local.Type) ? nonNull : value;
			return (type is null ? True : TypeOnly(value, input, type, pattern), _aliases[local]);
		}

		if (!_hoisted.Contains(local))
		{
			Report(pattern, "expression", "A pattern declares its local in a statement of a method's body, which the output declares it before.");
			return (False, value);
		}

		var localType = LocalType(local, designation!);
		var held = new Name(LocalName(local), localType) { Held = IsHeld(local) };
		Expr assigned;
		if (isSame)
		{
			assigned = value;
		}
		else
		{
			if (TestedType(input, tested, pattern) is not { } reference)
				return (False, value);
			if (source is not null && !IsPure(source))
				Report(source, "expression", "The object of as is written twice in the output, so it has no side effect.");
			assigned = new TypeAs(value, reference, new IrType(Kind.Object, Reference: reference, Nullable: true), PlaceOf(pattern));
		}

		var test = new Binary(BinaryOp.NotEqual, new Assign(held, assigned, localType), new NullLiteral(localType), false, IrType.Bool);
		return (test, new NonNull(held, localType with { Nullable = false }));
	}

	/// <summary>
	/// Refuses a pattern's local that the output reads as the value the pattern tests, when the local changes, or when the
	/// value is not a local or a parameter that does not change.
	/// </summary>
	private void RefuseAliasOf(ILocalSymbol local, SyntaxNode pattern, ExpressionSyntax? source)
	{
		if (Changes(local))
			Report(pattern, "expression", $"{local.Name} is the value the pattern tests in the output, so it does not change.");
		else if (source is not null && !(Unwrap(source) is IdentifierNameSyntax name && _model.GetSymbolInfo(name).Symbol is ILocalSymbol or IParameterSymbol && !Changes(_model.GetSymbolInfo(name).Symbol!)))
			Report(pattern, "expression", $"{local.Name} is the value the pattern tests in the output, which is a local or a parameter that does not change.");
	}

	/// <summary>
	/// A pattern of a string, a bool or a double on an object, with or without a local: the test of the object, and the
	/// cast of it, which the local is read as.
	/// </summary>
	private (Expr Test, Expr Receiver) ObjectDeclared(Expr value, IntrinsicKind kind, ITypeSymbol tested, SyntaxNode pattern, ILocalSymbol? local, ExpressionSyntax? source)
	{
		var cast = new Cast(value, Map(tested, pattern));
		if (local is not null && IsRead(local))
		{
			RefuseAliasOf(local, pattern, source);
			_aliases[local] = cast;
		}

		return (new Intrinsic(kind, [value], IrType.Bool), cast);
	}

	/// <summary>
	/// A property pattern, with or without a type and a local: the test of its type or of null, then a test of each
	/// member it names, which is a field or a property of the sources, or the length of a string or an array.
	/// </summary>
	private Expr Recursive(Expr value, ITypeSymbol? input, RecursivePatternSyntax pattern, ExpressionSyntax? source)
	{
		if (pattern.PositionalPatternClause is not null)
		{
			Report(pattern.PositionalPatternClause, "expression", "A positional pattern has no lowering. Name the properties.");
			return False;
		}

		var (test, receiver) = Declared(value, input, pattern, pattern.Designation, pattern.Type, source);
		if (pattern.Type is null && test is Literal { Value: true } && (input is { IsReferenceType: true } || IsNullable(input)))
			test = And(new Binary(BinaryOp.NotEqual, value, new NullLiteral(value.Type with { Nullable = true }), false, IrType.Bool), test);
		var receiverType = pattern.Type is null ? input : _model.GetTypeInfo(pattern.Type).Type;
		if (IsNullable(receiverType) && receiverType is INamedTypeSymbol { TypeArguments: [var underlying] })
			receiverType = underlying;
		foreach (var subpattern in pattern.PropertyPatternClause?.Subpatterns ?? [])
		{
			if (subpattern.ExpressionColon is not NameColonSyntax { Name: var member })
			{
				Report(subpattern, "expression", "A property pattern names each member, as { A: 1 }, and not a member of a member, as { A.B: 1 }.");
				continue;
			}

			var symbol = _model.GetSymbolInfo(member).Symbol;
			if (symbol is not null && FeatureMember(symbol) is { } replaced)
				symbol = replaced;
			Expr read;
			if (symbol is IPropertySymbol { Name: "Length" } && (receiverType is IArrayTypeSymbol || receiverType?.SpecialType == SpecialType.System_String))
				read = new Length(receiver);
			else if (symbol is IPropertySymbol { Name: "Count" } && (IsDictionary(receiverType) || IsSet(receiverType)))
				read = new Length(receiver);
			else if (symbol is IPropertySymbol bound && bindings.Of(bound) is { } binding)
				read = LowerBound(member, bound, receiver, [], binding, Map(bound.Type, member));
			else if (symbol is IFieldSymbol or IPropertySymbol && IsSource(symbol!))
				read = Member(receiver, symbol!, member);
			else
			{
				Report(member, "expression", $"{symbol?.Name ?? member.Identifier.Text} has no lowering in a property pattern. It is a field or a property of the sources, a property with a binding, as the Count of a list, or the Count of a dictionary or a set, or the Length of a string or an array.");
				continue;
			}

			var memberType = symbol switch
			{
				IPropertySymbol property => property.Type,
				IFieldSymbol field => field.Type,
				_ => null,
			};
			test = And(test, MemberPattern(read, memberType, subpattern.Pattern));
		}

		return test;
	}

	/// <summary>Each member is fetched once, at the point the enclosing property pattern reaches it.</summary>
	private Expr MemberPattern(Expr value, ITypeSymbol? input, PatternSyntax pattern)
	{
		var held = new Name(Fresh("p"), value.Type) { Held = HoldsCaptured(pattern) };
		var tested = PatternTest(held, input, pattern, null);
		var reads = new FirstRead(held.Identifier, held);
		reads.Expression(tested);
		var aliased = AliasesValue(pattern);
		if (reads.Count == 1 && !aliased)
			return new FirstRead(held.Identifier, value).Expression(tested);
		if (_before is null)
		{
			Report(pattern, "expression", "The output cannot hold the tested member's value at the point where this property pattern reads it.");
			return tested;
		}

		DeclareHeld(held, input, pattern);
		return FirstReadOfTest(tested, new Assign(held, value, value.Type));
	}
}
