namespace InauguralSwim;

/// <summary>
/// What a target's language has. Each capability selects the passes of <see cref="Pass.All"/> that rewrite the tree of
/// Ir.cs for the target before its emitter prints it. A capability is here only when a pass reads it.
/// </summary>
internal sealed record Profile
{
	/// <summary>
	/// A class has several constructors and several methods of one name that differ by the types of their parameters, as
	/// Java's do. Without them each of a type's several constructors is named, and so is each overload of a method, and
	/// two that take the same types in the output are allowed.
	/// </summary>
	public required bool Overloads { get; init; }

	/// <summary>
	/// A property with a setter is assigned as a field is, <c>x.value = 1</c>, as in TypeScript and Dart. Without it the
	/// setter is a method, <c>x.setValue(1)</c>, and an assignment to it is a statement of its own.
	/// </summary>
	public required bool Properties { get; init; }

	/// <summary>
	/// A constructor's body may call another constructor of its type, as Java's <c>this(...)</c> and TypeScript's named
	/// constructors may. Without it the body of a constructor that another calls is a method that both call.
	/// </summary>
	public required bool ConstructorCalls { get; init; }

	/// <summary>
	/// The language has a tuple type and its literal, as TypeScript's <c>[number, string]</c> and Dart's records are.
	/// Without it each shape of tuple that a method returns is a class of its unit.
	/// </summary>
	public required bool Tuples { get; init; }

	/// <summary>
	/// The language has <c>??</c>, which reads its left once. Without it <c>a ?? b</c> is a conditional that reads its
	/// left twice.
	/// </summary>
	public required bool Coalesce { get; init; }
}
