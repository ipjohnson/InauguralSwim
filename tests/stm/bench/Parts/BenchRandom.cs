namespace SplashTheMusical.Bench;

/// <summary>Marsaglia's xorshift32 from a fixed seed, so a part's input is the same in every run and target.</summary>
internal sealed class BenchRandom(uint seed)
{
	private uint _state = seed;

	public int Next(int bound) => (int)(NextUInt() % (uint)bound);

	public uint NextUInt()
	{
		_state ^= _state << 13;
		_state ^= _state >> 17;
		_state ^= _state << 5;
		return _state;
	}
}
