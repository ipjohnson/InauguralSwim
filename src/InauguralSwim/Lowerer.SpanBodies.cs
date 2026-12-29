using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

/// <summary>
/// The front end's part for a method, a local function and a method of a ref struct whose spans of chars receive spans over
/// strings and over arrays: a body per kind and an entry that tests the kind once per call.
/// </summary>
internal sealed partial class Lowerer
{
	/// <summary>
	/// The places of either kind that a method or a local function takes per kind, its span parameters of
	/// <see cref="SpanKind.Either"/> and then the span fields of either kind of this that it reads, or an empty list when it
	/// has such places and takes them in one body of either kind: a constructor, a virtual, abstract, override or
	/// interface member, a generic one, one with an escape hatch, and one of more than two places. A field that a member
	/// other than a constructor may give another kind, as <see cref="KeepsKind"/> says, is no place, because a call in the
	/// body may assign it, and every body reads it as either kind. Null for one without such places.
	/// </summary>
	private List<ISymbol>? BodySlots(IMethodSymbol method, SyntaxNode declaration)
	{
		List<ISymbol> slots = [.. method.Parameters.Where(parameter => IsCharSpan(parameter.Type) && parameter.RefKind == RefKind.None && !IsBoxedValueSpan(parameter) && GlobalKind(parameter) == SpanKind.Either)];
		if (method is { IsStatic: false, MethodKind: MethodKind.Ordinary, ContainingType.IsRefLikeType: true })
		{
			var model = Model(declaration.SyntaxTree);
			foreach (var name in declaration.DescendantNodes().OfType<IdentifierNameSyntax>())
			{
				// A name after a receiver other than this, in an object initializer or in a pattern is another object's field.
				if (name.Parent is MemberAccessExpressionSyntax { Expression: not ThisExpressionSyntax } access && access.Name == name
					|| name.Parent is NameColonSyntax or AssignmentExpressionSyntax { Parent: InitializerExpressionSyntax })
					continue;
				if (model.GetSymbolInfo(name).Symbol is { } field && IsHeldMember(field) && SymbolEqualityComparer.Default.Equals(field.ContainingType, method.ContainingType)
					&& GlobalKind(field) == SpanKind.Either && KeepsKind(field) && !slots.Contains(field, SymbolEqualityComparer.Default))
					slots.Add(field);
			}
		}

		if (slots.Count == 0)
			return null;
		var direct = method.MethodKind is MethodKind.Ordinary or MethodKind.LocalFunction && !method.IsVirtual && !method.IsAbstract && !method.IsOverride
			&& method.ExplicitInterfaceImplementations.Length == 0 && method.ContainingType.TypeKind != TypeKind.Interface
			&& !method.ContainingType.AllInterfaces.SelectMany(face => face.GetMembers()).Any(member => SymbolEqualityComparer.Default.Equals(method.ContainingType.FindImplementationForInterfaceMember(member), method));
		return direct && !method.IsGenericMethod && !method.IsExtensionMethod && !HasEscapeHatch(method) && slots.Count <= 2 ? slots : [];
	}

	/// <summary>Each set of kinds of the places of <see cref="BodySlots"/>, text first, as true for a string.</summary>
	private static IEnumerable<List<bool>> KindSets(int count) =>
		Enumerable.Range(0, 1 << count).Select(set => Enumerable.Range(0, count).Select(i => (set & (1 << (count - 1 - i))) == 0).ToList());

	/// <summary>
	/// Lowers <paramref name="lower"/> with each place of <paramref name="slots"/> bound to its kind of <paramref name="texts"/>,
	/// and each span local of <paramref name="declaration"/> bound to the join of its values in that body, as if alone.
	/// </summary>
	private T LowerBound<T>(SyntaxNode declaration, List<ISymbol> slots, List<bool> texts, Func<T> lower)
	{
		var outer = new Dictionary<ISymbol, SpanKind>(_boundKinds, SymbolEqualityComparer.Default);
		for (var i = 0; i < slots.Count; i++)
			_boundKinds[slots[i]] = texts[i] ? SpanKind.Text : SpanKind.Chars;
		BindLocals(declaration);
		ResetBody(declaration);
		try
		{
			return lower();
		}
		finally
		{
			_boundKinds.Clear();
			foreach (var (symbol, kind) in outer)
				_boundKinds[symbol] = kind;
		}
	}

	/// <summary>
	/// Forgets what an earlier body of a declaration left: its local functions that are written, and its arguments that are
	/// read into locals, which this body reads into its own.
	/// </summary>
	private void ResetBody(SyntaxNode declaration)
	{
		_written.RemoveWhere(function => function.Ancestors().Contains(declaration));
		_heldArguments.RemoveWhere(argument => argument.Ancestors().Contains(declaration));
	}

	/// <summary>Binds each span local of a declaration to the join of the kinds of its values with the places bound so far.</summary>
	private void BindLocals(SyntaxNode declaration)
	{
		var model = Model(declaration.SyntaxTree);
		var values = new Dictionary<ISymbol, List<ExpressionSyntax?>>(SymbolEqualityComparer.Default);
		foreach (var node in declaration.DescendantNodes())
		{
			if (node is VariableDeclaratorSyntax { Parent.Parent: LocalDeclarationStatementSyntax } variable
				&& model.GetDeclaredSymbol(variable) is ILocalSymbol { IsRef: false } local && IsReadOnlyCharSpan(local.Type) && !IsBoxed(local))
				values[local] = [variable.Initializer?.Value];
		}

		if (values.Count == 0)
			return;
		foreach (var assignment in declaration.DescendantNodes().OfType<AssignmentExpressionSyntax>().Where(assignment => assignment.IsKind(SyntaxKind.SimpleAssignmentExpression)))
		{
			if (model.GetSymbolInfo(assignment.Left).Symbol is ILocalSymbol local && values.TryGetValue(local, out var list))
				list.Add(assignment.Right);
		}

		var kinds = values.Keys.ToDictionary(local => local, _ => SpanKind.None, SymbolEqualityComparer.Default);
		SpanKind PlaceKind(ISymbol symbol) => kinds.TryGetValue(symbol, out var kind) ? kind : KindIn(symbol);
		for (var changed = true; changed;)
		{
			changed = false;
			foreach (var (local, list) in values)
			{
				var next = list.Aggregate(kinds[local], (joined, value) => JoinKinds(joined, ValueKind(value, model, PlaceKind)));
				if (next != kinds[local])
				{
					kinds[local] = next;
					changed = true;
				}
			}
		}

		foreach (var (local, kind) in kinds)
			_boundKinds[local] = kind == SpanKind.None ? SpanKind.Text : kind;
	}

	/// <summary>
	/// A method as C# declares it: one method, whose span locals of a feature's are bound to their kinds, or, for one of <see cref="BodySlots"/> with places, a body per set of kinds
	/// of its places and the entry, which keeps the method's name.
	/// </summary>
	private List<MethodDecl> LowerMethods(MethodDeclarationSyntax declaration)
	{
		var method = _model.GetDeclaredSymbol(declaration)!;
		if (BodySlots(method, declaration) is not { Count: > 0 } slots)
			return [_featureUnits.ContainsKey(_unit.Name) ? LowerBound(declaration, [], [], () => LowerMethod(declaration)) : LowerMethod(declaration)];
		var kinds = KindSets(slots.Count).ToList();
		var lowered = kinds.Select(texts => LowerBound(declaration, slots, texts, () => LowerMethod(declaration))).ToList();
		var first = lowered[0];
		var (parameters, entry) = EntryParameters(method, first.Parameters, slots);
		var bodies = lowered.Zip(kinds, (body, texts) => body with { Identifier = entry.BodyName(texts), IsSpanBody = true, IsDirect = true });
		var owner = Owner(method.ContainingType, declaration);
		var dispatch = Dispatch(entry, method, slots, parameters, (name, arguments) =>
			new Call(method.IsStatic ? null : This(), owner, name, arguments, false, first.ReturnType, first.Signature), first.ReturnType);
		return [first with { Identifier = entry.Method, Parameters = parameters, Body = [dispatch], IsSpanBody = false, IsDirect = IsDirect(method), SpanEntry = entry }, .. bodies];
	}

	/// <summary>A local function as C# declares it: one function, or a body per set of kinds of its spans of either kind and the entry.</summary>
	private List<LocalFunction> LowerLocalFunctions(LocalFunctionStatementSyntax function)
	{
		var symbol = (IMethodSymbol)_model.GetDeclaredSymbol(function)!;
		if (BodySlots(symbol, function) is not { Count: > 0 } slots)
			return [LowerLocalFunction(function)];
		var kinds = KindSets(slots.Count).ToList();
		var lowered = kinds.Select(texts => LowerBound(function, slots, texts, () => LowerLocalFunction(function))).ToList();
		var first = lowered[0];
		var (parameters, entry) = EntryParameters(symbol, first.Parameters, slots);
		var bodies = lowered.Zip(kinds, (body, texts) => body with { Identifier = entry.BodyName(texts), IsSpanBody = true }).ToList();
		var dispatch = Dispatch(entry, symbol, slots, parameters, (name, arguments) => new LocalCall(name, arguments, first.ReturnType), first.ReturnType);
		var captures = bodies.SelectMany(body => body.Captures).DistinctBy(capture => capture.Identifier).ToList();
		return [.. bodies, first with { Identifier = entry.Method, Parameters = parameters, Body = [dispatch], Captures = captures, IsSpanBody = false, SpanEntry = entry }];
	}

	/// <summary>The parameters of an entry, each span parameter of its places of either kind, and its <see cref="SpanEntry"/>.</summary>
	private (List<Parameter> Parameters, SpanEntry Entry) EntryParameters(IMethodSymbol method, IReadOnlyList<Parameter> lowered, List<ISymbol> slots)
	{
		var parameters = lowered.Select(parameter => parameter with { Held = null }).ToList();
		var indices = new List<int>();
		foreach (var slot in slots.OfType<IParameterSymbol>())
		{
			var index = parameters.FindIndex(parameter => parameter.Identifier == Rename(slot.Name) + "_a");
			parameters[index] = parameters[index] with { Type = IrType.TextOrChars };
			indices.Add(index);
		}

		var name = method.MethodKind == MethodKind.LocalFunction ? LocalFunctionName(method) : method.Name;
		return (parameters, WithFreeNames(new SpanEntry(name, indices, slots.Any(IsHeldMember), IsVisibleOutside(method)), method, slots.Count));
	}

	/// <summary>
	/// The body of an entry: a test of the kind of each place in turn, and in each branch the call of the body of those
	/// kinds, with each span parameter's array cast to its kind.
	/// </summary>
	private Stmt Dispatch(SpanEntry entry, IMethodSymbol method, List<ISymbol> slots, List<Parameter> parameters, Func<string, List<Expr>, Expr> call, IrType returnType)
	{
		Stmt Made(int at, List<bool> texts, List<Expr> arguments)
		{
			if (at == slots.Count)
			{
				var made = call(entry.BodyName(texts), arguments);
				return returnType.Kind == Kind.Void ? new Evaluate(made) : new ReturnValue(made);
			}

			Expr tested;
			var whenText = arguments;
			var whenChars = arguments;
			if (IsHeldMember(slots[at]))
			{
				tested = HeldSpan(This(), slots[at], method.DeclaringSyntaxReferences[0].GetSyntax()).Array;
			}
			else
			{
				var index = parameters.FindIndex(parameter => parameter.Identifier == Rename(slots[at].Name) + "_a");
				var name = new Name(parameters[index].Identifier, IrType.TextOrChars);
				tested = name;
				whenText = [.. arguments];
				whenText[index] = new Cast(name, IrType.String) { Narrowed = true };
				whenChars = [.. arguments];
				whenChars[index] = new Cast(name, IrType.ArrayOf(Kind.Char));
			}

			return new IfElse(
				new Intrinsic(IntrinsicKind.IsString, [tested], IrType.Bool),
				new Block([Made(at + 1, [.. texts, true], whenText)]),
				new Block([Made(at + 1, [.. texts, false], whenChars)]));
		}

		return Made(0, [], [.. parameters.Select(parameter => (Expr)new Name(parameter.Identifier, parameter.Type))]);
	}
}
