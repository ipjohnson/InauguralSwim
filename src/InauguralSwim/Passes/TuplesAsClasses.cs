namespace InauguralSwim;

/// <summary>
/// Makes each shape of tuple that a unit's methods return a class of that unit, for a target without tuples, as Java
/// has none. The class is the unit's name, <c>Tuple</c> and the element types, such as <c>SamplesTupleIntString</c>, so
/// two units' classes of one shape have names of their own. Its fields are <c>item1</c> and on, which its constructor
/// takes in order. A tuple a method returns, a key of a dictionary and an element of a set are new objects of the class,
/// and an element is a field of it. The class is a value type, whose <c>equals</c> and <c>hashCode</c> compare and hash
/// the elements, as C# compares a tuple that keys a dictionary. The tuple of a returned span over an array of references
/// has the type of the array's elements as its argument, and its class is generic, as <c>SamplesTupleArrayIntInt&lt;T&gt;</c>
/// with a <c>T[]</c>, so a member of a generic type and its callers name one class.
/// </summary>
internal sealed class TuplesAsClasses : Pass
{
	private static readonly IrType Element = new(Kind.Parameter, Reference: new TypeReference("T", "", false));

	public override string Name => "tuples-as-classes";

	public override bool Selects(Profile profile) => !profile.Tuples;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var classes = new Classes();
		var rewritten = units.Select(classes.Rewrite).ToList();
		return
		[
			.. rewritten.Select(unit => classes.Shapes.TryGetValue(unit.Unit, out var shapes)
				? unit with { Classes = [.. unit.Classes, .. shapes.Values.Select(Declaration)] }
				: unit),
		];
	}

	/// <summary>The class of a shape: a field for each element, and a constructor that takes them.</summary>
	private static ClassDecl Declaration(IrType shape)
	{
		var owner = shape.Reference!;
		var self = new ThisRef(new IrType(Kind.Object, Reference: owner));
		var elements = Declared(shape);
		var fields = elements.Select((type, i) => new FieldDecl(Item(i), type, false, true, false, null)).ToList();
		var parameters = elements.Select((type, i) => new Parameter(Item(i), type)).ToList();
		var body = elements.Select((type, i) => (Stmt)new Evaluate(new Assign(new FieldRef(self, owner, Item(i), type), new Name(Item(i), type), type))).ToList();
		return new ClassDecl(owner.Name, false, fields, [new ConstructorDecl(parameters, Signature(elements), body, new Place(owner.Unit, 0))], [])
		{
			IsValue = true,
			TypeParameters = owner.Arguments.Count == 0 ? [] : [new TypeParameter(Element.Reference!.Name, null)],
		};
	}

	/// <summary>The elements of a shape as its class declares them, with the array of a generic one of its type parameter.</summary>
	private static IReadOnlyList<IrType> Declared(IrType shape) =>
		shape.Reference!.Arguments.Count == 0 ? shape.Elements! : [IrType.ArrayOfType(Element), .. shape.Elements!.Skip(1)];

	private static string Item(int index) => $"item{index + 1}";

	/// <summary>The words of each element's type, as <see cref="ConstructorDecl.Signature"/> gives them.</summary>
	private static List<string> Signature(IReadOnlyList<IrType> elements) => [.. elements.Select(Word)];

	private static string Word(IrType type) => type.Kind switch
	{
		Kind.Array => type.Element switch
		{
			Kind.Object => type.Reference!.Name,
			Kind.Array => Word(type.ElementType()),
			var element => element.ToString(),
		} + "Array",
		Kind.List => Word(type.ElementType()) + "List",
		Kind.Map => Word(type.KeyType()) + Word(type.ValueType()) + "Map",
		Kind.Set => Word(type.ElementType()) + "Set",
		Kind.Object or Kind.Delegate => type.Reference!.Name,
		var kind => kind.ToString(),
	};

	private sealed class Classes : Rewriter
	{
		/// <summary>The class of each shape, by its unit and its name.</summary>
		public Dictionary<string, SortedDictionary<string, IrType>> Shapes { get; } = new(StringComparer.Ordinal);

		public override IrType Rewrite(IrType type)
		{
			type = base.Rewrite(type);
			if (type.Kind != Kind.Tuple)
				return type;
			var shape = type.Reference!;
			var owner = new TypeReference(Feature.ClassName(shape.Unit) + shape.Name, shape.Unit, false, IsValue: true) { Arguments = shape.Arguments };
			if (!Shapes.TryGetValue(owner.Unit, out var shapes))
				Shapes[owner.Unit] = shapes = new SortedDictionary<string, IrType>(StringComparer.Ordinal);
			shapes.TryAdd(owner.Name, type with { Reference = owner.Arguments.Count == 0 ? owner : owner with { Arguments = [Element] }, Nullable = false });
			return new IrType(Kind.Object, Reference: owner, Nullable: type.Nullable);
		}

		public override Expr Rewrite(TupleNew node)
		{
			var type = Rewrite(node.Type);
			var elements = node.Type with { Elements = [.. node.Type.Elements!.Select(Rewrite)] };
			return new New(type.Reference!, Signature(Declared(elements)), [.. node.Elements.Select(Expression)], type);
		}

		/// <summary>An intrinsic that makes tuples, as GetAt of an OrderedDictionary does, makes objects of the class.</summary>
		public override Expr Rewrite(Intrinsic node) => ((Intrinsic)base.Rewrite(node)) with { Type = Rewrite(node.Type) };

		public override Expr Rewrite(TupleItem node)
		{
			var tuple = Expression(node.Tuple);
			return new FieldRef(tuple, tuple.Type.Reference!, Item(node.Index), Rewrite(node.Type));
		}
	}
}
