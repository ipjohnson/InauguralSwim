using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace InauguralSwim.Tests;

/// <summary>
/// Holds the binding files of docs/escape-hatches.md: an entry binds a member or a type of .NET by its documentation
/// comment id with the checks of the attribute Bind, an author's entry replaces the built-in one, and the assemblies of
/// swim.json's references compile with the sources. The samples run the tests' bindings.json on every target.
/// </summary>
public sealed class BindingFileTests
{
	private const string Clamp = "internal static class Sample\n{\n\tpublic static int One() => 1;\n\n\tpublic static int Clamped(int value) => int.Clamp(value, 0, 9) + Math.Abs(value);\n}\n";

	private const string Plain = "internal static class Sample\n{\n\tpublic static int One() => 1;\n}\n";

	private const string ClampBinding = """
		{
		  "M:System.Int32.Clamp(System.Int32,System.Int32,System.Int32)": {
		    "ts": { "template": "Math.min(Math.max({0}, {1}), {2})" },
		    "dart": { "template": "math.min(math.max({0}, {1}), {2})", "import": "dart:math as math" },
		    "java": { "template": "Math.min(Math.max({0}, {1}), {2})" }
		  }
		}
		""";

	private const string Vendor = """
		namespace Vendor;

		public sealed class Counter
		{
			private int _count;

			public Counter(int start)
			{
				_count = start;
			}

			public int Count => _count;

			public int Next() => ++_count;
		}

		public static class Geometry
		{
			public static int Twice(int value) => value * 2;
		}
		""";

	private const string VendorUser =
		"internal static class Sample\n{\n\tpublic static int Run()\n\t{\n\t\tvar counter = new Vendor.Counter(3);\n\t\tcounter.Next();\n\t\treturn counter.Count + Vendor.Geometry.Twice(2);\n\t}\n\n\tpublic static int Plain() => 1;\n}\n";

	private const string VendorBinding = """
		{
		  "T:Vendor.Counter": {
		    "ts": { "type": "Counter", "import": "{ Counter } from 'vendor'" },
		    "dart": { "type": "Counter", "import": "package:vendor/vendor.dart" },
		    "java": { "type": "Counter", "import": "com.vendor.Counter" }
		  },
		  "M:Vendor.Counter.#ctor(System.Int32)": {
		    "ts": { "template": "new Counter({0})", "import": "{ Counter } from 'vendor'" },
		    "dart": { "template": "Counter({0})", "import": "package:vendor/vendor.dart" },
		    "java": { "template": "new Counter({0})", "import": "com.vendor.Counter" }
		  },
		  "M:Vendor.Counter.Next": {
		    "ts": { "template": "{this}.next()" },
		    "dart": { "template": "{this}.next()" },
		    "java": { "template": "{this}.next()" }
		  },
		  "P:Vendor.Counter.Count": {
		    "ts": { "template": "{this}.count" },
		    "dart": { "template": "{this}.count" },
		    "java": { "template": "{this}.getCount()" }
		  },
		  "M:Vendor.Geometry.Twice(System.Int32)": {
		    "ts": { "template": "twice({0})", "import": "{ twice } from 'vendor'" },
		    "dart": { "template": "twice({0})", "import": "package:vendor/vendor.dart" },
		    "java": { "template": "Geometry.twice({0})", "import": "com.vendor.Geometry" }
		  }
		}
		""";

	/// <summary>A framework member transpiles with its entry on every target, and without it is refused as it was.</summary>
	[VerifyTest]
	public void AFrameworkMemberWithAnEntryTranspilesOnEveryTargetAndWithoutOneIsRefused()
	{
		var bound = Run(Clamp, [new BindingFile("bindings.json", ClampBinding)]);
		var unbound = Run(Clamp, []);

		bound.Problems.Should().BeEmpty($"{string.Join('\n', bound.Problems)}");
		bound.Files["ts"]["code/Sample.ts"].Should().Contain("return Math.min(Math.max(value, 0), 9) + Math.abs(value);");
		bound.Files["dart"]["code/sample.dart"].Should().Contain("return math.min(math.max(value, 0), 9) + value.abs();");
		bound.Files["java"]["swim/code/Sample.java"].Should().Contain("return Math.min(Math.max(value, 0), 9) + Math.abs(value);");
		Imports(bound.Files["dart"]["code.dart"]).Should().Equal(["import 'dart:math' as math;"]);
		unbound.Files.Should().BeEmpty();
		unbound.Problems.Should().Equal([new Problem("Sample.cs", 5, "call", "int.Clamp has no lowering.")]);
	}

	[VerifyTest]
	public void AnAuthorsEntryReplacesTheBuiltInOneOfItsId()
	{
		var abs = """
			{
			  "M:System.Math.Abs(System.Int32)": {
			    "ts": { "template": "abs32({0})", "import": "{ abs32 } from './abs.ts'" },
			    "dart": { "template": "{0}.abs()" },
			    "java": { "template": "StrictMath.abs({0})" }
			  }
			}
			""";

		var result = Run(Clamp, [new BindingFile("bindings.json", ClampBinding), new BindingFile("abs.json", abs)]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		result.Files["ts"]["code/Sample.ts"].Should().Contain("+ abs32(value);");
		Imports(result.Files["ts"]["code/Sample.ts"]).Should().Equal(["import { abs32 } from './abs.ts';"]);
		result.Files["java"]["swim/code/Sample.java"].Should().Contain("+ StrictMath.abs(value);");
	}

	/// <summary>
	/// A type of a referenced assembly is written as each target's type with its import, in the files that write it, and its
	/// constructor, method and getter as their templates. Without the reference the sources do not compile, and without the
	/// entries the type and the calls are refused as before.
	/// </summary>
	[VerifyTest]
	public void ATypeAndMembersOfAReferencedAssemblyAreWrittenAsTheirEntriesGiveThem()
	{
		using var assembly = new VendorAssembly();
		var plain = new SourceFile("Plain.cs", "internal static class Plain\n{\n\tpublic static int One() => Sample.Plain();\n}\n");
		var units = new[] { new Unit("code", [], [new SourceFile("Sample.cs", VendorUser), plain]) };

		var bound = Transpiler.Run(units, Target.All, [new BindingFile("vendor.json", VendorBinding)], [assembly.Path]);
		var unreferenced = Transpiler.Run(units, Target.All, [], []);
		var unbound = Transpiler.Run(units, Target.All, [], [assembly.Path]);

		bound.Problems.Should().BeEmpty($"{string.Join('\n', bound.Problems)}");
		var ts = bound.Files["ts"]["code/Sample.ts"];
		ts.Should().Contain("\t\tlet counter: Counter = new Counter(3);\n\t\tcounter.next();\n\t\treturn counter.count + twice(2);\n");
		Imports(ts).Should().Equal(["import { Counter, twice } from 'vendor';"]);
		Imports(bound.Files["ts"]["code/Plain.ts"]).Should().Equal(["import { Sample } from './Sample.ts';"]);
		bound.Files["dart"]["code/sample.dart"].Should().Contain("\t\tCounter counter = Counter(3);\n\t\tcounter.next();\n\t\treturn counter.count + twice(2);\n");
		Imports(bound.Files["dart"]["code.dart"]).Should().Equal(["import 'package:vendor/vendor.dart';"]);
		var java = bound.Files["java"]["swim/code/Sample.java"];
		java.Should().Contain("\t\tCounter counter = new Counter(3);\n\t\tcounter.next();\n\t\treturn counter.getCount() + Geometry.twice(2);\n");
		Imports(java).Should().Equal(["import com.vendor.Counter;", "import com.vendor.Geometry;"]);
		Imports(bound.Files["java"]["swim/code/Plain.java"]).Should().BeEmpty();

		unreferenced.Files.Should().BeEmpty();
		unreferenced.Problems.Should().Contain(problem => problem.Rule == "csharp" && problem.Line == 5);
		unbound.Files.Should().BeEmpty();
		unbound.Problems.Should().Contain(new Problem("Sample.cs", 5, "type", "The type Vendor.Counter has no lowering."));
		unbound.Problems.Should().Contain(new Problem("Sample.cs", 7, "call", "Vendor.Geometry.Twice has no lowering."));
	}

	/// <summary>Each problem of a binding file has the rule binding and the line of its id, or of its target for a template or an import.</summary>
	[VerifyTest]
	[RowSource(nameof(BrokenBindingFiles))]
	public void AProblemOfABindingFileIsRefusedAtItsLineWithTheRuleBinding(string json, int line, string text)
	{
		var result = Run(Plain, [new BindingFile("bindings.json", json + "\n")]);

		result.Files.Should().BeEmpty();
		result.Problems.Where(problem => problem.File == "bindings.json" && problem.Line == line && problem.Rule == "binding" && problem.Text.StartsWith(text, StringComparison.Ordinal))
			.Should().NotBeEmpty($"{string.Join('\n', result.Problems)}");
	}

	public static readonly (string Json, int Line, string Text)[] BrokenBindingFiles =
	[
		("""
			{
			  "M:System.Math.Nope(System.Double)": {}
			}
			""", 2, "M:System.Math.Nope(System.Double) matches no symbol of the compilation."),
		("""
			{
			  "M:Sample.One": { "ts": { "template": "1" } }
			}
			""", 2, "M:Sample.One is declared in the sources, where the attribute Bind binds it."),
		("""
			{
			  "M:System.Math.Cbrt(System.Double)": {
			    "ts": { "template": "Math.cbrt({0})" }
			  }
			}
			""", 2, "M:System.Math.Cbrt(System.Double) has a binding for ts and none for dart, which swim.json lists."),
		("""
			{
			  "M:System.Math.Cbrt(System.Double)": {
			    "ts": { "template": "Math.cbrt({3})" }
			  }
			}
			""", 3, "The binding of M:System.Math.Cbrt(System.Double) for ts: {3} is past the parameters, of which the member has 1."),
		("""
			{
			  "M:System.Math.Cbrt(System.Double)": {
			    "ts": { "template": "Math.cbrt({0})", "imports": "x" }
			  }
			}
			""", 3,
			"The binding of M:System.Math.Cbrt(System.Double) for ts has the key imports, which it does not take. Its keys are template, import and feature."),
		("""
			{
			  "M:System.Math.Cbrt(System.Double)": {
			    "ts": { "type": "number" }
			  }
			}
			""", 3,
			"The binding of M:System.Math.Cbrt(System.Double) for ts has the key type, which it does not take. Its keys are template, import and feature."),
		("""
			{
			  "M:System.Math.Cbrt(System.Double)": {
			    "go": { "template": "f({0})" }
			  }
			}
			""", 3, "The target go of a binding of M:System.Math.Cbrt(System.Double) is not one of ts, dart, java."),
		("""
			{
			  "M:System.Math.Cbrt(System.Double)": {
			    "dart": { "template": "f({0})", "import": "'dart:math'" }
			  }
			}
			""", 3, "The import 'dart:math' of a binding for dart is a library"),
		("""
			{
			  "M:System.Exception.ToString": {}
			}
			""", 2, "M:System.Exception.ToString has a binding, so it is not virtual, abstract or override."),
		("""
			{
			  "M:System.Text.StringBuilder.get_Capacity": {}
			}
			""", 2, "M:System.Text.StringBuilder.get_Capacity is not a method, a constructor, a property, an indexer or a type, which a binding file binds."),
		("""
			{
			  "M:System.BitConverter.Int32BitsToSingle(System.Int32)": {}
			}
			""", 2, "M:System.BitConverter.Int32BitsToSingle(System.Int32) has a binding and returns float, which has no lowering."),
		("""
			{
			  "T:System.Collections.Generic.List`1": {}
			}
			""", 2, "T:System.Collections.Generic.List`1 has a binding, so it is a class that is not generic or static."),
		("""
			{
			  "M:System.Activator.CreateInstance``1": {}
			}
			""", 2, "The method M:System.Activator.CreateInstance``1 has a binding, so it is not an extension method, and not generic unless it is a method of .NET that returns no type parameter of its own."),
		("""
			{
			  "T:System.Text.StringBuilder": {
			    "ts": { "template": "string[]" }
			  }
			}
			""", 3, "The binding of T:System.Text.StringBuilder for ts has the key template, which it does not take. Its keys are type, import and feature."),
		("""
			{
			  "F:System.Math.PI": {}
			}
			""", 2, "F:System.Math.PI is not the id of a method, a property or a type, which starts with M:, P: or T:, nor features or featureFolder."),
		("""
			{
			  "M:System.Math.Cbrt(System.Double)": {},
			  "M:System.Math.Cbrt(System.Double)": {}
			}
			""", 3, "M:System.Math.Cbrt(System.Double) is bound twice in the file, first at line 2."),
		("""
			{
			  "M:System.Math.Cbrt(System.Double)": 1
			}
			""", 2, "The entry of M:System.Math.Cbrt(System.Double) is an object with a key for each target."),
		("[]", 1, "A binding file is an object with an entry for each id it binds."),
		("""
			{
			  "M:System.Math.Cbrt(System.Double)": {
			}
			""", 4, ""),
	];

	[VerifyTest]
	public void AnIdThatTwoBindingFilesBindIsRefusedAtTheSecond()
	{
		var result = Run(Clamp, [new BindingFile("a.json", ClampBinding), new BindingFile("b.json", ClampBinding)]);

		result.Files.Should().BeEmpty();
		result.Problems.Should().Equal([new Problem("b.json", 2, "binding", "M:System.Int32.Clamp(System.Int32,System.Int32,System.Int32) is bound in a.json at line 2 too.")]);
	}

	[VerifyTest]
	public void AReferenceThatDoesNotExistIsRefused()
	{
		var missing = Path.Combine(Path.GetTempPath(), "inauguralswim-tests", "missing.dll");

		var result = Transpiler.Run([new Unit("code", [], [new SourceFile("Plain.cs", "internal static class Plain\n{\n}\n")])], Target.All, [], [missing]);

		result.Problems.Should().Equal([new Problem(missing, 0, "csharp", "The assembly that the sources reference does not exist.")]);
	}

	private static TranspileResult Run(string source, IReadOnlyList<BindingFile> files) =>
		Transpiler.Run([new Unit("code", [], [new SourceFile("Sample.cs", source)])], Target.All, files);

	private static string[] Imports(string file) => [.. file.Split('\n').Where(line => line.StartsWith("import ", StringComparison.Ordinal))];

	/// <summary>The assembly Vendor, compiled from <see cref="Vendor"/> to a folder of its own under the temporary folder.</summary>
	private sealed class VendorAssembly : IDisposable
	{
		private readonly string _folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "inauguralswim-tests", Guid.NewGuid().ToString("N"));

		public VendorAssembly()
		{
			Directory.CreateDirectory(_folder);
			var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(System.IO.Path.PathSeparator)
				.Where(path => System.IO.Path.GetFileName(path).StartsWith("System.", StringComparison.Ordinal))
				.Select(path => MetadataReference.CreateFromFile(path));
			var compilation = CSharpCompilation.Create(
				"Vendor", [CSharpSyntaxTree.ParseText(Vendor)], references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
			var emitted = compilation.Emit(Path);
			emitted.Success.Should().BeTrue(string.Join('\n', emitted.Diagnostics));
		}

		public string Path => System.IO.Path.Combine(_folder, "Vendor.dll");

		public void Dispose() => Directory.Delete(_folder, recursive: true);
	}
}
