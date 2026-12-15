using System.Text;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Members and a type of .NET that bindings bind. The built-in binding file binds Math.Clamp, which TypeScript and Java
/// write with the feature math_clamp of C#, and Dart with its own clamp of int and the feature of double, and
/// StringBuilder, which each target writes as a type of its own. The tests' bindings.json binds Math.Round to a number of
/// digits, which each target writes with the feature round_digits of the binding file's feature folder.
/// </summary>
internal static class Framework
{
	public static int Clamped(int value) => Math.Clamp(value, -3, 7);

	public static int ClampedBetween(int value, int min, int max) => Math.Clamp(value, min, max);

	public static double ClampedBetween(double value, double min, double max) => Math.Clamp(value, min, max);

	public static double Rounded(double value, int digits) => Math.Round(value, digits);

	public static string Joined(int[] values)
	{
		var text = new StringBuilder();
		for (var i = 0; i < values.Length; i++)
		{
			if (i > 0)
				text.Append(", ");
			text.Append(values[i]);
		}

		return text.ToString();
	}
}
