namespace InauguralSwim.Features;

/// <summary>
/// A <c>double[,]</c> of .NET, an array of two dimensions, which holds its elements in one array, row after row. Its
/// creation, its indexer, <c>Length</c>, <c>Rank</c> and <c>GetLength</c> give and throw what .NET's give and throw.
/// </summary>
internal sealed class DoubleMatrix
{
	private readonly double[] _values;
	private readonly int _rows;
	private readonly int _columns;

	public DoubleMatrix(int rows, int columns)
	{
		if (rows < 0 || columns < 0)
			throw new OverflowException();
		_rows = rows;
		_columns = columns;
		_values = new double[rows * columns];
	}

	public double this[int row, int column]
	{
		get => _values[At(row, column)];
		set => _values[At(row, column)] = value;
	}

	public int Length => _values.Length;

	public int Rank => 2;

	public int GetLength(int dimension) => dimension switch
	{
		0 => _rows,
		1 => _columns,
		_ => throw new IndexOutOfRangeException(),
	};

	private int At(int row, int column)
	{
		if (row < 0 || row >= _rows || column < 0 || column >= _columns)
			throw new IndexOutOfRangeException();
		return row * _columns + column;
	}
}
