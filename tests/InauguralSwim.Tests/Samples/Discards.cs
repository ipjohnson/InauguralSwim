using System.Text;

namespace InauguralSwim.Tests.Samples;

/// <summary>A counter whose getter writes a char each time it is read, and a field and an auto-property beside it.</summary>
internal sealed class Ticker
{
	private readonly Action<char> _write;

	public Ticker(Action<char> write)
	{
		_write = write;
	}

	public int Reads;

	public int Size { get; set; } = 3;

	public int Next
	{
		get
		{
			Reads++;
			_write('n');
			return Reads;
		}
	}

	public Ticker Self()
	{
		_write('s');
		return this;
	}
}

/// <summary>
/// Discard assignments, <c>_ = value;</c>, of calls, property reads, conditionals, a switch expression and a lambda,
/// which every target evaluates for their effects in C#'s order.
/// </summary>
internal static class Discards
{
	/// <summary>Appends each char of the text to the log, with &amp;, &lt; and quotes escaped.</summary>
	private static void Escape(StringBuilder log, string text)
	{
		foreach (var c in text)
		{
			_ = c switch
			{
				'&' => log.Append("&amp;"),
				'<' => log.Append("&lt;"),
				'"' or '\'' => log.Append('q'),
				_ => log.Append(c),
			};
		}
	}

	/// <summary>Adds the value to the list and writes it to the log, and gives whether it was added.</summary>
	private static bool Take(List<int> items, StringBuilder log, int value)
	{
		log.Append(value);
		if (items.Contains(value))
			return false;
		items.Add(value);
		return true;
	}

	/// <summary>A method whose arrow body discards a call.</summary>
	private static void Skip(List<int> items, StringBuilder log) => _ = Take(items, log, 0);

	public static string Run()
	{
		var log = new StringBuilder();
		var items = new List<int>();
		var ticker = new Ticker(c => _ = log.Append(c));
		var flag = items.Count == 0;

		_ = Take(items, log, 1);
		_ = Take(items, log, 1);
		_ = items.Remove(1);
		_ = ticker.Next;
		_ = ticker.Self().Next;
		_ = ticker.Reads;
		_ = ticker.Size;
		_ = ticker.Self().Size;
		_ = flag ? Take(items, log, 2) : Take(items, log, 3);
		_ = !flag ? items.Count : ticker.Next;
		_ = items.Count > 5 ? 0 : log.Append('m').Length;
		_ = items[0];
		_ = (ticker.Next);
		Func<bool> later = () => Take(items, log, 9);
		_ = later;
		_ = new Ticker(c => _ = log.Append(c)).Self();
		log.Append('|');
		Escape(log, "a<b&'c\"");
		log.Append('|');
		Skip(items, log);
		Action add = () => _ = Take(items, log, 5);
		add();
		add();
		Action twice = () =>
		{
			_ = ticker.Next;
			_ = ticker.Next;
		};
		twice();
		Action peek = () => _ = ticker.Size;
		peek();
		log.Append('|').Append(ticker.Reads).Append(items.Count);
		return log.ToString();
	}

	public static int Probe()
	{
		var text = Run();
		var hash = text.Length;
		foreach (var c in text)
			hash = (hash * 31 + c) % 1000003;
		return hash;
	}
}
