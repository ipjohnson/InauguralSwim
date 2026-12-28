using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace InauguralSwim;

internal sealed partial class Lowerer
{
	// The span parameters and span locals of the sources that hold only spans over strings, by the file and the position of
	// their declaration, which the compilation of every unit shares. Found once, by FindTextSpans.
	private HashSet<(string Path, int Start)>? _textSpans;

	private static (string Path, int Start)? DeclarationKey(ISymbol symbol) =>
		symbol.OriginalDefinition.DeclaringSyntaxReferences is [var reference, ..] ? (reference.SyntaxTree.FilePath, reference.Span.Start) : null;

	/// <summary>
	/// Whether a span parameter or a span local of the sources holds only spans over strings, as <see cref="FindTextSpans"/>
	/// gives, so it is the string, its offset and its length.
	/// </summary>
	private bool IsTextSpan(ISymbol symbol) =>
		symbol is IParameterSymbol or ILocalSymbol && DeclarationKey(symbol) is { } key && (_textSpans ??= FindTextSpans()).Contains(key);

	/// <summary>
	/// Whether the body being lowered holds a span parameter or a span local as a string, its offset and its length: a
	/// parameter of a text body of a feature, or one of <see cref="IsTextSpan"/>.
	/// </summary>
	private bool HoldsText(ISymbol? symbol) => symbol is IParameterSymbol parameter && _textParameters.Contains(parameter) || (symbol is not null && IsTextSpan(symbol));

	private static bool IsReadOnlyCharSpan(ITypeSymbol? type) => type is INamedTypeSymbol { Name: "ReadOnlySpan" } && IsCharSpan(type);

	/// <summary>
	/// The kind of a span of chars that the analysis gives a value: over a string, empty, which is either, or another, which
	/// is over an array or may be either.
	/// </summary>
	private enum TextKind
	{
		Text,
		Empty,
		Other,
	}

	/// <summary>
	/// A place that holds spans of chars: a span local, or a span parameter of a method and of every method that overrides
	/// it, implements it or is implemented by it, which share one signature in every target. A local's is its
	/// declaration's place with the ordinal -1, and a parameter's is the place of the first method of its methods with its
	/// ordinal.
	/// </summary>
	private readonly record struct TextSlot(string Path, int Start, int Ordinal);

	/// <summary>
	/// The span parameters and span locals of the units of the run, not of the features, that hold only spans over strings:
	/// <c>ReadOnlySpan&lt;char&gt;</c> by value, whose every value is a string, <c>AsSpan</c> of one, a slice, <c>Trim</c>,
	/// <c>TrimStart</c> or <c>TrimEnd</c> of such a span, a parameter or a local of the set, a call of the sources that
	/// returns a slice of such a parameter, or an empty span. It starts from every such parameter and local and drops each
	/// that receives another value until none drops. A parameter of a method that a caller outside the run may call, of a
	/// method with an escape hatch, of a method that no call of the run reaches, or that the method passes by ref, is not in
	/// the set, and neither is a parameter of a method that overrides or implements one of those.
	/// </summary>
	private HashSet<(string Path, int Start)> FindTextSpans()
	{
		var trees = compilations.Trees.Where(tree => _unitOfPath.TryGetValue(tree.FilePath, out var unit) && !_featureUnits.ContainsKey(unit)).ToList();
		var methods = new Dictionary<(string, int), IMethodSymbol>();
		var types = new List<INamedTypeSymbol>();
		var locals = new Dictionary<(string, int), TextSlot>();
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
							types.Add(type);
						break;
					case VariableDeclaratorSyntax { Parent.Parent: LocalDeclarationStatementSyntax } variable:
						if (model.GetDeclaredSymbol(variable) is ILocalSymbol { IsRef: false } local && IsReadOnlyCharSpan(local.Type) && !IsBoxed(local) && DeclarationKey(local) is { } at)
						{
							var slot = new TextSlot(at.Path, at.Start, -1);
							locals[at] = slot;
							values[slot] = [(variable.Initializer?.Value, model)];
						}

						break;
					case InvocationExpressionSyntax or BaseObjectCreationExpressionSyntax or ConstructorInitializerSyntax:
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
				|| method.IsExtensionMethod || IsVisibleOutside(method) || HasEscapeHatch(method))
				outside.Add(key);
		}

		var closed = outside.Select(Find).ToHashSet();
		var parameters = new Dictionary<(string, int), TextSlot>();
		var excluded = new HashSet<TextSlot>();
		foreach (var (key, method) in methods)
		{
			var root = Find(key);
			if (closed.Contains(root))
				continue;
			foreach (var parameter in method.Parameters.Where(parameter => IsCharSpan(parameter.Type)))
			{
				var slot = new TextSlot(root.Item1, root.Item2, parameter.Ordinal);
				if (parameter.RefKind != RefKind.None || parameter.IsParams || !IsReadOnlyCharSpan(parameter.Type) || PassedByReference(parameter, method))
					excluded.Add(slot);
				if (DeclarationKey(parameter) is { } at)
					parameters[at] = slot;
				values.TryAdd(slot, []);
			}
		}

		TextSlot? SlotOf(ISymbol symbol) => DeclarationKey(symbol) is { } key
			? symbol switch
			{
				IParameterSymbol when parameters.TryGetValue(key, out var slot) => slot,
				ILocalSymbol when locals.TryGetValue(key, out var slot) => slot,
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
					excluded.UnionWith(unread.Parameters.Select(SlotOf).OfType<TextSlot>());
				continue;
			}

			foreach (var argument in arguments)
			{
				if (argument.Parameter is not { } parameter || SlotOf(parameter) is not { } slot)
					continue;
				values[slot].Add(argument.ArgumentKind == ArgumentKind.Explicit && argument.Syntax is ArgumentSyntax { Expression: var value } ? (value, model) : (null, model));
				if (argument.ArgumentKind is not (ArgumentKind.Explicit or ArgumentKind.DefaultValue))
					excluded.Add(slot);
			}
		}

		foreach (var (assignment, model) in assignments)
		{
			if (model.GetSymbolInfo(assignment.Left).Symbol is { } assigned && SlotOf(assigned) is { } slot)
				values[slot].Add((assignment.Right, model));
		}

		// A parameter that no call reaches keeps the array.
		var texts = values.Where(pair => !excluded.Contains(pair.Key) && (pair.Key.Ordinal < 0 || pair.Value.Count > 0)).Select(pair => pair.Key).ToHashSet();
		for (var dropped = true; dropped;)
		{
			dropped = false;
			foreach (var slot in texts.ToList())
			{
				if (values[slot].Any(value => KindOf(value.Value, value.Model) == TextKind.Other))
				{
					texts.Remove(slot);
					dropped = true;
				}
			}
		}

		return [.. parameters.Concat(locals).Where(pair => texts.Contains(pair.Value)).Select(pair => pair.Key)];

		TextKind KindOf(ExpressionSyntax? value, SemanticModel model)
		{
			if (value is null)
				return TextKind.Empty;
			value = Unwrap(value);
			var type = model.GetTypeInfo(value).Type;
			if (type?.SpecialType == SpecialType.System_String)
				return TextKind.Text;
			if (value.IsKind(SyntaxKind.DefaultLiteralExpression) || value is DefaultExpressionSyntax || value is CollectionExpressionSyntax { Elements.Count: 0 })
				return TextKind.Empty;
			if (!IsCharSpan(type))
				return TextKind.Other;
			if (value is CastExpressionSyntax { Expression: var operand })
				return KindOf(operand, model);
			if (value is ElementAccessExpressionSyntax { ArgumentList.Arguments: [{ Expression: RangeExpressionSyntax }] } ranged)
				return KindOf(ranged.Expression, model);
			var symbol = model.GetSymbolInfo(value).Symbol;
			return symbol switch
			{
				IPropertySymbol { Name: "Empty", IsStatic: true } empty when IsSpan(empty.ContainingType) => TextKind.Empty,
				IParameterSymbol or ILocalSymbol => SlotOf(symbol) is { } slot && texts.Contains(slot) ? TextKind.Text : TextKind.Other,
				IMethodSymbol method when SlicedReceiver(value, method, model) is { } receiver => KindOf(receiver, model),
				IMethodSymbol method when IsSource(method) && IsSpan(method.ReturnType) && value is InvocationExpressionSyntax invocation
					&& TextRoot(method, invocation) is { } parameter => SlotOf(parameter) is { } slot && texts.Contains(slot) ? TextKind.Text : TextKind.Other,
				_ => TextKind.Other,
			};
		}
	}

	/// <summary>
	/// The span whose part a call gives, for the calls that <see cref="TextSpanOf"/> takes the string of their span through:
	/// <c>Slice</c> of a span, <c>AsSpan</c>, and <c>Trim</c>, <c>TrimStart</c> or <c>TrimEnd</c> called on a span, of no
	/// argument or of a char. Null for another call.
	/// </summary>
	private static ExpressionSyntax? SlicedReceiver(ExpressionSyntax syntax, IMethodSymbol method, SemanticModel model)
	{
		if (syntax is not InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access, ArgumentList.Arguments: var arguments })
			return null;
		if (method is { Name: "Trim" or "TrimStart" or "TrimEnd", ReducedFrom: not null } && IsSystemType(method.ContainingType, "MemoryExtensions"))
			return arguments.Count == 0 || (arguments.Count == 1 && model.GetTypeInfo(arguments[0].Expression).Type?.SpecialType == SpecialType.System_Char) ? access.Expression : null;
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
