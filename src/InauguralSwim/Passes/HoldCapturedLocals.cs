namespace InauguralSwim;

/// <summary>
/// Holds each local that a lambda or a local function captures and that changes after it is declared, for a target whose
/// lambdas capture only a local that does not change, as Java's do. A number, a char, a bool, a string and an object of a
/// class that is not generic are held in an array of one element, and every other type, such as a list, a type parameter,
/// a generic class or a nullable value, in the class of the feature captured_local, whose one field holds it. The local is
/// the holder for its whole life, which no code assigns, and each read and write of it is of the holder's element or
/// field. A parameter that a lambda or a local function captures and that changes takes the name of its
/// <see cref="HeldParameter"/>, and the body declares a local of its own name that holds it, after the call of another
/// constructor that starts a constructor's body and reads the parameter itself.
/// </summary>
internal sealed class HoldCapturedLocals : Pass
{
	public override string Name => "hold-captured-locals";

	public override bool Selects(Profile profile) => !profile.MutableCaptures;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var holder = new Holder();
		return [.. units.Select(holder.Rewrite)];
	}

	/// <summary>The array that holds a local of the type, or null when the class of the feature captured_local holds it.</summary>
	private static IrType? ArrayOf(IrType type) => type switch
	{
		{ IsNullableValue: true } => null,
		{ Kind: Kind.Int or Kind.Long or Kind.UInt or Kind.Double or Kind.Char or Kind.Bool or Kind.String } => IrType.ArrayOf(type.Kind),
		{ Kind: Kind.ULong } => IrType.ArrayOf(Kind.Long),
		{ Kind: Kind.Object or Kind.Delegate, Reference: { Arguments.Count: 0 } reference } => new IrType(Kind.Array, Kind.Object, reference),
		_ => null,
	};

	/// <summary>The class of the feature captured_local of the type.</summary>
	private static TypeReference CapturedOf(IrType type) =>
		new(Feature.ClassName(Feature.CapturedLocal), Feature.CapturedLocal, false, Feature: Feature.CapturedLocal) { Arguments = [type] };

	/// <summary>The type of the holder of a local of the type.</summary>
	private static IrType HolderOf(IrType type) => ArrayOf(type) ?? new IrType(Kind.Object, Reference: CapturedOf(type));

	/// <summary>A new holder of the type, which holds the value when there is one.</summary>
	private static Expr NewHolder(IrType type, Expr? value)
	{
		if (ArrayOf(type) is { } array)
			return value is null ? new NewArray(new Literal(1, IrType.Int), array) : new ArrayLiteral([value], array);
		var captured = CapturedOf(type);
		return value is null
			? new New(captured, [], [], new IrType(Kind.Object, Reference: captured))
			: new New(captured, ["T"], [value], new IrType(Kind.Object, Reference: captured));
	}

	/// <summary>The element or the field of a holder that is the local of the type.</summary>
	private static Expr Held(string identifier, IrType type) => ArrayOf(type) is { } array
		? new Element(new Name(identifier, array), new Literal(0, IrType.Int), type)
		: new FieldRef(new Name(identifier, HolderOf(type)), CapturedOf(type), "value", type);

	private sealed class Holder : Rewriter
	{
		public override Declare Rewrite(Declare node)
		{
			var declaration = base.Rewrite(node);
			return node.Held is null ? declaration : new Declare(declaration.Identifier, HolderOf(declaration.Type), NewHolder(declaration.Type, declaration.Value));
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
			[.. parameters.Select(parameter => parameter.Held is { } held ? new Parameter(held.Identifier, parameter.Type) : parameter)];

		/// <summary>A body that declares a local holding each held parameter after its first <paramref name="skipped"/> statements.</summary>
		private static IReadOnlyList<Stmt> Holding(IReadOnlyList<Parameter> parameters, IReadOnlyList<Stmt> body, int skipped)
		{
			var holders = parameters
				.Where(parameter => parameter.Held is not null)
				.Select(parameter => (Stmt)new Declare(parameter.Identifier, HolderOf(parameter.Type), NewHolder(parameter.Type, new Name(parameter.Held!.Identifier, parameter.Type))))
				.ToList();
			return holders.Count == 0 ? body : [.. body.Take(skipped), .. holders, .. body.Skip(skipped)];
		}

		public override Expr Rewrite(Name node) => node.Held ? Held(node.Identifier, node.Type) : node;

		public override Stmt Rewrite(LocalFunction node)
		{
			var function = (LocalFunction)base.Rewrite(node);
			return function with
			{
				Parameters = Unheld(function.Parameters),
				Body = Holding(function.Parameters, function.Body, 0),
				Captures = [.. function.Captures.Select(capture => capture.Held ? capture with { Type = HolderOf(capture.Type) } : capture)],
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
