namespace InauguralSwim.Annotations;

/// <summary>
/// A class that each target takes from a file written by hand in its native folder of swim.json. The class runs on .NET
/// as it is, and the transpiler does not lower its body. The members other types call take and give types of the subset.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class NativeAttribute : Attribute
{
}
