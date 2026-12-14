namespace InauguralSwim;

/// <summary>
/// Moves the body of each constructor that another calls with <c>: this(...)</c> into a private method, for a target
/// whose constructors call no other, as Dart's generative constructors cannot. The method is <c>init</c> and the
/// constructor's name, such as <c>initOfInt</c>. The constructor calls the method, and so does each
/// <see cref="ThisCall"/> of it. The object is made once and its field initializers run once, as in C#. A method or a
/// field whose name in the output is the method's is refused.
/// </summary>
internal sealed class SplitConstructorCalls : Pass
{
	public override string Name => "split-constructor-calls";

	public override bool Selects(Profile profile) => !profile.ConstructorCalls;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems) =>
		[.. units.Select(unit => unit with { Classes = [.. unit.Classes.Select(declaration => Split(unit.Unit, declaration, problems))] })];

	private static ClassDecl Split(string unit, ClassDecl declaration, List<Problem> problems)
	{
		var called = declaration.Constructors.SelectMany(constructor => constructor.Body.Take(1).OfType<ThisCall>())
			.Select(call => Key(call.Signature)).ToHashSet(StringComparer.Ordinal);
		if (called.Count == 0)
			return declaration;

		var self = new ThisRef(new IrType(Kind.Object, Reference: new TypeReference(declaration.Identifier, unit, false)));
		var owner = self.Type.Reference!;
		var methods = declaration.Methods.ToList();
		var constructors = new List<ConstructorDecl>();
		foreach (var constructor in declaration.Constructors)
		{
			var body = Calls(constructor.Body, self);
			if (!called.Contains(Key(constructor.Signature)))
			{
				constructors.Add(constructor with { Body = body });
				continue;
			}

			var name = Init(constructor.Signature);
			if (declaration.Methods.Any(method => string.Equals(method.Identifier, name, StringComparison.OrdinalIgnoreCase))
				|| declaration.Fields.Any(field => field.Identifier == Emitter.Camel(name)))
				problems.Add(Refuse(constructor.Place, "overload", $"The constructor's body is the method {name} in Dart, whose name {declaration.Identifier} has already."));
			methods.Add(new MethodDecl(name, constructor.Parameters, IrType.Void, false, true, false, body));
			Expr init = new Call(self, owner, name, [.. constructor.Parameters.Select(parameter => new Name(parameter.Identifier, parameter.Type))], false, IrType.Void);
			constructors.Add(constructor with { Body = [new Evaluate(init)] });
		}

		return declaration with { Constructors = constructors, Methods = methods };
	}

	private static List<Stmt> Calls(IReadOnlyList<Stmt> body, ThisRef self) =>
	[
		.. body.Select(statement => statement is ThisCall call
			? new Evaluate(new Call(self, call.Owner, Init(call.Signature), call.Arguments, false, IrType.Void))
			: statement),
	];

	private static string Key(IReadOnlyList<string> signature) => string.Join(",", signature);

	private static string Init(IReadOnlyList<string> signature) => "InitOf" + string.Concat(signature);
}
