namespace InauguralSwim.Features;

/// <summary>
/// The members of <c>HashSet&lt;T&gt;</c> that a target has no member of its own for. Each takes the other collection as a
/// set of the same type, which the transpiler makes of a list, so it compares its elements as the set does.
/// </summary>
internal static class SetMembers
{
	/// <summary>Whether two sets hold the same elements, as <c>SetEquals</c> gives.</summary>
	public static bool SetEquals<T>(HashSet<T> set, HashSet<T> other)
	{
		if (set.Count != other.Count)
			return false;
		foreach (var item in other)
		{
			if (!set.Contains(item))
				return false;
		}

		return true;
	}
}
