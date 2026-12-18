using System.Text;

namespace InauguralSwim.Features;

/// <summary>
/// <c>string.Join</c> of an array or a list as .NET has it: a separator or an element that is null is empty. TypeScript's
/// join writes a separator that is null as <c>null</c>, and Dart's and Java's write an element that is null so.
/// </summary>
internal static class StringJoin
{
	public static string Join(string? separator, string?[] value)
	{
		var text = new StringBuilder();
		for (var i = 0; i < value.Length; i++)
		{
			if (i > 0)
				text.Append(separator);
			text.Append(value[i]);
		}

		return text.ToString();
	}

	public static string Join(char separator, string?[] value)
	{
		var text = new StringBuilder();
		for (var i = 0; i < value.Length; i++)
		{
			if (i > 0)
				text.Append(separator);
			text.Append(value[i]);
		}

		return text.ToString();
	}

	public static string Join(string? separator, IEnumerable<string?> values)
	{
		var text = new StringBuilder();
		var first = true;
		foreach (var value in values)
		{
			if (!first)
				text.Append(separator);
			text.Append(value);
			first = false;
		}

		return text.ToString();
	}

	public static string Join(char separator, IEnumerable<string?> values)
	{
		var text = new StringBuilder();
		var first = true;
		foreach (var value in values)
		{
			if (!first)
				text.Append(separator);
			text.Append(value);
			first = false;
		}

		return text.ToString();
	}

	/// <summary><c>string.Join</c> of a list of builders, whose text is each one's, and a builder that is null is empty.</summary>
	public static string JoinBuilders(char separator, IEnumerable<StringBuilder?> values)
	{
		var text = new StringBuilder();
		var first = true;
		foreach (var value in values)
		{
			if (!first)
				text.Append(separator);
			text.Append(value);
			first = false;
		}

		return text.ToString();
	}
}
