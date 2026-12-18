using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace InauguralSwim;

/// <summary>
/// The front end's part for patterns, of <c>is</c>, of a switch statement's case and of a switch expression's arm: a
/// constant, a relational pattern, <c>and</c>, <c>or</c> and <c>not</c>, a type with or without a local, <c>var</c>, and
/// a property pattern of one level. Each is a test of the value, which the test may write more than once.
/// docs/subset/patterns.md gives the lowering of each.
/// </summary>
internal sealed partial class Lowerer
{
	// The locals of patterns that are the value they test: a value's of its own type, which the output reads in their place.
	private readonly Dictionary<ILocalSymbol, Expr> _aliases = new(SymbolEqualityComparer.Default);

	/// <summary>
	/// <c>x is pattern</c>. A pattern other than a type writes the value more than once, so a value with a side effect is
	/// held in a local declared before the statement, which the test's first read assigns.
	/// </summary>
	private Expr LowerPattern(IsPatternExpressionSyntax test)
	{
		var input = _model.GetTypeInfo(test.Expression).Type;
		if (SpanInput(test.Expression, input) is { } span)
			return SpanPatternTest(span, test.Pattern);
		if (IsPure(test.Expression) || test.Pattern is TypePatternSyntax or UnaryPatternSyntax { Pattern: TypePatternSyntax })
			return PatternTest(LowerValue(test.Expression), input, test.Pattern, test.Expression);
		var value = LowerValue(test.Expression);
		if (_before is null)
		{
			Report(test.Expression, "expression", "The value a pattern tests has a side effect, so the output holds it in a local, which a field's initializer has no statement to declare.");
			return PatternTest(value, input, test.Pattern, test.Expression);
		}

		var held = new Name(Fresh("p"), value.Type);
		var tested = PatternTest(held, input, test.Pattern, null);
		var reads = new FirstRead(held.Identifier, held);
		reads.Expression(tested);
		if (reads.Count == 0)
		{
			Report(test.Pattern, "expression", "The pattern reads no part of a value that has a side effect, which the output would not evaluate.");
			return tested;
		}

		// A test that reads the value once, as a type pattern's local does, reads the value itself, unless a local of the
		// pattern is the held value, which the statement reads after the test.
		var isAliased = _aliases.Values.Any(alias => (alias is NonNull nonNull ? nonNull.Operand : alias) is Name { Identifier: var name } && name == held.Identifier);
		if (reads.Count == 1 && !isAliased)
			return new FirstRead(held.Identifier, value).Expression(tested);
		_before.Add(new Declare(held.Identifier, held.Type, null));
		return new FirstRead(held.Identifier, new Assign(held, value, value.Type)).Expression(tested);
	}

	/// <summary>
	/// The span of the value that a pattern, a switch statement or a switch expression tests, when it is a span of chars,
	/// or null for another value. Its parts have no side effect, as <see cref="SpanOf"/> gives them, so each test may write
	/// them again.
	/// </summary>
	private Triple? SpanInput(ExpressionSyntax value, ITypeSymbol? input) => input is not null && IsCharSpan(input) ? SpanOf(value) : null;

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
	private Expr SpanListTest(Triple span, ListPatternSyntax list)
	{
		var patterns = list.Patterns;
		var slice = patterns.IndexOf(pattern => pattern is SlicePatternSyntax);
		var count = new Literal(patterns.Count - (slice >= 0 ? 1 : 0), IrType.Int);
		Expr test = new Binary(slice >= 0 ? BinaryOp.GreaterOrEqual : BinaryOp.Equal, span.Count, count, false, IrType.Bool);
		var element = Compilation.GetSpecialType(SpecialType.System_Char);
		for (var i = 0; i < patterns.Count; i++)
		{
			if (i == slice)
				continue;
			var index = slice < 0 || i < slice ? new Literal(i, IrType.Int) : Subtract(span.Count, new Literal(patterns.Count - i, IrType.Int));
			var read = new Element(span.Array, Add(span.Offset, index), span.Array.Type.ElementType());
			test = And(test, PatternTest(read, element, patterns[i], null));
		}

		return test;
	}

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
		return FeatureMethod(
			CharSpanFeature, "A constant pattern of a span of chars", "IsText", Compilation.GetSpecialType(SpecialType.System_Boolean), [charSpan, text],
			[span.Array, span.Offset, span.Count, LowerValue(constant)], constant);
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
				if (_model.GetConstantValue(constant.Expression) is { HasValue: true, Value: double number } && double.IsNaN(number))
					Report(constant, "expression", "A pattern of NaN matches NaN, and the output's == does not. Test with double.IsNaN.");
				return OfValue(value, input, present => Equal(present, LowerValue(constant.Expression)));
			case RelationalPatternSyntax relational:
				var op = relational.OperatorToken.Kind() switch
				{
					SyntaxKind.LessThanToken => BinaryOp.Less,
					SyntaxKind.LessThanEqualsToken => BinaryOp.LessOrEqual,
					SyntaxKind.GreaterThanToken => BinaryOp.Greater,
					_ => BinaryOp.GreaterOrEqual,
				};
				return OfValue(value, input, present => new Binary(op, present, LowerValue(relational.Expression), false, IrType.Bool));
			case BinaryPatternSyntax both when both.IsKind(SyntaxKind.AndPattern):
				return And(PatternTest(value, input, both.Left, source), PatternTest(value, NarrowedBy(both.Left) ?? input, both.Right, source));
			case BinaryPatternSyntax either:
				return Or(PatternTest(value, input, either.Left, source), PatternTest(value, input, either.Right, source));
			case UnaryPatternSyntax not:
				return Negate(PatternTest(value, input, not.Pattern, source));
			case TypePatternSyntax typed:
				return TypeOnly(value, input, typed.Type, typed);
			case DeclarationPatternSyntax declared:
				return Declared(value, input, declared, declared.Designation, declared.Type, source).Test;
			case VarPatternSyntax { Designation: SingleVariableDesignationSyntax single } named:
				if (_model.GetDeclaredSymbol(single) is ILocalSymbol local && local.Type.IsReferenceType && IsRead(local))
				{
					Report(named, "expression", "A var pattern of an object has no lowering. Name its type.");
					return False;
				}

				Declared(value, input, named, single, null, source);
				return True;
			case RecursivePatternSyntax recursive:
				return Recursive(value, input, recursive, source);
		}

		Report(pattern, "expression", $"{pattern.Kind()} has no lowering. A pattern is a constant, a relational pattern, and, or, not, a type with or without a name, var, or a property pattern of one level.");
		return False;
	}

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
		IsNullable(input) && value.Type.IsNullableValue
			? And(new Binary(BinaryOp.NotEqual, value, new NullLiteral(value.Type), false, IrType.Bool), test(new NonNull(value, value.Type with { Nullable = false })))
			: test(value);

	/// <summary>The type a pattern narrows its value to, which the right of <c>and</c> takes.</summary>
	private ITypeSymbol? NarrowedBy(PatternSyntax pattern) => (_model.GetOperation(pattern) as IPatternOperation)?.NarrowedType;

	/// <summary>Whether a pattern of the type is of a type the value has already, which is a test against null for a reference.</summary>
	private bool IsSameType(ITypeSymbol? input, ITypeSymbol? tested) =>
		input is not null && tested is not null && Compilation.ClassifyConversion(input, tested) is { IsIdentity: true } or { IsImplicit: true, IsReference: true } or { IsNullable: true, IsImplicit: false };

	/// <summary><c>T</c> as a pattern: a test of its type, or of null when the value is a <c>T</c> already.</summary>
	private Expr TypeOnly(Expr value, ITypeSymbol? input, TypeSyntax type, SyntaxNode at)
	{
		var tested = _model.GetTypeInfo(type).Type;
		if (IsSameType(input, tested))
			return input!.IsValueType && !IsNullable(input) ? True : new Binary(BinaryOp.NotEqual, value, new NullLiteral(value.Type with { Nullable = true }), false, IrType.Bool);
		return TestedType(input, tested, at) is { } reference ? new TypeTest(value, reference, PlaceOf(at)) : False;
	}

	/// <summary>The class or interface of the sources that a test names, when the value's type is one too, or null after a refusal.</summary>
	private TypeReference? TestedType(ITypeSymbol? input, ITypeSymbol? tested, SyntaxNode at)
	{
		if (IsHierarchyType(tested) && (IsHierarchyType(input) || IsEqualsParameter(input)))
			return Owner((INamedTypeSymbol)tested!, at);
		Report(at, "expression", "A type pattern is of a class or an interface of the sources, on a value of one or on the object an override of Equals takes.");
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
			else if (Changes(local))
				Report(pattern, "expression", $"{local.Name} is the value the pattern tests in the output, so it does not change.");
			else if (source is not null && !(Unwrap(source) is IdentifierNameSyntax name && _model.GetSymbolInfo(name).Symbol is ILocalSymbol or IParameterSymbol && !Changes(_model.GetSymbolInfo(name).Symbol!)))
				Report(pattern, "expression", $"{local.Name} is the value the pattern tests in the output, which is a local or a parameter that does not change.");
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
			if (subpattern.ExpressionColon is not NameColonSyntax { Name: var member } || subpattern.Pattern is RecursivePatternSyntax)
			{
				Report(subpattern, "expression", "A property pattern is of one level: each member is named, and its pattern has no members of its own.");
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
			test = And(test, PatternTest(read, memberType, subpattern.Pattern, null));
		}

		return test;
	}
}
