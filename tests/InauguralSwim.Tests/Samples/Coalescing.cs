using System.Text;

namespace InauguralSwim.Tests.Samples;

/// <summary>Calls for the sides of <c>??</c>, which count the calls of each side and log their order.</summary>
internal sealed class SideLog
{
	private readonly StringBuilder _order = new();

	public int Lefts;

	public int Rights;

	public string Order => _order.ToString();

	public string? Left(string? value)
	{
		Lefts++;
		_order.Append('l');
		return value;
	}

	public string? Right(string? value)
	{
		Rights++;
		_order.Append('r');
		return value;
	}

	public int? Count(int? value)
	{
		Lefts++;
		_order.Append('c');
		return value;
	}

	/// <summary>The value while it is under the end, and null after.</summary>
	public int? Until(int value, int end)
	{
		Lefts++;
		_order.Append('u');
		if (value >= end)
			return null;
		return value;
	}

	public int Fallback(int value)
	{
		Rights++;
		_order.Append('f');
		return value;
	}

	public int Mark(int value)
	{
		_order.Append('m');
		return value;
	}
}

/// <summary>A label whose call of another constructor holds a <c>??</c> of calls.</summary>
internal sealed class SideLabel
{
	public SideLabel(SideLog log, string? first)
		: this(log.Left(first) ?? log.Right("made") ?? "none", 0)
	{
	}

	private SideLabel(string text, int weight)
	{
		Text = text;
		Weight = weight;
	}

	public string Text { get; }

	public int Weight { get; }
}

/// <summary>A title whose property's initializer holds a <c>??</c> of calls.</summary>
internal sealed class SideTitle(SideLog log, string? first)
{
	public string Text { get; } = log.Left(first) ?? log.Right(null) ?? "none";
}

/// <summary>
/// <c>??</c> whose left and right are calls, in a declaration, an assignment, a discard, a return, a loop's test, a branch
/// without a block, a lambda, an initializer and the call of another constructor. Each evaluates its left once and its
/// right only when the left is null, in C#'s order.
/// </summary>
internal static class Coalescing
{
	private static readonly string Shared = Pick(null) ?? Pick("shared") ?? "none";

	private static string? Pick(string? value) => value;

	private static string Named(SideLog log, string? text) => log.Left(text) ?? log.Right("named") ?? "none";

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	private static int Mix(int sum, string text)
	{
		foreach (var c in text)
			sum = Mix(sum, c);
		return sum;
	}

	public static int ProbeCoalescing()
	{
		var log = new SideLog();
		var given = log.Left("given") ?? log.Right("right");
		var missing = log.Left(null) ?? log.Right("right");
		var none = log.Left(null) ?? log.Right(null);
		var chained = log.Left(null) ?? log.Right(null) ?? log.Left("last");
		var sum = Mix(0, given ?? "null");
		sum = Mix(sum, missing ?? "null");
		sum = Mix(sum, none ?? "null");
		sum = Mix(sum, chained ?? "null");
		sum = Mix(sum, log.Order);

		var marked = log.Mark(1) + (log.Count(null) ?? log.Fallback(2)) + log.Mark(3);
		var counted = log.Count(4) ?? log.Fallback(5);
		int? both = log.Count(null) ?? log.Count(null);
		sum = Mix(Mix(Mix(sum, marked), counted), both ?? -9);
		sum = Mix(sum, log.Order);

		_ = log.Left(null) ?? log.Right("discard");
		if (log.Lefts > 0)
			sum = Mix(sum, log.Left(null) ?? log.Right("then") ?? "else");
		var turns = 0;
		while ((log.Until(turns, 2) ?? log.Fallback(-1)) >= 0)
			turns++;
		sum = Mix(Mix(sum, turns), log.Order);

		Func<string?, string> pick = text => log.Left(text) ?? log.Right("lambda") ?? "none";
		sum = Mix(sum, pick(null));
		sum = Mix(sum, pick("given"));
		sum = Mix(sum, Named(log, null));
		sum = Mix(sum, Named(log, "text"));
		sum = Mix(sum, new SideLabel(log, null).Text);
		sum = Mix(sum, new SideLabel(log, "first").Text);
		sum = Mix(sum, new SideTitle(log, null).Text);
		sum = Mix(sum, new SideTitle(log, "first").Text);
		sum = Mix(sum, Shared);
		return Mix(Mix(Mix(sum, log.Lefts), log.Rights), log.Order);
	}
}
