namespace InauguralSwim.Annotations;

/// <summary>
/// Binds a method or a getter to a target's own library. The C# body runs on .NET and the transpiler does not lower it.
/// In the target, a call of the member is written as <see cref="Template"/>, where <c>{this}</c> is the receiver and
/// <c>{0}</c>, <c>{1}</c> are the arguments. A member with a binding has one for each target swim.json lists.
/// </summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Property, AllowMultiple = true, Inherited = false)]
public sealed class BindAttribute : Attribute
{
	public BindAttribute(string target, string template)
	{
		Target = target;
		Template = template;
	}

	/// <summary>The target, as swim.json names it, such as <c>ts</c>.</summary>
	public string Target { get; }

	/// <summary>The target's expression for a call. <c>{{</c> and <c>}}</c> write a brace.</summary>
	public string Template { get; }

	/// <summary>
	/// What a file that calls the member imports: <c>{ sin } from 'mathjs'</c> in TypeScript, <c>dart:math as math</c> in
	/// Dart, and the class <c>java.util.Locale</c> in Java. Nothing when it is null.
	/// </summary>
	public string? Import { get; set; }
}
