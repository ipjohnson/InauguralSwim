using System.Globalization;

namespace InauguralSwim.Features;

/// <summary>
/// <c>System.Text.Encodings.Web.JavaScriptEncoder</c> as the JSON writer of the feature utf8_json_writer uses it: which
/// chars of a string the writer escapes. <c>Default</c> keeps the printable ASCII chars but <c>"&amp;'+&lt;&gt;\`</c>.
/// <c>UnsafeRelaxedJsonEscaping</c> keeps every char but <c>"</c>, <c>\</c>, U+FEFF, the spaces but U+0020, and the
/// controls, unassigned chars, private use chars and line and paragraph separators of .NET's char categories. Each
/// escapes both halves of a surrogate pair.
/// </summary>
internal sealed class JavaScriptEncoder
{
	/// <summary>Whether the encoder is <c>UnsafeRelaxedJsonEscaping</c>, which the writer reads, so its name has no underscore.</summary>
	internal readonly bool Relaxed;

	private JavaScriptEncoder(bool relaxed)
	{
		Relaxed = relaxed;
	}

	public static JavaScriptEncoder Default => new(false);

	public static JavaScriptEncoder UnsafeRelaxedJsonEscaping => new(true);

	/// <summary>Whether the writer escapes a char that is not a surrogate.</summary>
	internal bool Escapes(char c)
	{
		if (c == '"' || c == '\\')
			return true;
		if (!Relaxed)
			return c < ' ' || c > '~' || c == '&' || c == '\'' || c == '+' || c == '<' || c == '>' || c == '`';
		if (c == ' ')
			return false;
		if (c == (char)0xFEFF)
			return true;
		var category = char.GetUnicodeCategory(c);
		return category == UnicodeCategory.Control || category == UnicodeCategory.OtherNotAssigned || category == UnicodeCategory.PrivateUse
			|| category == UnicodeCategory.LineSeparator || category == UnicodeCategory.ParagraphSeparator || category == UnicodeCategory.SpaceSeparator;
	}
}
