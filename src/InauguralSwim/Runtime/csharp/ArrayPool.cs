namespace InauguralSwim.Features;

/// <summary>
/// The length of the array that <c>ArrayPool&lt;T&gt;.Shared.Rent</c> gives in .NET, which the transpiler makes a new
/// array of: none for 0, the least power of two from 16 to 2^30 that holds the length asked, and the length asked past
/// 2^30. The output keeps no pool, so a rented array is a new one, whose elements are zero where .NET's may hold what an
/// earlier renter wrote.
/// </summary>
internal static class ArrayPool
{
	private const int LargestBucket = 1 << 30;

	public static int RentLength(int minimumLength)
	{
		if (minimumLength < 0)
			throw new ArgumentOutOfRangeException(nameof(minimumLength), "The length is negative.");
		if (minimumLength == 0)
			return 0;
		var size = 16;
		while (size < minimumLength && size < LargestBucket)
			size *= 2;
		return size >= minimumLength ? size : minimumLength;
	}
}
