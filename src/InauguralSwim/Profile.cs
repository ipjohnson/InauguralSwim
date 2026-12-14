namespace InauguralSwim;

/// <summary>
/// What a target's language has. Each capability selects the passes of <see cref="Pass.All"/> that rewrite the tree of
/// Ir.cs for the target before its emitter prints it. A capability is here only when a pass reads it.
/// </summary>
internal sealed record Profile
{
	/// <summary>
	/// A class has several constructors that differ by the types of their parameters, as Java's do. Without them each of
	/// a type's several constructors is named, and two constructors that take the same types in the output are allowed.
	/// </summary>
	public required bool ConstructorOverloads { get; init; }
}
