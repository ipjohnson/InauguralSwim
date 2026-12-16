using System.Collections.Immutable;
using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

/// <summary>
/// The front end's part for values: tuples, nullable values, the equality and the copy of records and readonly structs,
/// the copies of a struct that is not readonly, and the widening of an int to a long, a uint or a double.
/// </summary>
internal sealed partial class Lowerer
{
	/// <summary>The tuple that <see cref="NullableTupleOf"/> converts, which its own values do not convert again.</summary>
	private ExpressionSyntax? _convertingTuple;

	/// <summary>The target of a deconstruction: a local it declares, a place it writes, or a discard when both are null.</summary>
	private readonly record struct Slot(ILocalSymbol? Declared, Expr? Write);

	// Tuples

	/// <summary>
	/// The tuple a method returns, in the unit of the method. Its shape names it, as <c>TupleIntString</c>, and a target
	/// without tuples makes a class of that unit for each shape.
	/// </summary>
	private IrType TupleType(INamedTypeSymbol tuple, string unit, SyntaxNode at)
	{
		if (tuple.TupleElements.Length > 7)
			Report(at, "tuple", "A tuple has 2 to 7 elements.");
		var elements = new List<IrType>();
		foreach (var element in tuple.TupleElements)
		{
			if (IsTuple(element.Type) || IsSpan(element.Type))
			{
				Report(at, "tuple", "An element of a tuple is not a tuple or a span.");
				elements.Add(IrType.Int);
			}
			else
			{
				elements.Add(Map(element.Type, at));
			}
		}

		return new IrType(Kind.Tuple, Reference: new TypeReference(TypeWord(tuple, unit), unit, false), Elements: elements);
	}

	/// <summary>The type of a call's value: the tuple of a method that returns one is of the unit of the method.</summary>
	private IrType ReturnType(IMethodSymbol method, SyntaxNode at)
	{
		if (IsTuple(method.ReturnType) && IsSource(method))
			return TupleType((INamedTypeSymbol)method.ReturnType, UnitOf(method.ContainingType), at);
		if (NullableTuple(method.ReturnType) is not null && IsSource(method) && UnitOf(method.ContainingType) != _unit.Name)
			Report(at, "tuple", $"{method.Name} returns a nullable tuple, which is read in its own unit, {UnitOf(method.ContainingType)}.");
		return Map(method.ReturnType, at);
	}

	/// <summary>A local for each element of a tuple local, named after it and the element's position, as <c>pair_1</c>.</summary>
	private static string ElementName(ILocalSymbol local, int index) => $"{Rename(local.Name)}_{index + 1}";

	/// <summary>The position of an element of a tuple, from 0, which a named element has as its <c>ItemN</c>.</summary>
	private static int TupleIndex(IFieldSymbol element) =>
		int.Parse((element.CorrespondingTupleField ?? element).Name.AsSpan("Item".Length), CultureInfo.InvariantCulture) - 1;

	/// <summary>A tuple local, which is a local of its own for each element, so the output allocates nothing for it.</summary>
	private void TupleLocal(ILocalSymbol local, VariableDeclaratorSyntax variable, List<Stmt> into)
	{
		var tuple = (INamedTypeSymbol)local.Type;
		if (tuple.TupleElements.Length > 7 || variable.Initializer?.Value is not { } value)
		{
			Report(variable, "tuple", "A tuple local has 2 to 7 elements and an initializer.");
			return;
		}

		var values = TupleValues(value, tuple, into);
		for (var i = 0; i < values.Count; i++)
			into.Add(new Declare(ElementName(local, i), Map(tuple.TupleElements[i].Type, variable), values[i]));
	}

	/// <summary>
	/// The values of a tuple's elements, in order: a tuple literal's, a tuple local's, or those of the tuple a call
	/// returns, which is held in a local of its own first. <paramref name="target"/> is the tuple type the values are for.
	/// </summary>
	private List<Expr> TupleValues(ExpressionSyntax syntax, INamedTypeSymbol target, List<Stmt> into)
	{
		syntax = Unwrap(syntax);
		var count = target.TupleElements.Length;
		switch (syntax)
		{
			case TupleExpressionSyntax literal when literal.Arguments.Count == count:
				var values = new List<Expr>();
				foreach (var argument in literal.Arguments)
					values.Add(LowerCopy(argument.Expression));

				return values;
			case IdentifierNameSyntax when _model.GetSymbolInfo(syntax).Symbol is ILocalSymbol { Type: INamedTypeSymbol { IsTupleType: true } tuple } local:
				SameShape(tuple, target, syntax);
				return [.. tuple.TupleElements.Select((element, i) => Copied(element.Type, new Name(ElementName(local, i), Map(element.Type, syntax)), syntax))];
			case InvocationExpressionSyntax or MemberAccessExpressionSyntax or IdentifierNameSyntax
				when _model.GetTypeInfo(syntax).Type is INamedTypeSymbol { IsTupleType: true } returned && (syntax is InvocationExpressionSyntax || IsTupleObject(syntax)):
				SameShape(returned, target, syntax);
				var call = LowerValue(syntax);
				if (call.Type is not { Kind: Kind.Tuple, Elements: { } elements } || elements.Count != count)
					return [.. Enumerable.Repeat(Zero, count)];
				var held = new Name(Fresh("t"), call.Type);
				into.Add(new Declare(held.Identifier, held.Type, call));
				return [.. elements.Select((type, i) => (Expr)new TupleItem(held, i, type))];
		}

		Report(syntax, "tuple", "A tuple's value is a tuple literal, a tuple local or a call of a method that returns a tuple.");
		return [.. Enumerable.Repeat(Zero, count)];
	}

	/// <summary>
	/// Whether a tuple is one object in the output: the <c>Value</c> of a nullable tuple, or the local a pattern declares
	/// of one, which is the value the pattern tests.
	/// </summary>
	private bool IsTupleObject(ExpressionSyntax syntax) => Unwrap(syntax) switch
	{
		MemberAccessExpressionSyntax { Name.Identifier.Text: "Value" } access => NullableTuple(_model.GetTypeInfo(access.Expression).Type) is not null,
		IdentifierNameSyntax name => _model.GetSymbolInfo(name).Symbol is ILocalSymbol local && IsTuple(local.Type) && _aliases.ContainsKey(local),
		_ => false,
	};

	/// <summary>
	/// A tuple where C# converts it to a nullable tuple: a literal or a tuple local is a new tuple of its elements, and a
	/// call's tuple is the one it gives. Null when the value is no tuple.
	/// </summary>
	private Expr? NullableTupleOf(ExpressionSyntax syntax)
	{
		if (!IsTuple(_model.GetTypeInfo(syntax).Type) || NullableTuple(_model.GetTypeInfo(syntax).ConvertedType) is not { } target)
			return null;
		var type = Map(_model.GetTypeInfo(syntax).ConvertedType, syntax);
		var into = new List<Stmt>();
		var outer = _convertingTuple;
		_convertingTuple = syntax;
		var values = TupleValues(syntax, target, into);
		_convertingTuple = outer;
		if (into.Count == 0)
			return new TupleNew(values, type with { Nullable = false });
		if (into is [Declare { Value: { } call }] && call.Type.Reference?.Unit == _unit.Name)
			return call;
		Report(syntax, "tuple", "A tuple converts to a nullable tuple as a literal, a tuple local or a call of a method of its unit.");
		return Zero;
	}

	/// <summary>Refuses a tuple of other element types, which C# converts element by element, unless it is a literal.</summary>
	private void SameShape(INamedTypeSymbol from, INamedTypeSymbol to, SyntaxNode at)
	{
		if (from.TupleElements.Length != to.TupleElements.Length
			|| from.TupleElements.Zip(to.TupleElements).Any(pair => !SymbolEqualityComparer.Default.Equals(pair.First.Type, pair.Second.Type)))
			Report(at, "tuple", "A tuple converts to a tuple of other element types only as a tuple literal.");
	}

	/// <summary>The tuple a method returns: a call of a method that returns the same tuple, or a new one of the values.</summary>
	private Expr TupleReturn(ExpressionSyntax value, INamedTypeSymbol tuple, IrType type, List<Stmt> into)
	{
		if (Unwrap(value) is InvocationExpressionSyntax && _model.GetTypeInfo(value).Type is INamedTypeSymbol { IsTupleType: true })
		{
			var values = TupleValues(value, tuple, into);
			if (values is [TupleItem { Tuple: Name held }, ..] && into is [.., Declare { Value: { } call } declared] && declared.Identifier == held.Identifier && call.Type == type)
			{
				into.RemoveAt(into.Count - 1);
				return call;
			}

			return new TupleNew(values, type);
		}

		return new TupleNew(TupleValues(value, tuple, into), type);
	}

	/// <summary>
	/// A deconstruction, <c>var (a, b) = ...</c> or <c>(a, b) = ...</c>, or the assignment of a whole tuple local. The values
	/// are read in order before any place is written, as C# reads them, so <c>(a, b) = (b, a)</c> swaps.
	/// </summary>
	private void Deconstruct(AssignmentExpressionSyntax assignment, List<Stmt> into)
	{
		if (_model.GetTypeInfo(assignment.Left).Type is not INamedTypeSymbol { IsTupleType: true } target
			|| (Unwrap(assignment.Right) is not TupleExpressionSyntax && !IsTuple(_model.GetTypeInfo(assignment.Right).Type)))
		{
			Report(assignment, "tuple", "A deconstruction takes a tuple. The Deconstruct of a record or of another type has no lowering.");
			return;
		}

		if (Slots(assignment.Left) is not { } slots)
			return;
		var values = TupleValues(assignment.Right, target, into);
		if (values.Count != slots.Count)
			return;

		// A new local cannot be read by the values, so they are written straight into the locals.
		var declaresOnly = slots.All(slot => slot.Write is null);
		var reads = new List<Expr>();
		foreach (var value in values)
		{
			if (declaresOnly || value is Literal or NullLiteral or TupleItem)
			{
				reads.Add(value);
				continue;
			}

			var held = new Name(Fresh("d"), value.Type);
			into.Add(new Declare(held.Identifier, held.Type, value));
			reads.Add(held);
		}

		for (var i = 0; i < slots.Count; i++)
		{
			if (slots[i].Declared is { } local)
				into.Add(new Declare(Rename(local.Name), LocalType(local, assignment), reads[i]));
			else if (slots[i].Write is { } write)
				into.Add(new Evaluate(new Assign(write, reads[i], write.Type, HasPlace(write) ? PlaceOf(assignment) : null)));
			else if (reads[i] is not (Literal or NullLiteral or Name or TupleItem))
				into.Add(new Evaluate(reads[i]));
		}
	}

	/// <summary>The places a deconstruction writes, in order, or null when it is refused.</summary>
	private List<Slot>? Slots(ExpressionSyntax left)
	{
		var slots = new List<Slot>();
		switch (left)
		{
			case DeclarationExpressionSyntax { Designation: ParenthesizedVariableDesignationSyntax designation }:
				foreach (var variable in designation.Variables)
				{
					switch (variable)
					{
						case SingleVariableDesignationSyntax single:
							slots.Add(Declared(single));
							break;
						case DiscardDesignationSyntax:
							slots.Add(default);
							break;
						default:
							Report(variable, "tuple", "A deconstruction is not nested.");
							return null;
					}
				}

				return slots;
			case TupleExpressionSyntax tuple:
				foreach (var argument in tuple.Arguments)
				{
					var expression = argument.Expression;
					if (expression is DeclarationExpressionSyntax { Designation: SingleVariableDesignationSyntax single })
					{
						slots.Add(Declared(single));
					}
					else if (expression is DeclarationExpressionSyntax { Designation: DiscardDesignationSyntax } || _model.GetSymbolInfo(expression).Symbol is IDiscardSymbol)
					{
						slots.Add(default);
					}
					else if (expression is TupleExpressionSyntax or DeclarationExpressionSyntax)
					{
						Report(expression, "tuple", "A deconstruction is not nested.");
						return null;
					}
					else
					{
						if (!IsFixed(expression))
							Report(expression, "tuple", "A deconstruction writes a local, a parameter, or a field or a property of this or of a type.");
						slots.Add(new Slot(null, LowerTarget(expression)));
					}
				}

				return slots;
			case IdentifierNameSyntax when _model.GetSymbolInfo(left).Symbol is ILocalSymbol { Type: INamedTypeSymbol { IsTupleType: true } whole } local:
				return [.. whole.TupleElements.Select((element, i) => new Slot(null, new Name(ElementName(local, i), Map(element.Type, left))))];
		}

		Report(left, "tuple", "A tuple is assigned to a tuple local or deconstructed into locals.");
		return null;
	}

	private Slot Declared(SingleVariableDesignationSyntax single)
	{
		var local = (ILocalSymbol)_model.GetDeclaredSymbol(single)!;
		if (IsBoxed(local))
			Report(single, "tuple", $"{local.Name} is declared by a deconstruction, so it is not passed as out.");
		return new Slot(local, null);
	}

	/// <summary>An element of a tuple, read from a tuple local's local for it or from the tuple a call returns.</summary>
	private Expr TupleElement(ExpressionSyntax syntax, IFieldSymbol element)
	{
		var index = TupleIndex(element);
		var receiver = syntax is MemberAccessExpressionSyntax access ? Unwrap(access.Expression) : null;
		if (receiver is not null && _model.GetSymbolInfo(receiver).Symbol is ILocalSymbol { Type: INamedTypeSymbol { IsTupleType: true } } local && !_aliases.ContainsKey(local))
			return new Name(ElementName(local, index), Map(element.Type, syntax));
		if (syntax is MemberBindingExpressionSyntax && _conditional is { Type: { Kind: Kind.Tuple, Elements: { } held } })
			return new TupleItem(_conditional, index, held[index]);
		if (receiver is InvocationExpressionSyntax || (receiver is not null && IsTupleObject(receiver)))
		{
			var tuple = LowerValue(receiver);
			return tuple.Type is { Kind: Kind.Tuple, Elements: { } elements } ? new TupleItem(tuple, index, elements[index]) : Zero;
		}

		if (receiver is MemberAccessExpressionSyntax { Name.Identifier.Text: "Key" } key && PairPart(key, "Key") is { Type: { Kind: Kind.Tuple, Elements: { } keyElements } } pairKey)
			return new TupleItem(pairKey, index, keyElements[index]);

		Report(syntax, "tuple", "An element of a tuple is read from a tuple local, from a call, or from the key of the pair a foreach over a dictionary gives.");
		return Zero;
	}

	// Nullable values

	/// <summary><c>x.HasValue</c> and <c>x.Value</c> of an <c>int?</c>, a <c>double?</c> or a <c>bool?</c>.</summary>
	private Expr NullableMember(MemberAccessExpressionSyntax access, string member)
	{
		var value = LowerValue(access.Expression);
		return member == "HasValue"
			? new Binary(BinaryOp.NotEqual, value, new NullLiteral(new IrType(Kind.Object, Nullable: true)), false, IrType.Bool)
			: value is NonNull ? value : new NonNull(value, value.Type with { Nullable = false });
	}

	private static bool IsLiftable(BinaryOp op) =>
		op is BinaryOp.Add or BinaryOp.Subtract or BinaryOp.Multiply or BinaryOp.Divide or BinaryOp.Remainder
			or BinaryOp.Less or BinaryOp.LessOrEqual or BinaryOp.Greater or BinaryOp.GreaterOrEqual;

	/// <summary>Whether an operand is an int? or a double? where C# lifts the operator around it.</summary>
	private bool IsLifted(ExpressionSyntax operand) =>
		NullableValue(_model.GetTypeInfo(operand).ConvertedType) is Kind.Int or Kind.Double && !IsNullConstant(operand);

	/// <summary>
	/// An arithmetic operator or an ordering of an int? or a double?, which C# lifts: arithmetic gives null when an operand
	/// is null, and an ordering gives false. The output tests each nullable operand against null, then computes with their
	/// values, so each such operand is read twice and has no side effect. An operand that is itself lifted arithmetic is
	/// tested by its own operands, as <c>(a * w + b) / n</c> tests <c>a</c> and <c>b</c> once.
	/// </summary>
	private Expr LowerLifted(BinaryExpressionSyntax binary, BinaryOp op)
	{
		var tested = new List<Expr>();
		var value = LiftedValue(binary, op, tested);
		var none = new NullLiteral(new IrType(Kind.Object, Nullable: true));
		if (value.Type.Kind == Kind.Bool)
		{
			for (var i = tested.Count - 1; i >= 0; i--)
				value = new Binary(BinaryOp.And, new Binary(BinaryOp.NotEqual, tested[i], none, false, IrType.Bool), value, false, IrType.Bool);
			return value;
		}

		var type = value.Type with { Nullable = true };
		Expr? anyNull = null;
		foreach (var operand in tested)
			anyNull = Or(anyNull, Equal(operand, none));
		return anyNull is null ? value : new Conditional(anyNull, new NullLiteral(type), value, type);
	}

	/// <summary>The value of lifted arithmetic or an ordering, from the values of its operands, each of which it adds to <paramref name="tested"/> when it may be null.</summary>
	private Expr LiftedValue(BinaryExpressionSyntax binary, BinaryOp op, List<Expr> tested)
	{
		var left = LiftedOperand(binary.Left, tested);
		var right = LiftedOperand(binary.Right, tested);
		var type = op is BinaryOp.Less or BinaryOp.LessOrEqual or BinaryOp.Greater or BinaryOp.GreaterOrEqual
			? IrType.Bool
			: new IrType(NullableValue(_model.GetTypeInfo(binary).Type) ?? left.Type.Kind);
		return new Binary(op, left, right, Wraps(op, type), type);
	}

	private Expr LiftedOperand(ExpressionSyntax operand, List<Expr> tested)
	{
		var inner = Unwrap(operand);
		if (inner is BinaryExpressionSyntax nested && NullableValue(_model.GetTypeInfo(nested).Type) is not null && LiftedOp(nested) is { } op)
			return LiftedValue(nested, op, tested);
		var value = LowerValue(operand);
		if (!value.Type.IsNullableValue)
			return value;
		if (!IsPure(operand))
			Report(operand, "nullable", "An operand of a lifted operator is tested against null and read, so it is written twice in the output and has no side effect.");
		tested.Add(value);
		return new NonNull(value, value.Type with { Nullable = false });
	}

	private static BinaryOp? LiftedOp(BinaryExpressionSyntax binary) => binary.Kind() switch
	{
		SyntaxKind.AddExpression => BinaryOp.Add,
		SyntaxKind.SubtractExpression => BinaryOp.Subtract,
		SyntaxKind.MultiplyExpression => BinaryOp.Multiply,
		SyntaxKind.DivideExpression => BinaryOp.Divide,
		SyntaxKind.ModuloExpression => BinaryOp.Remainder,
		_ => null,
	};

	/// <summary><c>x.GetValueOrDefault()</c> and <c>x.GetValueOrDefault(d)</c>, which are <c>x ?? 0</c> and <c>x ?? d</c>.</summary>
	private Expr ValueOrDefault(InvocationExpressionSyntax invocation, ExpressionSyntax nullable)
	{
		var value = LowerValue(nullable);
		var underlying = ((INamedTypeSymbol)_model.GetTypeInfo(nullable).Type!).TypeArguments[0];
		if (invocation.ArgumentList.Arguments.Count == 0 && NullableValue(_model.GetTypeInfo(nullable).Type) is null)
		{
			if (IsTuple(underlying))
			{
				Report(invocation, "tuple", "GetValueOrDefault of a nullable tuple has no lowering. Test HasValue, or give the default.");
				return Zero;
			}

			return new Coalesce(value, ZeroOrRefuse(underlying, invocation), value.Type with { Nullable = false }, PlaceOf(invocation));
		}

		Expr fallback = invocation.ArgumentList.Arguments is [{ Expression: var given }] ? LowerCopy(given) : value.Type.Kind switch
		{
			Kind.Double => new Literal(0.0, IrType.Double),
			Kind.Bool => new Literal(false, IrType.Bool),
			_ => Zero,
		};
		return new Coalesce(value, fallback, value.Type with { Nullable = false }, PlaceOf(invocation));
	}

	// Records and readonly structs

	/// <summary>The copy of a record or a readonly struct that a with expression makes, which each target writes as its method <c>copy</c>.</summary>
	private Expr CopyOf(WithExpressionSyntax with)
	{
		var type = _model.GetTypeInfo(with).Type;
		if (!IsValueType(type))
		{
			Report(with, "record", "A with expression copies a record or a readonly struct of the sources.");
			return Zero;
		}

		var source = LowerValue(with.Expression);
		var lowered = Map(type, with) with { Nullable = false };
		return new Call(source, lowered.Reference!, "Copy", [], false, lowered);
	}

	/// <summary>
	/// <c>a == b</c>, <c>a != b</c> or <c>a.Equals(b)</c> of a record or a readonly struct, which compares their fields. A
	/// record compared with null is compared as a reference is.
	/// </summary>
	private Expr ValueEquality(ExpressionSyntax left, ExpressionSyntax right, bool equal, SyntaxNode at)
	{
		var lowered = LowerValue(left);
		var other = LowerValue(right);
		if (lowered.Type.Nullable || other.Type.Nullable)
			Report(at, "record", "A record compared by its fields is not null here, because the output calls equals on it.");
		Expr test = new ValueEquals(lowered, other);
		return equal ? test : new Unary(UnaryOp.Not, test, false, IrType.Bool);
	}

	private bool IsNullConstant(ExpressionSyntax syntax) => _model.GetConstantValue(syntax) is { HasValue: true, Value: null };

	// Structs that are not readonly

	/// <summary>
	/// The value at a place where C# copies a struct: an assignment, a local's value, a field's initializer, an argument
	/// passed by value, an element of an array with elements, a member of an object initializer and a return. The output
	/// holds a struct that is not readonly as one object, so it copies a value that another place holds.
	/// </summary>
	private Expr LowerCopy(ExpressionSyntax value) => Copied(value, LowerValue(value));

	private Expr Copied(ExpressionSyntax syntax, Expr lowered) => Copied(_model.GetTypeInfo(syntax).Type, lowered, syntax);

	/// <summary>A value of the C# type <paramref name="type"/> where C# copies it, as <see cref="LowerCopy"/> gives it.</summary>
	private Expr Copied(ITypeSymbol? type, Expr lowered, SyntaxNode syntax)
	{
		if (IsFresh(lowered))
			return lowered;
		if (type is ITypeParameterSymbol { HasValueTypeConstraint: true } parameter)
		{
			Report(syntax, "struct-copy", $"This copies a value of {parameter.Name}, a type parameter constrained to struct, and the output has no copy of a type parameter's value. Pass it by ref.");
			return lowered;
		}

		return IsCopiedStruct(type) ? CopyCall(lowered) : lowered;
	}

	/// <summary>The copy of a struct that is not readonly, or the value as it is when it was refused and has no type of a struct.</summary>
	private static Expr CopyCall(Expr value) => value.Type is { Kind: Kind.Object, Reference.IsStruct: true } ? CopyOfStruct(value) : value;

	/// <summary>The member <c>copy</c> that each target gives a struct that is not readonly.</summary>
	private static Call CopyOfStruct(Expr value)
	{
		var type = value.Type with { Nullable = false };
		return new Call(value, type.Reference!, "Copy", [], false, type);
	}

	/// <summary>A value that no other place holds: a new object, or what a call gives, which the callee copied where it returned it.</summary>
	private static bool IsFresh(Expr value) => value switch
	{
		New or Call or LocalCall or Invoke or BoundCall or NullLiteral => true,
		NonNull inner => IsFresh(inner.Operand),
		Conditional conditional => IsFresh(conditional.WhenTrue) && IsFresh(conditional.WhenFalse),
		_ => false,
	};

	/// <summary>
	/// Whether a return hands over a struct that ends with it: a local or a parameter passed by value that no lambda and no
	/// local function captures, so it needs no copy.
	/// </summary>
	private bool IsOwned(ExpressionSyntax value)
	{
		if (Unwrap(value) is not IdentifierNameSyntax name
			|| _model.GetSymbolInfo(name).Symbol is not ({ } symbol and (ILocalSymbol or IParameterSymbol { RefKind: RefKind.None }))
			|| _model.GetTypeInfo(name).Type is not { } type
			|| !(IsCopiedStruct(type) || type is ITypeParameterSymbol { HasValueTypeConstraint: true }))
			return false;
		var member = name.Ancestors().LastOrDefault(node => node is MemberDeclarationSyntax and not BaseTypeDeclarationSyntax);
		if (member is null)
			return false;
		var region = member.DescendantNodes().FirstOrDefault(node => node is BlockSyntax or ArrowExpressionClauseSyntax);
		var flow = region switch
		{
			BlockSyntax block => _model.AnalyzeDataFlow(block),
			ArrowExpressionClauseSyntax arrow => _model.AnalyzeDataFlow(arrow.Expression),
			_ => null,
		};
		return flow is { Succeeded: true } && !flow.Captured.Contains(symbol, SymbolEqualityComparer.Default);
	}

	/// <summary>
	/// The receiver of a call of a member of a struct that is not readonly. C# calls a member that is not readonly on a copy
	/// of a struct that it cannot change: a readonly field, the loop's local of foreach, <c>this</c> in a readonly member, or
	/// the value of an auto-property, which the output holds as a field. So does the output.
	/// </summary>
	private Expr Receiving(ExpressionSyntax syntax, Expr? receiver, ISymbol member)
	{
		if (receiver is null || member.IsStatic || IsFresh(receiver) || !IsCopiedStruct(member.ContainingType))
			return receiver!;
		var called = member switch
		{
			IMethodSymbol method => method,
			IPropertySymbol property => property.GetMethod,
			_ => null,
		};
		if (called is null || called.IsReadOnly || (member is IPropertySymbol auto && IsAuto(auto)))
			return receiver;
		var target = Unwrap(syntax) switch
		{
			MemberAccessExpressionSyntax access => access.Expression,
			_ => null,
		};
		return IsUnchangeable(target, syntax) ? CopyCall(receiver) : receiver;
	}

	/// <summary>
	/// Whether a struct is one that C# does not change in place: <paramref name="target"/>, or <c>this</c> when it is null.
	/// </summary>
	private bool IsUnchangeable(ExpressionSyntax? target, SyntaxNode at)
	{
		if (target is null or ThisExpressionSyntax)
			return _model.GetEnclosingSymbol(at.SpanStart) is IMethodSymbol { IsReadOnly: true };
		target = Unwrap(target);
		switch (_model.GetSymbolInfo(target).Symbol)
		{
			case ILocalSymbol local:
				return local.IsForEach || local.IsUsing;
			case IPropertySymbol property:
				return IsAuto(property) || (property.IsIndexer && IsListMember(property));
			case IFieldSymbol { IsStatic: true } field:
				return field.IsReadOnly && _model.GetEnclosingSymbol(at.SpanStart) is not IMethodSymbol { MethodKind: MethodKind.StaticConstructor };
			case IFieldSymbol field:
				var outer = target is MemberAccessExpressionSyntax access ? access.Expression : null;
				if (field.IsReadOnly && !(outer is null or ThisExpressionSyntax
					&& _model.GetEnclosingSymbol(at.SpanStart) is IMethodSymbol { MethodKind: MethodKind.Constructor } constructor
					&& SymbolEqualityComparer.Default.Equals(constructor.ContainingType, field.ContainingType)))
					return true;
				return field.ContainingType.TypeKind == TypeKind.Struct && IsCopiedStruct(field.ContainingType) && IsUnchangeable(outer, at);
			default:
				return false;
		}
	}

	/// <summary>
	/// The zero of a struct of the sources without constructors, which is <c>new S()</c>, whose fields hold their zeros.
	/// Null for a struct with constructors, whose zero the output has no form of.
	/// </summary>
	private New? ZeroOf(ITypeSymbol type, SyntaxNode at) =>
		type is INamedTypeSymbol named && IsSourceStruct(named) && named.InstanceConstructors.All(constructor => constructor.IsImplicitlyDeclared)
			? new New(Owner(named, at), [], [], Map(named, at) with { Nullable = false })
			: null;

	/// <summary>The zero of a struct, as <c>default</c> and an array's elements hold it, which the rule <c>struct</c> refuses for a struct with constructors.</summary>
	private Expr ZeroOrRefuse(ITypeSymbol type, SyntaxNode at)
	{
		if (ZeroOf(type, at) is { } zero)
			return zero;
		Report(at, "struct", $"{type.Name} has constructors, and its zero, which default and a new array hold, has no form in the output. A struct without constructors has one.");
		return Zero;
	}

	/// <summary>
	/// Refuses an assignment of a whole struct to a ref parameter. C# writes the caller's struct, and the parameter in the
	/// output holds the caller's object, which the assignment would replace in the callee only.
	/// </summary>
	private void RefuseRefAssignment(AssignmentExpressionSyntax assignment)
	{
		if (_model.GetSymbolInfo(Unwrap(assignment.Left)).Symbol is IParameterSymbol { RefKind: RefKind.Ref } parameter && IsSourceStruct(parameter.Type))
			Report(assignment, "struct-copy", $"This assigns the whole struct of the ref parameter {parameter.Name}, which the output has no lowering of. Assign its fields.");
	}

	/// <summary>
	/// Refuses a struct that is not readonly as the type argument of a type parameter of the sources that is not constrained
	/// to struct. Generic code holds such a value where a class's object is, and does not copy it where C# does.
	/// </summary>
	private void RefuseStructArguments(ImmutableArray<ITypeParameterSymbol> parameters, ImmutableArray<ITypeSymbol> arguments, SyntaxNode at)
	{
		foreach (var (parameter, argument) in parameters.Zip(arguments))
		{
			if (IsCopiedStruct(argument) && !parameter.HasValueTypeConstraint && IsSource(parameter))
				Report(at, "struct-copy", $"The struct {argument.Name} is the type argument of {parameter.Name}, which is not constrained to struct, so the generic code does not copy it where C# does. Constrain {parameter.Name} to struct.");
		}
	}

	// Numbers

	/// <summary>
	/// A value widened as C# widens it implicitly: an int or a char to a long, a uint or a double, a uint to a long or a
	/// double, and a long to a double. A constant is widened where it is written.
	/// </summary>
	private Expr Widen(Expr value, ITypeSymbol? converted, SyntaxNode at)
	{
		var target = Primitive(converted is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [var inner] } ? inner : converted);
		Conversion? conversion = (value.Type.Kind, target) switch
		{
			(Kind.Int or Kind.Char, Kind.Double) => Conversion.IntToDouble,
			(Kind.Long, Kind.Double) => Conversion.LongToDouble,
			(Kind.UInt, Kind.Double) => Conversion.UIntToDouble,
			(Kind.Int or Kind.Char, Kind.Long) => Conversion.IntToLong,
			(Kind.UInt, Kind.Long) => Conversion.UIntToLong,
			(Kind.Int or Kind.Char, Kind.UInt) => Conversion.IntToUInt,
			_ => null,
		};
		if (conversion is not { } widening)
			return value;
		if (value.Type.IsNullableValue)
		{
			Report(at, "nullable", "A nullable value converts to another type only once it is read with Value, GetValueOrDefault or ??.");
			return value;
		}

		var type = new IrType(target);
		return (value, target) switch
		{
			(Literal { Value: int number }, Kind.Double) => new Literal((double)number, type),
			(Literal { Value: char unit }, Kind.Double) => new Literal((double)unit, type),
			(Literal { Value: int number }, Kind.Long) => new Literal((long)number, type),
			(Literal { Value: char unit }, Kind.Long) => new Literal((long)unit, type),
			(Literal { Value: int number }, Kind.UInt) when number >= 0 => new Literal((uint)number, type),
			(Literal { Value: char unit }, Kind.UInt) => new Literal((uint)unit, type),
			(Literal { Value: uint number }, Kind.Long) => new Literal((long)number, type),
			(Literal { Value: uint number }, Kind.Double) => new Literal((double)number, type),
			_ => new Convert(widening, value, type),
		};
	}

	private bool IsSByte(ExpressionSyntax syntax) => _model.GetTypeInfo(syntax).Type?.SpecialType == SpecialType.System_SByte;

	/// <summary>
	/// <c>++</c>, <c>--</c> or a compound assignment of an sbyte, which C# computes as an int and wraps to 8 bits: an
	/// assignment of the wrapped value, which reads the target again, so it has no side effect. Its value is the value
	/// assigned, so a postfix step is a statement of its own.
	/// </summary>
	private Expr Narrowed(ExpressionSyntax syntax, ExpressionSyntax targetSyntax, Expr target, BinaryOp op, Expr value, bool isPrefix)
	{
		if (!isPrefix && !IsEffect(syntax))
			Report(syntax, "expression", "x++ and x-- of an sbyte are a statement of their own, or ++x and --x, because the output assigns the wrapped value.");
		if (!IsPure(targetSyntax))
			Report(targetSyntax, "expression", "The target of this assignment is written twice in the output, so it has no side effect.");
		var wrapped = new Convert(Conversion.IntToSByte, new Binary(op, target, value, false, IrType.Int), IrType.Int);
		return new Assign(target, wrapped, IrType.Int, HasPlace(target) ? PlaceOf(syntax) : null);
	}

	/// <summary>An explicit cast between the numbers of the subset, or of a nullable value to its value.</summary>
	private Expr LowerCast(CastExpressionSyntax cast)
	{
		if (LowerClone(cast) is { } clone)
			return clone;
		var operand = LowerValue(cast.Expression);
		if (LowerObjectCast(cast, operand) is { } converted)
			return converted;
		var castType = _model.GetTypeInfo(cast).Type;
		if (NullableValue(castType) is { } nullable)
		{
			var widened = Widen(operand, castType, cast);
			return widened.Type.Kind == nullable ? widened with { Type = widened.Type with { Nullable = true } } : Refused();
		}

		if (operand.Type.IsNullableValue)
			operand = new NonNull(operand, operand.Type with { Nullable = false });
		var target = Primitive(castType);
		if (castType?.SpecialType == SpecialType.System_SByte)
		{
			if (_model.GetTypeInfo(cast.Expression).Type?.SpecialType == SpecialType.System_SByte)
				return operand;
			return operand.Type.Kind switch
			{
				Kind.Int or Kind.Char => new Convert(Conversion.IntToSByte, operand, IrType.Int),
				Kind.Long => new Convert(Conversion.IntToSByte, new Convert(Conversion.LongToInt, operand, IrType.Int), IrType.Int),
				_ => Refused(),
			};
		}

		if ((operand.Type.Kind, target) is (Kind.Int, Kind.Int) or (Kind.Long, Kind.Long) or (Kind.UInt, Kind.UInt) or (Kind.Double, Kind.Double) or (Kind.Char, Kind.Char)
			or (Kind.Char, Kind.Int))
			return operand;
		Conversion? conversion = (operand.Type.Kind, target) switch
		{
			(Kind.Int or Kind.Char, Kind.Double) => Conversion.IntToDouble,
			(Kind.Double, Kind.Int) => Conversion.DoubleToInt,
			(Kind.Int, Kind.Char) => Conversion.IntToChar,
			(Kind.Int or Kind.Char, Kind.Long) => Conversion.IntToLong,
			(Kind.Long, Kind.Int) => Conversion.LongToInt,
			(Kind.Long, Kind.Double) => Conversion.LongToDouble,
			(Kind.Double, Kind.Long) => Conversion.DoubleToLong,
			(Kind.Int or Kind.Char, Kind.UInt) => Conversion.IntToUInt,
			(Kind.UInt, Kind.Int) => Conversion.UIntToInt,
			(Kind.UInt, Kind.Long) => Conversion.UIntToLong,
			(Kind.Long, Kind.UInt) => Conversion.LongToUInt,
			(Kind.UInt, Kind.Double) => Conversion.UIntToDouble,
			(Kind.Double, Kind.UInt) => Conversion.DoubleToUInt,
			_ => null,
		};
		if (conversion is { } known)
			return new Convert(known, operand, new IrType(target));
		return Refused();

		Expr Refused()
		{
			Report(cast, "expression", $"A cast to {cast.Type} has no lowering.");
			return Zero;
		}
	}
}
