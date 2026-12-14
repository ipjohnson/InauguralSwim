using System.Text;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Members and a type of .NET that the tests' bindings.json binds: Math.Clamp, which is outside the functions of Math
/// the built-in binding file binds, StringBuilder, which each target writes as a type of its own, and Math.Round to a
/// number of digits, which each target writes with the feature math_round of the binding file's feature folder.
/// </summary>
internal static class Framework
{
	public static int Clamped(int value) => Math.Clamp(value, -3, 7);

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
