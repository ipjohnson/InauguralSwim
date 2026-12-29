using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Text;

namespace InauguralSwim;

/// <summary>
/// The front end's part for whether a caller may read the array or the string of a returned span from the field of
/// <c>this</c> that the member sliced. The caller reads the field after the call, so nothing may put another array or
/// string in it after the member takes the slice.
/// </summary>
internal sealed partial class Lowerer
{
	/// <summary>
	/// A field or an auto-property of <c>this</c> whose assignment the analysis looks for. With <paramref name="AnyPart"/>,
	/// a span field that is assigned a slice of itself counts too, which leaves its array and moves its offset.
	/// </summary>
	private readonly record struct Watched(ISymbol Member, bool AnyPart = false);

	// The receivers that HoldReceiver read into a local, by their expression, while SpanCall lowers their calls.
	private readonly Dictionary<ExpressionSyntax, Expr> _heldReceivers = [];

	/// <summary>
	/// Reads the receiver of a call that returns a slice of a field into a local, because the output writes the receiver in
	/// the call and again to read the field: one with a side effect, and one that a member which assigns or calls may
	/// change, as <c>holder.Lexer.Take(holder)</c> does. <c>this</c> and a local that no lambda changes stay as they are.
	/// </summary>
	private void HoldReceiver(ExpressionSyntax call, ISymbol member, Root root, List<Stmt>? into)
	{
		if (into is null || ReceiverOf(call) is not { } receiver || member.IsStatic || root.Kind is not (RootKind.Field or RootKind.ArrayField)
			|| Unwrap(receiver) is ThisExpressionSyntax or BaseExpressionSyntax)
			return;
		var isStable = _model.GetSymbolInfo(Unwrap(receiver)).Symbol switch
		{
			ILocalSymbol local => !IsHeld(local),
			IParameterSymbol { RefKind: RefKind.None } parameter => !IsPrimaryParameter(parameter) && !IsHeld(parameter),
			_ => false,
		};
		if (isStable || (IsPure(receiver) && ReadsOnly(member)))
			return;
		var value = LowerValue(receiver);
		var held = new Name(Fresh("s"), value.Type);
		into.Add(new Declare(held.Identifier, held.Type, value));
		_heldReceivers[receiver] = held;
	}

	private static ExpressionSyntax? ReceiverOf(ExpressionSyntax call) => call switch
	{
		InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access } => access.Expression,
		MemberAccessExpressionSyntax access => access.Expression,
		ElementAccessExpressionSyntax access => access.Expression,
		_ => null,
	};

	/// <summary>A receiver of a call, or the local that <see cref="HoldReceiver"/> read it into.</summary>
	private Expr LowerReceiver(ExpressionSyntax receiver) => _heldReceivers.TryGetValue(receiver, out var held) ? held : LowerValue(receiver);

	/// <summary>
	/// Whether an argument of a slice, which is read into a local before the statement, may replace the field that the slice
	/// is of. C# reads the field first. A span that is not a field of <c>this</c> is one that any call of the sources may replace.
	/// </summary>
	private bool MayReplaceSource(ExpressionSyntax argument, ExpressionSyntax? source)
	{
		if (source is not null && IsOnThis(Unwrap(source)) && _model.GetSymbolInfo(Unwrap(source)).Symbol is (IFieldSymbol or IPropertySymbol) and { } field && IsHeldMember(field))
		{
			var watched = new Watched(field, AnyPart: true);
			return MayBeReplaced(watched) && MayReplace(argument.Parent!, [argument.Span], watched, _model, new HashSet<ISymbol>(SymbolEqualityComparer.Default));
		}

		return argument.DescendantNodesAndSelf().OfType<ExpressionSyntax>().Any(node => CalledBy(node, _model) is { } called
			&& (called is IMethodSymbol { MethodKind: MethodKind.DelegateInvoke } || (IsSource(called) && !(called is IPropertySymbol property && IsAuto(property)))));
	}

	/// <summary>A part of a span that reads a field, read into a local before an argument of its slice that may assign the field.</summary>
	private Expr HoldField(Expr part)
	{
		if (part is not (FieldRef or Coalesce or Cast { Operand: FieldRef } or Length { Operand: FieldRef or Coalesce }))
			return part;
		var held = new Name(Fresh("h"), part.Type);
		_before!.Add(new Declare(held.Identifier, held.Type, part));
		return held;
	}

	/// <summary>
	/// Whether a member that returns a slice of a field of <c>this</c>, or anything it calls, may put another array or
	/// string in the field after it takes the slice and before it returns. A method of a struct that is not readonly runs on
	/// a copy where C# makes one, whose field the caller does not read, so for a string any assignment in it counts.
	/// </summary>
	private bool MayReplaceRoot(ISymbol member, Root root)
	{
		if (HeldMember(member.ContainingType.OriginalDefinition, root.Field!) is not { } field)
			return true;
		var watched = new Watched(field);
		if (!MayBeReplaced(watched))
			return false;
		var declaration = member.DeclaringSyntaxReferences[0].GetSyntax();
		var model = Model(declaration.SyntaxTree);
		var visited = new HashSet<ISymbol>(SymbolEqualityComparer.Default) { member };
		if (root.IsText && IsCopiedStruct(member.ContainingType) && MayReplace(declaration, [declaration.FullSpan], watched, model, visited))
			return true;
		return RegionsAfterSlices(declaration, field, root, model) is { Count: > 0 } regions && MayReplace(declaration, regions, watched, model, visited);
	}

	/// <summary>
	/// Whether anything but the construction of its object assigns a field or an auto-property, or whole structs of its
	/// type. A member that code outside its type may assign counts as assigned.
	/// </summary>
	private bool MayBeReplaced(Watched watched)
	{
		var field = watched.Member;
		var isReadOnly = field is IFieldSymbol { IsReadOnly: true } or IPropertySymbol { SetMethod: null };
		var writer = field is IPropertySymbol { SetMethod: { } set } ? set.DeclaredAccessibility : field.DeclaredAccessibility;
		if (!isReadOnly && writer != Accessibility.Private)
			return true;
		if (isReadOnly && !field.ContainingType.IsValueType)
			return false;
		return field.ContainingType.DeclaringSyntaxReferences.Any(reference =>
		{
			var type = reference.GetSyntax();
			var model = Model(type.SyntaxTree);
			return type.DescendantNodes().OfType<ExpressionSyntax>().Any(node => IsReplaced(node, watched, model)
				&& !(node.FirstAncestorOrSelf<AssignmentExpressionSyntax>() is { } assignment && IsConstruction(assignment, field, model)
					&& !assignment.Ancestors().Any(ancestor => ancestor is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax)));
		});
	}

	/// <summary>
	/// The parts of a member's body that may run after it takes a slice of the field: the rest of the expression that
	/// returns one and the finally clauses around it, and what follows a span local that receives one, with the loops around
	/// it.
	/// </summary>
	private List<TextSpan> RegionsAfterSlices(SyntaxNode declaration, ISymbol field, Root root, SemanticModel model)
	{
		var regions = new List<TextSpan>();
		var jumps = declaration.DescendantNodes().Any(node => node is LabeledStatementSyntax);
		foreach (var slice in declaration.DescendantNodes().OfType<ExpressionSyntax>().Where(node => IsFieldOrSlice(node, field, root, model)))
		{
			SyntaxNode child = slice;
			for (var node = slice.Parent; node is not null && child != declaration; child = node, node = node.Parent)
			{
				if (node is ReturnStatementSyntax or ArrowExpressionClauseSyntax)
				{
					regions.Add(TextSpan.FromBounds(slice.Span.End, node.Span.End));
					regions.AddRange(node.Ancestors().TakeWhile(ancestor => ancestor != declaration).OfType<TryStatementSyntax>()
						.Where(around => around.Finally is { } last && !last.Span.Contains(slice.Span)).Select(around => around.Finally!.Span));
					break;
				}

				if (IsSpanLocal(node, child, model))
				{
					regions.Add(jumps ? declaration.Span : TextSpan.FromBounds(slice.Span.End, declaration.Span.End));
					regions.AddRange(node.Ancestors().TakeWhile(ancestor => ancestor != declaration)
						.Where(ancestor => ancestor is WhileStatementSyntax or DoStatementSyntax or ForStatementSyntax or CommonForEachStatementSyntax).Select(loop => loop.Span));
					break;
				}
			}
		}

		return regions;
	}

	/// <summary>Whether an expression is the field of <c>this</c>, or a call or a getter of <c>this</c> that returns a slice of it.</summary>
	private bool IsFieldOrSlice(ExpressionSyntax node, ISymbol field, Root root, SemanticModel model)
	{
		var name = node is InvocationExpressionSyntax invocation ? invocation.Expression : node;
		if (!(node is ElementAccessExpressionSyntax { Expression: ThisExpressionSyntax } || IsOnThis(name)))
			return false;
		var symbol = model.GetSymbolInfo(node).Symbol;
		if (symbol is null || SymbolEqualityComparer.Default.Equals(symbol.OriginalDefinition, field.OriginalDefinition))
			return symbol is not null;
		return ((node is InvocationExpressionSyntax && symbol is IMethodSymbol { MethodKind: MethodKind.Ordinary, IsStatic: false } method && IsSource(method) && IsSpan(method.ReturnType))
				|| (symbol is IPropertySymbol { IsStatic: false } property && IsSource(property) && IsSpan(property.Type) && !IsAuto(property)))
			&& RootOf(symbol) == root;
	}

	/// <summary>Whether <paramref name="child"/> is the value that a declaration or an assignment gives a span local.</summary>
	private static bool IsSpanLocal(SyntaxNode node, SyntaxNode child, SemanticModel model) => node switch
	{
		VariableDeclaratorSyntax variable => model.GetDeclaredSymbol(variable) is ILocalSymbol local && IsSpan(local.Type),
		AssignmentExpressionSyntax assignment => child == assignment.Right && model.GetSymbolInfo(assignment.Left).Symbol is ILocalSymbol local && IsSpan(local.Type),
		_ => false,
	};

	/// <summary>
	/// Whether code in the regions of a declaration, or what it calls, may replace the field. A call that the sources do not
	/// fix, of a delegate or a virtual member, may, and so may one of .NET that takes an object which could call back.
	/// </summary>
	private bool MayReplace(SyntaxNode declaration, List<TextSpan> regions, Watched watched, SemanticModel model, HashSet<ISymbol> visited)
	{
		bool Runs(ISymbol? called) => called is not null && MayReplace(called, watched, visited);
		return declaration.DescendantNodes().Where(node => regions.Any(region => region.Contains(node.Span))).Any(node => node switch
		{
			CommonForEachStatementSyntax loop => model.GetForEachStatementInfo(loop) is var info
				&& (Runs(info.GetEnumeratorMethod) || Runs(info.MoveNextMethod) || Runs(info.CurrentProperty) || Runs(info.DisposeMethod)),
			UsingStatementSyntax => true,
			LocalDeclarationStatementSyntax { UsingKeyword.RawKind: not (int)SyntaxKind.None } => true,
			ExpressionSyntax expression => IsReplaced(expression, watched, model) || Runs(CalledBy(expression, model)) || Runs(model.GetConversion(expression).MethodSymbol),
			_ => false,
		});
	}

	/// <summary>The method or the property that an expression calls, or null for a name that an invocation around it calls and for any other.</summary>
	private static ISymbol? CalledBy(ExpressionSyntax expression, SemanticModel model) =>
		model.GetSymbolInfo(expression).Symbol switch
		{
			IMethodSymbol method when expression is not (SimpleNameSyntax or MemberAccessExpressionSyntax) => method,
			IPropertySymbol property => property,
			_ => null,
		};

	private bool MayReplace(ISymbol called, Watched watched, HashSet<ISymbol> visited)
	{
		if (called is IMethodSymbol { MethodKind: MethodKind.DelegateInvoke })
			return true;
		var owner = called.ContainingType;
		if (!IsSource(called))
		{
			// An implicit constructor of the sources runs the initializers of a new object.
			if (owner is null || IsSource(owner))
				return called is IMethodSymbol { MethodKind: not MethodKind.Constructor } && owner is not { TypeKind: TypeKind.Enum };
			var parameters = called switch
			{
				IMethodSymbol method => method.Parameters,
				IPropertySymbol property => property.Parameters,
				_ => [],
			};
			return !(called.IsStatic || IsInert(owner)) || parameters.Any(parameter => !IsInert(parameter.Type));
		}

		if (called is IPropertySymbol auto && IsAuto(auto))
			return false;
		if (called.IsAbstract || ((called.IsVirtual || called.IsOverride) && !called.IsSealed && !owner.IsSealed))
			return true;
		called = called.OriginalDefinition;
		if (!visited.Add(called))
			return false;
		return called.DeclaringSyntaxReferences.Select(reference => reference.GetSyntax()).Where(syntax => syntax is not TypeDeclarationSyntax)
			.Any(syntax => MayReplace(syntax, [syntax.FullSpan], watched, Model(syntax.SyntaxTree), visited));
	}

	/// <summary>
	/// Whether a value of a type of .NET calls no code of the sources: a number, a string, a type of .NET that is no
	/// delegate, interface or object, and a list, an array or a span of such.
	/// </summary>
	private static bool IsInert(ITypeSymbol type) => type switch
	{
		IArrayTypeSymbol array => IsInert(array.ElementType),
		INamedTypeSymbol { TypeKind: TypeKind.Enum } => true,
		INamedTypeSymbol { TypeKind: TypeKind.Delegate } or { SpecialType: SpecialType.System_Object } => false,
		INamedTypeSymbol { TypeKind: TypeKind.Interface } face => face.Name == "IFormatProvider",
		INamedTypeSymbol named => !IsSource(named) && named.TypeArguments.All(IsInert),
		_ => false,
	};

	/// <summary>
	/// Whether an expression names the field, a ref parameter or a ref local that may be the field, or <c>this</c>, where it
	/// is assigned or passed by reference. An assignment of a slice of a span field to itself leaves its array, so it counts
	/// only for <see cref="Watched.AnyPart"/>, and an object initializer assigns the field of a new object.
	/// </summary>
	private static bool IsReplaced(ExpressionSyntax expression, Watched watched, SemanticModel model)
	{
		var field = watched.Member;
		var type = field is IPropertySymbol property ? property.Type : ((IFieldSymbol)field).Type;
		// An array field of a generic base is a T[] in the base and an int[] in a type that derives from it.
		bool IsTyped(ITypeSymbol other) => SymbolEqualityComparer.Default.Equals(other.OriginalDefinition, type.OriginalDefinition)
			|| (other is IArrayTypeSymbol { ElementType: var element } && type is IArrayTypeSymbol { ElementType: var own } && (element is ITypeParameterSymbol || own is ITypeParameterSymbol));
		var mayBeField = expression switch
		{
			ThisExpressionSyntax => field.ContainingType.IsValueType,
			IdentifierNameSyntax or FieldExpressionSyntax => model.GetSymbolInfo(expression).Symbol switch
			{
				IParameterSymbol { RefKind: RefKind.Ref or RefKind.Out } parameter => IsTyped(parameter.Type),
				ILocalSymbol { IsRef: true } local => IsTyped(local.Type),
				(IFieldSymbol or IPropertySymbol) and { } symbol => SymbolEqualityComparer.Default.Equals(symbol.OriginalDefinition, field.OriginalDefinition),
				_ => false,
			},
			_ => false,
		};
		if (!mayBeField)
			return false;
		SyntaxNode place = expression;
		while (place.Parent is ParenthesizedExpressionSyntax or TupleExpressionSyntax or PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.SuppressNullableWarningExpression }
			|| (place.Parent is MemberAccessExpressionSyntax access && access.Name == place) || (place.Parent is ArgumentSyntax { Parent: TupleExpressionSyntax }))
			place = place.Parent;
		return place.Parent switch
		{
			AssignmentExpressionSyntax { Parent: InitializerExpressionSyntax } => false,
			AssignmentExpressionSyntax assignment => assignment.Left == place && (watched.AnyPart || !KeepsArray(assignment.Right, assignment.Left, model)),
			ArgumentSyntax argument => argument.RefKindKeyword.Kind() is SyntaxKind.RefKeyword or SyntaxKind.OutKeyword,
			RefExpressionSyntax => true,
			ForEachVariableStatementSyntax loop => loop.Variable == place,
			_ => false,
		};
	}

	/// <summary>Whether each value that an expression may give is a slice of the span that <paramref name="place"/> names.</summary>
	private static bool KeepsArray(ExpressionSyntax value, ExpressionSyntax place, SemanticModel model) => Unwrap(value) switch
	{
		ConditionalExpressionSyntax conditional => KeepsArray(conditional.WhenTrue, place, model) && KeepsArray(conditional.WhenFalse, place, model),
		SwitchExpressionSyntax switching => switching.Arms.All(arm => KeepsArray(arm.Expression, place, model)),
		var slice => IsSpan(model.GetTypeInfo(slice).Type) && IsSliceOf(slice, place, model),
	};
}
