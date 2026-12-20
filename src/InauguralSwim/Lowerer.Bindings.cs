using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

internal sealed partial class Lowerer
{
	private const string BindAttribute = "InauguralSwim.BindAttribute";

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

			var symbol = DocumentationCommentId.GetFirstSymbolForDeclarationId(entry.Id, compilations.Top);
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

		foreach (var tree in compilations.Trees.Where(tree => _unitOfPath.ContainsKey(tree.FilePath)))
		{
			var model = Model(tree);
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
		CheckBound(member, name, false, text => problems.Add(new Problem(line.File, line.Line, "binding", text)));
		var parameters = BoundParameters(member);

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

			var binding = Binding.Read(template, import, !member.IsStatic, parameters.Count, out var problem);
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

		if (member is not (IMethodSymbol { MethodKind: MethodKind.Ordinary or MethodKind.Constructor } or IPropertySymbol))
		{
			Refuse(entry.Place, $"{entry.Id} is not a method, a constructor, a property, an indexer or a type, which a binding file binds. A getter is bound by the id of its property, and an indexer by the id of its property Item.");
			return;
		}

		bindings.Declare(member, entry.Id, entry.Place);
		var callsFeatures = entry.Targets.Count > 0 && entry.Targets.All(given => given.Template is null && given.Feature is not null);
		CheckBound(member, entry.Id, callsFeatures, text => Refuse(entry.Place, text));
		var parameters = BoundParameters(member);
		foreach (var given in entry.Targets)
		{
			if (given.Template is null)
			{
				if (FeatureCallOf(entry.Id, member, given) is { } call)
					bindings.Add(member, given.Target, new Binding([], null, true, given.Feature, call));
				continue;
			}

			var binding = Binding.Read(given.Template, given.Import, HasThis(member), parameters.Count, out var problem);
			if (binding is null)
				Refuse(given.Place, $"The binding of {entry.Id} for {given.Target}: {problem}");
			else if (given.Import is not null && Target.ByName[given.Target].ImportProblem(given.Import) is { } refused)
				Refuse(given.Place, refused);
			else
				bindings.Add(member, given.Target, binding with { Feature = given.Feature });
		}
	}

	/// <summary>
	/// The static method of the class of a feature of C# that a binding with no template calls in place of a method of
	/// .NET: the method of the same name and the same return, whose parameters are the receiver of an instance method and
	/// then the method's parameters without those the output leaves out, as <see cref="BoundParameters"/> gives them. Null
	/// when the member or the feature has none, which is refused at the line of the binding's target.
	/// </summary>
	private FeatureCall? FeatureCallOf(string id, ISymbol member, TargetEntry given)
	{
		void Refuse(string text) => problems.Add(new Problem(given.Place.File, given.Place.Line, "binding", text));

		var feature = given.Feature!;
		var name = Feature.ClassName(feature);
		if (member is not IMethodSymbol { MethodKind: MethodKind.Ordinary } method)
		{
			Refuse($"The binding of {id} for {given.Target} calls a member of the feature {feature}, which replaces a method and not {id}.");
			return null;
		}

		List<(ITypeSymbol Type, RefKind RefKind)> expected =
		[
			.. method.IsStatic ? [] : new[] { ((ITypeSymbol)method.ContainingType, RefKind.None) },
			.. BoundParameters(method).Select(parameter => (parameter.Type, parameter.RefKind)),
		];
		var type = compilations.Features.GetSymbolsWithName(name, SymbolFilter.Type).OfType<INamedTypeSymbol>()
			.FirstOrDefault(found => found.ContainingType is null && found.DeclaringSyntaxReferences.Any(reference => _unitOfPath.GetValueOrDefault(reference.SyntaxTree.FilePath) == feature));
		// A member of a generic type, as List<T>.Exists, is replaced by a method with a type parameter for each of the type's.
		ImmutableArray<ITypeSymbol> typeParameters = method.IsGenericMethod ? [] : method.ContainingType.TypeArguments;
		IMethodSymbol? Matched(IMethodSymbol candidate)
		{
			if (candidate is not { MethodKind: MethodKind.Ordinary, IsStatic: true } || candidate.TypeParameters.Length != typeParameters.Length)
				return null;
			var constructed = candidate.IsGenericMethod ? candidate.Construct([.. typeParameters]) : candidate;
			return SymbolEqualityComparer.Default.Equals(constructed.ReturnType, method.ReturnType)
				&& constructed.Parameters.Length == expected.Count
				&& constructed.Parameters.Zip(expected).All(pair => pair.First.RefKind == pair.Second.RefKind && SymbolEqualityComparer.Default.Equals(pair.First.Type, pair.Second.Type))
				? candidate
				: null;
		}

		var found = type?.GetMembers(method.Name).OfType<IMethodSymbol>().Select(Matched).FirstOrDefault(matched => matched is not null);
		if (type is null || found is null)
		{
			var receiver = method.IsStatic ? "" : ", its receiver first,";
			var generic = typeParameters.Length == 0 ? "" : $", generic in the {typeParameters.Length} type parameters of {method.ContainingType.Name},";
			Refuse($"The binding of {id} for {given.Target} calls {name}.{method.Name} of the feature {feature}, which has no static method of that name{generic} with the parameters{receiver} and the return of {id}.");
			return null;
		}

		return new FeatureCall(new TypeReference(Joined(type), feature, false, Feature: feature), found.Name, Signature(found), found.IsGenericMethod);
	}

	/// <summary>
	/// Refuses a bound member that the output cannot call: a property of the sources with a setter, a generic or extension
	/// method, a member that is virtual, abstract or override, and a parameter or a return outside the subset. An override
	/// of .NET in a sealed type is taken, because each call of it is of that type. A property of .NET may have a setter,
	/// and an assignment to it is refused where it is. With <paramref name="callsFeatures"/>, as when each target calls a
	/// member of a feature of C#, a parameter may be out, because the feature's method takes what an out parameter is.
	/// </summary>
	private void CheckBound(ISymbol member, string name, bool callsFeatures, Action<string> refuse)
	{
		var parameters = BoundParameters(member);
		var returns = member switch
		{
			IMethodSymbol { MethodKind: MethodKind.Constructor } constructor => constructor.ContainingType,
			IMethodSymbol method => method.ReturnType,
			_ => ((IPropertySymbol)member).Type,
		};
		var isSealed = !IsSource(member) && (member.IsSealed || member.ContainingType.IsSealed);
		if (member is IPropertySymbol { SetMethod: not null } && IsSource(member))
			refuse($"The property {name} has a binding, so it has a getter and no setter.");
		// A generic method of .NET that returns no type parameter of its own, as List<T>.ConvertAll, is taken: each target infers its type arguments from the arguments.
		var takesGeneric = member is IMethodSymbol { IsGenericMethod: true } generic && !IsSource(generic)
			&& generic.ReturnType is not ITypeParameterSymbol { TypeParameterKind: TypeParameterKind.Method };
		if (member is IMethodSymbol { IsExtensionMethod: true } || (member is IMethodSymbol { IsGenericMethod: true } && !takesGeneric))
			refuse($"The method {name} has a binding, so it is not an extension method, and not generic unless it is a method of .NET that returns no type parameter of its own.");
		// A type of the sources implements no interface of .NET, so each call of a member of one reaches .NET's.
		var isInterfaceOfDotNet = !IsSource(member) && member.ContainingType.TypeKind == TypeKind.Interface;
		if ((member.IsVirtual || member.IsAbstract || (member.IsOverride && !isSealed)) && !isInterfaceOfDotNet)
			refuse($"{name} has a binding, so it is not virtual, abstract or override.");
		bool Takes(IParameterSymbol parameter) => parameter.RefKind == RefKind.Out && callsFeatures
			? Primitive(parameter.Type) is Kind.Int or Kind.Double or Kind.Char or Kind.Bool || (parameter.Type is INamedTypeSymbol { TypeKind: TypeKind.Class } named && IsSource(named))
			: parameter.RefKind == RefKind.None && !IsSpan(parameter.Type) && Lowers(parameter.Type);
		foreach (var parameter in parameters.Where(parameter => !Takes(parameter)))
			refuse($"The parameter {parameter.Name} of {name} is one value of a type of the subset, because {name} has a binding: not a span, and not ref, out or in. A binding that calls a feature of C# takes out.");
		if (IsSpan(returns) || !Lowers(returns))
			refuse($"{name} has a binding and returns {returns.ToDisplayString()}, which has no lowering.");
	}

	private static ImmutableArray<IParameterSymbol> ParametersOf(ISymbol member) => member is IMethodSymbol method ? method.Parameters : ((IPropertySymbol)member).Parameters;

	/// <summary>
	/// The parameters of a bound member that a call passes to the output, which a template numbers: those of a member of
	/// the sources, and those of a member of .NET without the parameters of <see cref="FixedOf"/>, whose one value the
	/// call passes and the output leaves out.
	/// </summary>
	private static List<IParameterSymbol> BoundParameters(ISymbol member) => [.. ParametersOf(member).Where(parameter => FixedOf(parameter) == Fixed.None)];

	/// <summary>A parameter of a member of .NET whose one value the subset takes, which the output leaves out.</summary>
	private enum Fixed
	{
		None,

		/// <summary>A StringComparison, which is Ordinal, as every target compares strings.</summary>
		Comparison,

		/// <summary>An IFormatProvider, which is CultureInfo.InvariantCulture, as every target formats and parses.</summary>
		Provider,

		/// <summary>A StringSplitOptions, which is None, as each target splits.</summary>
		SplitOptions,
	}

	private static Fixed FixedOf(IParameterSymbol parameter) => IsSource(parameter.ContainingSymbol) || parameter.RefKind != RefKind.None
		? Fixed.None
		: parameter.Type.ToDisplayString() switch
		{
			"System.StringComparison" => Fixed.Comparison,
			"System.IFormatProvider" or "System.IFormatProvider?" => Fixed.Provider,
			"System.StringSplitOptions" => Fixed.SplitOptions,
			_ => Fixed.None,
		};

	/// <summary>
	/// Refuses the value of a parameter of <see cref="FixedOf"/> that is not the one the subset takes: the argument, or
	/// the parameter's default when the call leaves it out. A culture other than the invariant one and a comparison other
	/// than the ordinal one have the rule <c>culture</c>.
	/// </summary>
	private void CheckFixed(IMethodSymbol method, IParameterSymbol parameter, ExpressionSyntax? value, SyntaxNode at)
	{
		var where = (SyntaxNode?)value ?? at;
		var name = $"{method.ContainingType.Name}.{method.Name}";
		object? constant = value is null
			? parameter.HasExplicitDefaultValue ? parameter.ExplicitDefaultValue : null
			: _model.GetConstantValue(value) is { HasValue: true } given ? given.Value : null;
		switch (FixedOf(parameter))
		{
			case Fixed.Comparison when constant is not (int)StringComparison.Ordinal:
				Report(where, "culture", method.ContainingType.SpecialType == SpecialType.System_String
					? $"{name} compares with StringComparison.Ordinal or OrdinalIgnoreCase. Another comparison has no lowering."
					: $"{name} compares with StringComparison.Ordinal, as every target compares strings. Another comparison has no lowering.");
				break;
			case Fixed.SplitOptions when constant is not (int)StringSplitOptions.None:
				Report(where, "call", $"{name} splits with StringSplitOptions.None, as each target splits. Skip or trim the parts in a loop.");
				break;
			case Fixed.Provider when value is null || _model.GetSymbolInfo(value).Symbol is not IPropertySymbol
			{
				Name: "InvariantCulture", ContainingType: { Name: "CultureInfo", ContainingNamespace: { Name: "Globalization", ContainingNamespace.Name: "System" } },
			}:
				Report(where, "culture", $"{name} formats and parses with CultureInfo.InvariantCulture, as every target does. Another culture has no lowering.");
				break;
		}
	}

	/// <summary>
	/// The text of the rule <c>culture</c> for a member of .NET without a binding whose overload with a StringComparison or
	/// an IFormatProvider has one: this overload reads the current culture, and that one takes the ordinal comparison or
	/// the invariant culture. Null when the member has no such overload.
	/// </summary>
	private string? CultureOverload(IMethodSymbol method)
	{
		if (IsSource(method))
			return null;
		var own = method.Parameters.Select(FixedOf).ToHashSet();
		foreach (var other in method.ContainingType.GetMembers(method.Name).OfType<IMethodSymbol>().Where(other => bindings.Of(other) is not null))
		{
			var kinds = other.Parameters.Select(FixedOf).ToHashSet();
			if (kinds.Contains(Fixed.Comparison) && !own.Contains(Fixed.Comparison))
				return $"{method.ContainingType.Name}.{method.Name} of these parameters compares by the current culture. Pass StringComparison.Ordinal, which the subset takes.";
			if (kinds.Contains(Fixed.Provider) && !own.Contains(Fixed.Provider))
				return $"{method.ContainingType.Name}.{method.Name} of these parameters reads the current culture. Pass CultureInfo.InvariantCulture, which the subset takes.";
		}

		return null;
	}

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
		// A value that a binding leaves out may be left out when it is a name or a constant, which does nothing when read.
		var inPlace = bound.Values.All(binding => binding.WritesInOrder(receiver is not null, arguments.Count, slot => IsName(values[receiver is null ? slot : slot - Binding.This])));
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

		var call = receiver is null
			? new BoundCall(name, null, values, bound, type)
			: new BoundCall(name, values[0], [.. values.Skip(1)], bound, type);
		return bound.Values.Any(binding => binding.Call is { IsGeneric: true })
			? call with { TypeArguments = [.. member.ContainingType.TypeArguments.Select(argument => Map(argument, syntax))] }
			: call;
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
	/// statement evaluates the call once, and what it evaluates before the call is quiet, as <see cref="IsQuiet"/> gives.
	/// A branch that <see cref="Branch"/> lowers into statements of its own is where its calls read their locals, and so is
	/// the initializer of an object that <see cref="Made"/> makes, whose values it lowers after the object. A static
	/// field's value reads its locals in the method that gives it, and an instance field's in each constructor that runs
	/// its initializer.
	/// </summary>
	private bool Hoists(ExpressionSyntax call)
	{
		SyntaxNode child = call;
		for (var node = call.Parent; node is not null; child = node, node = node.Parent)
		{
			if (child is ExpressionSyntax branch && _branches.Contains(branch))
				return true;
			if (node is InitializerExpressionSyntax && node.Parent is ExpressionSyntax made && _made.Contains(made))
				return true;
			switch (node)
			{
				case ExpressionStatementSyntax or LocalDeclarationStatementSyntax or ReturnStatementSyntax:
					return true;
				case FieldDeclarationSyntax:
					return true;
				case IfStatementSyntax branching:
					return child == branching.Condition;
				case SwitchStatementSyntax switching:
					return child == switching.Expression;
				case ForEachStatementSyntax loop:
					return child == loop.Expression;
				case ArrowExpressionClauseSyntax arrow:
					return arrow.Parent is BaseMethodDeclarationSyntax or BasePropertyDeclarationSyntax or AccessorDeclarationSyntax or LocalFunctionStatementSyntax;
				case LambdaExpressionSyntax lambda:
					return child == lambda.ExpressionBody;
			}

			var keeps = node switch
			{
				ParenthesizedExpressionSyntax or CastExpressionSyntax or CheckedExpressionSyntax or ArgumentSyntax or EqualsValueClauseSyntax or VariableDeclaratorSyntax => true,
				PrefixUnaryExpressionSyntax or PostfixUnaryExpressionSyntax or ExpressionElementSyntax or ArrayTypeSyntax or InterpolationSyntax => true,
				InterpolatedStringExpressionSyntax interpolated => interpolated.Contents.TakeWhile(content => content != child).All(content => content is not InterpolationSyntax hole || IsQuiet(hole.Expression)),
				BaseObjectCreationExpressionSyntax creation => child != creation.Initializer || creation.ArgumentList is null || creation.ArgumentList.Arguments.All(argument => IsQuiet(argument.Expression)),
				ArrayCreationExpressionSyntax creation => child == creation.Type,
				ArrayRankSpecifierSyntax rank => rank.Sizes.TakeWhile(size => size != child).All(IsQuiet),
				CollectionExpressionSyntax collection => collection.Elements.TakeWhile(element => element != child).All(element => element is ExpressionElementSyntax { Expression: var value } && IsQuiet(value)),
				InitializerExpressionSyntax { RawKind: (int)SyntaxKind.CollectionInitializerExpression } list => list.Expressions.TakeWhile(value => value != child).All(IsQuiet),
				InitializerExpressionSyntax { RawKind: (int)SyntaxKind.ObjectInitializerExpression or (int)SyntaxKind.WithInitializerExpression } members =>
					members.Expressions.TakeWhile(value => value != child).All(IsQuietMember),
				WithExpressionSyntax with => child == with.Expression || IsQuiet(with.Expression),
				IsPatternExpressionSyntax test => child == test.Expression,
				SwitchExpressionSyntax switching => child == switching.GoverningExpression,
				ConditionalAccessExpressionSyntax conditional => child == conditional.Expression,
				VariableDeclarationSyntax declaration => declaration.Parent is LocalDeclarationStatementSyntax or FieldDeclarationSyntax,
				MemberAccessExpressionSyntax access => child == access.Expression,
				BaseArgumentListSyntax list => list.Arguments.TakeWhile(argument => argument != child).All(argument => IsQuiet(argument.Expression)),
				InvocationExpressionSyntax invocation => child != invocation.ArgumentList || invocation.Expression is not MemberAccessExpressionSyntax access || IsQuiet(access.Expression),
				ElementAccessExpressionSyntax element => child == element.Expression || IsQuiet(element.Expression) || IsRangeCopy(element),
				// A start with a side effect is read into a local before the end, as the end is.
				RangeExpressionSyntax => true,
				ConditionalExpressionSyntax conditional => child == conditional.Condition,
				BinaryExpressionSyntax binary => child == binary.Left
					|| (!binary.IsKind(SyntaxKind.LogicalAndExpression) && !binary.IsKind(SyntaxKind.LogicalOrExpression) && !binary.IsKind(SyntaxKind.CoalesceExpression)
						&& (IsQuiet(binary.Left) || IsWrittenBack(binary.Left))),
				AssignmentExpressionSyntax assignment => !assignment.IsKind(SyntaxKind.CoalesceAssignmentExpression)
					&& (child == assignment.Left || IsPure(assignment.Left) || assignment.Left is DeclarationExpressionSyntax),
				_ => false,
			};
			if (!keeps)
				return false;
		}

		return false;
	}

	/// <summary>
	/// Whether an expression that a statement evaluates before a call leaves nothing that reading the call into locals before
	/// the statement could change: it has no side effect, as <see cref="IsPure"/> gives, it is a collection expression of
	/// such values, or it is <c>AsSpan</c> or <c>Trim</c> of such a value or a slice of one, a call of the sources that
	/// returns a span, which is read into locals before the statement in its turn, <c>Math.Min</c> or <c>Math.Max</c> of
	/// such values, which never throw, or an argument that <see cref="CallArguments"/> read into a local before the statement.
	/// </summary>
	private bool IsQuiet(ExpressionSyntax syntax)
	{
		if (IsPure(syntax) || _heldArguments.Contains(syntax))
			return true;

		// An object with an initializer and a with expression are made into a local before the statement in their turn.
		if (Initialized(syntax) is not null)
			return true;

		// A new collection of quiet elements is made the same whether it is made before or after the call.
		if (Unwrap(syntax) is CollectionExpressionSyntax collection)
			return collection.Elements.All(item => item is ExpressionElementSyntax { Expression: var value } && IsQuiet(value));
		if (Unwrap(syntax) is ElementAccessExpressionSyntax element)
			return element.ArgumentList.Arguments.All(argument => argument.Expression is RangeExpressionSyntax range
				? (range.LeftOperand is null || IsPure(range.LeftOperand)) && (range.RightOperand is null || IsPure(range.RightOperand))
				: IsPure(argument.Expression)) && IsQuiet(element.Expression);
		if (Unwrap(syntax) is not InvocationExpressionSyntax invocation || _model.GetSymbolInfo(invocation).Symbol is not IMethodSymbol method
			|| !invocation.ArgumentList.Arguments.All(argument => argument.RefKindKeyword.IsKind(SyntaxKind.None) && IsPure(argument.Expression)))
			return false;
		var receiver = invocation.Expression is MemberAccessExpressionSyntax access ? access.Expression : null;
		if (method.Name is "Min" or "Max" && IsSystemType(method.ContainingType, "Math"))
			return true;
		if (method.Name is "AsSpan" or "Trim" or "TrimStart" or "TrimEnd" && IsSystemType(method.ContainingType, "MemoryExtensions"))
			return receiver is not null && IsQuiet(receiver);
		return IsSpan(method.ReturnType) && IsSource(method) && (receiver is null || IsPure(receiver));
	}

	/// <summary>
	/// Whether an operand is read into locals before the statement in its turn, so a call after it that is read into a local
	/// keeps C#'s order: a call that writes back an out or ref argument, as <see cref="CopiedRef"/> gives, whose object and
	/// other arguments are quiet, or <c>!</c> of one, or an operator that evaluates both of two such operands or quiet ones.
	/// </summary>
	private bool IsWrittenBack(ExpressionSyntax syntax) => Unwrap(syntax) switch
	{
		InvocationExpressionSyntax call => call.ArgumentList.Arguments.Any(argument => !argument.RefKindKeyword.IsKind(SyntaxKind.None) && IsCopiedPlace(argument.Expression))
			&& (call.Expression is not MemberAccessExpressionSyntax access || IsQuiet(access.Expression))
			&& call.ArgumentList.Arguments.All(argument => !argument.RefKindKeyword.IsKind(SyntaxKind.None) || IsQuiet(argument.Expression)),
		PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.LogicalNotExpression } not => IsWrittenBack(not.Operand),
		BinaryExpressionSyntax binary when !binary.IsKind(SyntaxKind.LogicalAndExpression) && !binary.IsKind(SyntaxKind.LogicalOrExpression) && !binary.IsKind(SyntaxKind.CoalesceExpression)
			&& !binary.IsKind(SyntaxKind.IsExpression) && !binary.IsKind(SyntaxKind.AsExpression) =>
			(IsQuiet(binary.Left) || IsWrittenBack(binary.Left)) && (IsQuiet(binary.Right) || IsWrittenBack(binary.Right)),
		_ => false,
	};

	/// <summary>An assignment of an object initializer that is quiet: of a field or an auto-property, which runs no code, to a quiet value.</summary>
	private bool IsQuietMember(ExpressionSyntax syntax) =>
		syntax is AssignmentExpressionSyntax { RawKind: (int)SyntaxKind.SimpleAssignmentExpression, Left: IdentifierNameSyntax member } assignment
		&& _model.GetSymbolInfo(member).Symbol switch
		{
			IFieldSymbol => true,
			IPropertySymbol property => IsAuto(property),
			_ => false,
		}
		&& IsQuiet(assignment.Right);
}
