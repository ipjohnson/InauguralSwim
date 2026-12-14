namespace Quickstart;

/// <summary>The count, mean, variance and range of a run of numbers, kept in one pass with Welford's method.</summary>
public sealed partial class RunningStats
{
	private int _count;
	private double _mean;
	private double _squares;
	private double _min = double.PositiveInfinity;
	private double _max = double.NegativeInfinity;

	public int Count => _count;

	public double Mean => _mean;

	public double Min => _min;

	public double Max => _max;

	/// <summary>The sample variance, which is 0 below two values.</summary>
	public double Variance => _count < 2 ? 0.0 : _squares / (_count - 1);

	public double StandardDeviation => Math.Sqrt(Variance);

	public void Add(double value)
	{
		_count++;
		var delta = value - _mean;
		_mean += delta / _count;
		_squares += delta * (value - _mean);
		_min = Math.Min(_min, value);
		_max = Math.Max(_max, value);
	}
}
