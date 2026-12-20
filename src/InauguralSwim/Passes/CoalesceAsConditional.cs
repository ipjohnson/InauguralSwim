namespace InauguralSwim;

/// <summary>
/// Writes <c>a ?? b</c> for a target without <c>??</c>, as Java has none, so that the left is evaluated once and the right
/// only when the left is null. A left that has no side effect and whose value does not change between two reads is
/// written as <c>a != null ? a : b</c>: a local, a parameter, <c>this</c>, a constant, a field, a property, a length or an
/// element of those, a dictionary's <c>GetValueOrDefault</c> of those, <c>Volatile.Read</c> of a field or an element of
/// those, or a <c>?.</c> of those. Another left is kept when its right is such a value and is not null, and the emitter
/// writes it as Java's <c>Objects.requireNonNullElse(a, b)</c>, or when its right throws a new exception made of
/// constants, and the emitter writes <c>Objects.requireNonNullElseGet</c> with a lambda that throws it. Any other
/// <c>??</c> in a statement is <c>(t = a) != null ? t : b</c>, with a local <c>t</c> declared before the statement and
/// named by a count of the run, so it shadows no other local. A <c>??</c> outside a statement, in a field's initializer or
/// in the arguments of <c>: this(...)</c> or <c>: base(...)</c>, is kept as lazy, and the emitter writes it as
/// <c>Optional.ofNullable(a).orElseGet(() -> b)</c>. Java's lambda neither assigns a local nor reads one that changes, so
/// such a right that does is refused with the rule <c>coalesce</c>. When the result is not nullable, the left is read as
/// its value, which Java unboxes.
/// </summary>
internal sealed class CoalesceAsConditional : Pass
{
	public override string Name => "coalesce-as-conditional";

	public override bool Selects(Profile profile) => !profile.Coalesce;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var rewriter = new Conditionals(problems);
		return [.. units.Select(rewriter.Rewrite)];
	}

	/// <summary>Whether reading the expression twice gives one value and does nothing else, as the front end's names and slices do.</summary>
	private static bool IsPure(Expr expression) => expression switch
	{
		Literal or NullLiteral or InauguralSwim.Name or ThisRef => true,
		NonNull nonNull => IsPure(nonNull.Operand),
		FieldRef field => field.Target is null || IsPure(field.Target),
		Call { IsGetter: true } getter => getter.Target is null || IsPure(getter.Target),
		Length length => IsPure(length.Operand),
		CharAt at => IsPure(at.Text) && IsPure(at.Index),
		Element element => IsPure(element.Array) && IsPure(element.Index),
		Binary binary => IsPure(binary.Left) && IsPure(binary.Right),
		Unary unary => IsPure(unary.Operand),
		Convert conversion => IsPure(conversion.Operand),
		Conditional conditional => IsPure(conditional.Test) && IsPure(conditional.WhenTrue) && IsPure(conditional.WhenFalse),
		Intrinsic { Function: IntrinsicKind.DictionaryGetValueOrDefault } lookup => lookup.Arguments.All(IsPure),
		TupleNew tuple => tuple.Elements.All(IsPure),
		Atomic { Op: AtomicOp.Read } read => IsPure(read.Location),
		_ => false,
	};

	/// <summary>Whether the expression throws a new exception made of constants, which a lambda of Java holds without a local.</summary>
	private static bool ThrowsConstant(Expr expression) => expression is ThrowExpr { Thrown: var thrown } && thrown switch
	{
		Throw => true,
		ThrowValue { Value: New made } => made.Arguments.All(argument => argument is Literal or NullLiteral),
		ThrowValue { Value: BoundCall { Target: null } made } => made.Arguments.All(argument => argument is Literal or NullLiteral),
		_ => false,
	};

	private sealed class Conditionals(List<Problem> problems) : Rewriter
	{
		/// <summary>The locals to declare before each statement being rewritten, innermost last, or null for a statement that must come first.</summary>
		private readonly Stack<List<Declare>?> _statements = new();

		/// <summary>The locals and parameters that the constructor being rewritten assigns.</summary>
		private IReadOnlySet<string> _assigned = new HashSet<string>();

		private int _locals;

		public override FieldDecl Rewrite(FieldDecl declaration)
		{
			_assigned = new HashSet<string>();
			return base.Rewrite(declaration);
		}

		public override ConstructorDecl Rewrite(ConstructorDecl declaration)
		{
			var names = new Names();
			names.Walk(declaration.Body);
			_assigned = names.Written;
			return base.Rewrite(declaration);
		}

		protected override List<Stmt> Statements(IEnumerable<Stmt> statements)
		{
			var written = new List<Stmt>();
			foreach (var statement in statements)
			{
				var locals = statement is ThisCall or BaseCall or ExceptionCall ? null : new List<Declare>();
				_statements.Push(locals);
				var rewritten = Statement(statement);
				_statements.Pop();
				if (locals is not null)
					written.AddRange(locals);
				written.Add(rewritten);
			}

			return written;
		}

		public override Expr Rewrite(Coalesce node)
		{
			var left = Expression(node.Left);
			var right = Expression(node.Right);
			if (IsPure(left))
				return Conditional(left, left, right, node.Type);
			if (ThrowsConstant(right) || (IsPure(right) && !right.Type.Nullable))
				return node with { Left = left, Right = right };

			if (_statements.TryPeek(out var locals) && locals is not null)
			{
				var type = left.Type with { Nullable = true };
				var local = new InauguralSwim.Name($"t{++_locals}_coalesce", type);
				locals.Add(new Declare(local.Identifier, type, null));
				return Conditional(new Assign(local, left, type), local, right, node.Type);
			}

			var names = new Names();
			names.Expression(right);
			if (names.Written.Count > 0 || names.Read.Overlaps(_assigned))
				problems.Add(Refuse(node.Place, "coalesce", "Java has no ??, and outside a statement the output gives its right from a lambda, which neither assigns a local nor reads one that changes. Write the ?? in a statement of a method."));
			return node with { Left = left, Right = right, Lazy = true };
		}

		/// <summary><c>tested != null ? read : right</c>, where <paramref name="tested"/> gives the value that <paramref name="read"/> reads.</summary>
		private static Conditional Conditional(Expr tested, Expr read, Expr right, IrType type)
		{
			var test = new Binary(BinaryOp.NotEqual, tested, new NullLiteral(new IrType(Kind.Object, Nullable: true)), false, IrType.Bool);
			Expr chosen = type.Nullable ? read : new NonNull(read, read.Type with { Nullable = false });
			return new Conditional(test, chosen, right, type);
		}
	}

	/// <summary>The locals and parameters that a tree reads, and those it assigns or steps.</summary>
	private sealed class Names : Rewriter
	{
		public HashSet<string> Read { get; } = new(StringComparer.Ordinal);

		public HashSet<string> Written { get; } = new(StringComparer.Ordinal);

		public void Walk(IEnumerable<Stmt> body) => Statements(body);

		public override Expr Rewrite(InauguralSwim.Name node)
		{
			Read.Add(node.Identifier);
			return node;
		}

		public override Expr Rewrite(Assign node)
		{
			Write(node.Target);
			return base.Rewrite(node);
		}

		public override Expr Rewrite(CompoundAssign node)
		{
			Write(node.Target);
			return base.Rewrite(node);
		}

		public override Expr Rewrite(Step node)
		{
			Write(node.Target);
			return base.Rewrite(node);
		}

		private void Write(Expr target)
		{
			if (target is InauguralSwim.Name name)
				Written.Add(name.Identifier);
		}
	}
}
