namespace InauguralSwim.Features;

/// <summary>
/// The checks of <c>CopyTo</c> of a dictionary's <c>Keys</c> or <c>Values</c>, which the transpiler writes before the loop
/// that copies them, so the array is not written when .NET would throw.
/// </summary>
internal static class DictionaryCopyTo
{
	/// <summary>
	/// Throws <c>ArgumentOutOfRangeException</c> for an index outside an array of <paramref name="length"/>, and
	/// <c>ArgumentException</c> when the array from the index has no room for <paramref name="count"/> elements, as .NET does.
	/// </summary>
	public static void Check(int length, int index, int count)
	{
		if (index < 0 || index > length)
			throw new ArgumentOutOfRangeException(nameof(index));
		if (length - index < count)
			throw new ArgumentException("The array from the index has no room for every element of the collection.");
	}
}
