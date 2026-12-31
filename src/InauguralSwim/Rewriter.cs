namespace InauguralSwim;

/// <summary>
/// Rebuilds a unit of the tree of Ir.cs node by node. Each <c>Rewrite</c> gives a node with its children rewritten, so a
/// pass overrides only the nodes it changes. The types a node writes are children too, down to each
/// <see cref="TypeReference"/>. The tree stays immutable: a rewrite gives a new node and leaves the old one.
/// </summary>
internal abstract class Rewriter
{
	public virtual LoweredUnit Rewrite(LoweredUnit unit) => unit with
	{
		Classes = [.. unit.Classes.Select(Rewrite)],
		Delegates = [.. unit.Delegates.Select(Rewrite)],
		Natives = [.. unit.Natives.Select(Rewrite)],
	};

	public virtual NativeType Rewrite(NativeType native) => native;

	public virtual ClassDecl Rewrite(ClassDecl declaration) => declaration with
	{
		Base = declaration.Base is null ? null : Rewrite(declaration.Base),
		Host = declaration.Host is null ? null : Rewrite(declaration.Host),
		Interfaces = [.. declaration.Interfaces.Select(Rewrite)],
		TypeParameters = TypeParameters(declaration.TypeParameters),
		Fields = [.. declaration.Fields.Select(Rewrite)],
		Constructors = [.. declaration.Constructors.Select(Rewrite)],
		Methods = [.. declaration.Methods.Select(Rewrite)],
	};

	public virtual DelegateDecl Rewrite(DelegateDecl declaration) => declaration with
	{
		Parameters = Parameters(declaration.Parameters),
		ReturnType = Rewrite(declaration.ReturnType),
		TypeParameters = TypeParameters(declaration.TypeParameters),
	};

	public virtual FieldDecl Rewrite(FieldDecl declaration) => declaration with { Type = Rewrite(declaration.Type), Initializer = Optional(declaration.Initializer) };

	public virtual ConstructorDecl Rewrite(ConstructorDecl declaration) =>
		declaration with { Parameters = Parameters(declaration.Parameters), Body = Statements(declaration.Body) };

	public virtual MethodDecl Rewrite(MethodDecl declaration) => declaration with
	{
		Parameters = Parameters(declaration.Parameters),
		ReturnType = Rewrite(declaration.ReturnType),
		Body = Statements(declaration.Body),
		TypeParameters = TypeParameters(declaration.TypeParameters),
	};

	// Types

	public virtual IrType Rewrite(IrType type)
	{
		if (type.Reference is { } reference)
			type = type with { Reference = Rewrite(reference) };
		return type.Elements is { } elements ? type with { Elements = [.. elements.Select(Rewrite)] } : type;
	}

	public virtual TypeReference Rewrite(TypeReference reference) =>
		reference.Arguments.Count == 0 ? reference : reference with { Arguments = [.. reference.Arguments.Select(Rewrite)] };

	// Statements

	public virtual Stmt Statement(Stmt statement) => statement switch
	{
		Declare node => Rewrite(node),
		Evaluate node => Rewrite(node),
		IfElse node => Rewrite(node),
		WhileLoop node => Rewrite(node),
		DoLoop node => Rewrite(node),
		ForLoop node => Rewrite(node),
		ForEachLoop node => Rewrite(node),
		ReturnValue node => Rewrite(node),
		BreakLoop node => Rewrite(node),
		ContinueLoop node => Rewrite(node),
		Block node => Rewrite(node),
		Throw node => Rewrite(node),
		StackAllocate node => Rewrite(node),
		ThisCall node => Rewrite(node),
		BaseCall node => Rewrite(node),
		ThrowValue node => Rewrite(node),
		Rethrow node => Rewrite(node),
		TryStatement node => Rewrite(node),
		ExceptionCall node => Rewrite(node),
		LocalFunction node => Rewrite(node),
		LockStatement node => Rewrite(node),
		_ => throw new InvalidOperationException($"The rewriter has no rewrite of {statement.GetType().Name}."),
	};

	public virtual Declare Rewrite(Declare node) => node with { Type = Rewrite(node.Type), Value = Optional(node.Value) };

	public virtual Stmt Rewrite(Evaluate node) => node with { Expression = Expression(node.Expression) };

	public virtual Stmt Rewrite(IfElse node) =>
		node with { Test = Expression(node.Test), Then = Statement(node.Then), Else = node.Else is null ? null : Statement(node.Else) };

	public virtual Stmt Rewrite(WhileLoop node) => node with { Test = Expression(node.Test), Body = Statement(node.Body) };

	public virtual Stmt Rewrite(DoLoop node) => node with { Body = Statement(node.Body), Test = Expression(node.Test) };

	public virtual Stmt Rewrite(ForLoop node) => node with
	{
		Declarations = [.. node.Declarations.Select(Rewrite)],
		Initializers = Expressions(node.Initializers),
		Test = Optional(node.Test),
		Incrementors = Expressions(node.Incrementors),
		Body = Statement(node.Body),
	};

	public virtual Stmt Rewrite(ForEachLoop node) => node with
	{
		Collection = Expression(node.Collection),
		Item = node.Item is null ? null : node.Item with { Type = Rewrite(node.Item.Type) },
		Value = node.Value is null ? null : node.Value with { Type = Rewrite(node.Value.Type) },
		Body = Statement(node.Body),
	};

	public virtual Stmt Rewrite(ReturnValue node) => node with { Value = Optional(node.Value) };

	public virtual Stmt Rewrite(BreakLoop node) => node;

	public virtual Stmt Rewrite(ContinueLoop node) => node;

	public virtual Stmt Rewrite(Block node) => node with { Statements = Statements(node.Statements) };

	public virtual Stmt Rewrite(Throw node) => node with { Error = node.Error is null ? null : Rewrite(node.Error) };

	public virtual Stmt Rewrite(ThrowValue node) => node with { Value = Expression(node.Value) };

	public virtual Stmt Rewrite(Rethrow node) => node;

	public virtual Stmt Rewrite(LockStatement node) => node with { Monitor = Expression(node.Monitor), Body = Statements(node.Body) };

	public virtual Stmt Rewrite(TryStatement node) => node with
	{
		Body = Statements(node.Body),
		Catches = [.. node.Catches.Select(Rewrite)],
		Finally = node.Finally is null ? null : Statements(node.Finally),
	};

	public virtual CatchClause Rewrite(CatchClause clause) =>
		clause with { Type = clause.Type is { } type ? Rewrite(type) : null, Body = Statements(clause.Body) };

	public virtual Stmt Rewrite(ExceptionCall node) => node with { Message = Expression(node.Message) };

	public virtual Stmt Rewrite(LocalFunction node) => node with
	{
		TypeParameters = TypeParameters(node.TypeParameters),
		Parameters = Parameters(node.Parameters),
		ReturnType = Rewrite(node.ReturnType),
		Body = Statements(node.Body),
		Captures = [.. node.Captures.Select(capture => capture with { Type = Rewrite(capture.Type) })],
	};

	public virtual Stmt Rewrite(StackAllocate node) => node with { Count = Expression(node.Count), Body = Statements(node.Body) };

	public virtual Stmt Rewrite(ThisCall node) => node with { Owner = Rewrite(node.Owner), Arguments = Expressions(node.Arguments) };

	public virtual Stmt Rewrite(BaseCall node) => node with { Owner = Rewrite(node.Owner), Arguments = Expressions(node.Arguments) };

	// Expressions

	/// <summary>An expression rewritten, with the type it has rewritten too.</summary>
	public virtual Expr Expression(Expr expression)
	{
		var rewritten = Node(expression);
		var type = Rewrite(rewritten.Type);
		return type == rewritten.Type ? rewritten : rewritten with { Type = type };
	}

	private Expr Node(Expr expression) => expression switch
	{
		Literal node => Rewrite(node),
		NullLiteral node => Rewrite(node),
		NonNull node => Rewrite(node),
		Name node => Rewrite(node),
		ThisRef node => Rewrite(node),
		BaseRef node => Rewrite(node),
		TypeTest node => Rewrite(node),
		TypeAs node => Rewrite(node),
		Cast node => Rewrite(node),
		FieldRef node => Rewrite(node),
		Binary node => Rewrite(node),
		Unary node => Rewrite(node),
		Step node => Rewrite(node),
		Assign node => Rewrite(node),
		CompoundAssign node => Rewrite(node),
		Conditional node => Rewrite(node),
		Concat node => Rewrite(node),
		Call node => Rewrite(node),
		Unbox node => Rewrite(node),
		BoundCall node => Rewrite(node),
		Invoke node => Rewrite(node),
		MethodReference node => Rewrite(node),
		Lambda node => Rewrite(node),
		New node => Rewrite(node),
		NewArray node => Rewrite(node),
		ArrayLiteral node => Rewrite(node),
		Element node => Rewrite(node),
		Length node => Rewrite(node),
		CharAt node => Rewrite(node),
		Convert node => Rewrite(node),
		Intrinsic node => Rewrite(node),
		TupleNew node => Rewrite(node),
		TupleItem node => Rewrite(node),
		Coalesce node => Rewrite(node),
		ValueEquals node => Rewrite(node),
		LocalCall node => Rewrite(node),
		MessageOf node => Rewrite(node),
		ThrowExpr node => Rewrite(node),
		Atomic node => Rewrite(node),
		Sequence node => Rewrite(node),
		_ => throw new InvalidOperationException($"The rewriter has no rewrite of {expression.GetType().Name}."),
	};

	public virtual Expr Rewrite(Literal node) => node;

	public virtual Expr Rewrite(NullLiteral node) => node;

	public virtual Expr Rewrite(NonNull node) => node with { Operand = Expression(node.Operand) };

	public virtual Expr Rewrite(Name node) => node;

	public virtual Expr Rewrite(ThisRef node) => node;

	public virtual Expr Rewrite(BaseRef node) => node;

	public virtual Expr Rewrite(TypeTest node) => node with { Operand = Expression(node.Operand), Tested = Rewrite(node.Tested) };

	public virtual Expr Rewrite(TypeAs node) => node with { Operand = Expression(node.Operand), Tested = Rewrite(node.Tested) };

	public virtual Expr Rewrite(Cast node) => node with { Operand = Expression(node.Operand) };

	public virtual Expr Rewrite(FieldRef node) => node with { Target = Optional(node.Target), Owner = Rewrite(node.Owner) };

	public virtual Expr Rewrite(Binary node) => node with { Left = Expression(node.Left), Right = Expression(node.Right) };

	public virtual Expr Rewrite(Unary node) => node with { Operand = Expression(node.Operand) };

	public virtual Expr Rewrite(Step node) => node with { Target = Expression(node.Target) };

	public virtual Expr Rewrite(Assign node) => node with { Target = Expression(node.Target), Value = Expression(node.Value) };

	public virtual Expr Rewrite(CompoundAssign node) => node with { Target = Expression(node.Target), Value = Expression(node.Value) };

	public virtual Expr Rewrite(Conditional node) =>
		node with { Test = Expression(node.Test), WhenTrue = Expression(node.WhenTrue), WhenFalse = Expression(node.WhenFalse) };

	public virtual Expr Rewrite(Concat node) => node with { Parts = Expressions(node.Parts) };

	public virtual Expr Rewrite(Call node) => node with
	{
		Target = Optional(node.Target),
		Owner = Rewrite(node.Owner),
		Arguments = Expressions(node.Arguments),
		TypeArguments = [.. node.TypeArguments.Select(Rewrite)],
	};

	public virtual Expr Rewrite(Unbox node) => node with { Operand = Expression(node.Operand) };

	public virtual Expr Rewrite(BoundCall node) => node with
	{
		Target = Optional(node.Target),
		Arguments = Expressions(node.Arguments),
		TypeArguments = [.. node.TypeArguments.Select(Rewrite)],
	};

	public virtual Expr Rewrite(Invoke node) => node with { Delegate = Expression(node.Delegate), Arguments = Expressions(node.Arguments) };

	public virtual Expr Rewrite(MethodReference node) => node with { Target = Optional(node.Target), Owner = Rewrite(node.Owner) };

	public virtual Expr Rewrite(Lambda node) =>
		node with { Parameters = Parameters(node.Parameters), ReturnType = Rewrite(node.ReturnType), Body = Statements(node.Body) };

	public virtual Expr Rewrite(New node) => node with { Owner = Rewrite(node.Owner), Arguments = Expressions(node.Arguments) };

	public virtual Expr Rewrite(NewArray node) => node with { Count = Expression(node.Count) };

	public virtual Expr Rewrite(ArrayLiteral node) => node with { Elements = Expressions(node.Elements) };

	public virtual Expr Rewrite(Element node) => node with { Array = Expression(node.Array), Index = Expression(node.Index) };

	public virtual Expr Rewrite(Length node) => node with { Operand = Expression(node.Operand) };

	public virtual Expr Rewrite(CharAt node) => node with { Text = Expression(node.Text), Index = Expression(node.Index) };

	public virtual Expr Rewrite(Convert node) => node with { Operand = Expression(node.Operand) };

	public virtual Expr Rewrite(Intrinsic node) => node with { Arguments = Expressions(node.Arguments) };

	private List<TypeParameter> TypeParameters(IEnumerable<TypeParameter> parameters) =>
		[.. parameters.Select(parameter => parameter.Constraint is { } constraint ? parameter with { Constraint = Rewrite(constraint) } : parameter)];

	public virtual Expr Rewrite(TupleNew node) => node with { Elements = Expressions(node.Elements) };

	public virtual Expr Rewrite(TupleItem node) => node with { Tuple = Expression(node.Tuple) };

	public virtual Expr Rewrite(Coalesce node) => node with { Left = Expression(node.Left), Right = Expression(node.Right) };

	public virtual Expr Rewrite(ValueEquals node) => node with { Left = Expression(node.Left), Right = Expression(node.Right) };

	public virtual Expr Rewrite(LocalCall node) => node with { Arguments = Expressions(node.Arguments) };

	public virtual Expr Rewrite(MessageOf node) => node with { Exception = Expression(node.Exception) };

	public virtual Expr Rewrite(ThrowExpr node) => node with { Thrown = Statement(node.Thrown) };

	public virtual Expr Rewrite(Sequence node) => node with { Effects = Expressions(node.Effects), Value = Expression(node.Value) };

	public virtual Expr Rewrite(Atomic node) => node with { Location = Expression(node.Location), Values = Expressions(node.Values), Type = Rewrite(node.Type) };

	private List<Parameter> Parameters(IEnumerable<Parameter> parameters) => [.. parameters.Select(parameter => parameter with { Type = Rewrite(parameter.Type) })];

	protected virtual List<Stmt> Statements(IEnumerable<Stmt> statements) => [.. statements.Select(Statement)];

	private List<Expr> Expressions(IEnumerable<Expr> expressions) => [.. expressions.Select(Expression)];

	private Expr? Optional(Expr? expression) => expression is null ? null : Expression(expression);
}
