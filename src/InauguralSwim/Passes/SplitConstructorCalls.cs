namespace InauguralSwim;

/// <summary>
/// Moves the body of each constructor that another calls with <c>: this(...)</c> into a private method, for a target
/// whose constructors call no other, as Dart's generative constructors cannot. The method is <c>init</c> and the
/// constructor's name, such as <c>initOfInt</c>. The constructor calls the method, and so does each
/// <see cref="ThisCall"/> of it. The object is made once and its field initializers run once, as in C#. A method or a
/// field whose name in the output is the method's is refused. A constructor that calls its base's with arguments or by
/// its name, or that gives an exception its message, stays a constructor, because only a constructor calls a base's.
/// A <see cref="ThisCall"/> of one stays too, which Dart writes as a redirecting constructor, so the constructor that
/// holds it has no other statement, and one that has is refused.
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
		var kept = declaration.Constructors.Where(constructor => IsKept(constructor, declaration)).Select(constructor => Key(constructor.Signature)).ToHashSet(StringComparer.Ordinal);
		foreach (var constructor in declaration.Constructors)
		{
			if (constructor.Body is [ThisCall redirected, ..] && kept.Contains(Key(redirected.Signature)))
			{
				if (constructor.Body.Count > 1)
					problems.Add(Refuse(constructor.Place, "overload", $"This constructor of {declaration.Identifier} calls one that calls its base's with arguments or gives an exception its message, which Dart writes as a redirecting constructor, and such a constructor has no statement of its own. Move its statements into the constructor it calls."));
				constructors.Add(constructor);
				continue;
			}

			var body = Calls(constructor.Body, self, declaration);
			if (!called.Contains(Key(constructor.Signature)) || kept.Contains(Key(constructor.Signature)))
			{
				constructors.Add(constructor with { Body = body });
				continue;
			}

			var name = Init(constructor);
			if (declaration.Methods.Any(method => string.Equals(method.Identifier, name, StringComparison.OrdinalIgnoreCase))
				|| declaration.Fields.Any(field => field.Identifier == Emitter.Camel(name)))
				problems.Add(Refuse(constructor.Place, "overload", $"The constructor's body is the method {name} in Dart, whose name {declaration.Identifier} has already."));

			// A call of the base's constructor without arguments is the one Dart makes itself, so the method does not hold it.
			methods.Add(new MethodDecl(name, constructor.Parameters, IrType.Void, false, true, false, body is [BaseCall, ..] ? [.. body.Skip(1)] : body));
			Expr init = new Call(self, owner, name, [.. constructor.Parameters.Select(parameter => new Name(parameter.Identifier, parameter.Type))], false, IrType.Void);
			constructors.Add(constructor with { Body = [new Evaluate(init)] });
		}

		return declaration with { Constructors = constructors, Methods = methods };
	}

	/// <summary>
	/// Whether a constructor stays one where another calls it: it calls its base's with arguments or by its name, it gives
	/// an exception its message, or it calls such a constructor of its type.
	/// </summary>
	private static bool IsKept(ConstructorDecl constructor, ClassDecl declaration, int depth = 0) => constructor.Body switch
	{
		[ExceptionCall, ..] => true,
		[BaseCall call, ..] => call.Constructor is not null || call.Arguments.Count > 0,
		[ThisCall call, ..] => depth < declaration.Constructors.Count
			&& declaration.Constructors.FirstOrDefault(other => Key(other.Signature) == Key(call.Signature)) is { } other && IsKept(other, declaration, depth + 1),
		_ => false,
	};

	private static List<Stmt> Calls(IReadOnlyList<Stmt> body, ThisRef self, ClassDecl declaration) =>
	[
		.. body.Select(statement => statement is ThisCall call
			? new Evaluate(new Call(self, call.Owner, Init(declaration.Constructors.First(constructor => Key(constructor.Signature) == Key(call.Signature))), call.Arguments, false, IrType.Void))
			: statement),
	];

	private static string Key(IReadOnlyList<string> signature) => string.Join(",", signature);

	/// <summary>The method of a constructor's body: Init and the constructor's name, which is its own among the classes its type extends.</summary>
	private static string Init(ConstructorDecl constructor) =>
		"Init" + (constructor.Name is { Length: > 0 } name ? char.ToUpperInvariant(name[0]) + name[1..] : "Of" + string.Concat(constructor.Signature));
}
