namespace InauguralSwim.Features;

/// <summary>
/// <c>Array.Sort</c> and <c>MemoryExtensions.Sort</c> as .NET sorts them: of <c>int</c>, <c>long</c> and <c>double</c>, a port of the
/// introsort of .NET's <c>GenericArraySortHelper&lt;T&gt;</c> (dotnet/runtime, MIT), of <c>long</c> and <c>double</c> keys
/// with <c>int</c> items, a port of <c>GenericArraySortHelper&lt;TKey, TValue&gt;</c>, and of any element by a comparison,
/// a port of <c>ArraySortHelper&lt;T&gt;</c>. None is stable. The order of elements that compare equal, such as -0.0 and
/// 0.0, and of NaNs, which .NET moves to the front first, is .NET's.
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

	/// <summary><c>Sort</c> by a comparison, as <c>ArraySortHelper&lt;T&gt;.IntrospectiveSort</c> sorts.</summary>
	public static void Sort<T>(Span<T> keys, Comparison<T> comparer)
	{
		if (keys.Length > 1)
			IntroSort(keys, 2 * (Log2(keys.Length) + 1), comparer);
	}

	/// <summary><c>Sort</c> of ints by a comparison, which Java holds in an <c>int[]</c>, as the generic one sorts.</summary>
	public static void Sort(Span<int> keys, Comparison<int> comparer)
	{
		if (keys.Length > 1)
			IntroSort(keys, 2 * (Log2(keys.Length) + 1), comparer);
	}

	/// <summary>
	/// <c>Sort</c> of keys with their items, which move with them. A span of items of another length than the keys throws
	/// when <paramref name="sameLength"/> is set, as <c>MemoryExtensions.Sort</c> does, and a shorter one throws otherwise,
	/// as <c>Array.Sort</c> does, which moves the first items of a longer one.
	/// </summary>
	public static void Sort(Span<double> keys, Span<int> items, bool sameLength)
	{
		CheckItems(keys.Length, items.Length, sameLength);
		if (keys.Length <= 1)
			return;
		var nanLeft = 0;
		for (var i = 0; i < keys.Length; i++)
		{
			if (double.IsNaN(keys[i]))
			{
				Swap(keys, items, nanLeft, i);
				nanLeft++;
			}
		}

		if (nanLeft == keys.Length)
			return;
		var rest = keys.Slice(nanLeft);
		IntroSort(rest, items.Slice(nanLeft, rest.Length), 2 * (Log2(rest.Length) + 1));
	}

	/// <summary><c>Sort</c> of long keys with their items, as <see cref="Sort(Span{double}, Span{int}, bool)"/> gives.</summary>
	public static void Sort(Span<long> keys, Span<int> items, bool sameLength)
	{
		CheckItems(keys.Length, items.Length, sameLength);
		if (keys.Length > 1)
			IntroSort(keys, items.Slice(0, keys.Length), 2 * (Log2(keys.Length) + 1));
	}

	private static void CheckItems(int keys, int items, bool sameLength)
	{
		if (sameLength ? items != keys : items < keys)
			throw new ArgumentException("The items and the keys differ in length.");
	}

	private static void IntroSort(Span<int> keys, int depthLimit, Comparison<int> comparer)
	{
		var partitionSize = keys.Length;
		while (partitionSize > 1)
		{
			if (partitionSize <= IntrosortSizeThreshold)
			{
				if (partitionSize == 2)
				{
					SwapIfGreater(keys, comparer, 0, 1);
					return;
				}

				if (partitionSize == 3)
				{
					SwapIfGreater(keys, comparer, 0, 1);
					SwapIfGreater(keys, comparer, 0, 2);
					SwapIfGreater(keys, comparer, 1, 2);
					return;
				}

				InsertionSort(keys.Slice(0, partitionSize), comparer);
				return;
			}

			if (depthLimit == 0)
			{
				HeapSort(keys.Slice(0, partitionSize), comparer);
				return;
			}

			depthLimit--;
			var p = PickPivotAndPartition(keys.Slice(0, partitionSize), comparer);
			IntroSort(keys.Slice(p + 1, partitionSize - (p + 1)), depthLimit, comparer);
			partitionSize = p;
		}
	}

	private static int PickPivotAndPartition(Span<int> keys, Comparison<int> comparer)
	{
		var hi = keys.Length - 1;
		var middle = hi >> 1;
		SwapIfGreater(keys, comparer, 0, middle);
		SwapIfGreater(keys, comparer, 0, hi);
		SwapIfGreater(keys, comparer, middle, hi);
		var pivot = keys[middle];
		Swap(keys, middle, hi - 1);
		var left = 0;
		var right = hi - 1;
		while (left < right)
		{
			while (left < hi - 1)
			{
				left++;
				if (!(comparer(keys[left], pivot) < 0))
					break;
			}

			while (right > 0)
			{
				right--;
				if (!(comparer(pivot, keys[right]) < 0))
					break;
			}

			if (left >= right)
				break;
			Swap(keys, left, right);
		}

		if (left != hi - 1)
			Swap(keys, left, hi - 1);
		return left;
	}

	private static void HeapSort(Span<int> keys, Comparison<int> comparer)
	{
		var n = keys.Length;
		for (var i = n >> 1; i >= 1; i--)
			DownHeap(keys, i, n, comparer);
		for (var i = n; i > 1; i--)
		{
			Swap(keys, 0, i - 1);
			DownHeap(keys, 1, i - 1, comparer);
		}
	}

	private static void DownHeap(Span<int> keys, int i, int n, Comparison<int> comparer)
	{
		var d = keys[i - 1];
		while (i <= n >> 1)
		{
			var child = 2 * i;
			if (child < n && comparer(keys[child - 1], keys[child]) < 0)
				child++;
			if (!(comparer(d, keys[child - 1]) < 0))
				break;
			keys[i - 1] = keys[child - 1];
			i = child;
		}

		keys[i - 1] = d;
	}

	private static void InsertionSort(Span<int> keys, Comparison<int> comparer)
	{
		for (var i = 0; i < keys.Length - 1; i++)
		{
			var t = keys[i + 1];
			var j = i;
			while (j >= 0 && comparer(t, keys[j]) < 0)
			{
				keys[j + 1] = keys[j];
				j--;
			}

			keys[j + 1] = t;
		}
	}

	private static void SwapIfGreater(Span<int> keys, Comparison<int> comparer, int i, int j)
	{
		if (comparer(keys[i], keys[j]) > 0)
			Swap(keys, i, j);
	}

	private static void IntroSort<T>(Span<T> keys, int depthLimit, Comparison<T> comparer)
	{
		var partitionSize = keys.Length;
		while (partitionSize > 1)
		{
			if (partitionSize <= IntrosortSizeThreshold)
			{
				if (partitionSize == 2)
				{
					SwapIfGreater(keys, comparer, 0, 1);
					return;
				}

				if (partitionSize == 3)
				{
					SwapIfGreater(keys, comparer, 0, 1);
					SwapIfGreater(keys, comparer, 0, 2);
					SwapIfGreater(keys, comparer, 1, 2);
					return;
				}

				InsertionSort(keys.Slice(0, partitionSize), comparer);
				return;
			}

			if (depthLimit == 0)
			{
				HeapSort(keys.Slice(0, partitionSize), comparer);
				return;
			}

			depthLimit--;
			var p = PickPivotAndPartition(keys.Slice(0, partitionSize), comparer);
			IntroSort(keys.Slice(p + 1, partitionSize - (p + 1)), depthLimit, comparer);
			partitionSize = p;
		}
	}

	private static int PickPivotAndPartition<T>(Span<T> keys, Comparison<T> comparer)
	{
		var hi = keys.Length - 1;
		var middle = hi >> 1;
		SwapIfGreater(keys, comparer, 0, middle);
		SwapIfGreater(keys, comparer, 0, hi);
		SwapIfGreater(keys, comparer, middle, hi);
		var pivot = keys[middle];
		Swap(keys, middle, hi - 1);
		var left = 0;
		var right = hi - 1;
		while (left < right)
		{
			while (left < hi - 1)
			{
				left++;
				if (!(comparer(keys[left], pivot) < 0))
					break;
			}

			while (right > 0)
			{
				right--;
				if (!(comparer(pivot, keys[right]) < 0))
					break;
			}

			if (left >= right)
				break;
			Swap(keys, left, right);
		}

		if (left != hi - 1)
			Swap(keys, left, hi - 1);
		return left;
	}

	private static void HeapSort<T>(Span<T> keys, Comparison<T> comparer)
	{
		var n = keys.Length;
		for (var i = n >> 1; i >= 1; i--)
			DownHeap(keys, i, n, comparer);
		for (var i = n; i > 1; i--)
		{
			Swap(keys, 0, i - 1);
			DownHeap(keys, 1, i - 1, comparer);
		}
	}

	private static void DownHeap<T>(Span<T> keys, int i, int n, Comparison<T> comparer)
	{
		var d = keys[i - 1];
		while (i <= n >> 1)
		{
			var child = 2 * i;
			if (child < n && comparer(keys[child - 1], keys[child]) < 0)
				child++;
			if (!(comparer(d, keys[child - 1]) < 0))
				break;
			keys[i - 1] = keys[child - 1];
			i = child;
		}

		keys[i - 1] = d;
	}

	private static void InsertionSort<T>(Span<T> keys, Comparison<T> comparer)
	{
		for (var i = 0; i < keys.Length - 1; i++)
		{
			var t = keys[i + 1];
			var j = i;
			while (j >= 0 && comparer(t, keys[j]) < 0)
			{
				keys[j + 1] = keys[j];
				j--;
			}

			keys[j + 1] = t;
		}
	}

	private static void SwapIfGreater<T>(Span<T> keys, Comparison<T> comparer, int i, int j)
	{
		if (comparer(keys[i], keys[j]) > 0)
			Swap(keys, i, j);
	}

	private static void Swap<T>(Span<T> keys, int i, int j)
	{
		var t = keys[i];
		keys[i] = keys[j];
		keys[j] = t;
	}

	private static void IntroSort(Span<double> keys, Span<int> items, int depthLimit)
	{
		var partitionSize = keys.Length;
		while (partitionSize > 1)
		{
			if (partitionSize <= IntrosortSizeThreshold)
			{
				if (partitionSize == 2)
				{
					SwapIfGreater(keys, items, 0, 1);
					return;
				}

				if (partitionSize == 3)
				{
					SwapIfGreater(keys, items, 0, 1);
					SwapIfGreater(keys, items, 0, 2);
					SwapIfGreater(keys, items, 1, 2);
					return;
				}

				InsertionSort(keys.Slice(0, partitionSize), items.Slice(0, partitionSize));
				return;
			}

			if (depthLimit == 0)
			{
				HeapSort(keys.Slice(0, partitionSize), items.Slice(0, partitionSize));
				return;
			}

			depthLimit--;
			var p = PickPivotAndPartition(keys.Slice(0, partitionSize), items.Slice(0, partitionSize));
			IntroSort(keys.Slice(p + 1, partitionSize - (p + 1)), items.Slice(p + 1, partitionSize - (p + 1)), depthLimit);
			partitionSize = p;
		}
	}

	private static int PickPivotAndPartition(Span<double> keys, Span<int> items)
	{
		var hi = keys.Length - 1;
		var middle = hi >> 1;
		SwapIfGreater(keys, items, 0, middle);
		SwapIfGreater(keys, items, 0, hi);
		SwapIfGreater(keys, items, middle, hi);
		var pivot = keys[middle];
		Swap(keys, items, middle, hi - 1);
		var left = 0;
		var right = hi - 1;
		while (left < right)
		{
			while (left < hi - 1)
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
			Swap(keys, items, left, right);
		}

		if (left != hi - 1)
			Swap(keys, items, left, hi - 1);
		return left;
	}

	private static void HeapSort(Span<double> keys, Span<int> items)
	{
		var n = keys.Length;
		for (var i = n >> 1; i >= 1; i--)
			DownHeap(keys, items, i, n);
		for (var i = n; i > 1; i--)
		{
			Swap(keys, items, 0, i - 1);
			DownHeap(keys, items, 1, i - 1);
		}
	}

	private static void DownHeap(Span<double> keys, Span<int> items, int i, int n)
	{
		var d = keys[i - 1];
		var dItem = items[i - 1];
		while (i <= n >> 1)
		{
			var child = 2 * i;
			if (child < n && keys[child - 1] < keys[child])
				child++;
			if (!(d < keys[child - 1]))
				break;
			keys[i - 1] = keys[child - 1];
			items[i - 1] = items[child - 1];
			i = child;
		}

		keys[i - 1] = d;
		items[i - 1] = dItem;
	}

	private static void InsertionSort(Span<double> keys, Span<int> items)
	{
		for (var i = 0; i < keys.Length - 1; i++)
		{
			var t = keys[i + 1];
			var tItem = items[i + 1];
			var j = i;
			while (j >= 0 && t < keys[j])
			{
				keys[j + 1] = keys[j];
				items[j + 1] = items[j];
				j--;
			}

			keys[j + 1] = t;
			items[j + 1] = tItem;
		}
	}

	private static void SwapIfGreater(Span<double> keys, Span<int> items, int i, int j)
	{
		if (keys[i] > keys[j])
			Swap(keys, items, i, j);
	}

	private static void Swap(Span<double> keys, Span<int> items, int i, int j)
	{
		var t = keys[i];
		keys[i] = keys[j];
		keys[j] = t;
		var item = items[i];
		items[i] = items[j];
		items[j] = item;
	}

	private static void IntroSort(Span<long> keys, Span<int> items, int depthLimit)
	{
		var partitionSize = keys.Length;
		while (partitionSize > 1)
		{
			if (partitionSize <= IntrosortSizeThreshold)
			{
				if (partitionSize == 2)
				{
					SwapIfGreater(keys, items, 0, 1);
					return;
				}

				if (partitionSize == 3)
				{
					SwapIfGreater(keys, items, 0, 1);
					SwapIfGreater(keys, items, 0, 2);
					SwapIfGreater(keys, items, 1, 2);
					return;
				}

				InsertionSort(keys.Slice(0, partitionSize), items.Slice(0, partitionSize));
				return;
			}

			if (depthLimit == 0)
			{
				HeapSort(keys.Slice(0, partitionSize), items.Slice(0, partitionSize));
				return;
			}

			depthLimit--;
			var p = PickPivotAndPartition(keys.Slice(0, partitionSize), items.Slice(0, partitionSize));
			IntroSort(keys.Slice(p + 1, partitionSize - (p + 1)), items.Slice(p + 1, partitionSize - (p + 1)), depthLimit);
			partitionSize = p;
		}
	}

	private static int PickPivotAndPartition(Span<long> keys, Span<int> items)
	{
		var hi = keys.Length - 1;
		var middle = hi >> 1;
		SwapIfGreater(keys, items, 0, middle);
		SwapIfGreater(keys, items, 0, hi);
		SwapIfGreater(keys, items, middle, hi);
		var pivot = keys[middle];
		Swap(keys, items, middle, hi - 1);
		var left = 0;
		var right = hi - 1;
		while (left < right)
		{
			while (left < hi - 1)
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
			Swap(keys, items, left, right);
		}

		if (left != hi - 1)
			Swap(keys, items, left, hi - 1);
		return left;
	}

	private static void HeapSort(Span<long> keys, Span<int> items)
	{
		var n = keys.Length;
		for (var i = n >> 1; i >= 1; i--)
			DownHeap(keys, items, i, n);
		for (var i = n; i > 1; i--)
		{
			Swap(keys, items, 0, i - 1);
			DownHeap(keys, items, 1, i - 1);
		}
	}

	private static void DownHeap(Span<long> keys, Span<int> items, int i, int n)
	{
		var d = keys[i - 1];
		var dItem = items[i - 1];
		while (i <= n >> 1)
		{
			var child = 2 * i;
			if (child < n && keys[child - 1] < keys[child])
				child++;
			if (!(d < keys[child - 1]))
				break;
			keys[i - 1] = keys[child - 1];
			items[i - 1] = items[child - 1];
			i = child;
		}

		keys[i - 1] = d;
		items[i - 1] = dItem;
	}

	private static void InsertionSort(Span<long> keys, Span<int> items)
	{
		for (var i = 0; i < keys.Length - 1; i++)
		{
			var t = keys[i + 1];
			var tItem = items[i + 1];
			var j = i;
			while (j >= 0 && t < keys[j])
			{
				keys[j + 1] = keys[j];
				items[j + 1] = items[j];
				j--;
			}

			keys[j + 1] = t;
			items[j + 1] = tItem;
		}
	}

	private static void SwapIfGreater(Span<long> keys, Span<int> items, int i, int j)
	{
		if (keys[i] > keys[j])
			Swap(keys, items, i, j);
	}

	private static void Swap(Span<long> keys, Span<int> items, int i, int j)
	{
		var t = keys[i];
		keys[i] = keys[j];
		keys[j] = t;
		var item = items[i];
		items[i] = items[j];
		items[j] = item;
	}

	public static void Sort(Span<long> keys)
	{
		if (keys.Length > 1)
			IntroSort(keys, 2 * (Log2(keys.Length) + 1));
	}

	private static void IntroSort(Span<long> keys, int depthLimit)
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

	private static int PickPivotAndPartition(Span<long> keys)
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

	private static void HeapSort(Span<long> keys)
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

	private static void DownHeap(Span<long> keys, int i, int n)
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

	private static void InsertionSort(Span<long> keys)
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

	private static void SwapIfGreater(Span<long> keys, int i, int j)
	{
		if (keys[i] > keys[j])
			Swap(keys, i, j);
	}

	private static void Swap(Span<long> keys, int i, int j)
	{
		var t = keys[i];
		keys[i] = keys[j];
		keys[j] = t;
	}
}
