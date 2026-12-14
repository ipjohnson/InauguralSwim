namespace InauguralSwim;

/// <summary>
/// Makes each local function a private method of its class, for a target without local functions, as Java has none. The
/// method is named after its member and itself, as <c>Count_add</c>, and takes the function's parameters, then each local
/// and parameter it captures. A call passes them, so the function reads each as it is at the call. A captured local that
/// changes is held in an array of one element by <see cref="HoldCapturedLocals"/>, which runs first, and the method takes
/// the array, so a write is seen by the member. The method is static when the function is.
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
		List<Stmt> Body(string member, IReadOnlyList<Stmt> body)
		{
			var lifter = new Lifter(owner, member, taken, body);
			var rewritten = lifter.Body(body);
			lifted.AddRange(lifter.Lifted);
			return rewritten;
		}

		var methods = declaration.Methods.Select(method => method with { Body = Body(method.IsSetter ? "Set" + method.Identifier : method.Identifier, method.Body) }).ToList();
		var constructors = declaration.Constructors.Select(constructor => constructor with { Body = Body("Constructor", constructor.Body) }).ToList();
		return lifted.Count == 0 ? declaration : declaration with { Methods = [.. methods, .. lifted], Constructors = constructors };
	}

	/// <summary>Lifts the local functions of one member's body and makes each call of one a call of its method.</summary>
	private sealed class Lifter : Rewriter
	{
		private readonly TypeReference _owner;
		private readonly Dictionary<string, (LocalFunction Function, string Method)> _functions = new(StringComparer.Ordinal);

		public Lifter(TypeReference owner, string member, HashSet<string> taken, IReadOnlyList<Stmt> body)
		{
			_owner = owner;
			var finder = new Finder();
			foreach (var statement in body)
				finder.Statement(statement);
			foreach (var function in finder.Found)
			{
				var method = member + "_" + function.Identifier;
				for (var i = 2; !taken.Add(method); i++)
					method = $"{member}_{function.Identifier}{i}";
				_functions[function.Identifier] = (function, method);
			}
		}

		public List<MethodDecl> Lifted { get; } = [];

		public List<Stmt> Body(IReadOnlyList<Stmt> body)
		{
			var rewritten = Statements(body);
			foreach (var (function, method) in _functions.Values)
			{
				var parameters = function.Parameters.Concat(function.Captures.Select(capture => new Parameter(capture.Identifier, capture.Type))).ToList();
				Lifted.Add(new MethodDecl(method, parameters, function.ReturnType, function.IsStatic, true, false, Statements(function.Body), Place: function.Place));
			}

			return rewritten;
		}

		protected override List<Stmt> Statements(IEnumerable<Stmt> statements) => base.Statements(statements.Where(statement => statement is not LocalFunction));

		public override Expr Rewrite(LocalCall node)
		{
			var (function, method) = _functions[node.Function];
			var arguments = node.Arguments.Select(Expression).Concat(function.Captures.Select(capture => (Expr)new Name(capture.Identifier, capture.Type))).ToList();
			var target = function.IsStatic ? null : new ThisRef(new IrType(Kind.Object, Reference: _owner));
			return new Call(target, _owner, method, arguments, false, node.Type);
		}
	}

	/// <summary>The local functions of a body, those inside blocks, lambdas and other local functions included.</summary>
	private sealed class Finder : Rewriter
	{
		public List<LocalFunction> Found { get; } = [];

		public override Stmt Rewrite(LocalFunction node)
		{
			Found.Add(node);
			return base.Rewrite(node);
		}
	}
}
