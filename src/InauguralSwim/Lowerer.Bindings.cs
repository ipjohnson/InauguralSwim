using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

internal sealed partial class Lowerer
{
	private const string BindAttribute = "InauguralSwim.Annotations.BindAttribute";

	/// <summary>
	/// Fills <see cref="Bindings"/> from the attribute Bind of each method and property of the units. The transpiler finds
	/// the attribute by its full name. A binding that is refused is reported at the attribute's line, and its member is
	/// still bound, so its body is not lowered.
	/// </summary>
	private void ReadBindings()
	{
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
		bindings.Declare(member, line);
		var name = $"{member.ContainingType.Name}.{member.Name}";
		var (parameters, returns) = member switch
		{
			IMethodSymbol method => (method.Parameters, method.ReturnType),
			_ => (((IPropertySymbol)member).Parameters, ((IPropertySymbol)member).Type),
		};

		void Refuse(string text) => problems.Add(new Problem(line.File, line.Line, "binding", text));

		if (member is IPropertySymbol { SetMethod: not null })
			Refuse($"The property {name} has a binding, so it has a getter and no setter.");
		if (member is IMethodSymbol { IsGenericMethod: true } or IMethodSymbol { IsExtensionMethod: true })
			Refuse($"The method {name} has a binding, so it is not generic and not an extension method.");
		if (member.IsVirtual || member.IsAbstract || member.IsOverride)
			Refuse($"{name} has a binding, so it is not virtual, abstract or override.");
		foreach (var parameter in parameters.Where(parameter => parameter.RefKind != RefKind.None || parameter.IsParams || IsSpan(parameter.Type) || !Lowers(parameter.Type)))
			Refuse($"The parameter {parameter.Name} of {name} is one value of a type of the subset, because {name} has a binding: not a span, and not ref, out, in or params.");
		if (IsSpan(returns) || !Lowers(returns))
			Refuse($"{name} has a binding and returns {returns.ToDisplayString()}, which has no lowering.");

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
	/// A call of a member with a binding. When every binding writes the receiver and the arguments once each and in C#'s
	/// order, they are written in place. Otherwise each one that is not a name or a constant is read once into a local
	/// before the statement, in C#'s order, so every target evaluates each once and in C#'s order.
	/// </summary>
	private Expr LowerBound(ExpressionSyntax syntax, ISymbol member, Expr? receiver, List<Expr> arguments, IReadOnlyDictionary<string, Binding> bound, IrType type)
	{
		RefuseUnit(member.ContainingType, syntax);
		List<Expr> values = receiver is null ? arguments : [receiver, .. arguments];
		var inPlace = bound.Values.All(binding => binding.WritesInOrder(receiver is not null, arguments.Count));
		if (!inPlace && values.Any(value => !IsName(value)))
		{
			if (_before is null || !Hoists(syntax))
			{
				Report(
					syntax, "binding",
					$"A binding of {member.Name} writes a value twice, not at all or out of C#'s order, so the output reads the call's values into locals before its statement, which here would change what runs first. Assign the values to locals first.");
			}
			else
			{
				values = [.. values.Select(Held)];
			}
		}

		return receiver is null
			? new BoundCall(member.Name, null, values, bound, type)
			: new BoundCall(member.Name, values[0], [.. values.Skip(1)], bound, type);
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
