using DoubleMatrixFeature = InauguralSwim.Features.DoubleMatrix;
using IntMatrixFeature = InauguralSwim.Features.IntMatrix;

namespace InauguralSwim.Tests;

/// <summary>Holds the features int_matrix and double_matrix to int[,] and double[,].</summary>
public sealed partial class CSharpFeatureTests
{
	/// <summary>
	/// The features int_matrix and double_matrix give what int[,] and double[,] give for each pair of lengths: Length,
	/// Rank, GetLength, and each element written and read at indexes in and around each dimension, and throw where the
	/// arrays throw.
	/// </summary>
	[VerifyTest]
	public void TheFeaturesOfMatricesGiveWhatArraysOfTwoDimensionsGive()
	{
		var differ = new List<string>();
		foreach (var (rows, columns) in new[] { (0, 0), (0, 3), (2, 0), (2, 3), (3, 1), (-1, 2), (2, -1) })
		{
			var label = $"[{rows}, {columns}]";
			CompareOutcome(differ, label, () => Filled(new int[rows, columns]), () => Filled(new IntMatrixFeature(rows, columns)));
			CompareOutcome(differ, label + " of double", () => Filled(new double[rows, columns]), () => Filled(new DoubleMatrixFeature(rows, columns)));
		}

		differ.Should().BeEmpty(string.Join('\n', differ.Take(20)));
	}

	private static string Filled(int[,] matrix)
	{
		var text = new List<string> { $"{matrix.Length} {matrix.Rank} {matrix.GetLength(0)} {matrix.GetLength(1)} {MatrixOutcome(() => matrix.GetLength(2))}" };
		for (var row = -1; row <= matrix.GetLength(0); row++)
		{
			for (var column = -1; column <= matrix.GetLength(1); column++)
			{
				var (at, by) = (row, column);
				text.Add(MatrixOutcome(() => matrix[at, by] = at * 10 + by));
				text.Add(MatrixOutcome(() => matrix[at, by]));
			}
		}

		return string.Join(' ', text);
	}

	private static string Filled(IntMatrixFeature matrix)
	{
		var text = new List<string> { $"{matrix.Length} {matrix.Rank} {matrix.GetLength(0)} {matrix.GetLength(1)} {MatrixOutcome(() => matrix.GetLength(2))}" };
		for (var row = -1; row <= matrix.GetLength(0); row++)
		{
			for (var column = -1; column <= matrix.GetLength(1); column++)
			{
				var (at, by) = (row, column);
				text.Add(MatrixOutcome(() => matrix[at, by] = at * 10 + by));
				text.Add(MatrixOutcome(() => matrix[at, by]));
			}
		}

		return string.Join(' ', text);
	}

	private static string Filled(double[,] matrix)
	{
		var text = new List<string> { $"{matrix.Length} {matrix.Rank} {matrix.GetLength(0)} {matrix.GetLength(1)} {MatrixOutcome(() => matrix.GetLength(2))}" };
		for (var row = -1; row <= matrix.GetLength(0); row++)
		{
			for (var column = -1; column <= matrix.GetLength(1); column++)
			{
				var (at, by) = (row, column);
				text.Add(MatrixOutcome(() => matrix[at, by] = at + by / 4.0));
				text.Add(MatrixOutcome(() => matrix[at, by]));
			}
		}

		return string.Join(' ', text);
	}

	private static string Filled(DoubleMatrixFeature matrix)
	{
		var text = new List<string> { $"{matrix.Length} {matrix.Rank} {matrix.GetLength(0)} {matrix.GetLength(1)} {MatrixOutcome(() => matrix.GetLength(2))}" };
		for (var row = -1; row <= matrix.GetLength(0); row++)
		{
			for (var column = -1; column <= matrix.GetLength(1); column++)
			{
				var (at, by) = (row, column);
				text.Add(MatrixOutcome(() => matrix[at, by] = at + by / 4.0));
				text.Add(MatrixOutcome(() => matrix[at, by]));
			}
		}

		return string.Join(' ', text);
	}

	private static void CompareOutcome(List<string> differ, string call, Func<string> expected, Func<string> actual)
	{
		var (want, got) = (MatrixOutcome(expected), MatrixOutcome(actual));
		if (want != got)
			differ.Add($"{call}: the feature gives {got}, and .NET gives {want}.");
	}

	/// <summary>The value of a call, or the name of the exception it throws.</summary>
	private static string MatrixOutcome<T>(Func<T> call)
	{
		try
		{
			return string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0}", call());
		}
		catch (Exception exception) when (exception is IndexOutOfRangeException or OverflowException)
		{
			return exception.GetType().Name;
		}
	}
}
