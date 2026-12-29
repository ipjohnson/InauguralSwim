using System.Text;
using SplashTheMusical.Diagrams.Flowchart;
using SplashTheMusical.Parsing;

namespace SplashTheMusical.Bench;

/// <summary>FlowchartLexer over a flowchart of 1,500 edges, with subgraphs, classes and each kind of link and shape.</summary>
internal sealed class FlowchartLexerPart : BenchPart
{
	private const int Edges = 1500;

	private readonly string _source = Source();

	public override string Name => "FlowchartLexer";

	public override int Run()
	{
		var tokens = new PooledList<FlowchartToken>(64);
		try
		{
			Lex(ref tokens);
			return tokens.Count;
		}
		finally
		{
			tokens.Dispose();
		}
	}

	public override int Hash()
	{
		var tokens = new PooledList<FlowchartToken>(64);
		try
		{
			Lex(ref tokens);
			var hash = 17;
			for (var i = 0; i < tokens.Count; i++)
			{
				var token = tokens[i];
				hash = unchecked((((hash * 31) + (int)token.Kind) * 31) + token.Start + token.Length);
			}

			return hash;
		}
		finally
		{
			tokens.Dispose();
		}
	}

	private void Lex(ref PooledList<FlowchartToken> tokens)
	{
		var error = FlowchartLexer.Lex(_source.AsSpan(), ref tokens);
		if (error >= 0)
		{
			throw new InvalidOperationException($"The flowchart does not lex at {error}.");
		}
	}

	private static string Source()
	{
		var text = new StringBuilder();
		text.Append("flowchart TD\n");
		for (var i = 0; i < Edges; i++)
		{
			if (i % 50 == 0)
			{
				text.Append("  subgraph group").Append(i).Append(" [Group ").Append(i).Append("]\n");
			}

			var from = "n" + i;
			var to = "n" + (i + 1);
			var line = (i % 6) switch
			{
				0 => $"    {from}[Start of step {i}] --> {to}\n",
				1 => $"    {from}{{Is it ready?}} -->|Yes, go on| {to}\n",
				2 => $"    {from}(Round) -.-> {to}\n",
				3 => $"    {from}[\"A quoted label, {i}\"] ==> {to}:::hot\n",
				4 => $"    {from}((Circle)) -- a longer label --> {to}\n",
				_ => $"    {from}[(Database)] --- {to} & a{i}\n",
			};
			text.Append(line);
			if (i % 50 == 49)
			{
				text.Append("  end\n  style ").Append(from).Append(" fill:#f9f,stroke:#333,stroke-width:4px\n");
			}
		}

		text.Append("  classDef hot fill:#f96,stroke:#900\n");
		return text.ToString();
	}
}
