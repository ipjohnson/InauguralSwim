// The attributes of InauguralSwim's escape hatches, which the package InauguralSwim.Annotations adds to the project that
// references it. They are internal, and the compiler writes no use of them unless INAUGURALSWIM_ANNOTATIONS is defined,
// so the library's assembly carries none. The transpiler compiles this file with the sources it reads.
// The file compiles in C# 7.3 and in any nullable context.

namespace InauguralSwim
{
	/// <summary>
	/// Binds a method or a getter to a target's own library. The C# body runs on .NET and the transpiler does not lower it.
	/// In the target, a call of the member is written as <see cref="Template"/>, where <c>{this}</c> is the receiver and
	/// <c>{0}</c>, <c>{1}</c> are the arguments. A member with a binding has one for each target swim.json lists.
	/// </summary>
	[global::System.Diagnostics.Conditional("INAUGURALSWIM_ANNOTATIONS")]
	[global::System.AttributeUsage(global::System.AttributeTargets.Method | global::System.AttributeTargets.Property, AllowMultiple = true, Inherited = false)]
	internal sealed class BindAttribute : global::System.Attribute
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
		/// Dart, and the class <c>java.util.Locale</c> in Java. Nothing when it is not given.
		/// </summary>
		public string Import { get; set; } = "";
	}

	/// <summary>
	/// A type or a member that is left out of every target. The transpiler does not lower it, and refuses transpiled code
	/// that uses it.
	/// </summary>
	[global::System.Diagnostics.Conditional("INAUGURALSWIM_ANNOTATIONS")]
	[global::System.AttributeUsage(
		global::System.AttributeTargets.Class | global::System.AttributeTargets.Struct | global::System.AttributeTargets.Enum
		| global::System.AttributeTargets.Delegate | global::System.AttributeTargets.Constructor | global::System.AttributeTargets.Method
		| global::System.AttributeTargets.Property | global::System.AttributeTargets.Field,
		Inherited = false)]
	internal sealed class DotNetOnlyAttribute : global::System.Attribute
	{
	}

	/// <summary>
	/// A class that each target takes from a file written by hand in its native folder of swim.json. The class runs on .NET
	/// as it is, and the transpiler does not lower its body. The members other types call take and give types of the subset.
	/// </summary>
	[global::System.Diagnostics.Conditional("INAUGURALSWIM_ANNOTATIONS")]
	[global::System.AttributeUsage(global::System.AttributeTargets.Class, Inherited = false)]
	internal sealed class NativeAttribute : global::System.Attribute
	{
	}

	/// <summary>
	/// The name a type or a member has in the output, in every target or in the one <see cref="Target"/> names. A name for
	/// one target is taken over a name for every target.
	/// </summary>
	[global::System.Diagnostics.Conditional("INAUGURALSWIM_ANNOTATIONS")]
	[global::System.AttributeUsage(
		global::System.AttributeTargets.Class | global::System.AttributeTargets.Struct | global::System.AttributeTargets.Enum
		| global::System.AttributeTargets.Delegate | global::System.AttributeTargets.Method | global::System.AttributeTargets.Property
		| global::System.AttributeTargets.Field,
		AllowMultiple = true, Inherited = false)]
	internal sealed class TargetNameAttribute : global::System.Attribute
	{
		public TargetNameAttribute(string name)
		{
			Name = name;
		}

		/// <summary>The name in the output: letters, digits and _, not starting with a digit.</summary>
		public string Name { get; }

		/// <summary>The target the name is for, as swim.json names it, such as <c>ts</c>. Every target when it is not given.</summary>
		public string Target { get; set; } = "";
	}
}
