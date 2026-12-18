namespace InauguralSwim.Features;

/// <summary><c>BitOperations.PopCount</c> of a <c>uint</c>: the count of its bits that are set.</summary>
internal static class BitCount
{
	public static int PopCount(uint value)
	{
		var count = 0;
		var rest = value;
		while (rest != 0u)
		{
			rest &= rest - 1u;
			count++;
		}

		return count;
	}
}
