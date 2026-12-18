// Writes src/InauguralSwim/Runtime/csharp/CharCategory.Table.cs, the table of the feature char_category, from the
// categories of .NET's CharUnicodeInfo of each code point. Run it from the repository's root with the SDK of global.json:
//
//   dotnet run tools/GenerateCharCategories.cs
//
// The table is runs of code points of one category, in order from U+0000 to U+10FFFF. Each run is one UTF-16 unit: the
// category in its low 5 bits and the run's length less one in its high 11 bits, so a longer run is written as several.
using System.Globalization;
using System.Text;

const string Path = "src/InauguralSwim/Runtime/csharp/CharCategory.Table.cs";
const int MaxRun = 2048;
const int PerLine = 16;

if (!File.Exists(Path))
{
	Console.Error.WriteLine($"Run this from the repository's root, where {Path} is.");
	return 1;
}

var units = new List<char>();
var start = 0;
while (start <= 0x10FFFF)
{
	var category = CharUnicodeInfo.GetUnicodeCategory(start);
	var end = start + 1;
	while (end <= 0x10FFFF && end - start < MaxRun && CharUnicodeInfo.GetUnicodeCategory(end) == category)
		end++;
	units.Add((char)(((end - start - 1) << 5) | (int)category));
	start = end;
}

var text = new StringBuilder();
text.Append("namespace InauguralSwim.Features;\n\n");
text.Append("// Written by tools/GenerateCharCategories.cs from the categories of .NET ").Append(Environment.Version.Major).Append('.').Append(Environment.Version.Minor).Append(". Do not edit it.\n");
text.Append("internal static partial class CharCategory\n{\n");
text.Append("\t/// <summary>The runs of the categories of the code points, ").Append(units.Count).Append(" units, as tools/GenerateCharCategories.cs gives them.</summary>\n");
text.Append("\tprivate const string Table =\n");
for (var i = 0; i < units.Count; i += PerLine)
{
	text.Append(i == 0 ? "\t\t\"" : "\t\t+ \"");
	foreach (var unit in units.Skip(i).Take(PerLine))
		text.Append("\\u").Append(((int)unit).ToString("X4", CultureInfo.InvariantCulture));
	text.Append(i + PerLine < units.Count ? "\"\n" : "\";\n");
}

text.Append("}\n");
File.WriteAllText(Path, text.ToString());
Console.WriteLine($"Wrote {units.Count} runs to {Path}.");
return 0;
