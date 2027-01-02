namespace InauguralSwim;

/// <summary>
/// What files of a target name in their tree once the target's passes ran, from which its emitter writes their imports:
/// the types of the sources they write, the intrinsics and stack allocations a target may write with its runtime, and the
/// calls of members with a binding and the bound types of .NET they write, whose imports they write.
/// It walks the tree with <see cref="Rewriter"/> and gives back each node as it read it.
/// </summary>
internal sealed class References : Rewriter
{
	private readonly HashSet<TypeReference> _types = [];
	private readonly HashSet<IrType> _written = [];
	private readonly List<Intrinsic> _intrinsics = [];
	private readonly List<StackAllocate> _allocations = [];
	private readonly List<BoundCall> _bound = [];
	private readonly List<TypeReference> _boundTypes = [];
	private readonly List<TypeReference> _featureTypes = [];
	private readonly HashSet<(TypeReference Owner, string Method)> _functions = [];

	private References()
	{
	}

	/// <summary>
	/// The types of the sources the files write by name, in a declared type, a created object or array, the class of a
	/// static member, a base class, an interface, a type test, a cast, a catch clause, a type argument or a constraint. A
	/// type an expression only has, such as the object a call is made on, is not written. A generic type is here once,
	/// without its arguments.
	/// </summary>
	public IEnumerable<TypeReference> Types => _types.OrderBy(type => type.Unit, StringComparer.Ordinal).ThenBy(type => type.Name, StringComparer.Ordinal);

	/// <summary>The types the files write: of fields, parameters, returns, locals, created arrays and casts.</summary>
	public IReadOnlyCollection<IrType> Written => _written;

	public IReadOnlyList<Intrinsic> Intrinsics => _intrinsics;

	public IReadOnlyList<StackAllocate> Allocations => _allocations;

	public IReadOnlyList<BoundCall> Bound => _bound;

	/// <summary>The bound types of .NET the files write, in the order of their use.</summary>
	public IReadOnlyList<TypeReference> BoundTypes => _boundTypes;

	/// <summary>The classes of features of C# whose members the files call, in the order of their use.</summary>
	public IReadOnlyList<TypeReference> FeatureTypes => _featureTypes;

	/// <summary>
	/// The functions of <see cref="MethodDecl.IsFunction"/> that the files call, by the class that declares each and its
	/// name, without those of features, which only their own file calls.
	/// </summary>
	public IEnumerable<(TypeReference Owner, string Method)> Functions =>
		_functions.OrderBy(function => function.Owner.Unit, StringComparer.Ordinal).ThenBy(function => function.Owner.Name, StringComparer.Ordinal).ThenBy(function => function.Method, StringComparer.Ordinal);

	/// <summary>Whether the files write a throw expression, which Java writes with the feature <c>throw_expression</c>.</summary>
	public bool ThrowsInExpressions { get; private set; }

	/// <summary>Whether the files write <c>Volatile</c> or <c>Interlocked</c>, which Java writes with the feature <c>atomics</c>.</summary>
	public bool WritesAtomics { get; private set; }

	/// <summary>
	/// The imports of the bindings for the target that the files call and of the bound types they write, each once, in the
	/// order of their first use.
	/// </summary>
	public IEnumerable<string> BindingImports(string target) =>
		_bound.Select(call => call.Bindings.GetValueOrDefault(target)?.Import)
			.Concat(_boundTypes.Select(type => type.Bound!.GetValueOrDefault(target)?.Import))
			.OfType<string>()
			.Distinct(StringComparer.Ordinal);

	/// <summary>
	/// The features of the runtime the files use in a target, each once: <paramref name="intrinsic"/> gives the feature
	/// of an intrinsic and <paramref name="allocation"/> that of a stack allocation as the target writes them, the
	/// bindings for the target that the files call and the bound types they write give their own, and a call of a member of
	/// a feature of C# gives that feature.
	/// </summary>
	public IEnumerable<string> Features(string target, Func<Intrinsic, string?> intrinsic, string? allocation) =>
		_intrinsics.Select(intrinsic)
			.Concat(_allocations.Select(_ => allocation))
			.Concat(_bound.Select(call => call.Bindings.GetValueOrDefault(target)?.Feature))
			.Concat(_boundTypes.Select(type => type.Bound!.GetValueOrDefault(target)?.Feature))
			.Concat(_featureTypes.Select(type => type.Feature))
			.OfType<string>()
			.Distinct(StringComparer.Ordinal);

	public static References Of(IEnumerable<Module> files)
	{
		var references = new References();
		foreach (var file in files)
		{
			foreach (var declaration in file.Delegates)
				references.Rewrite(declaration);
			foreach (var declaration in file.Classes)
				references.Rewrite(declaration);
		}

		return references;
	}

	public override ClassDecl Rewrite(ClassDecl declaration)
	{
		if (declaration.Base is { } extended)
			Name(extended);
		foreach (var implemented in declaration.Interfaces)
			Name(implemented);
		Write(declaration.TypeParameters);
		return base.Rewrite(declaration);
	}

	public override DelegateDecl Rewrite(DelegateDecl declaration)
	{
		Write(declaration.Parameters);
		Write(declaration.ReturnType);
		Write(declaration.TypeParameters);
		return base.Rewrite(declaration);
	}

	public override FieldDecl Rewrite(FieldDecl declaration)
	{
		Write(declaration.Type);
		return base.Rewrite(declaration);
	}

	public override ConstructorDecl Rewrite(ConstructorDecl declaration)
	{
		Write(declaration.Parameters);
		return base.Rewrite(declaration);
	}

	public override MethodDecl Rewrite(MethodDecl declaration)
	{
		Write(declaration.Parameters);
		Write(declaration.ReturnType);
		Write(declaration.TypeParameters);
		return base.Rewrite(declaration);
	}

	public override Declare Rewrite(Declare node)
	{
		Write(node.Type);
		return base.Rewrite(node);
	}

	public override Stmt Rewrite(ForEachLoop node)
	{
		if (node.Item is { } item)
			Write(item.Type);
		if (node.Value is { } value)
			Write(value.Type);
		return base.Rewrite(node);
	}

	public override Stmt Rewrite(StackAllocate node)
	{
		_allocations.Add(node);
		return base.Rewrite(node);
	}

	public override Stmt Rewrite(Throw node)
	{
		if (node.Error is { } error)
			Write(new IrType(Kind.Object, Reference: error));
		return base.Rewrite(node);
	}

	public override Expr Rewrite(ThrowExpr node)
	{
		ThrowsInExpressions = true;
		return base.Rewrite(node);
	}

	public override Expr Rewrite(Atomic node)
	{
		WritesAtomics = true;
		return base.Rewrite(node);
	}

	public override CatchClause Rewrite(CatchClause clause)
	{
		if (clause.Type is { } type)
			Write(type);
		return base.Rewrite(clause);
	}

	public override Stmt Rewrite(LocalFunction node)
	{
		Write(node.TypeParameters);
		Write(node.Parameters);
		Write(node.ReturnType);
		return base.Rewrite(node);
	}

	public override Expr Rewrite(FieldRef node)
	{
		Member(node.Target, node.Owner);
		return base.Rewrite(node);
	}

	public override Expr Rewrite(Call node)
	{
		if (node.IsFunction)
			Function(node.Owner, node.Method);
		else
			Member(node.Target, node.Owner);
		foreach (var argument in node.TypeArguments)
			Write(argument);
		return base.Rewrite(node);
	}

	public override Expr Rewrite(BoundCall node)
	{
		_bound.Add(node);
		return base.Rewrite(node);
	}

	public override Expr Rewrite(MethodReference node)
	{
		if (node.IsFunction)
			Function(node.Owner, node.Method);
		else
			Member(node.Target, node.Owner);
		return base.Rewrite(node);
	}

	public override Expr Rewrite(Lambda node)
	{
		Write(node.Parameters);
		Write(node.ReturnType);
		return base.Rewrite(node);
	}

	public override Expr Rewrite(TypeTest node)
	{
		Name(node.Tested);
		return base.Rewrite(node);
	}

	public override Expr Rewrite(TypeAs node)
	{
		Name(node.Tested);
		return base.Rewrite(node);
	}

	public override Expr Rewrite(Cast node)
	{
		Write(node.Type);
		return base.Rewrite(node);
	}

	public override Expr Rewrite(New node)
	{
		if (node.Owner.Feature is null)
		{
			Name(node.Owner);
		}
		else
		{
			_featureTypes.Add(node.Owner.Erased());
			foreach (var argument in node.Owner.Arguments)
				Write(argument);
		}

		return base.Rewrite(node);
	}

	public override Expr Rewrite(NewArray node)
	{
		Write(node.Type);
		return base.Rewrite(node);
	}

	public override Expr Rewrite(ArrayLiteral node)
	{
		Write(node.Type);
		return base.Rewrite(node);
	}

	public override Expr Rewrite(Intrinsic node)
	{
		_intrinsics.Add(node);
		if (node.Function is IntrinsicKind.ListToArray or IntrinsicKind.NewGenericArray or IntrinsicKind.GenericArrayOf or IntrinsicKind.ArrayAsList or IntrinsicKind.ListAsBaseList)
			Write(node.Type);
		return base.Rewrite(node);
	}

	private void Function(TypeReference owner, string method)
	{
		if (owner.Feature is null)
			_functions.Add((owner.Erased(), method));
	}

	/// <summary>A member's class, which is written only when the member is static. A feature's class is imported from its feature's file.</summary>
	private void Member(Expr? target, TypeReference owner)
	{
		if (target is not null)
			return;
		if (owner.Feature is null)
			Name(owner);
		else
			_featureTypes.Add(owner);
	}

	/// <summary>
	/// A type of the sources written by name, without its arguments, and the types its arguments write. A feature's class
	/// is imported from its feature's file.
	/// </summary>
	private void Name(TypeReference reference)
	{
		if (reference.Feature is null)
			_types.Add(reference.Erased());
		else
			_featureTypes.Add(reference.Erased());
		foreach (var argument in reference.Arguments)
			Write(argument);
	}

	private void Write(IReadOnlyList<TypeParameter> parameters)
	{
		foreach (var constraint in parameters.Select(parameter => parameter.Constraint).OfType<IrType>())
			Write(constraint);
	}

	private void Write(IReadOnlyList<Parameter> parameters)
	{
		foreach (var parameter in parameters)
			Write(parameter.Type);
	}

	/// <summary>
	/// A type the files write. A type parameter names no type, and a delegate of .NET names only the types of its
	/// arguments.
	/// </summary>
	private void Write(IrType type)
	{
		_written.Add(type);

		// A tuple's shape is a type of its own only in a target without tuples, after the pass that makes it a class. A list, a
		// map, a set and an array of arrays write the types of their elements.
		if (type.Kind is Kind.Tuple or Kind.List or Kind.Map or Kind.Set || type is { Kind: Kind.Array, Element: Kind.Array })
		{
			foreach (var element in type.Elements ?? [])
				Write(element);
			return;
		}

		if (type.Reference is not { } reference)
			return;
		if (type.Kind is Kind.Parameter or Kind.Function)
		{
			foreach (var argument in reference.Arguments)
				Write(argument);
		}
		else if (reference.Bound is null)
		{
			Name(reference);
		}
		else
		{
			_boundTypes.Add(reference);
		}
	}
}
