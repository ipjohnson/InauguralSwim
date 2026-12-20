namespace InauguralSwim;

/// <summary>
/// Makes each local function a private method of its class, for a target without local functions, as Java has none. The
/// method is named after its member and itself, as <c>Count_add</c>, and takes the function's parameters, then each local
/// and parameter it captures. A call passes them, so the function reads each as it is at the call. A captured local that
/// changes is held by <see cref="HoldCapturedLocals"/>, which runs first, and the method takes the holder, so a write is
/// seen by the member. The method is static when the function is. It takes the type parameters
/// of a generic member before the function's own, so a function of a generic method may name them. A local function
/// inside a lambda of a field's value is lifted too, named after the field.
/// </summary>
internal sealed class LocalFunctionsAsMethods : Pass
{
	public override string Name => "local-functions-as-methods";

	public override bool Selects(Profile profile) => !profile.LocalFunctions;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems) =>
		[.. units.Select(unit => unit with { Classes = [.. unit.Classes.Select(declaration => Lift(unit.Unit, declaration))] })];

	private static ClassDecl Lift(string unit, ClassDecl declaration)
	{
		var owner = new TypeReference(declaration.Identifier, unit, false, IsValue: declaration.IsValue);
		var taken = declaration.Methods.Select(method => method.Identifier).Concat(declaration.Fields.Select(field => field.Identifier)).ToHashSet(StringComparer.Ordinal);
		var lifted = new List<MethodDecl>();
		Lifter Start(string member, IReadOnlyList<TypeParameter> typeParameters, Action<Finder> find)
		{
			var finder = new Finder();
			find(finder);
			return new Lifter(owner, member, typeParameters, taken, finder.Found);
		}

		List<Stmt> Body(string member, IReadOnlyList<TypeParameter> typeParameters, IReadOnlyList<Stmt> body)
		{
			var lifter = Start(member, typeParameters, finder => finder.Body(body));
			var rewritten = lifter.Body(body);
			lifted.AddRange(lifter.Methods());
			return rewritten;
		}

		FieldDecl Field(FieldDecl field)
		{
			if (field.Initializer is not { } value)
				return field;
			var lifter = Start(field.Identifier, [], finder => finder.Expression(value));
			var rewritten = lifter.Expression(value);
			lifted.AddRange(lifter.Methods());
			return field with { Initializer = rewritten };
		}

		var fields = declaration.Fields.Select(Field).ToList();
		var methods = declaration.Methods.Select(method => method with { Body = Body(method.IsSetter ? "Set" + method.Identifier : method.Identifier, method.TypeParameters, method.Body) }).ToList();
		var constructors = declaration.Constructors.Select(constructor => constructor with { Body = Body("Constructor", [], constructor.Body) }).ToList();
		return lifted.Count == 0 ? declaration : declaration with { Fields = fields, Methods = [.. methods, .. lifted], Constructors = constructors };
	}

	/// <summary>Lifts the local functions of one member's body and makes each call of one a call of its method.</summary>
	private sealed class Lifter : Rewriter
	{
		private readonly TypeReference _owner;
		private readonly IReadOnlyList<TypeParameter> _typeParameters;
		private readonly Dictionary<string, (LocalFunction Function, string Method)> _functions = new(StringComparer.Ordinal);

		public Lifter(TypeReference owner, string member, IReadOnlyList<TypeParameter> typeParameters, HashSet<string> taken, IReadOnlyList<LocalFunction> found)
		{
			_owner = owner;
			_typeParameters = typeParameters;
			foreach (var function in found)
			{
				var method = member + "_" + function.Identifier;
				for (var i = 2; !taken.Add(method); i++)
					method = $"{member}_{function.Identifier}{i}";
				_functions[function.Identifier] = (function, method);
			}
		}

		public List<Stmt> Body(IReadOnlyList<Stmt> body) => Statements(body);

		/// <summary>The method of each local function, after <see cref="Body"/> or <see cref="Rewriter.Expression"/> rewrote the member.</summary>
		public IEnumerable<MethodDecl> Methods() =>
			_functions.Values.Select(entry => new MethodDecl(
				entry.Method,
				[.. entry.Function.Parameters, .. entry.Function.Captures.Select(capture => new Parameter(capture.Identifier, capture.Type))],
				entry.Function.ReturnType,
				entry.Function.IsStatic,
				true,
				false,
				Statements(entry.Function.Body),
				Place: entry.Function.Place)
			{
				TypeParameters = [.. _typeParameters, .. entry.Function.TypeParameters],
			}).ToList();

		protected override List<Stmt> Statements(IEnumerable<Stmt> statements) => base.Statements(statements.Where(statement => statement is not LocalFunction));

		public override Expr Rewrite(LocalCall node)
		{
			var (function, method) = _functions[node.Function];
			var arguments = node.Arguments.Select(Expression).Concat(function.Captures.Select(capture => (Expr)new Name(capture.Identifier, capture.Type))).ToList();
			var target = function.IsStatic ? null : new ThisRef(new IrType(Kind.Object, Reference: _owner));
			return new Call(target, _owner, method, arguments, false, node.Type);
		}
	}

	/// <summary>The local functions of a body or a field's value, those inside blocks, lambdas and other local functions included.</summary>
	private sealed class Finder : Rewriter
	{
		public List<LocalFunction> Found { get; } = [];

		public void Body(IReadOnlyList<Stmt> body)
		{
			foreach (var statement in body)
				Statement(statement);
		}

		public override Stmt Rewrite(LocalFunction node)
		{
			Found.Add(node);
			return base.Rewrite(node);
		}
	}
}
