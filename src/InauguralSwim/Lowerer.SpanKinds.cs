using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace InauguralSwim;

internal sealed partial class Lowerer
{
	// The kind of each span parameter, span local, and span field or span auto-property of a ref struct of the sources, by the
	// file and the position of its declaration, which the compilation of every unit shares. Found once, by FindSpanKinds.
	private Dictionary<(string Path, int Start), SpanKind>? _spanKinds;

	// The span fields and span auto-properties that a member other than a constructor may give a span of another kind, by the
	// same key. Found by FindSpanKinds.
	private readonly HashSet<(string Path, int Start)> _reassigned = [];

	// The kinds that the body being lowered gives its span parameters, the span fields of this and its span locals, over
	// those of FindSpanKinds: one of the bodies per kind of a method, or a local whose values in that body are of one kind.
	private readonly Dictionary<ISymbol, SpanKind> _boundKinds = new(SymbolEqualityComparer.Default);

	private static (string Path, int Start)? DeclarationKey(ISymbol symbol) =>
		symbol.OriginalDefinition.DeclaringSyntaxReferences is [var reference, ..] ? (reference.SyntaxTree.FilePath, reference.Span.Start) : null;

	/// <summary>
	/// The kind that <see cref="FindSpanKinds"/> gives a span parameter, a span local, a span field or a span auto-property
	/// of the sources, the same in every body: <see cref="SpanKind.Chars"/> for another symbol.
	/// </summary>
	private SpanKind GlobalKind(ISymbol symbol) =>
		symbol is IParameterSymbol or ILocalSymbol or IFieldSymbol or IPropertySymbol && DeclarationKey(symbol) is { } key && (_spanKinds ??= FindSpanKinds()).TryGetValue(key, out var kind)
			? kind
			: SpanKind.Chars;

	/// <summary>
	/// Whether the span field or span auto-property holds one kind from the end of its constructor on, so a body of a method
	/// may take it as that kind: no other member assigns it anything but a slice of itself.
	/// </summary>
	private bool KeepsKind(ISymbol member) => GlobalKind(member) != SpanKind.Chars && DeclarationKey(member) is { } key && !_reassigned.Contains(key);

	/// <summary>Whether a symbol is an instance field or an instance auto-property of the sources, which the output writes as fields.</summary>
	private static bool IsHeldMember(ISymbol? symbol) =>
		symbol is IFieldSymbol { IsStatic: false } || (symbol is IPropertySymbol { IsStatic: false } auto && IsSource(auto) && IsAuto(auto));

	/// <summary>The name of the output's fields of a span field or a span auto-property.</summary>
	private static string HeldName(ISymbol member) => member is IPropertySymbol auto ? AutoName(auto) : member.Name;

	/// <summary>The kind of a span parameter, a span local or a span field in the body being lowered: its bound kind, else its <see cref="GlobalKind"/>.</summary>
	private SpanKind KindIn(ISymbol symbol) => _boundKinds.TryGetValue(symbol, out var bound) ? bound : GlobalKind(symbol);

	/// <summary>
	/// Whether the body being lowered holds a span parameter or a span local as a string, its offset and its length: a
	/// parameter of a text body of a feature, or one whose kind in the body is <see cref="SpanKind.Text"/>.
	/// </summary>
	private bool HoldsText(ISymbol? symbol) =>
		symbol is IParameterSymbol parameter && _textParameters.Contains(parameter) || (symbol is IParameterSymbol or ILocalSymbol && KindIn(symbol) == SpanKind.Text);

	/// <summary>Whether the body being lowered holds a span parameter or a span local as either kind, <see cref="Kind.TextOrChars"/>.</summary>
	private bool HoldsEither(ISymbol? symbol) => symbol is IParameterSymbol or ILocalSymbol && !(symbol is IParameterSymbol parameter && _textParameters.Contains(parameter)) && KindIn(symbol) == SpanKind.Either;

	private static bool IsReadOnlyCharSpan(ITypeSymbol? type) => type is INamedTypeSymbol { Name: "ReadOnlySpan" } && IsCharSpan(type);

	/// <summary>
	/// The kind of a span of chars that a place holds: none yet, over a string, over an array of chars, or either, which
	/// a place that receives both kinds holds. A place that the analysis cannot follow is over an array.
	/// </summary>
	internal enum SpanKind
	{
		None,
		Text,
		Chars,
		Either,
	}

	private static SpanKind JoinKinds(SpanKind left, SpanKind right) =>
		left == SpanKind.None ? right : right == SpanKind.None || right == left ? left : SpanKind.Either;

	/// <summary>
	/// A place that holds spans of chars: a span local, a span field or auto-property, or a span parameter of a method and of every method
	/// that overrides it, implements it or is implemented by it, which share one signature in every target. A local's is
	/// its declaration's place with the ordinal -1, a field's or an auto-property's with -2, and a parameter's is the place of the first method
	/// of its methods with its ordinal.
	/// </summary>
	private readonly record struct TextSlot(string Path, int Start, int Ordinal);

	/// <summary>
	/// The kind of each span parameter, span local, and span field or span auto-property of a ref struct of the units of the
	/// run, not of the features. A <c>ReadOnlySpan&lt;char&gt;</c> by value takes the join of the kinds of every value it receives: a string,
	/// <c>AsSpan</c> of one, a cast, a slice, <c>Trim</c>, <c>TrimStart</c> or <c>TrimEnd</c> of a span is of the span's
	/// kind, a conditional is of the join of its two spans, a place of the run is of its kind, a call of the sources that returns a slice of a parameter is of what it passes
	/// there, the local of a <c>foreach</c> over an enumerator of the sources is of the kind of its <c>Current</c>, an empty
	/// span is of any kind, and any other value is over an array. It starts each place at none and joins
	/// until no kind changes. A parameter of a method that a caller outside the run may call is either. A parameter of a
	/// method with an escape hatch, of a method that no call of the run reaches, or that the method passes by ref, holds
	/// an array, and so does a parameter of a method that overrides or implements one of those.
	/// </summary>
	private Dictionary<(string Path, int Start), SpanKind> FindSpanKinds()
	{
		var trees = compilations.Trees.Where(tree => _unitOfPath.TryGetValue(tree.FilePath, out var unit) && !_featureUnits.ContainsKey(unit)).ToList();
		var methods = new Dictionary<(string, int), IMethodSymbol>();
		var types = new List<INamedTypeSymbol>();
		var locals = new Dictionary<(string, int), TextSlot>();
		var fields = new Dictionary<(string, int), TextSlot>();
		var currents = new Dictionary<TextSlot, IPropertySymbol>();
		var values = new Dictionary<TextSlot, List<(ExpressionSyntax? Value, SemanticModel Model)>>();
		var calls = new List<(SyntaxNode Node, SemanticModel Model)>();
		var assignments = new List<(AssignmentExpressionSyntax Node, SemanticModel Model)>();
		var named = new List<(SimpleNameSyntax Node, SemanticModel Model)>();
		foreach (var tree in trees)
		{
			var model = Model(tree);
			foreach (var node in tree.GetRoot().DescendantNodes())
			{
				switch (node)
				{
					case BaseMethodDeclarationSyntax or LocalFunctionStatementSyntax:
						if (model.GetDeclaredSymbol(node) is IMethodSymbol method && method.Parameters.Any(parameter => IsCharSpan(parameter.Type)) && DeclarationKey(method) is { } key)
							methods[key] = method;
						break;
					case TypeDeclarationSyntax:
						if (model.GetDeclaredSymbol(node) is INamedTypeSymbol type)
						{
							types.Add(type);
							if (PrimaryConstructor(type) is { } primary && primary.Parameters.Any(parameter => IsCharSpan(parameter.Type)) && DeclarationKey(primary) is { } primaryKey)
								methods[primaryKey] = primary;
						}

						break;
					case VariableDeclaratorSyntax { Parent.Parent: LocalDeclarationStatementSyntax } variable:
						if (model.GetDeclaredSymbol(variable) is ILocalSymbol { IsRef: false } local && IsReadOnlyCharSpan(local.Type) && !IsBoxed(local) && DeclarationKey(local) is { } at)
						{
							var slot = new TextSlot(at.Path, at.Start, -1);
							locals[at] = slot;
							values[slot] = [(variable.Initializer?.Value, model)];
						}

						break;
					case VariableDeclaratorSyntax { Parent.Parent: FieldDeclarationSyntax } variable:
						if (model.GetDeclaredSymbol(variable) is IFieldSymbol { IsStatic: false, RefKind: RefKind.None, ContainingType.IsRefLikeType: true } field
							&& IsReadOnlyCharSpan(field.Type) && DeclarationKey(field) is { } place)
						{
							var slot = new TextSlot(place.Path, place.Start, -2);
							fields[place] = slot;
							values[slot] = variable.Initializer is { } initializer ? [(initializer.Value, model)] : [];
						}

						break;
					case PropertyDeclarationSyntax property:
						if (model.GetDeclaredSymbol(property) is { ContainingType.IsRefLikeType: true } auto && IsReadOnlyCharSpan(auto.Type) && IsHeldMember(auto) && DeclarationKey(auto) is { } propertyPlace)
						{
							var slot = new TextSlot(propertyPlace.Path, propertyPlace.Start, -2);
							fields[propertyPlace] = slot;
							values[slot] = property.Initializer is { } initializer ? [(initializer.Value, model)] : [];
						}

						break;
					case ForEachStatementSyntax loop:
						if (model.GetDeclaredSymbol(loop) is { } item && IsReadOnlyCharSpan(item.Type) && !IsBoxed(item) && DeclarationKey(item) is { } loopPlace
							&& model.GetForEachStatementInfo(loop).CurrentProperty is { } current && IsSource(current) && IsReadOnlyCharSpan(current.Type))
						{
							var slot = new TextSlot(loopPlace.Path, loopPlace.Start, -1);
							locals[loopPlace] = slot;
							currents[slot] = current;
							values[slot] = [];
						}

						break;
					case InvocationExpressionSyntax or BaseObjectCreationExpressionSyntax or ConstructorInitializerSyntax or PrimaryConstructorBaseTypeSyntax:
						calls.Add((node, model));
						break;
					case AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression } assignment:
						assignments.Add((assignment, model));
						break;
					case SimpleNameSyntax name when !IsInvoked(name):
						named.Add((name, model));
						break;
				}
			}
		}

		// The methods that share a signature, by the place of each, joined to the place of the first.
		var joined = new Dictionary<(string, int), (string, int)>();
		(string, int) Find((string, int) key)
		{
			while (joined.TryGetValue(key, out var next) && next != key)
				key = next;
			return key;
		}

		var outside = new HashSet<(string, int)>();
		var published = new HashSet<(string, int)>();
		void Join(IMethodSymbol method, IMethodSymbol other)
		{
			if (DeclarationKey(method) is not { } key)
				return;
			if (DeclarationKey(other) is not { } with || !methods.ContainsKey(with))
			{
				outside.Add(key);
				return;
			}

			var (left, right) = (Find(key), Find(with));
			if (left != right)
				joined[right] = left;
		}

		foreach (var method in methods.Values)
		{
			if (method.OverriddenMethod is { } overridden)
				Join(method, overridden.OriginalDefinition);
			foreach (var implemented in method.ExplicitInterfaceImplementations)
				Join(method, implemented.OriginalDefinition);
		}

		foreach (var type in types)
		{
			foreach (var member in type.AllInterfaces.SelectMany(face => face.GetMembers()).OfType<IMethodSymbol>().Where(member => member.Parameters.Any(parameter => IsCharSpan(parameter.Type))))
			{
				if (type.FindImplementationForInterfaceMember(member) is IMethodSymbol implementation)
					Join(implementation.OriginalDefinition, member.OriginalDefinition);
			}
		}

		// A method that a name reads without calling it, as a method group, is called through what takes it.
		var names = methods.Values.Select(method => method.Name).ToHashSet(StringComparer.Ordinal);
		foreach (var (name, model) in named.Where(name => names.Contains(name.Node.Identifier.Text)))
		{
			if (model.GetSymbolInfo(name).Symbol is IMethodSymbol referenced && DeclarationKey(referenced) is { } key)
				outside.Add(key);
		}

		foreach (var (key, method) in methods)
		{
			if (method.MethodKind is not (MethodKind.Ordinary or MethodKind.Constructor or MethodKind.LocalFunction or MethodKind.ExplicitInterfaceImplementation)
				|| method.IsExtensionMethod || HasEscapeHatch(method))
				outside.Add(key);
			else if (IsVisibleOutside(method))
				published.Add(key);
		}

		var closed = outside.Select(Find).ToHashSet();
		var open = published.Select(Find).ToHashSet();
		var parameters = new Dictionary<(string, int), TextSlot>();
		var kinds = new Dictionary<TextSlot, SpanKind>();
		var fixedKinds = new Dictionary<TextSlot, SpanKind>();
		foreach (var (key, method) in methods)
		{
			var root = Find(key);
			foreach (var parameter in method.Parameters.Where(parameter => IsCharSpan(parameter.Type)))
			{
				var slot = new TextSlot(root.Item1, root.Item2, parameter.Ordinal);
				if (DeclarationKey(parameter) is { } at)
					parameters[at] = slot;
				values.TryAdd(slot, []);
				if (closed.Contains(root) || parameter.RefKind != RefKind.None || parameter.IsParams || !IsReadOnlyCharSpan(parameter.Type) || PassedByReference(parameter, method))
					fixedKinds[slot] = SpanKind.Chars;
				else if (open.Contains(root))
					fixedKinds.TryAdd(slot, SpanKind.Either);
			}
		}

		TextSlot? SlotOf(ISymbol symbol) => DeclarationKey(symbol) is { } key
			? symbol switch
			{
				IParameterSymbol when parameters.TryGetValue(key, out var slot) => slot,
				ILocalSymbol when locals.TryGetValue(key, out var slot) => slot,
				IFieldSymbol or IPropertySymbol when fields.TryGetValue(key, out var slot) => slot,
				_ => null,
			}
			: null;

		foreach (var (node, model) in calls)
		{
			var operation = model.GetOperation(node);
			if (operation is IExpressionStatementOperation statement)
				operation = statement.Operation;
			var (target, arguments) = operation switch
			{
				IInvocationOperation invocation => (invocation.TargetMethod, invocation.Arguments),
				IObjectCreationOperation creation => (creation.Constructor, creation.Arguments),
				_ => (null, default),
			};
			if (target is null)
			{
				// A call the analysis cannot read keeps the array in each span parameter of what it calls.
				if (model.GetSymbolInfo(node).Symbol is IMethodSymbol unread)
				{
					foreach (var slot in unread.Parameters.Select(SlotOf).OfType<TextSlot>())
						fixedKinds[slot] = SpanKind.Chars;
				}

				continue;
			}

			foreach (var argument in arguments)
			{
				if (argument.Parameter is not { } parameter || SlotOf(parameter) is not { } slot)
					continue;
				values[slot].Add(argument.ArgumentKind == ArgumentKind.Explicit && argument.Syntax is ArgumentSyntax { Expression: var value } ? (value, model) : (null, model));
				if (argument.ArgumentKind is not (ArgumentKind.Explicit or ArgumentKind.DefaultValue))
					fixedKinds[slot] = SpanKind.Chars;
			}
		}

		foreach (var (assignment, model) in assignments)
		{
			if (Unwrap(assignment.Left) is ThisExpressionSyntax && model.GetTypeInfo(assignment.Left).Type is { } whole)
				_reassigned.UnionWith(whole.GetMembers().Where(member => SlotOf(member) is not null).Select(member => DeclarationKey(member)!.Value));
			if (model.GetSymbolInfo(assignment.Left).Symbol is not { } assigned || SlotOf(assigned) is not { } slot)
				continue;
			values[slot].Add((assignment.Right, model));
			if (IsHeldMember(assigned) && !IsConstruction(assignment, assigned, model) && !IsSliceOf(assignment.Right, assignment.Left, model))
				_reassigned.Add(DeclarationKey(assigned)!.Value);
		}

		// A parameter that no call reaches and a field that nothing assigns hold the array.
		foreach (var slot in parameters.Values.Concat(fields.Values))
		{
			if (values[slot].Count == 0)
				fixedKinds.TryAdd(slot, SpanKind.Chars);
		}

		SpanKind PlaceKind(ISymbol symbol) => SlotOf(symbol) is { } slot ? kinds[slot] : SpanKind.Chars;

		var rivals = methods.Where(method => HasRival(method.Value))
			.SelectMany(method => method.Value.Parameters.Where(parameter => IsCharSpan(parameter.Type)).Select(parameter => new TextSlot(Find(method.Key).Item1, Find(method.Key).Item2, parameter.Ordinal))).ToList();
		void FindKinds()
		{
			foreach (var slot in values.Keys)
				kinds[slot] = fixedKinds.TryGetValue(slot, out var given) ? given : SpanKind.None;
			for (var changed = true; changed;)
			{
				changed = false;
				foreach (var (slot, given) in values)
				{
					if (fixedKinds.ContainsKey(slot))
						continue;
					var kind = given.Aggregate(SpanKind.None, (joinedKind, value) => JoinKinds(joinedKind, ValueKind(value.Value, value.Model, PlaceKind)));
					if (currents.TryGetValue(slot, out var current))
						kind = MemberKind(current, PlaceKind);
					var next = JoinKinds(kinds[slot], kind);
					if (next != kinds[slot])
					{
						kinds[slot] = next;
						changed = true;
					}
				}
			}
		}

		FindKinds();

		// Either kind is an Object in Java, where an overload could take the place of the method, so there it keeps the array.
		while (rivals.Where(slot => kinds[slot] == SpanKind.Either).ToList() is { Count: > 0 } either)
		{
			foreach (var slot in either)
				fixedKinds[slot] = SpanKind.Chars;
			FindKinds();
		}

		// A place that receives only empty spans holds a string.
		var result = new Dictionary<(string Path, int Start), SpanKind>();
		foreach (var (key, slot) in parameters.Concat(locals).Concat(fields))
			result[key] = kinds[slot] == SpanKind.None ? SpanKind.Text : kinds[slot];

		return result;
	}

	/// <summary>
	/// Whether an assignment of a field or an auto-property is part of making its object: in a constructor of its type, of
	/// this, or in an object initializer.
	/// </summary>
	private static bool IsConstruction(AssignmentExpressionSyntax assignment, ISymbol member, SemanticModel model) =>
		assignment.Parent is InitializerExpressionSyntax
		|| (IsOnThis(Unwrap(assignment.Left)) && assignment.Ancestors().OfType<MemberDeclarationSyntax>().FirstOrDefault() is ConstructorDeclarationSyntax constructor
			&& SymbolEqualityComparer.Default.Equals(model.GetDeclaredSymbol(constructor)?.ContainingType.OriginalDefinition, member.ContainingType.OriginalDefinition));

	/// <summary>Whether a value is the span that <paramref name="place"/> names or a slice of it, whose array is the same.</summary>
	private static bool IsSliceOf(ExpressionSyntax value, ExpressionSyntax place, SemanticModel model)
	{
		value = Unwrap(value);
		if (value is ElementAccessExpressionSyntax { ArgumentList.Arguments: [{ Expression: RangeExpressionSyntax }] } ranged)
			return IsSliceOf(ranged.Expression, place, model);
		if (model.GetSymbolInfo(value).Symbol is IMethodSymbol method)
			return SlicedReceiver(value, method, model) is { } receiver && IsSliceOf(receiver, place, model);
		place = Unwrap(place);
		return SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(value).Symbol, model.GetSymbolInfo(place).Symbol)
			&& ((IsOnThis(value) && IsOnThis(place)) || (IsPure(place) && value.IsEquivalentTo(place, topLevel: false)));
	}

	/// <summary>
	/// The kind of the span that a field, an auto-property, a getter or a method of the sources gives: of the place that
	/// holds it, of the field whose slice it returns, or either where it carries one, by <paramref name="placeKind"/>.
	/// <paramref name="read"/> is the expression that reads it, or null for a <c>foreach</c>, because the body being lowered
	/// binds the kind of a member of this and not of another object's.
	/// </summary>
	private SpanKind MemberKind(ISymbol? symbol, Func<ISymbol, SpanKind> placeKind, ExpressionSyntax? read = null)
	{
		if ((IsHeldMember(symbol) ? symbol : FieldRoot(symbol)) is { } held)
		{
			var name = read is InvocationExpressionSyntax invocation ? invocation.Expression : read;
			return _boundKinds.ContainsKey(held) && (name is null || !IsOnThis(name)) ? SpanKind.Either : placeKind(held);
		}

		// What a member carries is one type in every body, so once the kinds are known it does not depend on the body.
		return symbol is IMethodSymbol or IPropertySymbol && IsSource(symbol) && CarriesEither(symbol, _spanKinds is null ? placeKind : GlobalKind) ? SpanKind.Either : SpanKind.Chars;
	}

	/// <summary>
	/// The kind of a value of a span of chars, as <see cref="FindSpanKinds"/> reads it, with <paramref name="placeKind"/>
	/// for a parameter, a local or a field.
	/// </summary>
	private SpanKind ValueKind(ExpressionSyntax? value, SemanticModel model, Func<ISymbol, SpanKind> placeKind)
	{
		if (value is null)
			return SpanKind.None;
		value = Unwrap(value);
		var type = model.GetTypeInfo(value).Type;
		if (type?.SpecialType == SpecialType.System_String)
			return SpanKind.Text;
		if (value.IsKind(SyntaxKind.DefaultLiteralExpression) || value is DefaultExpressionSyntax || value is CollectionExpressionSyntax { Elements.Count: 0 })
			return SpanKind.None;
		if (!IsCharSpan(type))
			return SpanKind.Chars;
		if (value is CastExpressionSyntax { Expression: var operand })
			return ValueKind(operand, model, placeKind);
		if (value is ConditionalExpressionSyntax { WhenTrue: var whenTrue, WhenFalse: var whenFalse })
			return JoinKinds(ValueKind(whenTrue, model, placeKind), ValueKind(whenFalse, model, placeKind));
		if (value is ElementAccessExpressionSyntax { ArgumentList.Arguments: [{ Expression: RangeExpressionSyntax }] } ranged)
			return ValueKind(ranged.Expression, model, placeKind);
		var symbol = model.GetSymbolInfo(value).Symbol;
		return symbol switch
		{
			IPropertySymbol { Name: "Empty", IsStatic: true } empty when IsSpan(empty.ContainingType) => SpanKind.None,
			IParameterSymbol or ILocalSymbol => placeKind(symbol),
			IMethodSymbol method when SlicedReceiver(value, method, model) is { } receiver
				=> ValueKind(receiver, model, placeKind),
			IMethodSymbol method when IsSource(method) && IsSpan(method.ReturnType) && value is InvocationExpressionSyntax invocation && TextRoot(method, invocation) is { } parameter
				=> placeKind(parameter) switch
				{
					SpanKind.Either => ValueKind(invocation.ArgumentList.Arguments[parameter.Ordinal].Expression, model, placeKind),
					var kind => kind,
				},
			_ => MemberKind(symbol, placeKind, value),
		};
	}

	/// <summary>
	/// The span whose part a call gives, for the calls that <see cref="TextSpanOf"/> takes the string of their span through:
	/// <c>Slice</c> of a span, <c>AsSpan</c>, and <c>Trim</c>, <c>TrimStart</c> or <c>TrimEnd</c> called on a span, of no
	/// argument, of a char, or of the chars of a string or a span. Null for another call.
	/// </summary>
	private static ExpressionSyntax? SlicedReceiver(ExpressionSyntax syntax, IMethodSymbol method, SemanticModel model)
	{
		if (syntax is not InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access, ArgumentList.Arguments: var arguments })
			return null;
		if (method is { Name: "Trim" or "TrimStart" or "TrimEnd", ReducedFrom: not null } && IsSystemType(method.ContainingType, "MemoryExtensions"))
			return arguments.Count == 0 || (arguments.Count == 1 && arguments[0].NameColon is null && model.GetTypeInfo(arguments[0].Expression).Type is { } trimmed
				&& (trimmed.SpecialType is SpecialType.System_Char or SpecialType.System_String || IsCharSpan(trimmed)))
				? access.Expression
				: null;
		var sliced = method.Name == "Slice" ? IsSpan(method.ContainingType) && arguments.Count > 0 : method.Name == "AsSpan" && IsSystemType(method.ContainingType, "MemoryExtensions");
		return sliced && arguments.Count <= 2
			&& arguments.All(argument => argument.NameColon is null && model.GetTypeInfo(argument.Expression).Type?.SpecialType == SpecialType.System_Int32)
				? access.Expression
				: null;
	}

	/// <summary>
	/// The span parameter of a method or a local function of the sources whose slice it returns, with no array of its own, so
	/// the call's span is over what its caller passes there. Null for another member.
	/// </summary>
	private IParameterSymbol? TextRoot(IMethodSymbol method, InvocationExpressionSyntax invocation) =>
		method.MethodKind is MethodKind.Ordinary or MethodKind.LocalFunction && !Carries(method.OriginalDefinition)
		&& RootOf(method.OriginalDefinition) is { Kind: RootKind.Parameter, Index: var index }
		&& index < invocation.ArgumentList.Arguments.Count && invocation.ArgumentList.Arguments[index].NameColon is null
			? method.Parameters[index]
			: null;

	/// <summary>Whether a name is the method that an invocation calls, as <c>M</c> of <c>M(x)</c>, <c>a.M(x)</c> and <c>a?.M(x)</c>.</summary>
	private static bool IsInvoked(SimpleNameSyntax name)
	{
		SyntaxNode called = name.Parent is MemberAccessExpressionSyntax access && access.Name == name ? access
			: name.Parent is MemberBindingExpressionSyntax binding ? binding
			: name;
		return called.Parent is InvocationExpressionSyntax invocation && invocation.Expression == called;
	}

	/// <summary>Whether a caller outside the run may call a method: it and every type around it are public or protected.</summary>
	private static bool IsVisibleOutside(IMethodSymbol method)
	{
		if (method.MethodKind == MethodKind.LocalFunction)
			return false;
		for (ISymbol? symbol = method; symbol is not null and not INamespaceSymbol; symbol = symbol.ContainingSymbol)
		{
			if (symbol.DeclaredAccessibility is Accessibility.Private or Accessibility.Internal or Accessibility.ProtectedAndInternal)
				return false;
		}

		return true;
	}

	/// <summary>Whether a method or a type around it has <c>[Bind]</c>, <c>[Native]</c> or <c>[DotNetOnly]</c>, whose signature is not the transpiler's.</summary>
	private static bool HasEscapeHatch(IMethodSymbol method)
	{
		for (ISymbol? symbol = method; symbol is not null and not INamespaceSymbol; symbol = symbol.ContainingSymbol)
		{
			if (symbol.GetAttributes().Any(attribute => attribute.AttributeClass?.Name is "BindAttribute" or "NativeAttribute" or "DotNetOnlyAttribute"))
				return true;
		}

		return false;
	}

	/// <summary>Whether a method passes its parameter as ref or out, which holds the parameter in boxes of the array's type.</summary>
	private bool PassedByReference(IParameterSymbol parameter, IMethodSymbol method) =>
		method.DeclaringSyntaxReferences.Select(reference => reference.GetSyntax()).Any(declaration =>
		{
			var model = Model(declaration.SyntaxTree);
			return declaration.DescendantNodes().OfType<ArgumentSyntax>().Any(argument => argument.RefKindKeyword.RawKind is (int)SyntaxKind.RefKeyword or (int)SyntaxKind.OutKeyword
				&& SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(argument.Expression).Symbol, parameter));
		});
}
