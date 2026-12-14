using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

internal sealed partial class Lowerer
{
	private const string BindAttribute = "InauguralSwim.Annotations.BindAttribute";

	/// <summary>
	/// Fills <see cref="Bindings"/> from the entries of the binding files, types first, and from the attribute Bind of each
	/// method and property of the units. The transpiler finds the attribute by its full name. A binding that is refused is
	/// reported at its attribute's or its target's line, and its member is still bound, so its body is not lowered.
	/// </summary>
	private void ReadBindings()
	{
		var symbols = new List<(BindingEntry Entry, ISymbol Symbol)>();
		foreach (var entry in entries)
		{
			void Refuse(string text) => problems.Add(new Problem(entry.Place.File, entry.Place.Line, "binding", text));

			var symbol = DocumentationCommentId.GetFirstSymbolForDeclarationId(entry.Id, compilation);
			if (symbol is null)
				Refuse($"{entry.Id} matches no symbol of the compilation.");
			else if (IsSource(symbol))
				Refuse($"{entry.Id} is declared in the sources, where the attribute Bind binds it.");
			else
				symbols.Add((entry, symbol));
		}

		foreach (var (entry, symbol) in symbols.Where(pair => pair.Symbol is INamedTypeSymbol))
			ReadType(entry, (INamedTypeSymbol)symbol);
		foreach (var (entry, symbol) in symbols.Where(pair => pair.Symbol is not INamedTypeSymbol))
			ReadMember(entry, symbol);

		foreach (var tree in compilation.SyntaxTrees.Where(tree => _unitOfPath.ContainsKey(tree.FilePath)))
		{
			var model = compilation.GetSemanticModel(tree);
			foreach (var node in tree.GetRoot().DescendantNodes())
			{
				switch (node)
				{
					case MethodDeclarationSyntax or PropertyDeclarationSyntax when model.GetDeclaredSymbol(node) is { } member && BindsOf(member) is { Count: > 0 } attributes:
						ReadBinding(member, (MemberDeclarationSyntax)node, attributes);
						break;
					case AccessorDeclarationSyntax accessor when model.GetDeclaredSymbol(accessor) is { } method && BindsOf(method) is { Count: > 0 }:
						Report(accessor, "binding", "A binding is on a property, which gives its getter, and not on an accessor.");
						break;
				}
			}
		}
	}

	private static List<AttributeData> BindsOf(ISymbol member) => [.. member.GetAttributes().Where(attribute => attribute.AttributeClass?.ToDisplayString() == BindAttribute)];

	private void ReadBinding(ISymbol member, MemberDeclarationSyntax declaration, List<AttributeData> attributes)
	{
		if (bindings.Of(member) is not null)
			return;
		var at = declaration switch
		{
			MethodDeclarationSyntax method => method.Identifier,
			_ => ((PropertyDeclarationSyntax)declaration).Identifier,
		};
		var span = at.GetLocation().GetLineSpan();
		var line = new Place(span.Path, span.StartLinePosition.Line + 1);
		var name = $"{member.ContainingType.Name}.{member.Name}";
		bindings.Declare(member, name, line);
		CheckBound(member, name, text => problems.Add(new Problem(line.File, line.Line, "binding", text)));
		var parameters = ParametersOf(member);

		foreach (var attribute in attributes)
		{
			var place = attribute.ApplicationSyntaxReference?.GetSyntax() ?? declaration;
			if (attribute.ConstructorArguments is not [{ Value: string target }, { Value: string template }])
			{
				Report(place, "binding", "A binding gives its target and its template as strings.");
				continue;
			}

			var import = attribute.NamedArguments.FirstOrDefault(argument => argument.Key == "Import").Value.Value as string;
			if (!Target.ByName.TryGetValue(target, out var known))
			{
				Report(place, "binding", $"The target {target} of a binding of {name} is not one of {string.Join(", ", Target.ByName.Keys)}.");
				continue;
			}

			if (bindings.Of(member)!.ContainsKey(target))
			{
				Report(place, "binding", $"{name} has two bindings for {target}.");
				continue;
			}

			var binding = Binding.Read(template, import, !member.IsStatic, parameters.Length, out var problem);
			if (binding is null)
				Report(place, "binding", $"The binding of {name} for {target}: {problem}");
			else if (import is not null && known.ImportProblem(import) is { } refused)
				Report(place, "binding", refused);
			else
				bindings.Add(member, target, binding);
		}
	}

	/// <summary>
	/// An entry of a binding file for a type of .NET: a class that is not generic or static. Each target gives the type it
	/// writes and its import, checked at the target's line.
	/// </summary>
	private void ReadType(BindingEntry entry, INamedTypeSymbol type)
	{
		if (type is not { TypeKind: TypeKind.Class, IsGenericType: false, IsStatic: false })
		{
			problems.Add(new Problem(entry.Place.File, entry.Place.Line, "binding", $"{entry.Id} has a binding, so it is a class that is not generic or static."));
			return;
		}

		bindings.DeclareType(type, entry.Id, entry.Place);
		foreach (var given in entry.Targets)
		{
			if (given.Import is not null && Target.ByName[given.Target].ImportProblem(given.Import) is { } refused)
				problems.Add(new Problem(given.Place.File, given.Place.Line, "binding", refused));
			else
				bindings.AddType(type, given.Target, new TypeBinding(given.Type!, given.Import, given.Feature));
		}
	}

	/// <summary>
	/// An entry of a binding file for a method, a constructor or a property of .NET, with the checks of the attribute
	/// Bind: the member's at the id's line, and each template's and import's at its target's line.
	/// </summary>
	private void ReadMember(BindingEntry entry, ISymbol member)
	{
		void Refuse(Place place, string text) => problems.Add(new Problem(place.File, place.Line, "binding", text));

		if (member is not (IMethodSymbol { MethodKind: MethodKind.Ordinary or MethodKind.Constructor } or IPropertySymbol { IsIndexer: false }))
		{
			Refuse(entry.Place, $"{entry.Id} is not a method, a constructor, a property or a type, which a binding file binds. A getter is bound by the id of its property.");
			return;
		}

		bindings.Declare(member, entry.Id, entry.Place);
		CheckBound(member, entry.Id, text => Refuse(entry.Place, text));
		var parameters = ParametersOf(member);
		foreach (var given in entry.Targets)
		{
			if (given.Template is null)
			{
				if (FeatureCallOf(entry.Id, member, given) is { } call)
					bindings.Add(member, given.Target, new Binding([], null, true, given.Feature, call));
				continue;
			}

			var binding = Binding.Read(given.Template, given.Import, HasThis(member), parameters.Length, out var problem);
			if (binding is null)
				Refuse(given.Place, $"The binding of {entry.Id} for {given.Target}: {problem}");
			else if (given.Import is not null && Target.ByName[given.Target].ImportProblem(given.Import) is { } refused)
				Refuse(given.Place, refused);
			else
				bindings.Add(member, given.Target, binding with { Feature = given.Feature });
		}
	}

	/// <summary>
	/// The static method of the class of a feature of C# that a binding with no template calls in place of a static method
	/// of .NET: the method of the same name, the same types of parameters and the same return. Null when the member or the
	/// feature has none, which is refused at the line of the binding's target.
	/// </summary>
	private FeatureCall? FeatureCallOf(string id, ISymbol member, TargetEntry given)
	{
		void Refuse(string text) => problems.Add(new Problem(given.Place.File, given.Place.Line, "binding", text));

		var feature = given.Feature!;
		var name = Feature.ClassName(feature);
		if (member is not IMethodSymbol { MethodKind: MethodKind.Ordinary, IsStatic: true } method)
		{
			Refuse($"The binding of {id} for {given.Target} calls a member of the feature {feature}, which replaces a static method and not {id}.");
			return null;
		}

		var type = compilation.GetSymbolsWithName(name, SymbolFilter.Type).OfType<INamedTypeSymbol>()
			.FirstOrDefault(found => found.ContainingType is null && found.DeclaringSyntaxReferences.Any(reference => _unitOfPath.GetValueOrDefault(reference.SyntaxTree.FilePath) == feature));
		var found = type?.GetMembers(method.Name).OfType<IMethodSymbol>().FirstOrDefault(candidate =>
			candidate is { MethodKind: MethodKind.Ordinary, IsStatic: true, IsGenericMethod: false }
			&& SymbolEqualityComparer.Default.Equals(candidate.ReturnType, method.ReturnType)
			&& candidate.Parameters.Length == method.Parameters.Length
			&& candidate.Parameters.Zip(method.Parameters).All(pair => pair.First.RefKind == pair.Second.RefKind && SymbolEqualityComparer.Default.Equals(pair.First.Type, pair.Second.Type)));
		if (type is null || found is null)
		{
			Refuse($"The binding of {id} for {given.Target} calls {name}.{method.Name} of the feature {feature}, which has no static method of that name with the parameters and the return of {id}.");
			return null;
		}

		return new FeatureCall(new TypeReference(Joined(type), feature, false, Feature: feature), found.Name, Signature(found));
	}

	/// <summary>
	/// Refuses a bound member that the output cannot call: a property with a setter, a generic or extension method, a
	/// member that is virtual, abstract or override, and a parameter or a return outside the subset. An override of .NET
	/// in a sealed type is taken, because each call of it is of that type.
	/// </summary>
	private void CheckBound(ISymbol member, string name, Action<string> refuse)
	{
		var parameters = ParametersOf(member);
		var returns = member switch
		{
			IMethodSymbol { MethodKind: MethodKind.Constructor } constructor => constructor.ContainingType,
			IMethodSymbol method => method.ReturnType,
			_ => ((IPropertySymbol)member).Type,
		};
		var isSealed = !IsSource(member) && (member.IsSealed || member.ContainingType.IsSealed);
		if (member is IPropertySymbol { SetMethod: not null })
			refuse($"The property {name} has a binding, so it has a getter and no setter.");
		if (member is IMethodSymbol { IsGenericMethod: true } or IMethodSymbol { IsExtensionMethod: true })
			refuse($"The method {name} has a binding, so it is not generic and not an extension method.");
		if (member.IsVirtual || member.IsAbstract || (member.IsOverride && !isSealed))
			refuse($"{name} has a binding, so it is not virtual, abstract or override.");
		foreach (var parameter in parameters.Where(parameter => parameter.RefKind != RefKind.None || parameter.IsParams || IsSpan(parameter.Type) || !Lowers(parameter.Type)))
			refuse($"The parameter {parameter.Name} of {name} is one value of a type of the subset, because {name} has a binding: not a span, and not ref, out, in or params.");
		if (IsSpan(returns) || !Lowers(returns))
			refuse($"{name} has a binding and returns {returns.ToDisplayString()}, which has no lowering.");
	}

	private static ImmutableArray<IParameterSymbol> ParametersOf(ISymbol member) => member is IMethodSymbol method ? method.Parameters : ((IPropertySymbol)member).Parameters;

	/// <summary>Whether a call of the member has a receiver, which a template writes as <c>{this}</c>.</summary>
	private static bool HasThis(ISymbol member) => !member.IsStatic && member is not IMethodSymbol { MethodKind: MethodKind.Constructor };

	/// <summary>
	/// A call of a member with a binding. When every binding writes the receiver and the arguments once each and in C#'s
	/// order, they are written in place. Otherwise each one that is not a name or a constant is read once into a local
	/// before the statement, in C#'s order, so every target evaluates each once and in C#'s order.
	/// </summary>
	private Expr LowerBound(ExpressionSyntax syntax, ISymbol member, Expr? receiver, List<Expr> arguments, IReadOnlyDictionary<string, Binding> bound, IrType type)
	{
		RefuseUnit(member.ContainingType, syntax);
		var name = member is IMethodSymbol { MethodKind: MethodKind.Constructor } ? "new " + member.ContainingType.Name : member.Name;
		List<Expr> values = receiver is null ? arguments : [receiver, .. arguments];
		var inPlace = bound.Values.All(binding => binding.WritesInOrder(receiver is not null, arguments.Count));
		if (!inPlace && values.Any(value => !IsName(value)))
		{
			if (_before is null || !Hoists(syntax))
			{
				Report(
					syntax, "binding",
					$"A binding of {name} writes a value twice, not at all or out of C#'s order, so the output reads the call's values into locals before its statement, which here would change what runs first. Assign the values to locals first.");
			}
			else
			{
				values = [.. values.Select(Held)];
			}
		}

		return receiver is null
			? new BoundCall(name, null, values, bound, type)
			: new BoundCall(name, values[0], [.. values.Skip(1)], bound, type);
	}

	/// <summary>A value read into a local before the statement, unless it is a name or a constant.</summary>
	private Expr Held(Expr value)
	{
		if (IsName(value))
			return value;
		var held = new Name(Fresh("b"), value.Type);
		_before!.Add(new Declare(held.Identifier, held.Type, value));
		return held;
	}

	/// <summary>A value that reading again gives again and does nothing else: a local, a parameter, <c>this</c>, a field, an element of a name or a constant.</summary>
	private static bool IsName(Expr value) => value switch
	{
		Literal or NullLiteral or Name or ThisRef => true,
		NonNull nonNull => IsName(nonNull.Operand),
		FieldRef { Target: null or ThisRef } => true,
		Element { Array: Name, Index: Literal } => true,
		_ => false,
	};

	/// <summary>
	/// Whether a call's values can be read into locals before the statement that holds it without changing C#'s order: the
	/// statement evaluates the call once, and what it evaluates before the call has no side effect.
	/// </summary>
	private static bool Hoists(ExpressionSyntax call)
	{
		SyntaxNode child = call;
		for (var node = call.Parent; node is not null; child = node, node = node.Parent)
		{
			switch (node)
			{
				case ExpressionStatementSyntax or LocalDeclarationStatementSyntax or ReturnStatementSyntax:
					return true;
				case IfStatementSyntax branch:
					return child == branch.Condition;
				case SwitchStatementSyntax switching:
					return child == switching.Expression;
				case ArrowExpressionClauseSyntax arrow:
					return arrow.Parent is BaseMethodDeclarationSyntax or BasePropertyDeclarationSyntax or AccessorDeclarationSyntax;
			}

			var keeps = node switch
			{
				ParenthesizedExpressionSyntax or CastExpressionSyntax or CheckedExpressionSyntax or ArgumentSyntax or EqualsValueClauseSyntax or VariableDeclaratorSyntax => true,
				PrefixUnaryExpressionSyntax or PostfixUnaryExpressionSyntax or BaseObjectCreationExpressionSyntax => true,
				VariableDeclarationSyntax declaration => declaration.Parent is LocalDeclarationStatementSyntax,
				MemberAccessExpressionSyntax access => child == access.Expression,
				BaseArgumentListSyntax list => list.Arguments.TakeWhile(argument => argument != child).All(argument => IsPure(argument.Expression)),
				InvocationExpressionSyntax invocation => child != invocation.ArgumentList || invocation.Expression is not MemberAccessExpressionSyntax access || IsPure(access.Expression),
				ElementAccessExpressionSyntax element => child == element.Expression || IsPure(element.Expression),
				ConditionalExpressionSyntax conditional => child == conditional.Condition,
				BinaryExpressionSyntax binary => child == binary.Left
					|| (!binary.IsKind(SyntaxKind.LogicalAndExpression) && !binary.IsKind(SyntaxKind.LogicalOrExpression) && !binary.IsKind(SyntaxKind.CoalesceExpression) && IsPure(binary.Left)),
				AssignmentExpressionSyntax assignment => !assignment.IsKind(SyntaxKind.CoalesceAssignmentExpression) && (child == assignment.Left || IsPure(assignment.Left)),
				_ => false,
			};
			if (!keeps)
				return false;
		}

		return false;
	}
}
