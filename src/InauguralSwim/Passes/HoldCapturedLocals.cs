namespace InauguralSwim;

/// <summary>
/// Holds each local that a lambda or a local function captures and that changes after it is declared in an array of one
/// element, for a target whose lambdas capture only a local that does not change, as Java's do. The local is the array
/// for its whole life, which no code assigns, and each read and write of it is of the array's element. A parameter that a
/// lambda or a local function captures and that changes takes the name of its <see cref="HeldParameter"/>, and the body
/// declares a local of its own name that holds it, after the call of another constructor that starts a constructor's
/// body and reads the parameter itself. A local or a parameter of a type that has no array in the target, a nullable
/// value, an array or a tuple, is refused with the rule <c>lambda</c>.
/// </summary>
internal sealed class HoldCapturedLocals : Pass
{
	public override string Name => "hold-captured-locals";

	public override bool Selects(Profile profile) => !profile.MutableCaptures;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var holder = new Holder(problems);
		return [.. units.Select(holder.Rewrite)];
	}

	/// <summary>The array that holds a local of the type, or null when the target has none.</summary>
	private static IrType? HolderOf(IrType type) => type switch
	{
		{ IsNullableValue: true } => null,
		{ Kind: Kind.Int or Kind.Long or Kind.UInt or Kind.Double or Kind.Char or Kind.Bool or Kind.String } => IrType.ArrayOf(type.Kind),
		{ Kind: Kind.Object or Kind.Delegate, Reference: { } reference } => new IrType(Kind.Array, Kind.Object, reference),
		_ => null,
	};

	private sealed class Holder(List<Problem> problems) : Rewriter
	{
		public override Declare Rewrite(Declare node)
		{
			var declaration = base.Rewrite(node);
			if (node.Held is not { } place)
				return declaration;
			if (HolderOf(declaration.Type) is not { } holder)
			{
				problems.Add(Refuse(place, "lambda", $"A lambda or a local function captures {node.Identifier}, which changes, and Java holds such a local in an array, which a value of its type has none of."));
				return declaration;
			}

			Expr value = declaration.Value is { } initial ? new ArrayLiteral([initial], holder) : new NewArray(new Literal(1, IrType.Int), holder);
			return new Declare(declaration.Identifier, holder, value);
		}

		public override MethodDecl Rewrite(MethodDecl declaration)
		{
			var method = base.Rewrite(declaration);
			return method with { Parameters = Unheld(method.Parameters), Body = Holding(method.Parameters, method.Body, 0) };
		}

		public override ConstructorDecl Rewrite(ConstructorDecl declaration)
		{
			var constructor = base.Rewrite(declaration);
			if (!constructor.Parameters.Any(parameter => parameter.Held is not null))
				return constructor;
			var calls = declaration.Body is [ThisCall or BaseCall or ExceptionCall, ..] ? 1 : 0;
			var body = Holding(constructor.Parameters, constructor.Body, calls).ToList();
			if (calls == 1)
				body[0] = Statement(new Copies(constructor.Parameters).Statement(declaration.Body[0]));
			return constructor with { Parameters = Unheld(constructor.Parameters), Body = body };
		}

		public override Expr Rewrite(Lambda node)
		{
			var lambda = (Lambda)base.Rewrite(node);
			return lambda with { Parameters = Unheld(lambda.Parameters), Body = Holding(lambda.Parameters, lambda.Body, 0) };
		}

		/// <summary>The parameters, each held one under the name of its <see cref="HeldParameter"/>.</summary>
		private static List<Parameter> Unheld(IReadOnlyList<Parameter> parameters) =>
			[.. parameters.Select(parameter => parameter.Held is { } held && HolderOf(parameter.Type) is not null ? new Parameter(held.Identifier, parameter.Type) : parameter)];

		/// <summary>A body that declares a local holding each held parameter after its first <paramref name="skipped"/> statements.</summary>
		private IReadOnlyList<Stmt> Holding(IReadOnlyList<Parameter> parameters, IReadOnlyList<Stmt> body, int skipped)
		{
			var holders = new List<Stmt>();
			foreach (var parameter in parameters)
			{
				if (parameter.Held is not { } held)
					continue;
				if (HolderOf(parameter.Type) is not { } holder)
				{
					problems.Add(Refuse(held.Place, "lambda", $"A lambda or a local function captures {parameter.Identifier}, which changes, and Java holds such a parameter in an array, which a value of its type has none of."));
					continue;
				}

				holders.Add(new Declare(parameter.Identifier, holder, new ArrayLiteral([new Name(held.Identifier, parameter.Type)], holder)));
			}

			return holders.Count == 0 ? body : [.. body.Take(skipped), .. holders, .. body.Skip(skipped)];
		}

		public override Expr Rewrite(Name node) =>
			node.Held && HolderOf(node.Type) is { } holder ? new Element(new Name(node.Identifier, holder), new Literal(0, IrType.Int), node.Type) : node;

		public override Stmt Rewrite(LocalFunction node)
		{
			var function = (LocalFunction)base.Rewrite(node);
			return function with
			{
				Parameters = Unheld(function.Parameters),
				Body = Holding(function.Parameters, function.Body, 0),
				Captures = [.. function.Captures.Select(capture => capture.Held && HolderOf(capture.Type) is { } holder ? capture with { Type = holder } : capture)],
			};
		}
	}

	/// <summary>Reads each held parameter by the name of its <see cref="HeldParameter"/>, as the call of another constructor does before the body holds it.</summary>
	private sealed class Copies(IReadOnlyList<Parameter> parameters) : Rewriter
	{
		public override Expr Rewrite(Name node) =>
			node.Held && parameters.FirstOrDefault(parameter => parameter.Identifier == node.Identifier && parameter.Held is not null) is { Held: { } held }
				? new Name(held.Identifier, node.Type)
				: node;
	}
}
