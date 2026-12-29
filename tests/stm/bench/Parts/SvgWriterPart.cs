using SplashTheMusical.Rendering;

namespace SplashTheMusical.Bench;

/// <summary>
/// SvgWriter writing 2,000 nodes and edges of a flowchart, each a <c>g</c> of a <c>rect</c>, a <c>text</c> and a
/// <c>path</c>, in the stylesheet output and into one buffer that the runs share.
/// </summary>
internal sealed class SvgWriterPart : BenchPart
{
	private const int Count = 2000;

	private readonly PooledBufferWriter _buffer = new();
	private readonly SvgPartElement[] _elements = Elements();

	public override string Name => "SvgWriter";

	public override int Run()
	{
		_buffer.Reset();
		Draw(new SvgWriter(_buffer, SvgOutput.Stylesheet), _elements);
		return _buffer.WrittenCount;
	}

	public override int Hash()
	{
		var hash = 17;
		foreach (var c in SvgWriter.Write(_elements, (svg, elements) => Draw(svg, elements)))
		{
			hash = unchecked((hash * 31) + c);
		}

		return hash;
	}

	private static void Draw(SvgWriter svg, SvgPartElement[] elements)
	{
		svg.StartElement("svg");
		svg.WriteAttribute("id", "bench");
		svg.WriteAttribute("viewBox", "0 0 4000 4000");
		foreach (var element in elements)
		{
			svg.StartElement("g");
			svg.WriteAttribute("class", "node default");
			svg.WriteAttribute("id", element.Id);
			svg.WriteAttribute("transform", $"translate({element.X}, {element.Y})");
			svg.StartElement("rect");
			svg.WriteAttribute("x", -element.Width / 2);
			svg.WriteAttribute("y", -20);
			svg.WriteAttribute("width", element.Width);
			svg.WriteAttribute("height", 40);
			svg.WriteAttribute("fill", "#ececff");
			svg.EndElement();
			svg.StartElement("text");
			svg.WriteAttribute("text-anchor", "middle");
			svg.WriteText(element.Label);
			svg.EndElement();
			svg.StartElement("path");
			svg.WriteAttribute("d", element.Path);
			svg.WriteAttribute("stroke-width", 1.5);
			svg.EndElement();
			svg.EndElement();
		}

		svg.EndElement();
	}

	private static SvgPartElement[] Elements()
	{
		var random = new BenchRandom(362436069);
		var elements = new SvgPartElement[Count];
		for (var i = 0; i < Count; i++)
		{
			var x = random.Next(400000) / 100.0;
			var y = random.Next(400000) / 100.0;
			var label = i % 5 == 0 ? $"Fish & chips <{i}>" : i % 7 == 0 ? $"Größe {i}" : $"Step {i}";
			var path = $"M{random.Next(900)},{random.Next(900)}L{random.Next(900)}.5,{random.Next(900)}C{random.Next(900)},{random.Next(900)},{random.Next(900)},{random.Next(900)},{random.Next(900)},{random.Next(900)}.25";
			elements[i] = new SvgPartElement($"flowchart-n{i}", x, y, 40 + random.Next(100), label, path);
		}

		return elements;
	}
}

internal sealed record SvgPartElement(string Id, double X, double Y, double Width, string Label, string Path);
