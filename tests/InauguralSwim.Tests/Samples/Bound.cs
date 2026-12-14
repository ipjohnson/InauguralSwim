using System.Numerics;
using InauguralSwim.Annotations;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Members bound to each target's own library: static methods, a static getter with an import in Dart, and a template
/// that writes its argument twice. The C# bodies run on .NET only.
/// </summary>
internal static class Bits
{
	[Bind("ts", "Math.clz32({0})")]
	[Bind("dart", "32 - ({0} & 0xFFFFFFFF).bitLength")]
	[Bind("java", "Integer.numberOfLeadingZeros({0})")]
	public static int LeadingZeros(int value) => BitOperations.LeadingZeroCount(unchecked((uint)value));

	[Bind("ts", "{0} * {0}")]
	[Bind("dart", "{0} * {0}")]
	[Bind("java", "{0} * {0}")]
	public static int Square(int value) => value * value;

	[Bind("ts", "Math.PI")]
	[Bind("dart", "math.pi", Import = "dart:math as math")]
	[Bind("java", "Math.PI")]
	public static double Pi => Math.PI;
}

/// <summary>A bound instance method, whose template writes its receiver as {this} and imports a class in Java.</summary>
internal sealed class Label
{
	private int _reads;

	public Label(string text)
	{
		Text = text;
	}

	public string Text { get; }

	public int Reads => _reads;

	[Bind("ts", "{this}.text.toUpperCase()")]
	[Bind("dart", "{this}.text.toUpperCase()")]
	[Bind("java", "{this}.text.toUpperCase(Locale.ROOT)", Import = "java.util.Locale")]
	public string Upper() => Text.ToUpperInvariant();

	public int Next() => ++_reads;
}
