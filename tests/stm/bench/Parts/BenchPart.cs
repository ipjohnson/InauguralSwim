namespace SplashTheMusical.Bench;

/// <summary>
/// A part of STM on an input that it builds once. The classes of this folder keep to InauguralSwim's subset, because
/// swim build writes them to each target. A main names the parts it runs, so Java compiles only what its parts reach.
/// </summary>
internal abstract class BenchPart
{
	public abstract string Name { get; }

	/// <summary>Runs the part once over its whole input. The number is of its output and is the same on every run.</summary>
	public abstract int Run();

	/// <summary>A hash of the part's whole output, which every target must share with .NET.</summary>
	public abstract int Hash();
}
