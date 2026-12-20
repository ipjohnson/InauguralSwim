namespace InauguralSwim.Features;

/// <summary>
/// <c>ToString()</c> of an enum as .NET writes it, from the values of its names in the order of the values as unsigned
/// numbers and the name of each. A value without a name is its digits. A value of an enum with <c>[Flags]</c> that no
/// name has is the names whose bits it holds, from the largest value down, each of whose bits are not yet taken,
/// written from the smallest with ", " between them, or its digits when bits are left. 0 is the name of 0 or "0".
/// </summary>
internal static class EnumText
{
	public static string Name(int value, int[] values, string[] names)
	{
		for (var i = 0; i < values.Length; i++)
		{
			if (values[i] == value)
				return names[i];
		}

		return NumberFormat.ToDecimal(value, 0);
	}

	public static string Flags(int value, int[] values, string[] names)
	{
		if (value == 0)
			return values.Length > 0 && values[0] == 0 ? names[0] : "0";
		var index = values.Length - 1;
		while (index >= 0 && unchecked((uint)values[index]) > unchecked((uint)value))
			index--;
		if (index >= 0 && values[index] == value)
			return names[index];
		var rest = value;
		var text = "";
		for (; index >= 0; index--)
		{
			var current = values[index];
			if (index == 0 && current == 0)
				break;
			if ((rest & current) == current)
			{
				rest &= ~current;
				text = text.Length == 0 ? names[index] : names[index] + ", " + text;
				if (rest == 0)
					break;
			}
		}

		return rest == 0 ? text : NumberFormat.ToDecimal(value, 0);
	}
}
