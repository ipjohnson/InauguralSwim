namespace Quickstart;

public static class Laps
{
	public static double Best(List<double> times) => times.Min();

	public static double Heading(double x, double y) => Math.Atan2(y, x);
}
