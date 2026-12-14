using System.Globalization;
using InauguralSwim;

namespace Quickstart;

/// <summary>The members of <see cref="RunningStats"/> that only .NET callers have.</summary>
public sealed partial class RunningStats
{
	/// <summary>Adds each value in order.</summary>
	[DotNetOnly]
	public void AddRange(IEnumerable<double> values)
	{
		foreach (var value in values)
			Add(value);
	}

	[DotNetOnly]
	public override string ToString() =>
		string.Create(CultureInfo.InvariantCulture, $"{Count} values, mean {Mean}, standard deviation {StandardDeviation}");
}
