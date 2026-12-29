namespace SplashTheMusical.Bench;

/// <summary>
/// JsNumber.Format over 50,000 doubles: of each four, a whole number, one of two decimals, one of three decimals below 0
/// and one of all its digits. The last takes FormatShortest.
/// </summary>
internal sealed class JsNumberPart : BenchPart
{
	private const int Count = 50000;

	private readonly double[] _values = Values();

	public override string Name => "JsNumber.Format";

	public override int Run()
	{
		Span<char> text = stackalloc char[JsNumber.MaxLength];
		var length = 0;
		foreach (var value in _values)
		{
			length += JsNumber.Format(value, text);
		}

		return length;
	}

	public override int Hash()
	{
		var hash = 17;
		foreach (var value in _values)
		{
			hash = TextHash.Add(hash, value);
		}

		return hash;
	}

	private static double[] Values()
	{
		var random = new BenchRandom(88172645);
		var values = new double[Count];
		for (var i = 0; i < Count; i++)
		{
			values[i] = (i % 4) switch
			{
				0 => random.Next(5000),
				1 => random.Next(200000) / 100.0,
				2 => -random.Next(2000000) / 1000.0,
				_ => random.NextUInt() / 4294967296.0 * 1000,
			};
		}

		return values;
	}
}
