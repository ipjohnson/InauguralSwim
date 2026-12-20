// The feature read_only_list of InauguralSwim's runtime: ReadOnlyCollection<T> as the base of a class of the sources.
// InauguralSwim writes it in the package runtime under the root package.
package swim.runtime;

/**
 * ReadOnlyCollection<T>, which a class of the sources extends: a list whose size and elements are those of the list it
 * wraps, so it sees what the list gains after, as .NET's view does. Adding, removing or setting an element throws, as
 * .NET's view throws NotSupportedException.
 */
public class ReadOnlyList<T> extends java.util.AbstractList<T> {
	private final java.util.List<T> items;

	public ReadOnlyList(java.util.List<T> items) {
		this.items = items;
	}

	@Override
	public T get(int index) {
		return items.get(index);
	}

	@Override
	public int size() {
		return items.size();
	}
}
