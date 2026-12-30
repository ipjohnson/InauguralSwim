namespace InauguralSwim;

/// <summary>
/// Drops the bodies of the features of C# that take a span of chars as a string and that no call of the target reaches, as
/// <see cref="Lowerer.PruneTextBodies"/> gives. A run of features alone writes the published runtime, whose bodies another
/// run calls, so it drops only the private ones. It runs after the passes that change which bodies are called.
/// </summary>
internal sealed class TextBodies : Pass
{
	public override string Name => "text-bodies";

	public override bool Selects(Profile profile) => true;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems) =>
		Lowerer.PruneTextBodies(units, keepPublic: units.All(unit => unit.IsFeature));
}
