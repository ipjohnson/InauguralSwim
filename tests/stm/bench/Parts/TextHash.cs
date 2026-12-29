namespace SplashTheMusical.Bench;

/// <summary>The hash of a part's numbers, over the digits JavaScript writes, so two targets agree only on equal doubles.</summary>
internal static class TextHash
{
	public static int Add(int hash, double value)
	{
		foreach (var c in JsNumber.ToString(value))
		{
			hash = unchecked((hash * 31) + c);
		}

		return unchecked((hash * 31) + ' ');
	}
}
