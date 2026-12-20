namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Arrays of two dimensions, int[,] and double[,], as STM's layouts use them: made with two lengths, filled, read and
/// written by row and column, stepped and added to in place, read by a local function, passed to a method, measured
/// with Length, Rank and GetLength, and an index outside a dimension, which throws.
/// </summary>
internal static class Grids
{
	public static int Probe()
	{
		var sum = Counts();
		sum = Mix(sum, Widths());
		sum = Mix(sum, Bounds());
		return sum;
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	/// <summary>An int[,] of the crossings of each pair, which a local function reads.</summary>
	private static int Counts()
	{
		const int n = 4;
		var pairs = new int[n, n];
		var total = 0;
		for (var i = 0; i < n; i++)
		{
			for (var j = i + 1; j < n; j++)
			{
				pairs[i, j] = (i + 1) * (j + 2) % 5;
				total += pairs[i, j];
			}
		}

		pairs[0, 0]++;
		pairs[1, 1] += 7;
		pairs[2, 3] -= 1;
		int Row(int row)
		{
			var count = 0;
			for (var column = 0; column < pairs.GetLength(1); column++)
				count = Mix(count, pairs[row, column]);
			return count;
		}

		var sum = total;
		for (var row = 0; row < pairs.GetLength(0); row++)
			sum = Mix(sum, Row(row));
		sum = Mix(sum, pairs.Length);
		sum = Mix(sum, pairs.Rank);
		var empty = new int[0, 3];
		sum = Mix(sum, empty.Length);
		return Mix(sum, empty.GetLength(1));
	}

	/// <summary>The widest of each pair, as ZenUML's layout keeps it.</summary>
	private static double[] Widest(double[,] matrix, int n)
	{
		var widest = new double[n];
		for (var i = 0; i < n; i++)
		{
			for (var j = 0; j < n; j++)
			{
				if (matrix[i, j] > widest[j])
					widest[j] = matrix[i, j];
			}
		}

		return widest;
	}

	/// <summary>A double[,] filled with Math.Max, and passed to a method that reads it.</summary>
	private static int Widths()
	{
		var n = 3;
		var matrix = new double[n, n];
		matrix[0, 1] = 1.5;
		matrix[1, 2] = 2.25;
		matrix[0, 1] = Math.Max(0.75, matrix[0, 1]);
		matrix[2, 0] = Math.Max(4.5, matrix[2, 0]);
		matrix[1, 2] *= 2;
		var sum = 0;
		foreach (var width in Widest(matrix, n))
			sum = Mix(sum, (int)(width * 100));
		return Mix(sum, (int)(matrix[1, 1] * 10));
	}

	/// <summary>An index outside one dimension throws, though the element it would be is inside the whole array.</summary>
	private static int Bounds()
	{
		var grid = new int[2, 3];
		var sum = 0;
		int[] rows = [0, 1, 2, -1, 0];
		int[] columns = [2, 0, 0, 0, 3];
		for (var i = 0; i < rows.Length; i++)
		{
			try
			{
				grid[rows[i], columns[i]] = i + 1;
				sum = Mix(sum, grid[rows[i], columns[i]]);
			}
			catch (IndexOutOfRangeException)
			{
				sum = Mix(sum, -1);
			}
		}

		try
		{
			sum = Mix(sum, grid.GetLength(2));
		}
		catch (IndexOutOfRangeException)
		{
			sum = Mix(sum, -2);
		}

		return sum;
	}
}
