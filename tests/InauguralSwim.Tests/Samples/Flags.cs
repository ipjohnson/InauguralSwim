namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Bools combined with &amp;, | and ^ and their compound assignments, whose right side counts its calls, so a target
/// that skips the right or turns a bool into a number gives other results.
/// </summary>
internal sealed class Flags
{
	private readonly bool[] _seen = new bool[4];
	private bool _dirty;

	public int Calls { get; private set; }

	public bool Any { get; set; }

	public bool Dirty
	{
		get => _dirty;
		set => _dirty = value;
	}

	public bool Next(bool value)
	{
		Calls++;
		return value;
	}

	/// <summary>Each operator on each pair of bools, as six bits of the pair: |=, &amp;=, ^=, |, &amp; and ^, each tested with == true.</summary>
	public int Combine()
	{
		var code = 0;
		for (var i = 0; i < 4; i++)
		{
			var a = (i & 1) != 0;
			var b = (i & 2) != 0;
			var or = a;
			or |= Next(b);
			var and = a;
			and &= Next(b);
			var xor = a;
			xor ^= Next(b);
			code = code * 2 + (or == true ? 1 : 0);
			code = code * 2 + (and == true ? 1 : 0);
			code = code * 2 + (xor == true ? 1 : 0);
			code = code * 2 + ((a | Next(b)) == true ? 1 : 0);
			code = code * 2 + ((a & Next(b)) == true ? 1 : 0);
			code = code * 2 + ((a ^ Next(b)) == true ? 1 : 0);
		}

		return code;
	}

	/// <summary>The operators of locals, whose right has no side effect, and a compound assignment whose value is read.</summary>
	public static int Plain(bool a, bool b, bool c)
	{
		var all = a & b & c;
		var any = a | b | c;
		var odd = a ^ b ^ c;
		var last = a;
		var read = (last |= b) == true;
		return (all ? 1 : 0) + (any ? 2 : 0) + (odd ? 4 : 0) + (read ? 8 : 0) + (last ? 16 : 0);
	}

	/// <summary>Marks a slot, the field Any, the property Dirty and an element of a list with each operator.</summary>
	public int Mark(int index, bool value, List<bool> marks)
	{
		var next = (index + 1) % 4;
		_seen[index] |= Next(value);
		_seen[next] &= Next(value);
		Any |= Next(value);
		Dirty = Dirty ^ Next(value);
		marks[index] ^= Next(value);
		marks[next] &= Next(!value);
		var code = 0;
		foreach (var seen in _seen)
			code = code * 2 + (seen == true ? 1 : 0);
		return code * 4 + (Any == true ? 2 : 0) + (Dirty == true ? 1 : 0);
	}
}
