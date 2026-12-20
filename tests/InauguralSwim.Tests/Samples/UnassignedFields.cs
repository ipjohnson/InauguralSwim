namespace InauguralSwim.Tests.Samples;

/// <summary>A pool whose readonly fields one constructor assigns only when it is pooled.</summary>
internal sealed class FieldPool
{
	private readonly bool _pooled;
	private readonly List<int>? _kept;
	private readonly int _capacity;
	private readonly double _scale;

	public FieldPool()
		: this(pooled: true)
	{
	}

	private FieldPool(bool pooled)
	{
		_pooled = pooled;
		if (pooled)
		{
			_kept = [3, 4];
			_capacity = 8;
			_scale = 1.5;
		}
	}

	public int? Missing { get; }

	public static FieldPool Unpooled() => new(pooled: false);

	public int Read()
	{
		var kept = _kept?.Count ?? 0;
		var missing = Missing ?? 5;
		return (_pooled ? 1000 : 0) + kept * 100 + _capacity * 10 + (int)(_scale * 2) + missing;
	}
}

/// <summary>A readonly field that no constructor assigns on the path taken holds C#'s default.</summary>
internal static class UnassignedFields
{
	public static int Probe() => FieldPool.Unpooled().Read() * 10000 + new FieldPool().Read();
}
