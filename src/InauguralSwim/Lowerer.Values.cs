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
	/// A tuple as one object, which a method returns or a parameter, a field, a property, an element of a collection or a
	/// lambda holds. Its shape names it, as <c>TupleIntString</c>, and a target without tuples makes a class of
	/// the shape's unit, as <see cref="TupleUnit"/> gives, for each shape.
	/// </summary>
	private IrType TupleType(INamedTypeSymbol tuple, string unit, SyntaxNode at)
	{
		unit = TupleUnit(tuple, unit) ?? unit;
		if (tuple.TupleElements.Length > 7)
			Report(at, "tuple", "A tuple has 2 to 7 elements.");
		var elements = new List<IrType>();
		foreach (var element in tuple.TupleElements)
		{
			if (IsTuple(element.Type) || IsSpan(element.Type) || element.Type is ITypeParameterSymbol)
			{
				Report(at, "tuple", "An element of a tuple is not a tuple, a span or a type parameter.");
				elements.Add(IrType.Int);
			}
			else
			{
				elements.Add(Map(element.Type, at));
			}
		}

		return new IrType(Kind.Tuple, Reference: new TypeReference(TypeWord(tuple, unit), unit, false), Elements: elements);
	}

	/// <summary>
	/// The unit whose class a tuple's shape is in a target without tuples, which every unit that names the shape uses or is,
	/// so the units share one class of it: the unit of the types of the sources its elements hold that uses the units of
	/// the others, or, when they hold none, the unit that every other unit of the run uses. Null when there is no such unit,
	/// or when <paramref name="unit"/> is a feature of C#, so the shape is a class of each unit that names it.
	/// </summary>
	private string? TupleUnit(INamedTypeSymbol tuple, string unit)
	{
		if (units.All(other => other.Name != unit))
			return null;
		var named = new HashSet<string>(StringComparer.Ordinal);
		foreach (var element in tuple.TupleElements)
			SourceUnits(element.Type, named);
		if (named.Count == 0)
			return units.FirstOrDefault(bottom => units.All(other => other == bottom || other.Uses.Contains(bottom.Name)))?.Name;
		return named.FirstOrDefault(top => named.All(other => other == top || units.Any(used => used.Name == top && used.Uses.Contains(other))));
	}

	/// <summary>The units of the types of the sources that a type names, through its type arguments and its arrays' elements.</summary>
	private void SourceUnits(ITypeSymbol type, HashSet<string> into)
	{
		switch (type)
		{
			case IArrayTypeSymbol array:
				SourceUnits(array.ElementType, into);
				break;
			case INamedTypeSymbol { IsTupleType: true } tuple:
				foreach (var element in tuple.TupleElements)
					SourceUnits(element.Type, into);
				break;
			case INamedTypeSymbol named:
				if (IsSource(named))
					into.Add(UnitOf(named));
				foreach (var argument in named.TypeArguments)
					SourceUnits(argument, into);
				break;
		}
	}

	/// <summary>
	/// The type of a call's value: the tuple of a method that returns one is of the unit of the method. A tuple that a type
	/// argument gives, as <c>Dequeue</c> of a <c>Queue&lt;(int, int)&gt;</c> does, is of the caller's unit.
	/// </summary>
	private IrType ReturnType(IMethodSymbol method, SyntaxNode at)
	{
		if (IsTuple(method.ReturnType) && IsTuple(method.OriginalDefinition.ReturnType) && IsSource(method))
			return TupleType((INamedTypeSymbol)method.ReturnType, UnitOf(method.ContainingType), at);
		if (IsKeyValuePair(method.ReturnType) && IsKeyValuePair(method.OriginalDefinition.ReturnType) && IsSource(method))
			return TupleType(PairTuple(method.ReturnType), UnitOf(method.ContainingType), at);
		if (NullableTuple(method.ReturnType) is { } nullable && IsSource(method) && UnitOf(method.ContainingType) != _unit.Name && TupleUnit(nullable, _unit.Name) is null)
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
		if (tuple.TupleElements.Length > 7)
		{
			Report(variable, "tuple", "A tuple local has 2 to 7 elements.");
			return;
		}

		// C# assigns every element of a local without a value before it reads one, so each target's local needs none.
		if (variable.Initializer?.Value is not { } value)
		{
			for (var i = 0; i < tuple.TupleElements.Length; i++)
				into.Add(new Declare(ElementName(local, i), Map(tuple.TupleElements[i].Type, variable), null));
			return;
		}

		var values = TupleValues(value, tuple, into);
		for (var i = 0; i < values.Count; i++)
			into.Add(new Declare(ElementName(local, i), Map(tuple.TupleElements[i].Type, variable), values[i]));
	}

	/// <summary>
	/// The values of a tuple's elements, in order: a tuple literal's, a tuple local's, or those of a tuple object, such as
	/// a call's, a parameter's or a list's element, which is held in a local of its own first. <paramref name="target"/>
	/// is the tuple type the values are for.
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
			case IdentifierNameSyntax when IsTupleLocal(syntax) && _model.GetSymbolInfo(syntax).Symbol is ILocalSymbol { Type: INamedTypeSymbol shape } local:
				if (!SameCount(shape, target, syntax))
					return [.. Enumerable.Repeat(Zero, count)];
				return [.. shape.TupleElements.Select((element, i) =>
					ConvertedElement(Copied(element.Type, new Name(ElementName(local, i), Map(element.Type, syntax)), syntax), element.Type, target.TupleElements[i].Type, syntax))];
			case not TupleExpressionSyntax when _model.GetTypeInfo(syntax).Type is INamedTypeSymbol given && (given.IsTupleType || IsKeyValuePair(given)):
				var whole = given.IsTupleType ? given : PairTuple(given);
				if (!SameCount(whole, target, syntax))
					return [.. Enumerable.Repeat(Zero, count)];
				var tuple = LowerValue(syntax);
				if (tuple.Type is not { Kind: Kind.Tuple, Elements: { } elements } || elements.Count != count)
					return [.. Enumerable.Repeat(Zero, count)];
				var held = new Name(Fresh("t"), tuple.Type with { Nullable = false });
				into.Add(new Declare(held.Identifier, held.Type, tuple));
				return [.. elements.Select((type, i) =>
					ConvertedElement(Copied(whole.TupleElements[i].Type, new TupleItem(held, i, type), syntax), whole.TupleElements[i].Type, target.TupleElements[i].Type, syntax))];
		}

		Report(syntax, "tuple", "A tuple converts to a tuple of other element types only as a tuple literal.");
		return [.. Enumerable.Repeat(Zero, count)];
	}

	/// <summary>
	/// .NET's zero of a tuple, a new tuple of each element's zero, or null when an element is a reference that is not
	/// null, which Dart's tuple type does not let hold null. A field of such a tuple holds nothing until it is assigned, as
	/// a field of such a reference does.
	/// </summary>
	private TupleNew? TupleZero(INamedTypeSymbol tuple, SyntaxNode at) =>
		tuple.TupleElements.All(element => HoldsZero(element.Type))
			? new TupleNew([.. tuple.TupleElements.Select(element => AbsentOf(element.Type, at))], TupleType(tuple, _unit.Name, at))
			: null;

	/// <summary>Whether an element of a tuple holds its zero in the output: a value, a struct, or a reference that may be null.</summary>
	private static bool HoldsZero(ITypeSymbol type) =>
		Primitive(type) is not (Kind.Object or Kind.String) || IsNullable(type) || IsSourceStruct(type) || type.NullableAnnotation == NullableAnnotation.Annotated;

	/// <summary>
	/// A tuple local, which is a local for each element, and not the local of a pattern that holds a tuple object or a
	/// local passed as out, whose array holds a tuple object.
	/// </summary>
	private bool IsTupleLocal(ExpressionSyntax syntax) =>
		Unwrap(syntax) is IdentifierNameSyntax name && _model.GetSymbolInfo(name).Symbol is ILocalSymbol local && IsTuple(local.Type) && !_aliases.ContainsKey(local) && !IsBoxed(local);

	/// <summary>
	/// A tuple as one object, of the type C# converts it to: a new one of a tuple literal's elements or of a tuple local's
	/// locals. A tuple object is not written after it is made, so a copy of it is the object itself.
	/// </summary>
	private Expr TupleOf(ExpressionSyntax syntax)
	{
		var info = _model.GetTypeInfo(syntax);
		if ((info.ConvertedType ?? info.Type) is not INamedTypeSymbol { IsTupleType: true } tuple)
		{
			Report(syntax, "tuple", $"A tuple converts to no type but a tuple and a nullable tuple, and here it converts to {Display(info.ConvertedType!)}.");
			return Zero;
		}

		var type = TupleType(tuple, _unit.Name, syntax);
		var values = new List<Stmt>();
		var elements = TupleValues(syntax, tuple, values);
		if (values.Count == 0)
			return new TupleNew(elements, type);
		Report(syntax, "tuple", "A tuple read as one value here is a tuple literal or a tuple local.");
		return Zero;
	}

	/// <summary>
	/// <c>a == b</c> and <c>a != b</c> of two tuples, which C# compares element by element after it evaluates both. Each
	/// is a tuple literal of values without a side effect, a tuple local, or a tuple object without one, and each element
	/// is a number, a char, a bool, a string or an enum.
	/// </summary>
	private Expr TupleEquality(BinaryExpressionSyntax binary, bool equal)
	{
		var left = (INamedTypeSymbol)_model.GetTypeInfo(binary.Left).Type!;
		var right = (INamedTypeSymbol)_model.GetTypeInfo(binary.Right).Type!;
		if (left.TupleElements.Length != right.TupleElements.Length || !IsPure(binary.Left) || !IsPure(binary.Right)
			|| left.TupleElements.Concat(right.TupleElements).Any(element => Primitive(element.Type) is Kind.Object || IsNullable(element.Type)))
		{
			Report(binary, "tuple", "== and != compare two tuples without a side effect, whose elements are numbers, chars, bools, strings or enums.");
			return new Literal(false, IrType.Bool);
		}

		var mine = PureElements(binary.Left, left);
		var theirs = PureElements(binary.Right, right);
		if (mine.Count != left.TupleElements.Length || theirs.Count != mine.Count)
			return new Literal(false, IrType.Bool);
		Expr? all = null;
		for (var i = 0; i < mine.Count; i++)
		{
			var pair = new Binary(BinaryOp.Equal, mine[i], theirs[i], false, IrType.Bool);
			all = all is null ? pair : new Binary(BinaryOp.And, all, pair, false, IrType.Bool);
		}

		return equal ? all! : new Unary(UnaryOp.Not, all!, false, IrType.Bool);
	}

	/// <summary>The elements of a tuple without a side effect, each of which is read where it is compared.</summary>
	private List<Expr> PureElements(ExpressionSyntax syntax, INamedTypeSymbol tuple)
	{
		if (Unwrap(syntax) is TupleExpressionSyntax literal)
			return [.. literal.Arguments.Select(argument => LowerValue(argument.Expression))];
		if (IsTupleLocal(syntax))
			return TupleValues(syntax, tuple, []);
		var whole = LowerValue(syntax);
		return [.. (whole.Type.Elements ?? []).Select((type, i) => (Expr)new TupleItem(whole, i, type))];
	}

	/// <summary>
	/// A tuple where C# converts it to a nullable tuple: a literal or a tuple local is a new tuple of its elements, and a
	/// call's tuple is the one it gives. Null when the value is no tuple.
	/// </summary>
	private Expr? NullableTupleOf(ExpressionSyntax syntax)
	{
		// A tuple literal of null has no type of its own, as (width, null).
		if ((!IsTuple(_model.GetTypeInfo(syntax).Type) && syntax is not TupleExpressionSyntax) || NullableTuple(_model.GetTypeInfo(syntax).ConvertedType) is not { } target)
			return null;
		var type = Map(_model.GetTypeInfo(syntax).ConvertedType, syntax);
		var into = new List<Stmt>();
		var outer = _convertingTuple;
		_convertingTuple = syntax;
		var values = TupleValues(syntax, target, into);
		_convertingTuple = outer;
		if (into.Count == 0)
			return new TupleNew(values, type with { Nullable = false });
		if (into is [Declare { Value: { } call }] && call.Type.Reference?.Unit == type.Reference?.Unit)
			return call;
		Report(syntax, "tuple", "A tuple converts to a nullable tuple as a literal, a tuple local or a call of a method of its unit.");
		return Zero;
	}

	/// <summary>Refuses a tuple of another count of elements, which C# converts only as a literal.</summary>
	private bool SameCount(INamedTypeSymbol from, INamedTypeSymbol to, SyntaxNode at)
	{
		if (from.TupleElements.Length == to.TupleElements.Length)
			return true;
		Report(at, "tuple", "A tuple converts to a tuple of another count of elements only as a tuple literal.");
		return false;
	}

	/// <summary>
	/// An element of a tuple converted to the element type of the tuple it becomes, as C# converts a tuple element by
	/// element: unchanged for the same type, a reference conversion, or a value or a struct that becomes nullable, and widened
	/// for an implicit conversion of numbers. Another conversion is refused with the rule <c>tuple</c>.
	/// </summary>
	private Expr ConvertedElement(Expr value, ITypeSymbol from, ITypeSymbol to, SyntaxNode at)
	{
		if (SymbolEqualityComparer.Default.Equals(from, to))
			return value;
		var conversion = Compilation.ClassifyConversion(from, to);
		if (conversion.IsIdentity || (conversion.IsImplicit && (conversion.IsReference || conversion.IsNullable || conversion.IsNumeric)))
			return Widen(value, to, at);
		Report(at, "tuple", $"A tuple's element of {Display(from)} converts to {Display(to)} only in a tuple literal.");
		return value;
	}

	/// <summary>The tuple a method returns: a tuple object of the same type, or a new one of the values.</summary>
	private Expr TupleReturn(ExpressionSyntax value, INamedTypeSymbol tuple, IrType type, List<Stmt> into)
	{
		if (Unwrap(value) is not TupleExpressionSyntax && !IsTupleLocal(value) && _model.GetTypeInfo(value).Type is INamedTypeSymbol { IsTupleType: true })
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
		var given = _model.GetTypeInfo(assignment.Right).Type;
		var record = Unwrap(assignment.Right) is not TupleExpressionSyntax && !IsTuple(given) && !IsKeyValuePair(given)
			&& _model.GetDeconstructionInfo(assignment).Method is { IsImplicitlyDeclared: true, ContainingType.IsRecord: true } deconstruct && IsSource(deconstruct.ContainingType)
				? deconstruct
				: null;
		if (_model.GetTypeInfo(assignment.Left).Type is not INamedTypeSymbol { IsTupleType: true } target
			|| (Unwrap(assignment.Right) is not TupleExpressionSyntax && !IsTuple(given) && !IsKeyValuePair(given) && record is null))
		{
			Report(assignment, "tuple", "A deconstruction takes a tuple, a KeyValuePair or a positional record of the sources. The Deconstruct a type declares has no lowering.");
			return;
		}

		if (Slots(assignment.Left, assignment.Right, into) is not { } slots)
			return;
		var values = record is null ? TupleValues(assignment.Right, target, into) : RecordValues(assignment.Right, record, target, into);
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
			if (slots[i].Declared is { } tupleLocal && IsTuple(tupleLocal.Type) && reads[i].Type.Kind == Kind.Tuple)
			{
				// A local of a tuple is a local of each element, as TupleLocal declares it.
				var held = new Name(Fresh("t"), reads[i].Type with { Nullable = false });
				into.Add(new Declare(held.Identifier, held.Type, reads[i]));
				TupleLocalOf(tupleLocal, held, into);
			}
			else if (slots[i].Declared is { } local)
				into.Add(new Declare(Rename(local.Name), LocalType(local, assignment), reads[i]) { Held = IsHeld(local) ? PlaceOf(local.DeclaringSyntaxReferences[0].GetSyntax()) : null });
			else if (slots[i].Write is { } write)
				into.Add(new Evaluate(new Assign(write, reads[i], write.Type, HasPlace(write) ? PlaceOf(assignment) : null)));
			else if (reads[i] is not (Literal or NullLiteral or Name or TupleItem))
				into.Add(new Evaluate(reads[i]));
		}
	}

	/// <summary>
	/// The values a positional record of the sources deconstructs into, each read from the property of its parameter of the
	/// record's Deconstruct, as C# writes it, after the record is read into a local of its own.
	/// </summary>
	private List<Expr> RecordValues(ExpressionSyntax syntax, IMethodSymbol deconstruct, INamedTypeSymbol target, List<Stmt> into)
	{
		if (deconstruct.Parameters.Length != target.TupleElements.Length)
			return [];
		var record = LowerValue(syntax);
		var held = new Name(Fresh("r"), record.Type with { Nullable = false });
		into.Add(new Declare(held.Identifier, held.Type, record));
		return [.. deconstruct.Parameters.Select((parameter, i) =>
		{
			var property = deconstruct.ContainingType.GetMembers(parameter.Name).OfType<IPropertySymbol>().First();
			return ConvertedElement(Copied(property.Type, Member(held, property, syntax), syntax), property.Type, target.TupleElements[i].Type, syntax);
		})];
	}

	/// <summary>
	/// The places a deconstruction writes, in order, or null when it is refused. The object and the index of a place that
	/// may name another place once the values are read are read into locals of <paramref name="into"/> first, in order, as
	/// C# reads them before the values.
	/// </summary>
	private List<Slot>? Slots(ExpressionSyntax left, ExpressionSyntax right, List<Stmt> into)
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
						var write = LowerTarget(expression);
						if (!IsFixed(expression) && !(IsSteadyPlace(Unwrap(expression)) && !WritesLocal(right)))
							write = HeldPlace(write, expression, into, WritesLocal(right));
						slots.Add(new Slot(null, write));
					}
				}

				return slots;
			case IdentifierNameSyntax when _model.GetSymbolInfo(left).Symbol is ILocalSymbol { Type: INamedTypeSymbol { IsTupleType: true } whole } local:
				return [.. whole.TupleElements.Select((element, i) => new Slot(null, new Name(ElementName(local, i), Map(element.Type, left))))];
		}

		Report(left, "tuple", "A tuple is assigned to a tuple local or deconstructed into locals.");
		return null;
	}

	/// <summary>
	/// A place whose object and index are read into locals of <paramref name="into"/>, unless they are constants, or names
	/// when the values assign nothing, as <paramref name="valuesWrite"/> says. The object of a member is not null, because
	/// C# throws before it writes a member of null.
	/// </summary>
	private Expr HeldPlace(Expr place, ExpressionSyntax at, List<Stmt> into, bool valuesWrite)
	{
		Expr Hold(Expr value)
		{
			if (value is Literal or NullLiteral or ThisRef || (!valuesWrite && IsName(value)))
				return value;
			var held = new Name(Fresh("p"), value.Type);
			into.Add(new Declare(held.Identifier, held.Type, value));
			return held;
		}

		Expr Present(Expr target) => target.Type.Nullable && target is not NonNull ? new NonNull(target, target.Type with { Nullable = false }) : target;

		switch (place)
		{
			case FieldRef { Target: { } target } field:
				return field with { Target = Hold(Present(target)) };
			case Call { IsGetter: true, Target: { } target, Arguments.Count: 0 } getter:
				return getter with { Target = Hold(Present(target)) };
			case Element element:
				var array = Hold(element.Array);
				return element with { Array = array, Index = Hold(element.Index) };
			case Name or FieldRef or Call { IsGetter: true, Target: null }:
				return place;
		}

		Report(at, "tuple", "A deconstruction writes a local, a parameter, a field, a property or an element of an array or a list.");
		return place;
	}

	/// <summary>
	/// Whether a place names the same place after a deconstruction's values are read as before, as C# finds it first: a
	/// member or an element of a local or a parameter at indices of locals, parameters and constants.
	/// </summary>
	private bool IsSteadyPlace(ExpressionSyntax place) => place switch
	{
		MemberAccessExpressionSyntax access => IsSteadyValue(access.Expression),
		ElementAccessExpressionSyntax element => IsSteadyValue(element.Expression) && element.ArgumentList.Arguments.All(argument => IsSteadyValue(argument.Expression)),
		_ => false,
	};

	private bool IsSteadyValue(ExpressionSyntax value) => Unwrap(value) switch
	{
		LiteralExpressionSyntax or ThisExpressionSyntax => true,
		IdentifierNameSyntax name => _model.GetSymbolInfo(name).Symbol is ILocalSymbol or IParameterSymbol { RefKind: RefKind.None },
		BinaryExpressionSyntax binary => IsSteadyValue(binary.Left) && IsSteadyValue(binary.Right),
		_ => false,
	};

	/// <summary>Whether an expression assigns, increments or decrements anything, which may be a local a place reads.</summary>
	private static bool WritesLocal(ExpressionSyntax values) => values.DescendantNodesAndSelf().Any(node =>
		node is AssignmentExpressionSyntax
		|| node.IsKind(SyntaxKind.PreIncrementExpression) || node.IsKind(SyntaxKind.PreDecrementExpression)
		|| node.IsKind(SyntaxKind.PostIncrementExpression) || node.IsKind(SyntaxKind.PostDecrementExpression));

	private Slot Declared(SingleVariableDesignationSyntax single)
	{
		var local = (ILocalSymbol)_model.GetDeclaredSymbol(single)!;
		if (IsBoxed(local))
			Report(single, "tuple", $"{local.Name} is declared by a deconstruction, so it is not passed as out.");
		return new Slot(local, null);
	}

	/// <summary>An element of a tuple, read from a tuple local's local for it or from a tuple object.</summary>
	private Expr TupleElement(ExpressionSyntax syntax, IFieldSymbol element)
	{
		var index = TupleIndex(element);
		var receiver = syntax is MemberAccessExpressionSyntax access ? Unwrap(access.Expression) : null;
		if (receiver is not null && IsTupleLocal(receiver))
			return new Name(ElementName((ILocalSymbol)_model.GetSymbolInfo(receiver).Symbol!, index), Map(element.Type, syntax));
		if (syntax is MemberBindingExpressionSyntax && _conditional is { Type: { Kind: Kind.Tuple, Elements: { } held } })
			return new TupleItem(_conditional, index, held[index]);
		if (receiver is MemberAccessExpressionSyntax { Name.Identifier.Text: "Key" } key && PairPart(key, "Key") is { Type: { Kind: Kind.Tuple, Elements: { } keyElements } } pairKey)
			return new TupleItem(pairKey, index, keyElements[index]);
		var reported = problems.Count;
		if (receiver is not null && LowerValue(receiver) is { Type: { Kind: Kind.Tuple, Elements: { } elements } } tuple)
			return new TupleItem(tuple, index, elements[index]);
		if (problems.Count > reported)
			return Zero;

		Report(syntax, "tuple", "An element of a tuple is read from a tuple local or from a tuple object.");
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

	/// <summary>
	/// <c>==</c> and <c>!=</c> of an int?, a uint?, a char?, a double?, a bool? or a nullable enum with a value of its
	/// type or another nullable one, which C# lifts: two nulls are equal, and null is not equal to a value. The output
	/// tests each nullable operand against null before it compares the values, as <c>k != null &amp;&amp; k == 2</c>,
	/// because Java's compare of a boxed number with a number unboxes null. So a nullable operand is read twice and
	/// has no side effect, or it is read into a local before the statement. Null for an operator that is not lifted, as
	/// a test against null is not.
	/// </summary>
	private Expr? LiftedEquality(BinaryExpressionSyntax binary, bool equal)
	{
		if (IsNullConstant(binary.Left) || IsNullConstant(binary.Right)
			|| (NullableValue(_model.GetTypeInfo(binary.Left).ConvertedType) is null && NullableValue(_model.GetTypeInfo(binary.Right).ConvertedType) is null))
			return null;
		Expr Operand(ExpressionSyntax operand) =>
			NullableValue(_model.GetTypeInfo(operand).Type) is not null ? HeldOnce(operand, "An operand of a lifted == or !=") : LowerValue(operand);
		var left = Operand(binary.Left);
		var right = Operand(binary.Right);
		var none = new NullLiteral(new IrType(Kind.Object, Nullable: true));
		static Expr Value(Expr value) => value.Type.IsNullableValue ? new NonNull(value, value.Type with { Nullable = false }) : value;
		Expr IsNull(Expr value) => new Binary(BinaryOp.Equal, value, none, false, IrType.Bool);
		Expr HasValue(Expr value) => new Binary(BinaryOp.NotEqual, value, none, false, IrType.Bool);
		var compared = new Binary(equal ? BinaryOp.Equal : BinaryOp.NotEqual, Value(left), Value(right), false, IrType.Bool);
		return (left.Type.IsNullableValue, right.Type.IsNullableValue) switch
		{
			(true, true) when equal => new Conditional(IsNull(left), IsNull(right), And(HasValue(right), compared), IrType.Bool),
			(true, true) => new Conditional(IsNull(left), HasValue(right), Or(IsNull(right), compared), IrType.Bool),
			(true, false) => equal ? And(HasValue(left), compared) : Or(IsNull(left), compared),
			(false, true) => equal ? And(HasValue(right), compared) : Or(IsNull(right), compared),
			_ => compared,
		};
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
	/// <c>a == b</c>, <c>a != b</c> or <c>a.Equals(b)</c> of a record or a readonly struct, which compares their fields, and
	/// <c>object.Equals(a, b)</c> of such values or of objects of a class that overrides Equals. A record compared with
	/// the null literal is compared as a reference is. When either may be null, the output tests it for null before it calls
	/// equals, as C# does: two nulls are equal, and a null is not equal to an object.
	/// </summary>
	private Expr ValueEquality(ExpressionSyntax left, ExpressionSyntax right, bool equal, SyntaxNode at)
	{
		var lowered = LowerValue(left);
		var other = LowerValue(right);
		if ((lowered.Type.Nullable && !IsPure(left)) || (other.Type.Nullable && !IsPure(right)))
			Report(at, "record", "A value that may be null is tested for null and compared, so it is written twice in the output and has no side effect.");
		Expr test = new ValueEquals(NonNullOf(lowered), NonNullOf(other));
		if (other.Type.Nullable)
			test = new Binary(BinaryOp.And, new Binary(BinaryOp.NotEqual, other, new NullLiteral(other.Type), false, IrType.Bool), test, false, IrType.Bool);
		if (lowered.Type.Nullable)
		{
			Expr bothNull = other.Type.Nullable ? new Binary(BinaryOp.Equal, other, new NullLiteral(other.Type), false, IrType.Bool) : new Literal(false, IrType.Bool);
			test = new Conditional(new Binary(BinaryOp.Equal, lowered, new NullLiteral(lowered.Type), false, IrType.Bool), bothNull, test, IrType.Bool);
		}

		return equal ? test : new Unary(UnaryOp.Not, test, false, IrType.Bool);
	}

	private static Expr NonNullOf(Expr value) => value.Type.Nullable ? new NonNull(value, value.Type with { Nullable = false }) : value;

	private bool IsNullConstant(ExpressionSyntax syntax) => _model.GetConstantValue(syntax) is { HasValue: true, Value: null };

	// Structs that are not readonly

	/// <summary>
	/// The value at a place where C# copies a struct: an assignment, a local's value, a field's initializer, an argument
	/// passed by value, an element of an array with elements, a member of an object initializer and a return. The output
	/// holds a struct that is not readonly as one object, so it copies a value that another place holds.
	/// </summary>
	private Expr LowerCopy(ExpressionSyntax value) => Copied(value, LowerValue(value));

	/// <summary>
	/// A value where C# copies it. A <c>ref</c> that a ref return gives is not copied, and the value of a call of a member
	/// that returns a ref is, because the callee gives its element, where a callee that returns a value copied it.
	/// </summary>
	private Expr Copied(ExpressionSyntax syntax, Expr lowered) =>
		Unwrap(syntax) is RefExpressionSyntax ? lowered : Copied(_model.GetTypeInfo(syntax).Type, lowered, syntax, ReturnsRef(syntax));

	/// <summary>Whether an expression is a call or an element of a member that returns a ref.</summary>
	private bool ReturnsRef(ExpressionSyntax syntax) =>
		_model.GetSymbolInfo(Unwrap(syntax)).Symbol is IMethodSymbol { ReturnsByRef: true } or IMethodSymbol { ReturnsByRefReadonly: true }
			or IPropertySymbol { ReturnsByRef: true } or IPropertySymbol { ReturnsByRefReadonly: true };

	/// <summary>A value of the C# type <paramref name="type"/> where C# copies it, as <see cref="LowerCopy"/> gives it.</summary>
	private Expr Copied(ITypeSymbol? type, Expr lowered, SyntaxNode syntax, bool byRef = false)
	{
		if (IsFresh(lowered) && !byRef)
			return lowered;
		if (type is ITypeParameterSymbol { HasValueTypeConstraint: true } parameter)
		{
			Report(syntax, "struct-copy", $"This copies a value of {parameter.Name}, a type parameter constrained to struct, and the output has no copy of a type parameter's value. Pass it by ref.");
			return lowered;
		}

		if (InlineArrayElement(type) is not null)
		{
			Report(syntax, "struct-copy", "An inline array is read and written by its elements, and a copy of it whole has no lowering.");
			return lowered;
		}

		if (MayHoldStruct(type))
			return new Intrinsic(IntrinsicKind.CopyValue, [lowered], lowered.Type);
		return IsCopiedStruct(type) ? StructCopy(type, lowered, syntax) : lowered;
	}

	/// <summary>
	/// The copy of a struct of the C# type <paramref name="type"/> that is not readonly, as <see cref="CopyCall"/> gives it.
	/// A struct that holds an inline array is refused with the rule <c>struct-copy</c>, because its copy would share the
	/// array.
	/// </summary>
	private Expr StructCopy(ITypeSymbol? type, Expr value, SyntaxNode at)
	{
		if (HoldsInlineArray(type))
			Report(at, "struct-copy", $"This copies the struct {type!.Name}, which holds an inline array, and the copy would share the array in the output, where C# copies its elements. Pass it by ref.");
		return CopyCall(value);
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
	/// of a struct that it cannot change: a readonly field, the loop's local of foreach, an <c>in</c> or <c>ref readonly</c>
	/// parameter, <c>this</c> in a readonly member, or the value of an auto-property, which the output holds as a field. So
	/// does the output.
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
			ElementAccessExpressionSyntax element => element.Expression,
			_ => null,
		};
		return IsUnchangeable(target, syntax) ? StructCopy(member.ContainingType, receiver, syntax) : receiver;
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
			case IParameterSymbol parameter:
				return parameter.RefKind is RefKind.In or RefKind.RefReadOnlyParameter;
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
	/// The zero of a struct of the sources, which is <c>new S()</c>, whose fields hold their zeros. A struct with
	/// constructors makes it with the constructor without parameters that the output gives it. Null for a struct that
	/// declares a constructor without parameters, whose zero the output has no form of.
	/// </summary>
	private Expr? ZeroOf(ITypeSymbol type, SyntaxNode at) =>
		InlineArrayElement(type) is { } inline ? new NewArray(new Literal(inline.Length, IrType.Int), Map(type, at))
		: IsReplacedStruct(type) ? StructZero(type, at)
		: type is INamedTypeSymbol named && IsSourceStruct(named) && HasZero(named)
			? new New(Owner(named, at), [], [], Map(named, at) with { Nullable = false })
			: null;

	/// <summary>The zero of a struct, as <c>default</c> and an array's elements hold it, which the rule <c>struct</c> refuses for a struct that declares a constructor without parameters.</summary>
	private Expr ZeroOrRefuse(ITypeSymbol type, SyntaxNode at)
	{
		if (ZeroOf(type, at) is { } zero)
			return zero;
		Report(at, "struct", $"{type.Name} declares a constructor without parameters, which new {type.Name}() runs, so its zero, which default and a new array hold, has no form in the output.");
		return Zero;
	}

	/// <summary>
	/// Refuses an assignment of a whole struct to a ref parameter. C# writes the caller's struct, and the parameter in the
	/// output holds the caller's object, which the assignment would replace in the callee only.
	/// </summary>
	private void RefuseRefAssignment(AssignmentExpressionSyntax assignment)
	{
		if (_model.GetSymbolInfo(Unwrap(assignment.Left)).Symbol is IParameterSymbol { RefKind: RefKind.Ref } parameter && !IsBoxedParameter(parameter))
			Report(assignment, "struct-copy", $"This assigns the whole struct of the ref parameter {parameter.Name}, which the output has no lowering of. Assign its fields.");
		if (_model.GetSymbolInfo(Unwrap(assignment.Left)).Symbol is ILocalSymbol { IsRef: true } local && IsCopiedStruct(local.Type))
			Report(assignment, "struct-copy", $"This assigns the whole struct of the ref local {local.Name}, which the output has no lowering of. Assign its fields.");
	}

	/// <summary>
	/// Whether a type is a type parameter of the sources, not constrained to class or to struct, that a struct that is not
	/// readonly is the type argument of, directly or through another type parameter. Its generic code copies its values
	/// where C# copies them, with the feature struct_value, which tells such a struct from another value.
	/// </summary>
	private bool MayHoldStruct(ITypeSymbol? type) =>
		type is ITypeParameterSymbol { HasValueTypeConstraint: false, HasReferenceTypeConstraint: false } parameter
		&& StructArguments().Parameters.Contains(parameter.OriginalDefinition);

	/// <summary>Whether elements of a type are copied one by one where C# copies them: a struct that is not readonly, or a type parameter that may hold one.</summary>
	private bool IsCopiedElement(ITypeSymbol type) => IsCopiedStruct(type) || MayHoldStruct(type);

	/// <summary>A struct that is not readonly as a refusal names it, or a type parameter that may hold one.</summary>
	private static string StructText(ITypeSymbol type) =>
		type is ITypeParameterSymbol ? $"{type.Name}, a type parameter that a struct that is not readonly is the type argument of," : $"the struct {type.Name}";

	/// <summary>Whether a struct is the type argument of a type parameter of the sources, so it has the mark of the feature struct_value.</summary>
	private bool IsStructArgument(INamedTypeSymbol type) => IsCopiedStruct(type) && StructArguments().Structs.Contains(type.OriginalDefinition);

	/// <summary>The interface of the feature struct_value, which marks a struct that a type parameter may hold.</summary>
	private static readonly TypeReference StructValueMark = new(Feature.ClassName(Feature.StructValue), Feature.StructValue, false, Feature: Feature.StructValue, IsInterface: true);

	private (HashSet<ITypeParameterSymbol> Parameters, HashSet<ITypeSymbol> Structs)? _structArguments;

	/// <summary>
	/// The type parameters of the sources that may hold a struct that is not readonly, and the structs that are the type
	/// arguments of a type parameter of the sources, from each generic name, call and implicit creation of every unit.
	/// </summary>
	private (HashSet<ITypeParameterSymbol> Parameters, HashSet<ITypeSymbol> Structs) StructArguments()
	{
		if (_structArguments is { } known)
			return known;
		var pairs = new List<(ITypeParameterSymbol Parameter, ITypeSymbol Argument)>();
		void Of(INamedTypeSymbol? type)
		{
			for (var at = type; at is not null; at = at.ContainingType)
				pairs.AddRange(at.TypeParameters.Zip(at.TypeArguments));
		}

		foreach (var tree in compilations.Trees)
		{
			var model = Model(tree);
			foreach (var node in tree.GetRoot().DescendantNodes())
			{
				var symbol = node switch
				{
					GenericNameSyntax name => model.GetSymbolInfo(name).Symbol,
					InvocationExpressionSyntax invocation => model.GetSymbolInfo(invocation).Symbol,
					ImplicitObjectCreationExpressionSyntax creation => model.GetTypeInfo(creation).Type,
					_ => null,
				};
				if (symbol is IMethodSymbol method)
				{
					pairs.AddRange(method.TypeParameters.Zip(method.TypeArguments));
					Of(method.ContainingType);
				}
				else
				{
					Of(symbol as INamedTypeSymbol);
				}
			}
		}

		var parameters = new HashSet<ITypeParameterSymbol>(SymbolEqualityComparer.Default);
		var structs = new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default);
		var sourced = pairs.Where(pair => IsSource(pair.Parameter)).Select(pair => (Parameter: pair.Parameter.OriginalDefinition, pair.Argument)).ToList();
		foreach (var (parameter, argument) in sourced.Where(pair => IsCopiedStruct(pair.Argument)))
		{
			parameters.Add(parameter);
			structs.Add(argument.OriginalDefinition);
		}

		for (var grown = true; grown;)
		{
			grown = false;
			foreach (var (parameter, argument) in sourced)
				grown |= argument is ITypeParameterSymbol held && parameters.Contains(held.OriginalDefinition) && parameters.Add(parameter);
		}

		_structArguments = (parameters, structs);
		return (parameters, structs);
	}

	// Numbers

	/// <summary>
	/// A value widened as C# widens it implicitly: an int or a char to a long, a uint or a double, a uint to a long or a
	/// double, a long to a double, a uint and a constant int to a ulong, a ulong to a double, an int, a long, a uint or a
	/// ulong to a BigInteger, and an int, a char, a uint or a long to a decimal. A constant is widened where it is written.
	/// </summary>
	private Expr Widen(Expr value, ITypeSymbol? converted, SyntaxNode at)
	{
		var unwrapped = converted is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T, TypeArguments: [var inner] } ? inner : converted;
		if (IsDecimal(unwrapped) && value.Type.Kind is Kind.Int or Kind.Char or Kind.UInt or Kind.Long)
			return WidenToDecimal(value, at);
		if (IsDecimal(unwrapped) && value.Type.Kind == Kind.ULong)
		{
			Report(at, "expression", "A ulong as a decimal has no lowering. A decimal is made from an int or a long, a constant, or decimal.Parse.");
			return value;
		}

		var target = Primitive(unwrapped);
		Conversion? conversion = (value.Type.Kind, target) switch
		{
			(Kind.Int or Kind.Char, Kind.Double) => Conversion.IntToDouble,
			(Kind.Long, Kind.Double) => Conversion.LongToDouble,
			(Kind.UInt, Kind.Double) => Conversion.UIntToDouble,
			(Kind.Int or Kind.Char, Kind.Long) => Conversion.IntToLong,
			(Kind.UInt, Kind.Long) => Conversion.UIntToLong,
			(Kind.Int or Kind.Char, Kind.UInt) => Conversion.IntToUInt,
			(Kind.Int or Kind.Char, Kind.ULong) => Conversion.IntToULong,
			(Kind.UInt, Kind.ULong) => Conversion.UIntToULong,
			(Kind.ULong, Kind.Double) => Conversion.ULongToDouble,
			(Kind.Int or Kind.Char, Kind.BigInteger) => Conversion.IntToBigInteger,
			(Kind.Long, Kind.BigInteger) => Conversion.LongToBigInteger,
			(Kind.UInt, Kind.BigInteger) => Conversion.UIntToBigInteger,
			(Kind.ULong, Kind.BigInteger) => Conversion.ULongToBigInteger,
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
			(Literal { Value: int number }, Kind.ULong) when number >= 0 => new Literal((ulong)number, type),
			(Literal { Value: char unit }, Kind.ULong) => new Literal((ulong)unit, type),
			(Literal { Value: uint number }, Kind.ULong) => new Literal((ulong)number, type),
			_ => new Convert(widening, value, type),
		};
	}

	/// <summary>
	/// The conversion that wraps an int to an <c>sbyte</c>, a <c>byte</c>, a <c>short</c> or a <c>ushort</c>, or null for
	/// another type.
	/// </summary>
	private static Conversion? Narrowing(ITypeSymbol? type) => type?.SpecialType switch
	{
		SpecialType.System_SByte => Conversion.IntToSByte,
		SpecialType.System_Byte => Conversion.IntToByte,
		SpecialType.System_Int16 => Conversion.IntToShort,
		SpecialType.System_UInt16 => Conversion.IntToUShort,
		_ => null,
	};

	/// <summary>The least and the greatest value of an integer type an int holds, or null for another type.</summary>
	private static (int Min, int Max)? IntRange(ITypeSymbol? type) => type?.SpecialType switch
	{
		SpecialType.System_SByte => (sbyte.MinValue, sbyte.MaxValue),
		SpecialType.System_Byte => (byte.MinValue, byte.MaxValue),
		SpecialType.System_Int16 => (short.MinValue, short.MaxValue),
		SpecialType.System_UInt16 => (ushort.MinValue, ushort.MaxValue),
		SpecialType.System_Int32 => (int.MinValue, int.MaxValue),
		_ => null,
	};

	/// <summary>
	/// The conversion that wraps an int to the type of the value, an <c>sbyte</c>, a <c>byte</c>, a <c>short</c>, a
	/// <c>ushort</c> or an enum of byte, or null.
	/// </summary>
	private Conversion? Narrowing(ExpressionSyntax syntax) => Narrowing(Underlying(_model.GetTypeInfo(syntax).Type));

	/// <summary>The type of an enum's values, or the type itself.</summary>
	private static ITypeSymbol? Underlying(ITypeSymbol? type) => type is INamedTypeSymbol { EnumUnderlyingType: { } underlying } ? underlying : type;

	/// <summary>
	/// <c>++</c>, <c>--</c> or a compound assignment of an sbyte, a byte, a short or a ushort, which C# computes as an int
	/// and wraps to 8 or 16 bits: an assignment of the wrapped value, which reads the target again, so it has no side effect. Its value is the
	/// value assigned, so a postfix step is a statement of its own.
	/// </summary>
	private Expr Narrowed(ExpressionSyntax syntax, ExpressionSyntax targetSyntax, Expr target, BinaryOp op, Expr value, bool isPrefix)
	{
		if (!isPrefix && !IsEffect(syntax))
			Report(syntax, "expression", "x++ and x-- of an sbyte, a byte, a short or a ushort are a statement of their own, or ++x and --x, because the output assigns the wrapped value.");
		if (!IsPure(targetSyntax))
			Report(targetSyntax, "expression", "The target of this assignment is written twice in the output, so it has no side effect.");
		var wrapped = new Convert(Narrowing(targetSyntax)!.Value, new Binary(op, target, value, false, IrType.Int), IrType.Int);
		return new Assign(target, wrapped, IrType.Int, HasPlace(target) ? PlaceOf(syntax) : null);
	}

	/// <summary>
	/// An explicit cast between the numbers of the subset, or of a nullable value to its value. A cast of a lambda to a
	/// delegate type is the lambda.
	/// </summary>
	private Expr LowerCast(CastExpressionSyntax cast)
	{
		if (LowerClone(cast) is { } clone)
			return clone;
		if (Unwrap(cast.Expression) is CollectionExpressionSyntax && _model.GetTypeInfo(cast).Type is IArrayTypeSymbol)
			return LowerValue(cast.Expression);
		var castType = _model.GetTypeInfo(cast).Type;
		var fromType = _model.GetTypeInfo(cast.Expression).Type;
		if (castType is INamedTypeSymbol { TypeKind: TypeKind.Delegate } && Unwrap(cast.Expression) is AnonymousFunctionExpressionSyntax)
			return LowerValue(cast.Expression);
		if (castType is ITypeParameterSymbol parameter && !IsHierarchyType(fromType))
		{
			Report(
				cast, "expression",
				$"A cast to the type parameter {parameter.Name} has no lowering, because Java and TypeScript erase a type argument, so they cannot check it as .NET does. Hold the value in a field or a local of {parameter.Name}, or of a class of the sources.");
			return Zero;
		}

		var operand = LowerValue(cast.Expression);
		if (LowerObjectCast(cast, operand) is { } converted)
			return converted;
		if (LowerListCast(cast, operand) is { } list)
			return list;
		if (LowerDecimalCast(cast, operand) is { } decimalCast)
			return decimalCast;
		if (NullableValue(castType) is { } nullable)
		{
			var widened = Widen(operand, castType, cast);
			return widened.Type.Kind == nullable ? widened with { Type = widened.Type with { Nullable = true } } : Refused();
		}

		if (operand.Type.IsNullableValue)
			operand = new NonNull(operand, operand.Type with { Nullable = false });
		if (castType?.SpecialType == SpecialType.System_Single)
			return FloatCast(cast, operand);
		var target = Primitive(castType);
		if (Narrowing(Underlying(castType)) is { } narrowing)
		{
			// An int of a type whose values the cast's type holds, as a byte cast to a short, is the same int.
			if (IntRange(Underlying(_model.GetTypeInfo(cast.Expression).Type)) is { } from && IntRange(Underlying(castType)) is { } to && from.Min >= to.Min && from.Max <= to.Max)
				return operand;
			return operand.Type.Kind switch
			{
				Kind.Int or Kind.Char or Kind.UInt => new Convert(narrowing, operand, IrType.Int),
				Kind.Long => new Convert(narrowing, new Convert(Conversion.LongToInt, operand, IrType.Int), IrType.Int),
				Kind.ULong => new Convert(narrowing, new Convert(Conversion.ULongToInt, operand, IrType.Int), IrType.Int),
				Kind.Double when narrowing != Conversion.IntToSByte => new Convert(Conversion.DoubleToInt, operand, IrType.Int),
				_ => Refused(),
			};
		}

		if ((operand.Type.Kind, target) is (Kind.Int, Kind.Int) or (Kind.Long, Kind.Long) or (Kind.UInt, Kind.UInt) or (Kind.ULong, Kind.ULong) or (Kind.Double, Kind.Double)
			or (Kind.Char, Kind.Char) or (Kind.Char, Kind.Int) or (Kind.BigInteger, Kind.BigInteger))
			return operand;
		Conversion? conversion = (operand.Type.Kind, target) switch
		{
			(Kind.Int or Kind.Char, Kind.Double) => Conversion.IntToDouble,
			(Kind.Double, Kind.Int) => Conversion.DoubleToInt,
			(Kind.Int or Kind.UInt, Kind.Char) => Conversion.IntToChar,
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
			(Kind.Int or Kind.Char, Kind.ULong) => Conversion.IntToULong,
			(Kind.Long, Kind.ULong) => Conversion.LongToULong,
			(Kind.UInt, Kind.ULong) => Conversion.UIntToULong,
			(Kind.ULong, Kind.Int) => Conversion.ULongToInt,
			(Kind.ULong, Kind.UInt) => Conversion.ULongToUInt,
			(Kind.ULong, Kind.Long) => Conversion.ULongToLong,
			(Kind.ULong, Kind.Double) => Conversion.ULongToDouble,
			(Kind.Int or Kind.Char, Kind.BigInteger) => Conversion.IntToBigInteger,
			(Kind.Long, Kind.BigInteger) => Conversion.LongToBigInteger,
			(Kind.UInt, Kind.BigInteger) => Conversion.UIntToBigInteger,
			(Kind.ULong, Kind.BigInteger) => Conversion.ULongToBigInteger,
			(Kind.BigInteger, Kind.Int) => Conversion.BigIntegerToInt,
			(Kind.BigInteger, Kind.Long) => Conversion.BigIntegerToLong,
			_ => null,
		};
		if (conversion is { } known)
			return new Convert(known, operand, new IrType(target));
		if ((operand.Type.Kind, target) is (Kind.Long, Kind.Char))
			return new Convert(Conversion.IntToChar, new Convert(Conversion.LongToInt, operand, IrType.Int), IrType.Char);
		return Refused();

		Expr Refused()
		{
			Report(cast, "expression", $"A cast to {cast.Type} has no lowering.");
			return Zero;
		}
	}

	/// <summary>
	/// <c>(float)x</c> of a double or an int whose value C# converts back to a double, as an argument of a double, an
	/// element of a tuple of doubles or the operand of <c>(double)</c> is: the double rounded to the nearest float. A
	/// float that stays one is refused, because the subset has no float.
	/// </summary>
	private Expr FloatCast(CastExpressionSyntax cast, Expr operand)
	{
		SyntaxNode outer = cast;
		while (outer.Parent is ParenthesizedExpressionSyntax parenthesized)
			outer = parenthesized;
		var toDouble = _model.GetTypeInfo(cast).ConvertedType?.SpecialType == SpecialType.System_Double
			|| (outer.Parent is CastExpressionSyntax wider && _model.GetTypeInfo(wider).Type?.SpecialType == SpecialType.System_Double);
		if (!toDouble || operand.Type.Kind is not (Kind.Double or Kind.Int))
		{
			Report(cast, "expression", "A cast to float is of a double or an int whose value converts back to a double, as (double)(float)x is. A float that stays one has no lowering, because the subset has no float. Keep the value a double.");
			return Zero;
		}

		var value = operand.Type.Kind == Kind.Int ? new Convert(Conversion.IntToDouble, operand, IrType.Double) : operand;
		return new Intrinsic(IntrinsicKind.FloatRound, [value], IrType.Double);
	}
}
