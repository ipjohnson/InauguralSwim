namespace InauguralSwim.Tests;

public sealed partial class TranspileTests
{
	/// <summary>&amp;, | and ^ of bools and their compound assignments, as docs/subset.md gives their lowering to each target.</summary>
	[VerifyTest]
	public void BoolOperatorsAreWrittenAsTheSubsetGivesThem()
	{
		var result = Subset();

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var ts = result.Files["ts"]["src/samples/Flags.ts"];
		var dart = result.Files["dart"]["lib/src/samples/flags.dart"];
		var java = result.Files["java"]["src/main/java/example/swim/samples/Flags.java"];

		// TypeScript evaluates a right with a side effect on either branch of a conditional, and ^ is !==.
		ts.Should().Contain("or = or ? (this.next(b) || true) : this.next(b);");
		ts.Should().Contain("and = and ? this.next(b) : (this.next(b) && false);");
		ts.Should().Contain("xor = xor !== this.next(b);");
		ts.Should().Contain("(((a ? (this.next(b) || true) : this.next(b)) === true) ? 1 : 0)");
		ts.Should().Contain("(((a ? this.next(b) : (this.next(b) && false)) === true) ? 1 : 0)");
		ts.Should().Contain("(((a !== this.next(b)) === true) ? 1 : 0)");

		// A right without a side effect is the right of && or ||, and an assignment whose value is read stays one.
		ts.Should().Contain("let all: boolean = (a && b) && c;");
		ts.Should().Contain("let any: boolean = (a || b) || c;");
		ts.Should().Contain("let odd: boolean = (a !== b) !== c;");
		ts.Should().Contain("let read: boolean = (last = last || b) === true;");

		// The target of a compound assignment is written twice: an element, a field, a property and an element of a list.
		ts.Should().Contain("this._seen[index] = this._seen[index] ? (this.next(value) || true) : this.next(value);");
		ts.Should().Contain("this._seen[next] = this._seen[next] ? this.next(value) : (this.next(value) && false);");
		ts.Should().Contain("this.any = this.any ? (this.next(value) || true) : this.next(value);");
		ts.Should().Contain("this.dirty = this.dirty !== this.next(value);");
		ts.Should().Contain("marks[index] = marks[index] !== this.next(value);");
		foreach (var bitwise in new[] { "|=", "&=", "^=", "| this", "& this", "^ this", "a | b", "a & b", "a ^ b" })
			ts.Should().NotContain(bitwise);

		// Dart and Java have the operators of bools.
		dart.Should().Contain("or |= this.next(b);");
		dart.Should().Contain("((a & this.next(b)) == true)");
		dart.Should().Contain("bool odd = (a ^ b) ^ c;");
		dart.Should().Contain("marks[index] ^= this.next(value);");
		java.Should().Contain("xor ^= this.next(b);");
		java.Should().Contain("((a | this.next(b)) == true)");
		java.Should().Contain("boolean read = (last |= b) == true;");
		java.Should().Contain("marks.set(next, marks.get(next) & this.next(!value));");
	}

	[VerifyTest]
	public void BoolOperatorsAreRewrittenOnlyForATargetWithoutThem()
	{
		var rewriting = Pass.All.OfType<BoolOperatorsAsLogical>().Single();

		foreach (var target in Target.All)
			rewriting.Selects(target.Profile).Should().Be(target.Name == "ts", target.Name);
	}

	/// <summary>TypeScript reads the target of a compound assignment of a bool twice, so its object and its index are names.</summary>
	[VerifyTest]
	public void ACompoundAssignmentOfABoolWhoseTargetHasASideEffectIsRefusedForTypeScript()
	{
		var result = Transpile([new SourceFile(
			"Sample.cs",
			"""
			internal sealed class Holder
			{
				private readonly bool[] _items = new bool[2];
				private int _index;

				public bool Flag { get; set; }

				public Holder Self() => this;

				public int Next() => _index++;

				public void Mark(bool value)
				{
					Self().Flag |= value;
					_items[Next()] &= value;
					var index = Next();
					_items[index] ^= value;
					Flag |= value;
				}
			}
			""")]);

		result.Problems.Should().Equal(
			[
				new Problem("Sample.cs", 14, "expression", RefusedTarget),
				new Problem("Sample.cs", 15, "expression", RefusedTarget),
			]);
	}

	private const string RefusedTarget =
		"TypeScript writes a compound assignment of a bool in full, so its target is read twice. The target is a local, a parameter, or a field, a property or an element whose object and index are locals, parameters, fields, constants or elements of arrays at those.";
}
