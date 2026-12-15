namespace InauguralSwim.Features;

/// <summary>
/// <c>Array.Sort</c> and <c>MemoryExtensions.Sort</c> of <c>int</c> and <c>double</c> as .NET sorts them: a port of the
/// introsort of .NET's <c>GenericArraySortHelper&lt;T&gt;</c> (dotnet/runtime, MIT), which is not stable. The order of
/// elements that compare equal, such as -0.0 and 0.0, and of NaNs, which .NET moves to the front first, is .NET's.
/// </summary>
internal static class ArraySort
{
	private const int IntrosortSizeThreshold = 16;

	public static void Sort(Span<int> keys)
	{
		if (keys.Length > 1)
			IntroSort(keys, 2 * (Log2(keys.Length) + 1));
	}

	public static void Sort(Span<double> keys)
	{
		if (keys.Length <= 1)
			return;
		var nanLeft = 0;
		for (var i = 0; i < keys.Length; i++)
		{
			if (double.IsNaN(keys[i]))
			{
				var temp = keys[nanLeft];
				keys[nanLeft] = keys[i];
				keys[i] = temp;
				nanLeft++;
			}
		}

		if (nanLeft == keys.Length)
			return;
		var rest = keys.Slice(nanLeft);
		IntroSort(rest, 2 * (Log2(rest.Length) + 1));
	}

	private static int Log2(int value)
	{
		var log = 0;
		while (value > 1)
		{
			value >>= 1;
			log++;
		}

		return log;
	}

	private static void IntroSort(Span<int> keys, int depthLimit)
	{
		var partitionSize = keys.Length;
		while (partitionSize > 1)
		{
			if (partitionSize <= IntrosortSizeThreshold)
			{
				if (partitionSize == 2)
				{
					SwapIfGreater(keys, 0, 1);
					return;
				}

				if (partitionSize == 3)
				{
					SwapIfGreater(keys, 0, 1);
					SwapIfGreater(keys, 0, 2);
					SwapIfGreater(keys, 1, 2);
					return;
				}

				InsertionSort(keys.Slice(0, partitionSize));
				return;
			}

			if (depthLimit == 0)
			{
				HeapSort(keys.Slice(0, partitionSize));
				return;
			}

			depthLimit--;
			var p = PickPivotAndPartition(keys.Slice(0, partitionSize));
			IntroSort(keys[(p + 1)..partitionSize], depthLimit);
			partitionSize = p;
		}
	}

	private static void IntroSort(Span<double> keys, int depthLimit)
	{
		var partitionSize = keys.Length;
		while (partitionSize > 1)
		{
			if (partitionSize <= IntrosortSizeThreshold)
			{
				if (partitionSize == 2)
				{
					SwapIfGreater(keys, 0, 1);
					return;
				}

				if (partitionSize == 3)
				{
					SwapIfGreater(keys, 0, 1);
					SwapIfGreater(keys, 0, 2);
					SwapIfGreater(keys, 1, 2);
					return;
				}

				InsertionSort(keys.Slice(0, partitionSize));
				return;
			}

			if (depthLimit == 0)
			{
				HeapSort(keys.Slice(0, partitionSize));
				return;
			}

			depthLimit--;
			var p = PickPivotAndPartition(keys.Slice(0, partitionSize));
			IntroSort(keys[(p + 1)..partitionSize], depthLimit);
			partitionSize = p;
		}
	}

	private static int PickPivotAndPartition(Span<int> keys)
	{
		var last = keys.Length - 1;
		var middle = (keys.Length - 1) >> 1;
		SwapIfGreater(keys, 0, middle);
		SwapIfGreater(keys, 0, last);
		SwapIfGreater(keys, middle, last);
		var nextToLast = keys.Length - 2;
		var pivot = keys[middle];
		Swap(keys, middle, nextToLast);
		var left = 0;
		var right = nextToLast;
		while (left < right)
		{
			while (left < nextToLast)
			{
				left++;
				if (!(pivot > keys[left]))
					break;
			}

			while (right > 0)
			{
				right--;
				if (!(pivot < keys[right]))
					break;
			}

			if (left >= right)
				break;
			Swap(keys, left, right);
		}

		if (left != nextToLast)
			Swap(keys, left, nextToLast);
		return left;
	}

	private static int PickPivotAndPartition(Span<double> keys)
	{
		var last = keys.Length - 1;
		var middle = (keys.Length - 1) >> 1;
		SwapIfGreater(keys, 0, middle);
		SwapIfGreater(keys, 0, last);
		SwapIfGreater(keys, middle, last);
		var nextToLast = keys.Length - 2;
		var pivot = keys[middle];
		Swap(keys, middle, nextToLast);
		var left = 0;
		var right = nextToLast;
		while (left < right)
		{
			while (left < nextToLast)
			{
				left++;
				if (!(pivot > keys[left]))
					break;
			}

			while (right > 0)
			{
				right--;
				if (!(pivot < keys[right]))
					break;
			}

			if (left >= right)
				break;
			Swap(keys, left, right);
		}

		if (left != nextToLast)
			Swap(keys, left, nextToLast);
		return left;
	}

	private static void HeapSort(Span<int> keys)
	{
		var n = keys.Length;
		for (var i = n >> 1; i >= 1; i--)
			DownHeap(keys, i, n);
		for (var i = n; i > 1; i--)
		{
			Swap(keys, 0, i - 1);
			DownHeap(keys, 1, i - 1);
		}
	}

	private static void HeapSort(Span<double> keys)
	{
		var n = keys.Length;
		for (var i = n >> 1; i >= 1; i--)
			DownHeap(keys, i, n);
		for (var i = n; i > 1; i--)
		{
			Swap(keys, 0, i - 1);
			DownHeap(keys, 1, i - 1);
		}
	}

	private static void DownHeap(Span<int> keys, int i, int n)
	{
		var d = keys[i - 1];
		while (i <= n >> 1)
		{
			var child = 2 * i;
			if (child < n && keys[child - 1] < keys[child])
				child++;
			if (!(d < keys[child - 1]))
				break;
			keys[i - 1] = keys[child - 1];
			i = child;
		}

		keys[i - 1] = d;
	}

	private static void DownHeap(Span<double> keys, int i, int n)
	{
		var d = keys[i - 1];
		while (i <= n >> 1)
		{
			var child = 2 * i;
			if (child < n && keys[child - 1] < keys[child])
				child++;
			if (!(d < keys[child - 1]))
				break;
			keys[i - 1] = keys[child - 1];
			i = child;
		}

		keys[i - 1] = d;
	}

	private static void InsertionSort(Span<int> keys)
	{
		for (var i = 0; i < keys.Length - 1; i++)
		{
			var t = keys[i + 1];
			var j = i;
			while (j >= 0 && t < keys[j])
			{
				keys[j + 1] = keys[j];
				j--;
			}

			keys[j + 1] = t;
		}
	}

	private static void InsertionSort(Span<double> keys)
	{
		for (var i = 0; i < keys.Length - 1; i++)
		{
			var t = keys[i + 1];
			var j = i;
			while (j >= 0 && t < keys[j])
			{
				keys[j + 1] = keys[j];
				j--;
			}

			keys[j + 1] = t;
		}
	}

	private static void SwapIfGreater(Span<int> keys, int i, int j)
	{
		if (keys[i] > keys[j])
			Swap(keys, i, j);
	}

	private static void SwapIfGreater(Span<double> keys, int i, int j)
	{
		if (keys[i] > keys[j])
			Swap(keys, i, j);
	}

	private static void Swap(Span<int> keys, int i, int j)
	{
		var t = keys[i];
		keys[i] = keys[j];
		keys[j] = t;
	}

	private static void Swap(Span<double> keys, int i, int j)
	{
		var t = keys[i];
		keys[i] = keys[j];
		keys[j] = t;
	}
}
