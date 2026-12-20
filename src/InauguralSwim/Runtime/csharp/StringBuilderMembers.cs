using System.Text;

namespace InauguralSwim.Features;

/// <summary>
/// The members of <c>StringBuilder</c> that no target's builder has, as .NET has them: <c>Append</c> of a run of a
/// string, <c>AppendJoin</c> of a list of strings, <c>ToString</c> of a run, <c>Insert</c> of a char or a string,
/// <c>Remove</c> of a run and <c>Replace</c> of a string or a char, and the set of <c>Length</c>, which cuts the text or
/// pads it with '\0'. An index or a count out of the text throws <c>ArgumentException</c>, of which .NET's
/// <c>ArgumentOutOfRangeException</c> and <c>ArgumentNullException</c> are kinds. Each appends, removes or replaces in the
/// builder and gives it.
/// </summary>
internal static class StringBuilderMembers
{
	public static StringBuilder Append(StringBuilder builder, string? value, int startIndex, int count)
	{
		if (startIndex < 0 || count < 0)
			throw new ArgumentException("Index was out of range.");
		if (value == null)
		{
			if (startIndex == 0 && count == 0)
				return builder;
			throw new ArgumentException("Value cannot be null.");
		}

		if (count == 0)
			return builder;
		if (startIndex > value.Length - count)
			throw new ArgumentException("Index and count must refer to a location within the string.");
		return builder.Append(value.Substring(startIndex, count));
	}

	public static StringBuilder AppendJoin(StringBuilder builder, char separator, IEnumerable<string?> values)
	{
		var first = true;
		foreach (var value in values)
		{
			if (!first)
				builder.Append(separator);
			builder.Append(value);
			first = false;
		}

		return builder;
	}

	public static StringBuilder AppendJoin(StringBuilder builder, string? separator, IEnumerable<string?> values)
	{
		var first = true;
		foreach (var value in values)
		{
			if (!first)
				builder.Append(separator);
			builder.Append(value);
			first = false;
		}

		return builder;
	}

	/// <summary><c>ToString(startIndex, length)</c>, a run of the builder's text.</summary>
	public static string Substring(StringBuilder builder, int startIndex, int length)
	{
		if (startIndex < 0 || length < 0 || startIndex > builder.Length - length)
			throw new ArgumentException("Index and length must refer to a location within the string.");
		return builder.ToString().Substring(startIndex, length);
	}

	public static StringBuilder Insert(StringBuilder builder, int index, char value) => Insert(builder, index, value.ToString());

	/// <summary><c>Insert</c> of a string, which inserts nothing for null or an empty string.</summary>
	public static StringBuilder Insert(StringBuilder builder, int index, string? value)
	{
		if (index < 0 || index > builder.Length)
			throw new ArgumentException("Index was out of range. Must be non-negative and less than or equal to the size of the collection.");
		if (value == null || value.Length == 0)
			return builder;
		var text = builder.ToString();
		builder.Clear();
		return builder.Append(text.Substring(0, index)).Append(value).Append(text.Substring(index));
	}

	public static StringBuilder Remove(StringBuilder builder, int startIndex, int length)
	{
		if (startIndex < 0 || length < 0 || length > builder.Length - startIndex)
			throw new ArgumentException("Index and length must refer to a location within the string.");
		if (length == 0)
			return builder;
		var text = builder.ToString();
		builder.Clear();
		return builder.Append(text.Substring(0, startIndex)).Append(text.Substring(startIndex + length));
	}

	/// <summary>The set of <c>Length</c>, which gives the length the builder has after it.</summary>
	public static int SetLength(StringBuilder builder, int value)
	{
		if (value < 0)
			throw new ArgumentException("Length cannot be less than zero.");
		var length = builder.Length;
		if (value < length)
			Remove(builder, value, length - value);
		for (var i = length; i < value; i++)
			builder.Append('\0');
		return value;
	}

	public static StringBuilder Replace(StringBuilder builder, string oldValue, string? newValue)
	{
		if (oldValue.Length == 0)
			throw new ArgumentException("The value cannot be an empty string.");
		var text = builder.ToString();
		var at = text.IndexOf(oldValue, StringComparison.Ordinal);
		if (at < 0)
			return builder;
		builder.Clear();
		var start = 0;
		while (at >= 0)
		{
			builder.Append(text.Substring(start, at - start));
			builder.Append(newValue);
			start = at + oldValue.Length;
			at = text.IndexOf(oldValue, start, StringComparison.Ordinal);
		}

		return builder.Append(text.Substring(start));
	}

	public static StringBuilder Replace(StringBuilder builder, char oldChar, char newChar)
	{
		var text = builder.ToString();
		if (text.IndexOf(oldChar) < 0)
			return builder;
		var chars = new char[text.Length];
		for (var i = 0; i < text.Length; i++)
		{
			var c = text[i];
			chars[i] = c == oldChar ? newChar : c;
		}

		builder.Clear();
		return builder.Append(new string(chars));
	}
}
