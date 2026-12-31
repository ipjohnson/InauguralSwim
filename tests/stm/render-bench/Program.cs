using System.Globalization;
using SplashTheMusical.RenderBench;

// Each line of the file of cases is a case's name, its path in the corpus and its file, with a tab between them.
foreach (var line in File.ReadLines(args[0]))
{
	var fields = line.Split('\t');
	var warmUp = double.Parse(args[1], CultureInfo.InvariantCulture);
	var timed = double.Parse(args[2], CultureInfo.InvariantCulture);
	Console.WriteLine(WholeRender.Line(fields[0], File.ReadAllText(fields[2]), warmUp, timed));
}
