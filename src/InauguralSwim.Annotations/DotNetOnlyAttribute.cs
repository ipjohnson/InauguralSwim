namespace InauguralSwim.Annotations;

/// <summary>
/// A type or a member that is left out of every target. The transpiler does not lower it, and refuses transpiled code
/// that uses it.
/// </summary>
[AttributeUsage(
	AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Enum | AttributeTargets.Delegate | AttributeTargets.Constructor
	| AttributeTargets.Method | AttributeTargets.Property | AttributeTargets.Field,
	Inherited = false)]
public sealed class DotNetOnlyAttribute : Attribute
{
}
