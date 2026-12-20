using InauguralSwim;

namespace Quickstart;

/// <summary>
/// The bearing of a line of the plane, with JsMath of InauguralSwim.Portable, whose Atan2 gives the same double in .NET
/// and in every target, where Math.Atan2 is refused.
/// </summary>
public static class Bearing
{
	/// <summary>The angle of the line from (x1, y1) to (x2, y2) in degrees, counterclockwise from the x axis, from 0 up to 360.</summary>
	public static double Degrees(double x1, double y1, double x2, double y2)
	{
		var degrees = JsMath.Atan2(y2 - y1, x2 - x1) * 180.0 / Math.PI;
		return degrees < 0.0 ? degrees + 360.0 : degrees;
	}
}
