using System.Globalization;
using InauguralSwim.Annotations;

namespace InauguralSwim.Tests.Samples;

/// <summary>
/// A double as text with a fixed number of decimals, as .NET's F format writes it. The formatting of numbers is not in
/// the subset, so the type is native: each target takes it from its folder under tests/InauguralSwim.Tests/Native, where
/// it is written by hand with the language's own formatting.
/// </summary>
[Native]
internal sealed class FixedText
{
	private readonly string _format;

	public FixedText(int digits)
	{
		Digits = digits;
		_format = "F" + digits.ToString(CultureInfo.InvariantCulture);
	}

	public int Digits { get; }

	public string Format(double value) => value.ToString(_format, CultureInfo.InvariantCulture);
}
