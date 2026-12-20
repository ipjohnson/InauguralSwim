// Writes src/InauguralSwim/Runtime/csharp/StringInfo.Table.cs, the table of the feature string_info, from the
// grapheme-break property that .NET's StringInfo reads for each code point. Run it from the repository's root with the
// SDK of global.json:
//
//   dotnet run tools/GenerateGraphemeBreaks.cs
//
// .NET does not make the property public. StringInfo reads it with the internal CharUnicodeInfo.GetGraphemeClusterBreakType,
// whose values are those of the internal enum GraphemeClusterBreakType: Unicode's Grapheme_Cluster_Break, with
// Extended_Pictographic as a value of its own. This program calls that method by reflection, so the table is the one of
// the .NET it runs on, and it stops when the method or its values are not those it reads.
//
// The table is runs of code points of one property, in order from U+0000 to U+10FFFF. Each run is one UTF-16 unit: the
// property in its low 4 bits and the run's length less one in its high 12 bits, so a longer run is written as several.
// A surrogate is Other, because StringInfo reads one that is not in a pair as U+FFFD, which is Other.
using System.Globalization;
using System.Reflection;
using System.Text;

const string Path = "src/InauguralSwim/Runtime/csharp/StringInfo.Table.cs";
const int MaxRun = 4096;
const int PerLine = 16;
string[] names =
[
	"Other", "CR", "LF", "Control", "Extend", "ZWJ", "Regional_Indicator", "Prepend", "SpacingMark", "L", "V", "T", "LV", "LVT",
	"Extended_Pictograph",
];

if (!File.Exists(Path))
{
	Console.Error.WriteLine($"Run this from the repository's root, where {Path} is.");
	return 1;
}

var method = typeof(CharUnicodeInfo).GetMethod("GetGraphemeClusterBreakType", BindingFlags.Static | BindingFlags.NonPublic, [typeof(Rune)]);
if (method is null || !method.ReturnType.IsEnum || !Enum.GetNames(method.ReturnType).SequenceEqual(names)
	|| names.Any(name => (int)Enum.Parse(method.ReturnType, name) != Array.IndexOf(names, name)))
{
	Console.Error.WriteLine($"The .NET {Environment.Version} this runs on has no CharUnicodeInfo.GetGraphemeClusterBreakType(Rune) of the values {string.Join(", ", names)}.");
	return 1;
}

int Property(int codePoint) => codePoint is >= 0xD800 and <= 0xDFFF ? 0 : (int)method.Invoke(null, [new Rune(codePoint)])!;

var units = new List<char>();
var start = 0;
while (start <= 0x10FFFF)
{
	var property = Property(start);
	var end = start + 1;
	while (end <= 0x10FFFF && end - start < MaxRun && Property(end) == property)
		end++;
	units.Add((char)(((end - start - 1) << 4) | property));
	start = end;
}

var text = new StringBuilder();
text.Append("namespace InauguralSwim.Features;\n\n");
text.Append("// Written by tools/GenerateGraphemeBreaks.cs from the grapheme-break property of .NET ").Append(Environment.Version.Major).Append('.').Append(Environment.Version.Minor).Append(". Do not edit it.\n");
text.Append("internal static partial class StringInfo\n{\n");
text.Append("\t/// <summary>The runs of the grapheme-break property of the code points, ").Append(units.Count).Append(" units, as tools/GenerateGraphemeBreaks.cs gives them.</summary>\n");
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
