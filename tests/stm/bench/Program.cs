using SplashTheMusical.Bench;

// The JIT compiled the dagre layout for the last time 1.3 seconds after its start, and 2.8 seconds on a busy machine.
const double WarmUpMilliseconds = 3000;

BenchPart[] parts = [new FlowchartLexerPart(), new DagrePart(), new CosePart(), new JsNumberPart(), new SvgWriterPart()];
foreach (var part in parts)
	Console.WriteLine(Bench.Line(part, WarmUpMilliseconds));
