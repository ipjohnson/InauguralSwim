namespace InauguralSwim;

/// <summary>
/// Makes each static method and static getter that only the run's sources reach, as <see cref="MethodDecl.IsDirect"/>
/// gives, a function of its class's file, for a target without <see cref="Profile.TrimsStaticMembers"/>. A bundler of
/// TypeScript keeps a class whole or drops it, and drops a function that nothing calls. So a file that calls one static
/// method of a class no longer keeps the others and what they call.
/// <para>
/// A method that is public, that has a setter of its name, or that replaces a static field stays in its class. So does an
/// internal method of a class that no other type of the run names, because only code written by hand can call it, as a
/// main calls a probe. And so does a method that names its class, itself or through the functions it calls, when the value of a static field of the class
/// calls a member or a constructor of the class. TypeScript makes that value while the class is not defined for a
/// function outside it.
/// </para>
/// A private member that a function reads is written without <c>private</c>, which TypeScript holds to the class, and
/// with <c>@internal</c>, which keeps it out of the declarations.
/// </summary>
internal sealed class StaticMethodsAsFunctions : Pass
{
	public override string Name => "static-methods-as-functions";

	public override bool Selects(Profile profile) => !profile.TrimsStaticMembers;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var named = Named.In(units);
		var functions = new HashSet<Member>();
		foreach (var unit in units)
		{
			foreach (var declaration in unit.Classes)
				functions.UnionWith(FunctionsOf(unit.Unit, declaration, named.Contains((unit.Unit, declaration.Identifier))));
		}

		var writer = new Writer(functions);
		var written = units.Select(writer.Rewrite).ToList();
		return [.. written.Select(unit => unit with { Classes = [.. unit.Classes.Select(declaration => Expose(unit.Unit, declaration, writer.Read))] })];
	}

	private static IEnumerable<Member> FunctionsOf(string unit, ClassDecl declaration, bool isNamed)
	{
		if (declaration.Kind == ClassKind.Interface)
			return [];
		var moved = declaration.Methods
			.Where(method => method is { IsStatic: true, IsDirect: true, IsSetter: false, IsField: false, IsAbstract: false }
				&& (method.IsPrivate || isNamed)
				&& !declaration.Methods.Any(setter => setter.IsSetter && setter.Identifier == method.Identifier))
			.ToDictionary(method => new Member(unit, declaration.Identifier, method.Identifier));
		if (!declaration.Fields.Any(field => field is { IsStatic: true, Initializer: { } value } && Uses.Of(unit, declaration.Identifier, value).Runs))
			return moved.Keys;

		// A method that calls one that stays names the class by that call, so a method that stays may keep another.
		var uses = moved.ToDictionary(pair => pair.Key, pair => Uses.Of(unit, declaration.Identifier, pair.Value));
		while (moved.Keys.FirstOrDefault(member => uses[member].NamesClass || uses[member].Calls.Any(other => !moved.ContainsKey(other))) is { } kept)
			moved.Remove(kept);
		return moved.Keys;
	}

	private static ClassDecl Expose(string unit, ClassDecl declaration, HashSet<Member> read)
	{
		bool IsRead(string identifier) => read.Contains(new Member(unit, declaration.Identifier, identifier));
		return declaration with
		{
			Fields = [.. declaration.Fields.Select(field => field.IsPrivate && IsRead(field.Identifier) ? field with { IsPrivate = false, IsInternal = true } : field)],
			Methods = [.. declaration.Methods.Select(method => method.IsPrivate && IsRead(method.Identifier) ? method with { IsPrivate = false, IsInternal = true } : method)],
		};
	}

	/// <summary>A member by its name in the output, which no other member of its class has after the passes before this one.</summary>
	private sealed record Member(string Unit, string Type, string Identifier)
	{
		public static Member Of(TypeReference owner, string identifier) => new(owner.Unit, owner.Name, identifier);
	}

	/// <summary>The types of the sources that another type of them names.</summary>
	private sealed class Named : Rewriter
	{
		private readonly HashSet<(string Unit, string Type)> _types = [];
		private string _unit = "";
		private string _type = "";

		public static HashSet<(string Unit, string Type)> In(IReadOnlyList<LoweredUnit> units)
		{
			var named = new Named();
			foreach (var unit in units)
				named.Rewrite(unit);
			return named._types;
		}

		public override LoweredUnit Rewrite(LoweredUnit unit)
		{
			_unit = unit.Unit;
			return base.Rewrite(unit);
		}

		public override ClassDecl Rewrite(ClassDecl declaration)
		{
			_type = declaration.Identifier;
			return base.Rewrite(declaration);
		}

		public override TypeReference Rewrite(TypeReference reference)
		{
			if ((reference.Unit, reference.Name) != (_unit, _type))
				_types.Add((reference.Unit, reference.Name));
			return base.Rewrite(reference);
		}
	}

	/// <summary>What a static field's value or a method uses of its class.</summary>
	private sealed class Uses(string unit, string type) : Rewriter
	{
		/// <summary>The static methods and getters of the class that the code calls or takes as delegates.</summary>
		public HashSet<Member> Calls { get; } = [];

		/// <summary>Whether the code names the class other than by <see cref="Calls"/>.</summary>
		public bool NamesClass { get; private set; }

		/// <summary>Whether the code calls a member of the class or makes an object of it.</summary>
		public bool Runs { get; private set; }

		public static Uses Of(string unit, string type, Expr value)
		{
			var uses = new Uses(unit, type);
			uses.Expression(value);
			return uses;
		}

		public static Uses Of(string unit, string type, MethodDecl method)
		{
			var uses = new Uses(unit, type);
			uses.Statements(method.Body);
			return uses;
		}

		public override TypeReference Rewrite(TypeReference reference)
		{
			NamesClass |= IsOwn(reference);
			return base.Rewrite(reference);
		}

		public override Expr Rewrite(New node)
		{
			Runs |= IsOwn(node.Owner);
			return base.Rewrite(node);
		}

		public override Expr Rewrite(Call node)
		{
			if (!IsOwn(node.Owner))
				return base.Rewrite(node);
			Runs = true;
			if (node.Target is not null)
				return base.Rewrite(node);
			Calls.Add(Member.Of(node.Owner, node.Method));
			foreach (var argument in node.Arguments)
				Expression(argument);
			foreach (var argument in node.TypeArguments)
				Rewrite(argument);
			return node;
		}

		public override Expr Rewrite(MethodReference node)
		{
			if (!IsOwn(node.Owner))
				return base.Rewrite(node);
			Runs = true;
			if (node.Target is not null)
				return base.Rewrite(node);
			Calls.Add(Member.Of(node.Owner, node.Method));
			return node;
		}

		private bool IsOwn(TypeReference owner) => owner.Unit == unit && owner.Name == type;
	}

	/// <summary>Marks each function and each use of one, and gathers the members that the functions read.</summary>
	private sealed class Writer(HashSet<Member> functions) : Rewriter
	{
		private string _unit = "";
		private string _type = "";
		private bool _inFunction;

		/// <summary>The members of the sources that a function names.</summary>
		public HashSet<Member> Read { get; } = [];

		public override LoweredUnit Rewrite(LoweredUnit unit)
		{
			_unit = unit.Unit;
			return base.Rewrite(unit);
		}

		public override ClassDecl Rewrite(ClassDecl declaration)
		{
			_type = declaration.Identifier;
			return base.Rewrite(declaration);
		}

		public override MethodDecl Rewrite(MethodDecl declaration)
		{
			if (!declaration.IsStatic || !functions.Contains(new Member(_unit, _type, declaration.Identifier)))
				return base.Rewrite(declaration);
			_inFunction = true;
			var rewritten = base.Rewrite(declaration) with { IsFunction = true };
			_inFunction = false;
			return rewritten;
		}

		public override Expr Rewrite(FieldRef node)
		{
			Reads(node.Owner, node.Field);
			return base.Rewrite(node);
		}

		public override Expr Rewrite(Call node)
		{
			Reads(node.Owner, node.Method);
			var rewritten = (Call)base.Rewrite(node);
			return IsFunction(node.Target, node.Owner, node.Method) ? rewritten with { IsFunction = true } : rewritten;
		}

		public override Expr Rewrite(MethodReference node)
		{
			Reads(node.Owner, node.Method);
			var rewritten = (MethodReference)base.Rewrite(node);
			return IsFunction(node.Target, node.Owner, node.Method) ? rewritten with { IsFunction = true } : rewritten;
		}

		private bool IsFunction(Expr? target, TypeReference owner, string method) => target is null && functions.Contains(Member.Of(owner, method));

		private void Reads(TypeReference owner, string member)
		{
			if (_inFunction)
				Read.Add(Member.Of(owner, member));
		}
	}
}
