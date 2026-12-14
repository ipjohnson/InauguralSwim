namespace InauguralSwim.Annotations;

/// <summary>
/// The name a type or a member has in the output, in every target or in the one <see cref="Target"/> names. A name for one
/// target is taken over a name for every target.
/// </summary>
[AttributeUsage(
	AttributeTargets.Class | AttributeTargets.Struct | AttributeTargets.Enum | AttributeTargets.Delegate | AttributeTargets.Method | AttributeTargets.Property
	| AttributeTargets.Field,
	AllowMultiple = true, Inherited = false)]
public sealed class TargetNameAttribute : Attribute
{
	public TargetNameAttribute(string name)
	{
		Name = name;
	}

	/// <summary>The name in the output: letters, digits and _, not starting with a digit.</summary>
	public string Name { get; }

	/// <summary>The target the name is for, as swim.json names it, such as <c>ts</c>. Every target when it is null.</summary>
	public string? Target { get; set; }
}
