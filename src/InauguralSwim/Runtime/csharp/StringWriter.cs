using System.Text;

namespace InauguralSwim.Features;

/// <summary>
/// <c>System.IO.StringWriter</c> as .NET has it, which replaces <c>System.IO.TextWriter</c> too, because a string writer is
/// the one text writer the subset makes: a StringBuilder that each Write appends to. Its NewLine is <c>"\n"</c>, which is
/// .NET's Environment.NewLine but on Windows, where .NET's is <c>"\r\n"</c>, and a NewLine set to null, which .NET
/// takes as Environment.NewLine, writes nothing at the end of a line. After Dispose, a write throws
/// ObjectDisposedException, and ToString still gives the text, as in .NET.
/// </summary>
internal sealed class StringWriter : IDisposable
{
	private readonly StringBuilder _builder = new();
	private string _newLine = "\n";
	private bool _open = true;

	public string NewLine
	{
		get => _newLine;
		set => _newLine = value;
	}

	public void Write(char value)
	{
		EnsureOpen();
		_builder.Append(value);
	}

	public void Write(string? value)
	{
		EnsureOpen();
		if (value is not null)
			_builder.Append(value);
	}

	public void WriteLine()
	{
		EnsureOpen();
		_builder.Append(_newLine);
	}

	public void WriteLine(char value)
	{
		EnsureOpen();
		_builder.Append(value);
		_builder.Append(_newLine);
	}

	public void WriteLine(string? value)
	{
		EnsureOpen();
		if (value is not null)
			_builder.Append(value);
		_builder.Append(_newLine);
	}

	public StringBuilder GetStringBuilder() => _builder;

	public void Flush()
	{
	}

	public void Dispose() => _open = false;

	public override string ToString() => _builder.ToString();

	private void EnsureOpen()
	{
		if (!_open)
			throw new ObjectDisposedException("StringWriter");
	}
}
