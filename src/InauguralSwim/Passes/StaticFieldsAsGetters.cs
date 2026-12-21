namespace InauguralSwim;

/// <summary>
/// Makes each static field whose value names another type of its unit a static getter that makes the value on its first
/// read, for a target without lazy static fields. TypeScript makes a class's static fields when the class's module runs,
/// and a module of the unit that it imports may not have run yet, as when two modules import each other. A static field
/// whose value calls a method, a getter or a constructor of its own class that names another type of the unit, itself
/// or through the members of the class it calls, is a getter too, and so is one whose value reads a getter of its
/// own class, which TypeScript declares after the field, or such a field of its own class. The value is in the private static field
/// <c>&lt;name&gt;_v</c>, which holds null until it is made where its type has no zero, and <c>&lt;name&gt;_m</c> says
/// whether it is made. The getter sets <c>&lt;name&gt;_m</c> before it makes the value, so a value that reads its own
/// field reads it unmade, as .NET reads a static field that is not yet made as its zero. A type of another unit, which
/// runs before the unit, makes no field a getter.
/// </summary>
internal sealed class StaticFieldsAsGetters : Pass
{
	public override string Name => "static-fields-as-getters";

	public override bool Selects(Profile profile) => !profile.LazyStaticFields;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems) =>
		[.. units.Select(unit => unit with { Classes = [.. unit.Classes.Select(declaration => Rewrite(unit.Unit, declaration, problems))] })];

	private static ClassDecl Rewrite(string unit, ClassDecl declaration, List<Problem> problems)
	{
		var owner = new TypeReference(declaration.Identifier, unit, false, IsValue: declaration.IsValue, IsStruct: declaration.IsStruct);
		var lazy = new HashSet<string>(StringComparer.Ordinal);
		var statics = declaration.Fields.Where(field => field.IsStatic && field.Initializer is { } value && value is not Literal).ToList();
		var reaching = new Dictionary<string, bool>(StringComparer.Ordinal);
		foreach (var field in statics)
		{
			// TypeScript refuses a static field whose value reads a getter that its class declares after it.
			var named = Named.Of(field.Initializer!, unit, declaration.Identifier);
			if (named.ReadsGetter || Reaches(named))
				lazy.Add(field.Identifier);
		}

		// Whether what a value names, or what the members of its own class that it calls name, is another type of the unit.
		bool Reaches(Named named)
		{
			if (named.Types.Any(type => type.Unit == unit && type.Name != declaration.Identifier))
				return true;
			if (named.Makes && (declaration.Constructors.Any(constructor => Reaches(Named.Of(constructor.Body, unit, declaration.Identifier)))
				|| declaration.Fields.Any(field => !field.IsStatic && field.Initializer is { } value && Reaches(Named.Of(value, unit, declaration.Identifier)))))
				return true;
			foreach (var called in named.Calls.Distinct(StringComparer.Ordinal))
			{
				if (reaching.TryGetValue(called, out var known))
				{
					if (known)
						return true;
					continue;
				}

				// A member that calls itself is not followed again.
				reaching[called] = false;
				reaching[called] = declaration.Methods.Where(method => method.Identifier == called).Any(method => Reaches(Named.Of(method.Body, unit, declaration.Identifier)));
				if (reaching[called])
					return true;
			}

			return false;
		}

		bool added;
		do
		{
			added = false;
			foreach (var field in statics.Where(field => !lazy.Contains(field.Identifier)))
			{
				if (Named.Of(field.Initializer!, unit, declaration.Identifier).Fields.Any(read => read.Owner.Unit == unit && read.Owner.Name == declaration.Identifier && read.Target is null && lazy.Contains(read.Field)))
					added = lazy.Add(field.Identifier) || added;
			}
		}
		while (added);

		if (lazy.Count == 0)
			return declaration;
		var taken = declaration.Fields.Select(field => field.Identifier).Concat(declaration.Methods.Select(method => method.Identifier)).ToHashSet(StringComparer.Ordinal);
		var fields = new List<FieldDecl>();
		var getters = new List<MethodDecl>();
		foreach (var field in declaration.Fields)
		{
			if (!lazy.Contains(field.Identifier))
			{
				fields.Add(field);
				continue;
			}

			var (value, made) = (field.Identifier + "_v", field.Identifier + "_m");
			if (taken.Contains(value) || taken.Contains(made))
			{
				if (field.Place is { } place)
					problems.Add(Refuse(place, "load", $"The static field {field.Identifier} is made on its first read, from the fields {value} and {made}, and {declaration.Identifier} has a member of one of those names."));
				fields.Add(field);
				continue;
			}

			// The value holds null until it is made, where its type has no zero, because tsc takes no ! on a static field.
			var held = field.Type.IsPrimitive || field.Type.Nullable ? field.Type : field.Type with { Nullable = true };
			var valueRef = new FieldRef(null, owner, value, held);
			var madeRef = new FieldRef(null, owner, made, IrType.Bool);
			fields.Add(new FieldDecl(value, held, true, false, true, null, field.Place));
			fields.Add(new FieldDecl(made, IrType.Bool, true, false, true, new Literal(false, IrType.Bool), field.Place));
			getters.Add(new MethodDecl(
				field.Identifier, [], field.Type, true, field.IsPrivate, true,
				[
					new IfElse(
						new Unary(UnaryOp.Not, madeRef, false, IrType.Bool),
						new Block([new Evaluate(new Assign(madeRef, new Literal(true, IrType.Bool), IrType.Bool)), new Evaluate(new Assign(valueRef, field.Initializer!, field.Type))]),
						null),
					new ReturnValue(held == field.Type ? valueRef : new NonNull(valueRef, field.Type)),
				],
				Place: field.Place)
			{
				IsField = true,
			});
		}

		return declaration with { Fields = fields, Methods = [.. getters, .. declaration.Methods] };
	}

	/// <summary>The types and the static fields that a value or a body names, and the members of its class that it calls.</summary>
	private sealed class Named : Rewriter
	{
		private string _unit = "";
		private string _class = "";

		public List<TypeReference> Types { get; } = [];

		/// <summary>The methods and the getters of the class that the value calls, by name.</summary>
		public List<string> Calls { get; } = [];

		/// <summary>Whether the value makes an object of the class.</summary>
		public bool Makes { get; private set; }

		/// <summary>Whether the value reads a getter of the class.</summary>
		public bool ReadsGetter { get; private set; }

		public List<FieldRef> Fields { get; } = [];

		public static Named Of(Expr value, string unit, string declaring)
		{
			var named = new Named { _unit = unit, _class = declaring };
			named.Expression(value);
			return named;
		}

		public static Named Of(IReadOnlyList<Stmt> body, string unit, string declaring)
		{
			var named = new Named { _unit = unit, _class = declaring };
			named.Statements(body);
			return named;
		}

		public override TypeReference Rewrite(TypeReference reference)
		{
			Types.Add(reference);
			return base.Rewrite(reference);
		}

		public override Expr Rewrite(FieldRef node)
		{
			Fields.Add(node);
			return base.Rewrite(node);
		}

		public override Expr Rewrite(Call node)
		{
			if (IsOwn(node.Owner))
			{
				Calls.Add(node.Method);
				ReadsGetter |= node.IsGetter;
			}

			return base.Rewrite(node);
		}

		public override Expr Rewrite(New node)
		{
			Makes |= IsOwn(node.Owner);
			return base.Rewrite(node);
		}

		public override Expr Rewrite(MethodReference node)
		{
			if (IsOwn(node.Owner))
				Calls.Add(node.Method);
			return base.Rewrite(node);
		}

		private bool IsOwn(TypeReference owner) => owner.Unit == _unit && owner.Name == _class;
	}
}
