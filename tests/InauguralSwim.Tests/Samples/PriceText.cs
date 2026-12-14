using InauguralSwim.Annotations;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Prices in cents as text, which the targets transpile over the native <see cref="FixedText"/>. One member has another
/// name in Dart, and one is for .NET only.
/// </summary>
internal static class PriceText
{
	/// <summary>The price in units with two decimals. Dart refuses a static member named as an instance member of Object, as toString is.</summary>
	[TargetName("textOf", Target = "dart")]
	public static string ToString(int cents) => new FixedText(2).Format(cents / 100.0);

	/// <summary>The price as a log line, with string interpolation, which the subset refuses.</summary>
	[DotNetOnly]
	public static string LogLine(int cents) => $"{cents} cents are {ToString(cents)}";
}
