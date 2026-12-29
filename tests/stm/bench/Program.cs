using SplashTheMusical.Bench;

BenchPart[] parts = [new FlowchartLexerPart(), new DagrePart(), new CosePart(), new JsNumberPart(), new SvgWriterPart()];
foreach (var part in parts)
	Console.WriteLine(Bench.Line(part));
