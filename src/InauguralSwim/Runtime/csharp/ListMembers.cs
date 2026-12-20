namespace InauguralSwim.Features;

/// <summary>
/// The members of <c>List&lt;T&gt;</c> that a target has no member of its own for, as .NET has them: each searches from
/// the first element, or <c>FindLast</c> from the last, and calls its predicate once for each element it reaches, and a
/// range outside the list throws
/// <c>ArgumentOutOfRangeException</c> or <c>ArgumentException</c>. Each member's type parameter is the list's.
/// </summary>
internal static class ListMembers
{
	public static T? Find<T>(List<T> list, Predicate<T> match)
		where T : class?
	{
		var count = list.Count;
		for (var i = 0; i < count; i++)
		{
			if (match(list[i]))
				return list[i];
		}

		return null;
	}

	/// <summary>Searches from the last element back to the first.</summary>
	public static T? FindLast<T>(List<T> list, Predicate<T> match)
		where T : class?
	{
		for (var i = list.Count - 1; i >= 0; i--)
		{
			if (match(list[i]))
				return list[i];
		}

		return null;
	}

	public static int FindIndex<T>(List<T> list, Predicate<T> match)
	{
		var count = list.Count;
		for (var i = 0; i < count; i++)
		{
			if (match(list[i]))
				return i;
		}

		return -1;
	}

	/// <summary>Searches from the last element back to the first.</summary>
	public static int FindLastIndex<T>(List<T> list, Predicate<T> match)
	{
		for (var i = list.Count - 1; i >= 0; i--)
		{
			if (match(list[i]))
				return i;
		}

		return -1;
	}

	/// <summary>
	/// <c>Find</c> of a list of values, which gives <paramref name="none"/>, the element type's default, where nothing
	/// matches.
	/// </summary>
	public static T FindOr<T>(List<T> list, Predicate<T> match, T none)
	{
		var count = list.Count;
		for (var i = 0; i < count; i++)
		{
			if (match(list[i]))
				return list[i];
		}

		return none;
	}

	/// <summary><c>FindLast</c> of a list of values, which gives <paramref name="none"/> where nothing matches.</summary>
	public static T FindLastOr<T>(List<T> list, Predicate<T> match, T none)
	{
		for (var i = list.Count - 1; i >= 0; i--)
		{
			if (match(list[i]))
				return list[i];
		}

		return none;
	}

	/// <summary>
	/// Calls the action on each element in order. An action that adds or removes an element throws
	/// <c>InvalidOperationException</c> after its call, as .NET's does. One that replaces an element does not, where .NET's
	/// throws, because a target's list keeps no version.
	/// </summary>
	public static void ForEach<T>(List<T> list, Action<T> action)
	{
		var count = list.Count;
		for (var i = 0; i < count; i++)
		{
			action(list[i]);
			if (list.Count != count)
				throw new InvalidOperationException("The list was changed while ForEach ran over it.");
		}
	}

	/// <summary>
	/// <c>IndexOf</c> of a list of doubles, which compares as <c>double.Equals</c> does: NaN finds NaN, and 0.0 finds -0.0.
	/// </summary>
	public static int IndexOfDouble(List<double> list, double value)
	{
		var count = list.Count;
		for (var i = 0; i < count; i++)
		{
			var item = list[i];
			if (item == value || (double.IsNaN(item) && double.IsNaN(value)))
				return i;
		}

		return -1;
	}

	/// <summary><c>Remove</c> of a list of doubles, which removes the first element <see cref="IndexOfDouble"/> finds.</summary>
	public static bool RemoveDouble(List<double> list, double value)
	{
		var index = IndexOfDouble(list, value);
		if (index < 0)
			return false;
		list.RemoveAt(index);
		return true;
	}

	/// <summary><c>ToArray</c> of a list of chars, which Java's streams have no array of.</summary>
	public static char[] ToCharArray(List<char> list)
	{
		var array = new char[list.Count];
		for (var i = 0; i < array.Length; i++)
			array[i] = list[i];
		return array;
	}

	/// <summary><c>ToArray</c> of a list of bools, which Java's streams have no array of.</summary>
	public static bool[] ToBoolArray(List<bool> list)
	{
		var array = new bool[list.Count];
		for (var i = 0; i < array.Length; i++)
			array[i] = list[i];
		return array;
	}

	/// <summary><c>ToArray</c> of a list of longs.</summary>
	public static long[] ToLongArray(List<long> list)
	{
		var array = new long[list.Count];
		for (var i = 0; i < array.Length; i++)
			array[i] = list[i];
		return array;
	}

	public static bool Remove<T>(List<T> list, T item)
	{
		var index = list.IndexOf(item);
		if (index < 0)
			return false;
		list.RemoveAt(index);
		return true;
	}

	/// <summary>Keeps the elements that do not match in their order, and gives how many it removed.</summary>
	public static int RemoveAll<T>(List<T> list, Predicate<T> match)
	{
		var count = list.Count;
		var kept = 0;
		for (var i = 0; i < count; i++)
		{
			var item = list[i];
			if (match(item))
				continue;
			list[kept] = item;
			kept++;
		}

		RemoveRange(list, kept, count - kept);
		return count - kept;
	}

	public static List<T> GetRange<T>(List<T> list, int index, int count)
	{
		CheckRange(list, index, count);
		var range = new List<T>(count);
		for (var i = 0; i < count; i++)
			range.Add(list[index + i]);
		return range;
	}

	public static void RemoveRange<T>(List<T> list, int index, int count)
	{
		CheckRange(list, index, count);
		var end = list.Count;
		for (var i = index + count; i < end; i++)
			list[i - count] = list[i];
		for (var i = 0; i < count; i++)
			list.RemoveAt(end - 1 - i);
	}

	/// <summary>Copies the elements first, so a list may insert itself, as .NET's may.</summary>
	public static void InsertRange<T>(List<T> list, int index, IEnumerable<T> collection)
	{
		if (index < 0 || index > list.Count)
			throw new ArgumentOutOfRangeException(nameof(index));
		var items = new List<T>(collection);
		var count = items.Count;
		var end = list.Count;
		for (var i = 0; i < count; i++)
			list.Add(items[i]);
		for (var i = end - 1; i >= index; i--)
			list[i + count] = list[i];
		for (var i = 0; i < count; i++)
			list[index + i] = items[i];
	}

	public static void Reverse<T>(List<T> list, int index, int count)
	{
		CheckRange(list, index, count);
		var low = index;
		var high = index + count - 1;
		while (low < high)
		{
			var item = list[low];
			list[low] = list[high];
			list[high] = item;
			low++;
			high--;
		}
	}

	/// <summary>
	/// The setter of <c>Capacity</c>, which keeps nothing, because a target's list has no capacity that code reads. It
	/// throws where .NET's does, below the count, and gives the capacity, as the assignment does.
	/// </summary>
	public static int SetCapacity<T>(List<T> list, int capacity)
	{
		if (capacity < list.Count)
			throw new ArgumentOutOfRangeException(nameof(capacity));
		return capacity;
	}

	private static void CheckRange<T>(List<T> list, int index, int count)
	{
		if (index < 0)
			throw new ArgumentOutOfRangeException(nameof(index));
		if (count < 0)
			throw new ArgumentOutOfRangeException(nameof(count));
		if (list.Count - index < count)
			throw new ArgumentException("The index and the count give no range of the list.");
	}
}
