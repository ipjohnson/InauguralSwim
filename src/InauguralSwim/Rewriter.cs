namespace InauguralSwim;

/// <summary>
/// Rebuilds a unit of the tree of Ir.cs node by node. Each <c>Rewrite</c> gives a node with its children rewritten, so a
/// pass overrides only the nodes it changes. The tree stays immutable: a rewrite gives a new node and leaves the old one.
/// </summary>
internal abstract class Rewriter
{
	public virtual LoweredUnit Rewrite(LoweredUnit unit) =>
		unit with { Classes = [.. unit.Classes.Select(Rewrite)], Delegates = [.. unit.Delegates.Select(Rewrite)] };

	public virtual ClassDecl Rewrite(ClassDecl declaration) => declaration with
	{
		Fields = [.. declaration.Fields.Select(Rewrite)],
		Constructors = [.. declaration.Constructors.Select(Rewrite)],
		Methods = [.. declaration.Methods.Select(Rewrite)],
	};

	public virtual DelegateDecl Rewrite(DelegateDecl declaration) => declaration;

	public virtual FieldDecl Rewrite(FieldDecl declaration) => declaration with { Initializer = Optional(declaration.Initializer) };

	public virtual ConstructorDecl Rewrite(ConstructorDecl declaration) => declaration with { Body = Statements(declaration.Body) };

	public virtual MethodDecl Rewrite(MethodDecl declaration) => declaration with { Body = Statements(declaration.Body) };

	// Statements

	public Stmt Statement(Stmt statement) => statement switch
	{
		Declare node => Rewrite(node),
		Evaluate node => Rewrite(node),
		IfElse node => Rewrite(node),
		WhileLoop node => Rewrite(node),
		DoLoop node => Rewrite(node),
		ForLoop node => Rewrite(node),
		ReturnValue node => Rewrite(node),
		BreakLoop node => Rewrite(node),
		ContinueLoop node => Rewrite(node),
		Block node => Rewrite(node),
		Throw node => Rewrite(node),
		StackAllocate node => Rewrite(node),
		ThisCall node => Rewrite(node),
		_ => throw new InvalidOperationException($"The rewriter has no rewrite of {statement.GetType().Name}."),
	};

	public virtual Declare Rewrite(Declare node) => node with { Value = Optional(node.Value) };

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

	public virtual Stmt Rewrite(ReturnValue node) => node with { Value = Optional(node.Value) };

	public virtual Stmt Rewrite(BreakLoop node) => node;

	public virtual Stmt Rewrite(ContinueLoop node) => node;

	public virtual Stmt Rewrite(Block node) => node with { Statements = Statements(node.Statements) };

	public virtual Stmt Rewrite(Throw node) => node;

	public virtual Stmt Rewrite(StackAllocate node) => node with { Count = Expression(node.Count), Body = Statements(node.Body) };

	public virtual Stmt Rewrite(ThisCall node) => node with { Arguments = Expressions(node.Arguments) };

	// Expressions

	public Expr Expression(Expr expression) => expression switch
	{
		Literal node => Rewrite(node),
		NullLiteral node => Rewrite(node),
		NonNull node => Rewrite(node),
		Name node => Rewrite(node),
		ThisRef node => Rewrite(node),
		FieldRef node => Rewrite(node),
		Binary node => Rewrite(node),
		Unary node => Rewrite(node),
		Step node => Rewrite(node),
		Assign node => Rewrite(node),
		CompoundAssign node => Rewrite(node),
		Conditional node => Rewrite(node),
		Call node => Rewrite(node),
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
		_ => throw new InvalidOperationException($"The rewriter has no rewrite of {expression.GetType().Name}."),
	};

	public virtual Expr Rewrite(Literal node) => node;

	public virtual Expr Rewrite(NullLiteral node) => node;

	public virtual Expr Rewrite(NonNull node) => node with { Operand = Expression(node.Operand) };

	public virtual Expr Rewrite(Name node) => node;

	public virtual Expr Rewrite(ThisRef node) => node;

	public virtual Expr Rewrite(FieldRef node) => node with { Target = Optional(node.Target) };

	public virtual Expr Rewrite(Binary node) => node with { Left = Expression(node.Left), Right = Expression(node.Right) };

	public virtual Expr Rewrite(Unary node) => node with { Operand = Expression(node.Operand) };

	public virtual Expr Rewrite(Step node) => node with { Target = Expression(node.Target) };

	public virtual Expr Rewrite(Assign node) => node with { Target = Expression(node.Target), Value = Expression(node.Value) };

	public virtual Expr Rewrite(CompoundAssign node) => node with { Target = Expression(node.Target), Value = Expression(node.Value) };

	public virtual Expr Rewrite(Conditional node) =>
		node with { Test = Expression(node.Test), WhenTrue = Expression(node.WhenTrue), WhenFalse = Expression(node.WhenFalse) };

	public virtual Expr Rewrite(Call node) => node with { Target = Optional(node.Target), Arguments = Expressions(node.Arguments) };

	public virtual Expr Rewrite(BoundCall node) => node with { Target = Optional(node.Target), Arguments = Expressions(node.Arguments) };

	public virtual Expr Rewrite(Invoke node) => node with { Delegate = Expression(node.Delegate), Arguments = Expressions(node.Arguments) };

	public virtual Expr Rewrite(MethodReference node) => node with { Target = Optional(node.Target) };

	public virtual Expr Rewrite(Lambda node) => node with { Body = Statements(node.Body) };

	public virtual Expr Rewrite(New node) => node with { Arguments = Expressions(node.Arguments) };

	public virtual Expr Rewrite(NewArray node) => node with { Count = Expression(node.Count) };

	public virtual Expr Rewrite(ArrayLiteral node) => node with { Elements = Expressions(node.Elements) };

	public virtual Expr Rewrite(Element node) => node with { Array = Expression(node.Array), Index = Expression(node.Index) };

	public virtual Expr Rewrite(Length node) => node with { Operand = Expression(node.Operand) };

	public virtual Expr Rewrite(CharAt node) => node with { Text = Expression(node.Text), Index = Expression(node.Index) };

	public virtual Expr Rewrite(Convert node) => node with { Operand = Expression(node.Operand) };

	public virtual Expr Rewrite(Intrinsic node) => node with { Arguments = Expressions(node.Arguments) };

	private List<Stmt> Statements(IEnumerable<Stmt> statements) => [.. statements.Select(Statement)];

	private List<Expr> Expressions(IEnumerable<Expr> expressions) => [.. expressions.Select(Expression)];

	private Expr? Optional(Expr? expression) => expression is null ? null : Expression(expression);
}
