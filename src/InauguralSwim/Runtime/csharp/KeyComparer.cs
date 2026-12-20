namespace InauguralSwim.Features;

/// <summary>
/// <c>IEqualityComparer&lt;T&gt;</c>, which a class of the sources implements with its own Equals and GetHashCode, and which
/// the feature concurrent_dictionary takes. Its type parameter is not nullable, because the subset has no nullable type
/// parameter, so an implementation whose parameters may be null takes more than the interface gives it.
/// </summary>
internal interface KeyComparer<T>
{
	bool Equals(T x, T y);

	int GetHashCode(T obj);
}
