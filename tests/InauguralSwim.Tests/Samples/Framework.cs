using System.Text;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Members and a type of .NET that the tests' bindings.json binds: Math.Clamp, which is outside the functions of Math
/// the built-in binding file binds, and StringBuilder, which each target writes as a type of its own.
/// </summary>
internal static class Framework
{
	public static int Clamped(int value) => Math.Clamp(value, -3, 7);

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
