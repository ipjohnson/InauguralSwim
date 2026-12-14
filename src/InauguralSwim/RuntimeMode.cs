namespace InauguralSwim;

/// <summary>The values of a target's option <c>runtime</c> in swim.json, and the rule of the warnings of the runtime.</summary>
internal static class RuntimeMode
{
	/// <summary>The target writes the features its units use in the runtime's folder of its output. The default.</summary>
	public const string Vendored = "vendored";

	/// <summary>The target's files import the features from the runtime package that its manifest depends on.</summary>
	public const string Published = "published";

	/// <summary>The rule of a warning of a public member whose signature names a type of the runtime.</summary>
	public const string Rule = "runtime";
}
