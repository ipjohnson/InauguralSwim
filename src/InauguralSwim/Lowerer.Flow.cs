using System.Globalization;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

/// <summary>
/// The front end's part for control flow: exceptions, <c>throw</c>, <c>try</c>, <c>using</c>, local functions, and the
/// locals and parameters that lambdas and local functions capture. docs/subset.md gives the lowering of each and what is
/// refused.
/// </summary>
internal sealed partial class Lowerer
{
	// The names an exception has in a target as a member of its own: JavaScript's Error's, Dart's field and Java's Throwable's.
	private static readonly HashSet<string> ExceptionMembers =
	[
		"message", "name", "stack", "cause", "getMessage", "getLocalizedMessage", "getCause", "initCause", "getStackTrace", "setStackTrace", "fillInStackTrace",
		"printStackTrace", "addSuppressed", "getSuppressed", "stackTrace",
	];

	// The catch clauses around the statement being lowered, innermost last: the local C# declares and the clause's name.
	private readonly Stack<(ILocalSymbol? Local, string Identifier)> _catches = new();

	// The local functions written so far, which a block writes once where its plan puts them.
	private readonly HashSet<LocalFunctionStatementSyntax> _written = [];
	private readonly Dictionary<IMethodSymbol, string> _localFunctionNames = new(SymbolEqualityComparer.Default);

	private readonly Dictionary<ISymbol, bool> _heldLocals = new(SymbolEqualityComparer.Default);

	// Exceptions

	private static bool IsSystemException(ITypeSymbol? type) =>
		type is INamedTypeSymbol { Name: "Exception", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } };

	private static bool IsDisposable(ITypeSymbol? type) =>
		type is INamedTypeSymbol { Name: "IDisposable", ContainingNamespace: { Name: "System", ContainingNamespace.IsGlobalNamespace: true } };

	/// <summary>Whether a type is a class of the sources whose first base of .NET is one that <see cref="IsBaseException"/> gives.</summary>
	private bool IsSourceException(ITypeSymbol? type)
	{
		if (type is not INamedTypeSymbol { TypeKind: TypeKind.Class } named || !IsSource(named))
			return false;
		var at = named.BaseType;
		while (at is not null && IsSource(at))
			at = at.BaseType;
		return IsBaseException(at);
	}

	/// <summary>
	/// Whether a class of the sources may extend an exception of .NET: <c>Exception</c>, or one that neither it nor a base of
	/// it is bound or replaced, as <c>NotSupportedException</c>. Only a catch of every exception catches such an exception
	/// of .NET, so the class extends the target's exception as a class that extends <c>Exception</c> does.
	/// </summary>
	private bool IsBaseException(ITypeSymbol? type)
	{
		if (type is not INamedTypeSymbol { TypeKind: TypeKind.Class } || !IsException(type))
			return false;
		for (var at = type; at is not null && !IsSystemException(at); at = at.BaseType)
		{
			if (IsSource(at) || IsReplaced(at) || bindings.TypeOf(at) is not null)
				return false;
		}

		return true;
	}

	/// <summary>Whether a type is an exception of .NET that the class of a feature replaces, as <c>OperationCanceledException</c>.</summary>
	private static bool IsReplacedException(ITypeSymbol? type) => IsReplaced(type) && IsException(type);

	/// <summary>Whether a type is <c>Exception</c> or derives from it.</summary>
	private static bool IsException(ITypeSymbol? type)
	{
		for (var at = type; at is not null; at = at.BaseType)
		{
			if (IsSystemException(at))
				return true;
		}

		return false;
	}

	/// <summary>The bound exception of .NET that an exception of .NET is or derives from, or null for one that none is.</summary>
	private TypeReference? BoundError(ITypeSymbol type)
	{
		for (var at = type; at is not null && !IsSystemException(at); at = at.BaseType)
		{
			if (bindings.TypeOf(at) is { } bound)
				return bound;
		}

		return null;
	}

	/// <summary>
	/// Refuses a member of an exception of the sources whose name in the output is one the target's exception has, with the
	/// rule <c>exception</c>.
	/// </summary>
	private void RefuseExceptionMembers(INamedTypeSymbol symbol)
	{
		foreach (var member in symbol.GetMembers().Where(member => !member.IsImplicitlyDeclared))
		{
			if (OutputName(member) is { } name && ExceptionMembers.Contains(name) && member.DeclaringSyntaxReferences is [var reference, ..])
				Report(reference.GetSyntax(), "exception", $"{member.Name} is {name} in the output, which an exception of TypeScript, Dart or Java has as a member of its own.");
		}
	}

	/// <summary>
	/// <c>: base(message)</c> of a constructor of a class whose base is <c>Exception</c>, or <c>: Exception(message)</c> of
	/// its primary constructor, which gives the exception its message. <c>base(message, inner)</c> gives it the message,
	/// because the subset reads no inner exception. <c>base()</c>, and a constructor that calls no other, give it the text
	/// .NET writes from the exception's type. A class whose base is another exception of .NET, as
	/// <c>NotSupportedException</c>, calls <c>base(message)</c> or <c>base(message, inner)</c>, because .NET's text of
	/// <c>base()</c> is that exception's own.
	/// </summary>
	private ExceptionCall? ExceptionCallOf(INamedTypeSymbol exception, IMethodSymbol? called, BaseArgumentListSyntax? arguments, SyntaxNode? initializer, SyntaxNode at)
	{
		var extendsException = IsSystemException(exception.BaseType);
		switch (called)
		{
			case null when initializer is null && extendsException:
			case { Parameters: [] } when extendsException && IsSystemException(called.ContainingType):
				return DefaultExceptionCall(exception);
			case { Parameters: [{ Type.SpecialType: SpecialType.System_String }, ..] } when initializer is not null && IsBaseException(called.ContainingType)
				&& called.Parameters.Skip(1).All(parameter => IsSystemException(parameter.Type)):
				return new ExceptionCall(Arguments(arguments, called, initializer)[0]);
		}

		Report(
			initializer ?? at, "exception",
			extendsException
				? "A constructor of an exception of the sources calls base(), base(message) or base(message, inner)."
				: $"A constructor of an exception of the sources that extends {exception.BaseType!.Name} calls base(message) or base(message, inner), because .NET's message of base() is the text of {exception.BaseType.Name}.");
		return null;
	}

	/// <summary>The call of the base that gives an exception .NET's message of <c>base()</c>, which names its type.</summary>
	private static ExceptionCall DefaultExceptionCall(INamedTypeSymbol exception) =>
		new(new Literal($"Exception of type '{DotNetName(exception)}' was thrown.", IrType.String));

	/// <summary>A type's full name as .NET's reflection gives it, with a nested type after a <c>+</c>.</summary>
	private static string DotNetName(INamedTypeSymbol type) =>
		type.ContainingType is { } outer ? DotNetName(outer) + "+" + type.MetadataName
		: type.ContainingNamespace is { IsGlobalNamespace: false } space ? space.ToDisplayString() + "." + type.MetadataName
		: type.MetadataName;

	/// <summary><c>Message</c> of an exception of the sources. .NET writes its own text for its exceptions, so it is not read of one.</summary>
	private Expr LowerMessage(ExpressionSyntax syntax)
	{
		var receiver = syntax is MemberAccessExpressionSyntax access ? _model.GetTypeInfo(access.Expression).Type : syntax is MemberBindingExpressionSyntax ? _conditionalType : _type;
		if (IsSourceException(receiver))
			return new MessageOf(Receiver(syntax));
		Report(syntax, "exception", "Message is read only of an exception of a class of the sources, and this exception is of .NET. .NET writes its own text for its exceptions, which the targets do not. Throw and catch an exception of a class of the sources, whose message every target keeps.");
		return new Literal("", IrType.String);
	}

	/// <summary>
	/// <c>throw</c>: <c>throw;</c> and <c>throw e;</c> of the exception a catch clause caught throw it again, an exception
	/// of the sources or a bound one is thrown as it is, and a new exception of .NET is its bound exception or the target's
	/// error of throw, with its type and its constant message as the text.
	/// </summary>
	private void LowerThrow(ExpressionSyntax? value, SyntaxNode at, List<Stmt> into)
	{
		if (value is null || (Unwrap(value) is IdentifierNameSyntax name && _catches.Any(clause => clause.Local is not null
			&& SymbolEqualityComparer.Default.Equals(clause.Local, _model.GetSymbolInfo(name).Symbol))))
		{
			if (_catches.Count == 0)
			{
				Report(at, "exception", "throw; is in a catch clause.");
				return;
			}

			var caught = value is null ? _catches.Peek() : _catches.First(clause => SymbolEqualityComparer.Default.Equals(clause.Local, _model.GetSymbolInfo(value).Symbol));
			into.Add(new Rethrow(caught.Identifier));
			return;
		}

		var type = _model.GetTypeInfo(value).Type;
		if (Unwrap(value) is BaseObjectCreationExpressionSyntax creation && type is not null && !IsSource(type) && !IsReplaced(type)
			&& !(_model.GetSymbolInfo(creation).Symbol is IMethodSymbol constructor && bindings.Of(constructor) is not null))
		{
			var message = type.Name;
			if (creation.ArgumentList is { Arguments: [{ Expression: { } first }, ..] } && _model.GetConstantValue(first) is { HasValue: true, Value: string text })
				message += ": " + text;
			into.Add(new Throw(message, BoundError(type)));
			return;
		}

		if (!IsSourceException(type) && !IsReplacedException(type) && !(IsException(type) && bindings.TypeOf(type) is not null))
		{
			Report(value, "exception", $"A throw throws an exception of a class of the sources, a new exception of .NET or one a catch clause caught. {type?.ToDisplayString() ?? "This"} has no lowering.");
			return;
		}

		into.Add(new ThrowValue(LowerValue(value)));
	}

	/// <summary>
	/// A throw expression inside another expression, as <c>x ?? throw ...</c>, <c>c ? x : throw ...</c> or the arm
	/// <c>_ =&gt; throw ...</c>, which throws as <see cref="LowerThrow"/> does and is of the type of the expression around it.
	/// <c>throw e</c> of the exception a catch clause caught is refused, because Dart throws it again only as a statement.
	/// </summary>
	private Expr LowerThrowExpression(ThrowExpressionSyntax thrown)
	{
		var statements = new List<Stmt>();
		LowerThrow(thrown.Expression, thrown, statements);
		var info = _model.GetTypeInfo(thrown);
		var type = Map(info.ConvertedType ?? info.Type, thrown);
		switch (statements)
		{
			case [var single] when single is Throw or ThrowValue:
				return new ThrowExpr(single, type);
			case [Rethrow]:
				Report(thrown, "exception", "A throw expression throws a new exception or one of the sources. The exception a catch clause caught is thrown again by a statement.");
				break;
		}

		return Zero;
	}

	/// <summary>
	/// <c>try</c>. A catch clause catches an exception of a class of the sources, a bound exception of .NET, or every
	/// exception, as <c>catch</c> and <c>catch (Exception)</c> do. A filter is refused.
	/// </summary>
	private void LowerTry(TryStatementSyntax attempt, List<Stmt> into)
	{
		var caught = Fresh("e");
		var body = LowerBlock(attempt.Block.Statements, 0);
		var catches = new List<CatchClause>();
		foreach (var clause in attempt.Catches)
		{
			if (clause.Filter is not null)
				Report(clause.Filter, "exception", "A catch clause has no filter. Test the exception in the clause, and throw; it again.");
			var type = clause.Declaration is { } declared ? _model.GetTypeInfo(declared.Type).Type : null;
			var local = clause.Declaration is { } named && named.Identifier.Text.Length > 0 ? _model.GetDeclaredSymbol(named) : null;
			IrType? caughtType = null;
			var identifier = caught;
			if (type is not null && !IsSystemException(type))
			{
				if (!IsSourceException(type) && !IsReplacedException(type) && !(IsException(type) && bindings.TypeOf(type) is not null))
				{
					Report(clause.Declaration!.Type, "exception", $"A catch clause catches an exception of a class of the sources, a bound exception of .NET or every exception. {type.ToDisplayString()} has no lowering.");
					continue;
				}

				caughtType = Map(type, clause.Declaration!.Type) with { Nullable = false };
				identifier = local is null ? caught : Rename(local.Name);
			}

			_catches.Push((local, identifier));
			var handler = LowerBlock(clause.Block.Statements, 0);
			_catches.Pop();
			catches.Add(new CatchClause(caughtType, identifier, handler));
		}

		var final = attempt.Finally is { } finallyClause ? LowerBlock(finallyClause.Block.Statements, 0) : null;
		into.Add(new TryStatement(body, catches, final, caught));
	}

	// using

	/// <summary>
	/// <c>using (...)</c> as try and finally: each resource is made, then the rest runs in a try whose finally calls its
	/// <c>Dispose</c>, as C# does, the last resource innermost.
	/// </summary>
	private void LowerUsing(UsingStatementSyntax statement, List<Stmt> into)
	{
		if (statement.AwaitKeyword != default)
		{
			Report(statement, "statement", "await using has no lowering.");
			return;
		}

		if (statement.Declaration is { } declaration)
		{
			into.AddRange(Resources(declaration.Variables, 0, () => Statements(statement.Statement)));
			return;
		}

		var value = statement.Expression!;
		var type = _model.GetTypeInfo(value).Type;
		var held = new Name(Fresh("u"), TypeOf(value));
		into.Add(new Declare(held.Identifier, held.Type, LowerValue(value)));
		if (Dispose(type, held, value) is { } dispose)
			into.Add(new TryStatement(Statements(statement.Statement), [], [dispose], Fresh("e")));
	}

	/// <summary>The resources of <c>using</c> from <paramref name="index"/> on, each declared and disposed of around the next, and the body innermost.</summary>
	private List<Stmt> Resources(IReadOnlyList<VariableDeclaratorSyntax> variables, int index, Func<List<Stmt>> body)
	{
		if (index == variables.Count)
			return body();
		var variable = variables[index];
		var local = (ILocalSymbol)_model.GetDeclaredSymbol(variable)!;
		var statements = new List<Stmt>();
		var before = _before;
		_before = statements;
		LowerLocal(variable, statements);
		_before = before;
		var resource = new Name(Rename(local.Name), LocalType(local, variable));
		var rest = Resources(variables, index + 1, body);
		if (Dispose(local.Type, resource, variable) is { } dispose)
			statements.Add(new TryStatement(rest, [], [dispose], Fresh("e")));
		return statements;
	}

	/// <summary>
	/// The call of a resource's <c>Dispose</c>, when it is not null. A resource is of a class of the sources, or of a class of
	/// .NET that the class of a feature replaces, as <c>JsonDocument</c>, whose Dispose is the feature's.
	/// </summary>
	private Stmt? Dispose(ITypeSymbol? type, Name resource, SyntaxNode at)
	{
		var owner = type is INamedTypeSymbol replaced && IsReplaced(replaced) ? FeatureClass(replaced) : type;
		var dispose = owner is INamedTypeSymbol { TypeKind: TypeKind.Class or TypeKind.Struct } named && IsSource(named)
			? Compilation.GetSpecialType(SpecialType.System_IDisposable).GetMembers("Dispose").FirstOrDefault() is { } member
				? named.FindImplementationForInterfaceMember(member) as IMethodSymbol
				: null
			: null;
		if (dispose is null || !IsSource(dispose) || dispose.MethodKind != MethodKind.Ordinary)
		{
			Report(at, "statement", "using disposes of an object of a class or a struct of the sources, or of a class of .NET that a feature replaces, that implements IDisposable with a public Dispose.");
			return null;
		}

		var target = resource.Type.Nullable ? new NonNull(resource, resource.Type with { Nullable = false }) : (Expr)resource;
		Stmt call = new Evaluate(new Call(target, Owner(dispose.ContainingType, at), dispose.Name, [], false, IrType.Void, Signature(dispose)));
		return resource.Type.Nullable ? new IfElse(new Binary(BinaryOp.NotEqual, resource, new NullLiteral(resource.Type), false, IrType.Bool), call, null) : call;
	}

	/// <summary>A statement as a list, the statements of a block when it is one.</summary>
	private List<Stmt> Statements(StatementSyntax statement) => statement is BlockSyntax block ? LowerBlock(block.Statements, 0) : [Single(statement)];

	/// <summary>
	/// A local declaration with <c>using</c>, whose resources are disposed of at the end of the block: the rest of the
	/// block runs in the try of each.
	/// </summary>
	private void LowerUsingDeclaration(LocalDeclarationStatementSyntax local, IReadOnlyList<StatementSyntax> statements, int index, List<Stmt> into)
	{
		if (local.AwaitKeyword != default)
		{
			Report(local, "statement", "await using has no lowering.");
			return;
		}

		Hoist(local, into);
		into.AddRange(Resources(local.Declaration.Variables, 0, () => LowerBlock(statements, index + 1)));
	}

	// Local functions

	/// <summary>
	/// Writes the local functions of a block where the output declares them: after the statement that declares the last
	/// local of the block that each captures, itself or through the local functions it calls, and after those functions.
	/// A function that a statement before that names, or that calls another that calls it, is refused with the rule
	/// <c>local-function</c>. Each is written once, so the rest of a block after <c>stackalloc</c> writes those left.
	/// </summary>
	private void WriteLocalFunctions(IReadOnlyList<StatementSyntax> statements, int position, List<Stmt> into)
	{
		foreach (var function in Plan(statements).Where(planned => planned.Position <= position && _written.Add(planned.Function)))
			into.AddRange(LowerLocalFunctions(function.Function));
	}

	private List<(LocalFunctionStatementSyntax Function, int Position)> Plan(IReadOnlyList<StatementSyntax> statements)
	{
		var functions = statements.OfType<LocalFunctionStatementSyntax>().ToList();
		if (functions.Count == 0)
			return [];
		var symbols = functions.ToDictionary(function => (ISymbol)_model.GetDeclaredSymbol(function)!, function => function, SymbolEqualityComparer.Default);
		var positions = new Dictionary<LocalFunctionStatementSyntax, int>();
		var order = new List<LocalFunctionStatementSyntax>();
		var visiting = new HashSet<LocalFunctionStatementSyntax>();

		int Place(LocalFunctionStatementSyntax function)
		{
			if (positions.TryGetValue(function, out var known))
				return known;
			if (!visiting.Add(function))
			{
				Report(function, "local-function", $"{function.Identifier.Text} and a local function it calls call each other, and Dart declares a local function before it is named.");
				return 0;
			}

			var captured = Captured(function);
			var position = 0;
			for (var i = 0; i < statements.Count; i++)
			{
				if (statements[i] is not LocalFunctionStatementSyntax && Declares(statements[i]).Any(captured.Contains))
					position = i + 1;
			}

			foreach (var called in Called(function).Where(called => !SymbolEqualityComparer.Default.Equals(called, _model.GetDeclaredSymbol(function))))
			{
				if (symbols.TryGetValue(called, out var other))
					position = Math.Max(position, Place(other));
			}

			visiting.Remove(function);
			positions[function] = position;
			order.Add(function);
			var symbol = _model.GetDeclaredSymbol(function);
			for (var i = 0; i < position; i++)
			{
				if (statements[i] is not LocalFunctionStatementSyntax && Names(statements[i]).Any(named => SymbolEqualityComparer.Default.Equals(named, symbol)))
				{
					Report(statements[i], "local-function", $"This statement calls {function.Identifier.Text} before a statement that declares a local it captures, and the output declares the function after that statement.");
					break;
				}
			}

			return position;
		}

		foreach (var function in functions)
			Place(function);
		return [.. order.Select(function => (function, positions[function]))];
	}

	/// <summary>The locals a statement declares, in any statement or expression inside it.</summary>
	private IEnumerable<ISymbol> Declares(SyntaxNode statement) =>
		statement.DescendantNodesAndSelf().Where(node => node is VariableDeclaratorSyntax or SingleVariableDesignationSyntax or ForEachStatementSyntax or CatchDeclarationSyntax)
			.Select(node => _model.GetDeclaredSymbol(node)).OfType<ILocalSymbol>();

	/// <summary>The symbols a node names, but not the parameter of a named argument, which is the called method's.</summary>
	private IEnumerable<ISymbol> Names(SyntaxNode node) =>
		node.DescendantNodesAndSelf().OfType<IdentifierNameSyntax>().Where(name => name.Parent is not NameColonSyntax).Select(name => _model.GetSymbolInfo(name).Symbol).OfType<ISymbol>();

	/// <summary>The local functions a local function's body names.</summary>
	private IEnumerable<IMethodSymbol> Called(LocalFunctionStatementSyntax function) =>
		Names(function).OfType<IMethodSymbol>().Where(method => method.MethodKind == MethodKind.LocalFunction).Distinct(SymbolEqualityComparer.Default).Cast<IMethodSymbol>();

	/// <summary>
	/// The locals and parameters of the member around a lambda or a local function that its body names, with those the
	/// local functions it calls capture, each once, in the order they are first named.
	/// </summary>
	private List<ISymbol> Captured(SyntaxNode function, HashSet<SyntaxNode>? visiting = null)
	{
		visiting ??= [];
		visiting.Add(function);
		var captured = new List<ISymbol>();
		foreach (var symbol in Names(function))
		{
			if (symbol is ILocalSymbol or IParameterSymbol && !symbol.DeclaringSyntaxReferences.Any(reference => reference.SyntaxTree == function.SyntaxTree && function.Span.Contains(reference.Span))
				&& !captured.Contains(symbol, SymbolEqualityComparer.Default))
				captured.Add(symbol);
			if (symbol is IMethodSymbol { MethodKind: MethodKind.LocalFunction } called && called.DeclaringSyntaxReferences is [var declared]
				&& declared.GetSyntax() is LocalFunctionStatementSyntax other && !visiting.Contains(other))
			{
				foreach (var inner in Captured(other, visiting).Where(inner => !inner.DeclaringSyntaxReferences.Any(reference => function.Span.Contains(reference.Span))))
				{
					if (!captured.Contains(inner, SymbolEqualityComparer.Default))
						captured.Add(inner);
				}
			}
		}

		return captured;
	}

	/// <summary>
	/// A local function. It is not async. A generic one takes each type parameter in the type of a parameter, so every
	/// target infers its type arguments from a call's. It captures what a lambda may, and returns a tuple as a method does.
	/// One that returns a slice of one of its span parameters returns the packed number, as a method does, and the caller
	/// takes the array from the argument. One that returns another span returns its array with it.
	/// </summary>
	private LocalFunction LowerLocalFunction(LocalFunctionStatementSyntax function)
	{
		var symbol = (IMethodSymbol)_model.GetDeclaredSymbol(function)!;
		foreach (var parameter in symbol.TypeParameters.Where(parameter => !symbol.Parameters.Any(given => Mentions(given.Type, parameter))))
			Report(
				function.TypeParameterList!, "local-function",
				$"The type parameter {parameter.Name} of the local function {symbol.Name} is in the type of no parameter, so a target does not infer it from a call. Take it in a parameter, or write the function for each type.");
		if (symbol.IsAsync || function.Modifiers.Any(SyntaxKind.ExternKeyword) || function.Modifiers.Any(SyntaxKind.UnsafeKeyword))
			Report(function, "local-function", "An async, extern or unsafe local function has no lowering.");
		var name = LocalFunctionName(symbol);
		if (VariableNames(symbol).Contains(name))
			Report(function, "local-function", $"The local function {symbol.Name} is {name} in the output, which is the name of a local or a parameter of its member.");
		var captures = CheckCaptures(function, "local-function")
			.SelectMany(captured => captured switch
			{
				ILocalSymbol local when IsBoxed(local) => [new Capture(Rename(local.Name), LocalBox(local, function), false)],
				ILocalSymbol { Type: INamedTypeSymbol { IsTupleType: true } tuple } local => tuple.TupleElements.Select((element, index) => new Capture(ElementName(local, index), Map(element.Type, function), false)),
				ILocalSymbol local => [new Capture(LocalName(local), LocalType(local, function), IsHeld(local))],
				IParameterSymbol { RefKind: RefKind.Out } parameter => [new Capture(Rename(parameter.Name), BoxOf(parameter.Type, function), false)],
				_ => (IEnumerable<Capture>)[new Capture(Rename(captured.Name), Map(((IParameterSymbol)captured).Type, function), IsHeld((IParameterSymbol)captured))],
			})
			.ToList();
		var (returnsSpan, carried, tupleReturn, before, outer, isUnchecked) = (_returnsSpan, _carried, _tupleReturn, _before, _outer, _unchecked);
		(_returnsSpan, _tupleReturn, _outer, _unchecked) = (IsSpan(symbol.ReturnType), null, null, 0);
		if (symbol.ReturnType is INamedTypeSymbol { IsTupleType: true } tuple)
			_tupleReturn = (tuple, TupleType(tuple, _unit.Name, function.ReturnType));
		var parameters = Parameters(symbol, function);
		var returnType = _returnsSpan ? SpanReturnType(symbol.ReturnType, symbol, function.ReturnType) : _tupleReturn?.Type ?? Map(symbol.ReturnType, function.ReturnType);
		var body = new List<Stmt>();
		if (function.Body is { } block)
		{
			body = LowerBlock(block.Statements, 0);
		}
		else if (function.ExpressionBody is { } arrow)
		{
			_before = body;
			Hoist(arrow, body);
			if (arrow.Expression is ThrowExpressionSyntax thrown)
				LowerThrow(thrown.Expression, thrown, body);
			else if (_returnsSpan)
				body.Add(SpanReturn(arrow.Expression));
			else if (symbol.ReturnsVoid)
				LowerEffect(arrow.Expression, body);
			else
				LowerReturn(arrow.Expression, body);
		}

		(_returnsSpan, _carried, _tupleReturn, _before, _outer, _unchecked) = (returnsSpan, carried, tupleReturn, before, outer, isUnchecked);
		var isStatic = symbol.IsStatic || _model.GetEnclosingSymbol(function.SpanStart) is { } enclosing && EnclosingMember(enclosing).IsStatic;
		return new LocalFunction(LocalFunctionName(symbol), parameters, returnType, body, captures, isStatic, PlaceOf(function))
		{
			TypeParameters = TypeParametersOf(symbol.TypeParameters, function),
		};
	}

	/// <summary>Whether a type is a type parameter or is made of one, as <c>List&lt;T&gt;</c> and <c>T[]</c> are of <c>T</c>.</summary>
	private static bool Mentions(ITypeSymbol type, ITypeParameterSymbol parameter) => type switch
	{
		ITypeParameterSymbol given => SymbolEqualityComparer.Default.Equals(given, parameter),
		IArrayTypeSymbol array => Mentions(array.ElementType, parameter),
		INamedTypeSymbol named => named.TypeArguments.Any(argument => Mentions(argument, parameter)),
		_ => false,
	};

	/// <summary>
	/// A local function's name in the output, in camel case as a method's is, so it does not hide a type. When a local or a
	/// parameter of its member has that name, it is the name with Fn after it, as <c>positionFn</c>. A local function of the
	/// member declared before it with the same name keeps it, and this one is the name with a number after it, from 2, as
	/// <c>fits2</c>, so Java's methods of the two have names of their own.
	/// </summary>
	private string LocalFunctionName(IMethodSymbol function)
	{
		if (_localFunctionNames.TryGetValue(function, out var known))
			return known;
		var name = Rename(Emitter.Camel(function.Name));
		if (VariableNames(function).Contains(name))
			name = Rename(Emitter.Camel(function.Name) + "Fn");
		var syntax = function.DeclaringSyntaxReferences[0].GetSyntax();
		var member = syntax.Ancestors().FirstOrDefault(node => node is MemberDeclarationSyntax or AccessorDeclarationSyntax) ?? syntax;
		var model = Model(syntax.SyntaxTree);
		var earlier = member.DescendantNodes().OfType<LocalFunctionStatementSyntax>()
			.Where(other => other.SpanStart < syntax.SpanStart && other.Identifier.Text == function.Name)
			.Select(other => model.GetDeclaredSymbol(other)).OfType<IMethodSymbol>()
			.Select(LocalFunctionName).ToHashSet(StringComparer.Ordinal);
		var unique = name;
		for (var i = 2; earlier.Contains(unique) || (unique != name && VariableNames(function).Contains(unique)); i++)
			unique = name + i.ToString(CultureInfo.InvariantCulture);
		_localFunctionNames[function] = unique;
		return unique;
	}

	/// <summary>The names in the output of the locals and the parameters of the member around a local function.</summary>
	private HashSet<string> VariableNames(IMethodSymbol function)
	{
		var syntax = function.DeclaringSyntaxReferences[0].GetSyntax();
		var member = syntax.Ancestors().FirstOrDefault(node => node is MemberDeclarationSyntax or AccessorDeclarationSyntax) ?? syntax;
		var model = Model(syntax.SyntaxTree);
		return [.. member.DescendantNodes().Where(node => node is VariableDeclaratorSyntax or SingleVariableDesignationSyntax or ParameterSyntax or ForEachStatementSyntax or CatchDeclarationSyntax)
			.Select(node => model.GetDeclaredSymbol(node)).Where(declared => declared is ILocalSymbol or IParameterSymbol).Select(declared => Rename(declared!.Name))];
	}

	/// <summary>
	/// A local function, a static method with a binding, a search of <see cref="IsSearchDelegate"/> or another instance
	/// method with a binding as a delegate: a lambda of fresh parameters that calls it, which
	/// every target writes as it writes a lambda, so Java's method of a local function takes its captures there. Null for a
	/// generic method and one of a ref, out, span or tuple value.
	/// </summary>
	private Lambda? DelegateOf(ExpressionSyntax syntax, IMethodSymbol method, Func<List<Expr>, Expr> call)
	{
		if (!IsDelegable(syntax, method) || _model.GetTypeInfo(syntax).ConvertedType is not INamedTypeSymbol { DelegateInvokeMethod: { } invoke } converted)
			return null;
		var parameters = invoke.Parameters.Select(parameter => new Parameter(Fresh("v"), Map(parameter.Type, syntax))).ToList();
		var value = call([.. parameters.Select(parameter => (Expr)new Name(parameter.Identifier, parameter.Type))]);
		Stmt body = invoke.ReturnsVoid ? new Evaluate(value) : new ReturnValue(value);
		return new Lambda(parameters, Map(invoke.ReturnType, syntax), [body], Map(converted, syntax));
	}

	/// <summary>Whether <see cref="DelegateOf"/> makes a lambda of a method: one of no generic parameter and no ref, out, span or tuple value, that becomes a delegate.</summary>
	private bool IsDelegable(ExpressionSyntax syntax, IMethodSymbol method) =>
		!method.IsGenericMethod && !IsSpan(method.ReturnType) && !IsTuple(method.ReturnType)
		&& !method.Parameters.Any(parameter => parameter.RefKind != RefKind.None || IsSpan(parameter.Type) || IsTuple(parameter.Type))
		&& _model.GetTypeInfo(syntax).ConvertedType is INamedTypeSymbol { DelegateInvokeMethod: not null };

	/// <summary>The member a symbol of a body is in: the method around its lambdas and local functions.</summary>
	private static ISymbol EnclosingMember(ISymbol symbol)
	{
		while (symbol is IMethodSymbol { MethodKind: MethodKind.LocalFunction or MethodKind.AnonymousFunction } && symbol.ContainingSymbol is { } outer)
			symbol = outer;
		return symbol;
	}

	/// <summary>
	/// The locals and parameters a lambda or a local function captures, after refusing those no target holds alike: a span,
	/// a tuple local that changes, whose elements are locals of their own, a local that a for statement declares and a lambda captures, whose closure TypeScript and Dart make
	/// anew each time round the loop, and a catch clause's exception that changes.
	/// </summary>
	private List<ISymbol> CheckCaptures(SyntaxNode function, string rule)
	{
		var captured = Captured(function);
		foreach (var symbol in captured)
		{
			var name = symbol.Name;
			var type = symbol switch
			{
				ILocalSymbol local => local.Type,
				IParameterSymbol parameter => parameter.Type,
				_ => null,
			};
			if (IsSpan(type))
				Report(function, rule, $"{name} is a span, which a lambda or a local function does not capture.");
			else if (symbol is ILocalSymbol tupleLocal && IsTuple(type) && !IsBoxed(tupleLocal) && Changes(tupleLocal))
				Report(function, rule, $"{name} is a tuple local that changes after it is declared, which a lambda or a local function does not capture. Read the tuple into a local that does not change first.");
			else if (symbol is ILocalSymbol local && local.DeclaringSyntaxReferences[0].GetSyntax() is VariableDeclaratorSyntax { Parent.Parent: ForStatementSyntax }
				&& function is AnonymousFunctionExpressionSyntax)
				Report(function, rule, $"{name} is a local of a for statement, which C# shares between the loop's rounds, and TypeScript and Dart make anew for each.");
			else if (symbol is ILocalSymbol caught && caught.DeclaringSyntaxReferences[0].GetSyntax() is CatchDeclarationSyntax && Changes(caught))
				Report(function, rule, $"{name} is a catch clause's exception that changes, which Java's lambdas do not capture.");
		}

		return captured;
	}

	/// <summary>
	/// Whether a local is held: a lambda or a local function captures it, and it changes after it is declared, or a pattern
	/// declares it, which the output assigns in the test. A local passed as out is an array already.
	/// </summary>
	private bool IsHeld(ILocalSymbol local)
	{
		if (_heldLocals.TryGetValue(local, out var held))
			return held;
		var declaration = local.DeclaringSyntaxReferences[0].GetSyntax();
		held = IsCaptured(local, declaration) && !IsBoxed(local) && (DeclaredByPattern(declaration) || Changes(local));
		_heldLocals[local] = held;
		return held;
	}

	/// <summary>
	/// Whether a pattern declares a local, as <c>is Rect rect</c> and <c>is var (a, b)</c> do, and not an out argument or a
	/// deconstruction, as <c>out var a</c>, <c>var (a, b) = pair</c> and <c>foreach (var (a, b) in pairs)</c> do.
	/// </summary>
	private static bool DeclaredByPattern(SyntaxNode declaration)
	{
		if (declaration is not SingleVariableDesignationSyntax)
			return false;
		var parent = declaration.Parent;
		while (parent is ParenthesizedVariableDesignationSyntax)
			parent = parent.Parent;
		return parent is not DeclarationExpressionSyntax;
	}

	/// <summary>
	/// Whether a parameter of a method, a constructor, a lambda or a local function is held: a lambda or a local function
	/// inside it captures it, and it changes. A ref, out and in parameter is not captured, and a primary constructor's
	/// parameter is a field.
	/// </summary>
	private bool IsHeld(IParameterSymbol parameter)
	{
		if (parameter.RefKind != RefKind.None || IsPrimaryParameter(parameter) || parameter.DeclaringSyntaxReferences is not [var reference, ..])
			return false;
		if (_heldLocals.TryGetValue(parameter, out var held))
			return held;
		held = IsCaptured(parameter, reference.GetSyntax()) && Changes(parameter);
		_heldLocals[parameter] = held;
		return held;
	}

	/// <summary>Whether a lambda or a local function that does not declare a local or a parameter names it.</summary>
	private bool IsCaptured(ISymbol variable, SyntaxNode declaration)
	{
		var member = declaration.Ancestors().FirstOrDefault(node => node is MemberDeclarationSyntax or AccessorDeclarationSyntax) ?? declaration;
		var model = Model(declaration.SyntaxTree);
		return member.DescendantNodes().Where(node => node is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax && !node.Span.Contains(declaration.Span))
			.Any(function => function.DescendantNodes().OfType<IdentifierNameSyntax>().Any(name => SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(name).Symbol, variable)));
	}

	/// <summary>
	/// Whether a local or a parameter is written after it is declared: assigned, stepped, passed as ref or out, or declared
	/// without a value. A tuple local is written when one of its elements is.
	/// </summary>
	private bool Changes(ISymbol variable)
	{
		SyntaxNode member;
		if (variable.DeclaringSyntaxReferences is [var reference, ..])
		{
			var declaration = reference.GetSyntax();
			if (declaration is VariableDeclaratorSyntax { Initializer: null } && declaration.Parent?.Parent is not (UsingStatementSyntax or FixedStatementSyntax))
				return true;
			member = declaration.Ancestors().FirstOrDefault(node => node is MemberDeclarationSyntax or AccessorDeclarationSyntax) ?? declaration;
		}
		else if (variable.ContainingSymbol.DeclaringSyntaxReferences is [var accessor, ..])
		{
			// A parameter of an accessor, as an index of an indexer or a setter's value, has no syntax of its own.
			member = accessor.GetSyntax();
		}
		else
		{
			return true;
		}

		var model = Model(member.SyntaxTree);
		// An element of a tuple local is a local of its own, so writing one changes the tuple.
		var isTuple = variable is ILocalSymbol { Type.IsTupleType: true };
		bool Is(ExpressionSyntax target) => Unwrap(target) switch
		{
			TupleExpressionSyntax tuple => tuple.Arguments.Any(argument => Is(argument.Expression)),
			MemberAccessExpressionSyntax { Expression: var owner } when isTuple && SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(owner).Symbol, variable) => true,
			var other => SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(other).Symbol, variable),
		};
		return member.DescendantNodes().Any(node => node switch
		{
			AssignmentExpressionSyntax assignment => Is(assignment.Left),
			PrefixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.PreIncrementExpression or (int)SyntaxKind.PreDecrementExpression } step => Is(step.Operand),
			PostfixUnaryExpressionSyntax { RawKind: (int)SyntaxKind.PostIncrementExpression or (int)SyntaxKind.PostDecrementExpression } step => Is(step.Operand),
			ArgumentSyntax { RefKindKeyword.RawKind: (int)SyntaxKind.RefKeyword or (int)SyntaxKind.OutKeyword } argument => Is(argument.Expression),
			_ => false,
		});
	}
}
