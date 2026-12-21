using System.Runtime.CompilerServices;
using System.Text;

namespace InauguralSwim.Tests.Samples;

/// <summary>A writer of attributes whose values an interpolated string handler writes into its buffer.</summary>
internal sealed class AttributeWriter
{
	private readonly StringBuilder _text = new();

	internal StringBuilder Value { get; } = new();

	public int Handlers { get; private set; }

	public void Begin()
	{
		Value.Clear();
		Handlers++;
	}

	public void Write(string name, [InterpolatedStringHandlerArgument("")] ref AttributeHandler value)
	{
		_text.Append(' ').Append(name).Append("=\"").Append(value.Text()).Append('"');
	}

	public static void WriteTo(AttributeWriter writer, string name, [InterpolatedStringHandlerArgument("writer")] ref AttributeHandler value)
	{
		writer.Write(name, ref value);
	}

	public string Text() => _text.ToString();
}

/// <summary>
/// The handler of <see cref="AttributeWriter"/>: a literal part is appended as it is, an int in brackets, a double
/// doubled, a char twice, and a span of chars reversed, so the output shows which Append C# chose for each hole.
/// </summary>
[InterpolatedStringHandler]
internal ref struct AttributeHandler
{
	private readonly AttributeWriter _writer;
	private int _parts;

	public AttributeHandler(int literalLength, int formattedCount, AttributeWriter writer)
	{
		_writer = writer;
		_parts = 0;
		writer.Begin();
		writer.Value.Append(literalLength).Append('/').Append(formattedCount).Append(':');
	}

	public readonly string Text() => _writer.Value.ToString() + "#" + _parts;

	public void AppendLiteral(string text)
	{
		_writer.Value.Append(text);
		_parts++;
	}

	public void AppendFormatted(int value)
	{
		_writer.Value.Append('[').Append(value).Append(']');
		_parts++;
	}

	public void AppendFormatted(double value)
	{
		_writer.Value.Append((int)(value * 2));
		_parts++;
	}

	public void AppendFormatted(char value)
	{
		_writer.Value.Append(value).Append(value);
		_parts++;
	}

	public void AppendFormatted(string? value)
	{
		_writer.Value.Append(value ?? "none");
		_parts++;
	}

	public void AppendFormatted(ReadOnlySpan<char> value)
	{
		for (var i = value.Length - 1; i >= 0; i--)
		{
			_writer.Value.Append(value[i]);
		}

		_parts++;
	}
}

/// <summary>
/// Interpolated strings that C# converts to a handler of the sources: the handler is made before the call, each part
/// is a call of the Append that C# chose, and the call takes the handler.
/// </summary>
internal static class TextHandlers
{
	public static string Written()
	{
		var writer = new AttributeWriter();
		var x = 3;
		var y = 1.25;
		string? missing = null;
		var name = "abc";
		writer.Write("transform", $"translate({x},{y})");
		writer.Write("mark", $"{'q'}-{missing}-{name}-{name.AsSpan(1)}");
		writer.Write("sum", $"{x + 4}");
		writer.Write("plain", $"text");
		AttributeWriter.WriteTo(writer, "static", $"{x}{y}");
		return writer.Text() + "|" + writer.Handlers;
	}

	public static int Probe()
	{
		var text = Written();
		var result = text.Length;
		foreach (var c in text)
		{
			result = unchecked((result * 31) + c);
		}

		return result;
	}
}
