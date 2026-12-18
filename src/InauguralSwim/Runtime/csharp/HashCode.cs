namespace InauguralSwim.Features;

/// <summary>
/// <c>System.HashCode</c>, a struct that is not readonly, as the feature hash_code_combine hashes: <c>Add</c> takes the int
/// the transpiler hashes each value to, and <c>ToHashCode</c> gives what <c>HashCode.Combine</c> of those values gives, as
/// .NET's do. .NET's own takes a seed at random for each process, so its values differ from these. Each int is mixed in
/// as xxHash32 mixes the last words of an input, from the seed 0, and the end is xxHash32's.
/// </summary>
internal struct HashCode
{
	private const int Prime2 = unchecked((int)2246822519U);
	private const int Prime3 = unchecked((int)3266489917U);
	private const int Prime4 = 668265263;
	private const int Prime5 = 374761393;

	private int _hash;
	private int _count;

	public void Add(int value)
	{
		var hash = _count == 0 ? Prime5 : _hash;
		_hash = unchecked(Rotate(hash + value * Prime3, 17) * Prime4);
		_count++;
	}

	public int ToHashCode()
	{
		var hash = unchecked((_count == 0 ? Prime5 : _hash) + _count * 4);
		hash ^= Shift(hash, 15);
		hash = unchecked(hash * Prime2);
		hash ^= Shift(hash, 13);
		hash = unchecked(hash * Prime3);
		hash ^= Shift(hash, 16);
		return hash;
	}

	private static int Rotate(int value, int count) => (value << count) | Shift(value, 32 - count);

	private static int Shift(int value, int count) => unchecked((int)((uint)value >> count));
}
