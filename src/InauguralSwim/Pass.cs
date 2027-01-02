namespace InauguralSwim;

/// <summary>
/// One rewrite of the tree of Ir.cs for the targets whose <see cref="Profile"/> selects it. A pass has one job. It runs
/// after <see cref="Lowerer"/> and before the target's emitter, and may refuse what its targets cannot write.
/// </summary>
internal abstract class Pass
{
	/// <summary>Every pass, in the order a target takes the units through those its profile selects.</summary>
	public static IReadOnlyList<Pass> All { get; } =
	[
		new SpanBodies(), new SetsAsSearchValues(), new PrefixesInPlace(), new TextBodies(), new BytesAsInts(), new AtomicsAsPlain(), new NameLocals(shadowing: true), new NameLocals(shadowing: false), new HoldCapturedLocals(), new LocalFunctionsAsMethods(), new TuplesAsClasses(), new CoalesceAsConditional(), new BoolOperatorsAsLogical(), new NameConstructors(), new NameMethods(), new MarkConstructors(), new NameErasedMethods(), new NameSetters(), new ListElementsAsCalls(), new ValueKeysAsFeature(), new GenericArraysAsFeature(), new ReadsAsLocals(),
		new SplitConstructorCalls(), new StaticFieldsAsGetters(), new SlicesAsReads(), new OutsAsCells(), new InterfaceTestsAsMarks(), new DerivedInBaseFiles(), new StaticMethodsAsFunctions(), new TablesAsMethods(), new BytesAsSigned(),
	];

	/// <summary>What the pass does, in a word or two, such as <c>name-constructors</c>.</summary>
	public abstract string Name { get; }

	/// <summary>Whether a target with the profile takes the pass.</summary>
	public abstract bool Selects(Profile profile);

	/// <summary>
	/// The features of C# that the pass may call in the units and that they do not call before it, which a run lowers with
	/// those the units use.
	/// </summary>
	public virtual IEnumerable<string> Features(IReadOnlyList<LoweredUnit> units) => [];

	/// <summary>
	/// Rewrites every unit of a run. A pass sees all the units, because a type of one is made in another. A construct the
	/// pass refuses is added to <paramref name="problems"/>.
	/// </summary>
	public abstract IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems);

	private protected static Problem Refuse(Place place, string rule, string text) => new(place.File, place.Line, rule, text);
}
