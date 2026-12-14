namespace InauguralSwim;

/// <summary>
/// Makes each setter a method, <c>Set</c> and the property's name, for a target without properties, and each assignment
/// to a property with a setter a call of it. The assignment is a statement of its own or a part of a for statement's
/// header, because the call gives no value. A step or a compound assignment of such a property, an assignment whose
/// value is read, and a setter whose name another method has are refused.
/// </summary>
internal sealed class NameSetters : Pass
{
	public override string Name => "name-setters";

	public override bool Selects(Profile profile) => !profile.Properties;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		foreach (var declaration in units.SelectMany(unit => unit.Classes))
		{
			foreach (var setter in declaration.Methods.Where(method => method.IsSetter && method.Place is not null))
			{
				var name = Of(setter.Identifier);
				if (declaration.Methods.Any(method => !method.IsSetter && !method.IsGetter && string.Equals(method.Identifier, name, StringComparison.OrdinalIgnoreCase)))
					problems.Add(Refuse(setter.Place!, "property", $"The setter of {setter.Identifier} is the method {name} in Java, which {declaration.Identifier} has already."));
			}
		}

		var namer = new Namer(problems);
		return [.. units.Select(namer.Rewrite)];
	}

	private static string Of(string property) => "Set" + property;

	private sealed class Namer(List<Problem> problems) : Rewriter
	{
		public override MethodDecl Rewrite(MethodDecl declaration) =>
			base.Rewrite(declaration.IsSetter ? declaration with { Identifier = Of(declaration.Identifier), IsSetter = false } : declaration);

		public override Stmt Rewrite(Evaluate node) => new Evaluate(Statement(node.Expression));

		public override Stmt Rewrite(ForLoop node) => node with
		{
			Declarations = [.. node.Declarations.Select(Rewrite)],
			Initializers = [.. node.Initializers.Select(Statement)],
			Test = node.Test is null ? null : Expression(node.Test),
			Incrementors = [.. node.Incrementors.Select(Statement)],
			Body = Statement(node.Body),
		};

		public override Expr Rewrite(Assign node) => Refused(node.Target, node.Place, "An assignment to a property with a setter is a statement of its own in Java, where the setter gives no value.")
			?? base.Rewrite(node);

		public override Expr Rewrite(CompoundAssign node) => Refused(node.Target, node.Place, "A compound assignment of a property with a setter has no lowering to Java. Write the assignment in full.")
			?? base.Rewrite(node);

		public override Expr Rewrite(Step node) => Refused(node.Target, node.Place, "++ and -- of a property with a setter have no lowering to Java. Write the assignment in full.")
			?? base.Rewrite(node);

		/// <summary>An expression whose value is not read: an assignment to a property is a call of its setter.</summary>
		private Expr Statement(Expr expression) => expression is Assign { Target: Call { IsGetter: true } getter } assign
			? new Call(getter.Target is null ? null : Expression(getter.Target), getter.Owner, Of(getter.Method), [Expression(assign.Value)], false, IrType.Void)
			: Expression(expression);

		private Expr? Refused(Expr target, Place? place, string text)
		{
			if (target is not Call { IsGetter: true } || place is null)
				return null;
			problems.Add(Refuse(place, "property", text));
			return target;
		}
	}
}
