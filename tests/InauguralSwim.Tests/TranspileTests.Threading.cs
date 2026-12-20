namespace InauguralSwim.Tests;

/// <summary>What of Volatile, Interlocked, lock, cancellation, TimeProvider and DateTimeOffset the subset does not take, which is refused at its line.</summary>
public sealed partial class TranspileTests
{
	/// <summary>
	/// Volatile or Interlocked of a local, of a parameter passed by value or of another object's field, of a uint or of a
	/// double for Interlocked, and a member of Interlocked that is not lowered are refused, and so are lock of a type
	/// parameter and a member of CancellationToken or DateTimeOffset that the feature does not declare.
	/// </summary>
	[VerifyTest]
	[Row("public static int Local() { var count = 0; return Interlocked.Increment(ref count); }", "call")]
	[Row("public static int OfOther(Other other) => Interlocked.Increment(ref other.Count);", "call")]
	[Row("public static int ByValue(int count) => Interlocked.Increment(ref count);", "call")]
	[Row("public static long Unsigned(Other other) => Interlocked.Increment(ref other.Total);", "call")]
	[Row("public static double Exchanged(double[] values) => Interlocked.Exchange(ref values[0], 1.0);", "call")]
	[Row("public static int Barrier() { Interlocked.MemoryBarrier(); return 0; }", "call")]
	[Row("public static void Locked<T>(T held) where T : class { lock (held) { } }", "statement")]
	[Row("public static void Registered(CancellationToken token) => token.Register(() => { });", "call")]
	[Row("public static bool Waited(CancellationToken token) => token.WaitHandle is null;", "member")]
	[Row("public static int Year(DateTimeOffset now) => now.Year;", "member")]
	public void AThreadingMemberTheSubsetDoesNotTakeIsRefusedAtItsLine(string member, string rule) => RefusedAtThirdLine(member, rule);

	/// <summary>
	/// A construction of CancellationTokenSource or OperationCanceledException whose parameters no constructor of the
	/// feature takes is refused, though the feature has a constructor of as many parameters.
	/// </summary>
	[VerifyTest]
	[Row("public static bool Timed() { using var source = new CancellationTokenSource(500); return source.IsCancellationRequested; }")]
	[Row("public static void Told() => throw new OperationCanceledException(\"text\");")]
	public void ACancellationConstructorTheFeatureDoesNotDeclareIsRefusedAtItsLine(string member) => RefusedAtThirdLine(member, "expression");

	private static void RefusedAtThirdLine(string member, string rule)
	{
		var result = Transpile([new SourceFile("Sample.cs", $"internal static class Sample\n{{\n\t{member}\n}}\n\ninternal sealed class Other\n{{\n\tpublic int Count;\n\tpublic uint Total;\n}}\n")]);

		result.Files.Should().BeEmpty();
		result.Problems.Where(problem => problem.Rule == rule && problem.Line == 3 && problem.File == "Sample.cs")
			.Should().NotBeEmpty($"{string.Join('\n', result.Problems)}");
	}

	/// <summary>
	/// TypeScript and Dart write Volatile and Interlocked as plain reads and writes and lock as its body, and Java writes
	/// each with Atomics of the feature atomics and synchronized.
	/// </summary>
	[VerifyTest]
	public void VolatileInterlockedAndLockArePlainInTypeScriptAndDartAndSynchronizedInJava()
	{
		var result = Transpile([new SourceFile("Sample.cs", """
			internal sealed class Sample
			{
				private readonly Lock _adding = new();
				private string? _made;
				private long _uses;

				public string Made()
				{
					lock (_adding)
						_uses++;
					if (Volatile.Read(ref _made) is { } made)
						return made;
					var fresh = "made";
					return Interlocked.CompareExchange(ref _made, fresh, null) ?? fresh;
				}

				public long Use() => Interlocked.Increment(ref _uses);
			}
			""")]);

		result.Problems.Should().BeEmpty();
		var ts = result.Files["ts"]["code/Sample.ts"];
		ts.Should().Contain("\t\t\tthis._adding;\n\t\t\tthis._uses++;\n");
		ts.Should().Contain("let t1_atomic: string | null = this._made;\n\t\t\tif (t1_atomic === null) {\n\t\t\t\tthis._made = fresh;\n\t\t\t}\n\t\t\treturn t1_atomic;");
		ts.Should().Contain("return this._uses = BigInt.asIntN(64, this._uses + 1n);");
		ts.Should().NotContain("Atomics");
		var dart = result.Files["dart"]["code/sample.dart"];
		dart.Should().Contain("if (identical(t1_atomic, null)) {");
		dart.Should().Contain("return this._uses = this._uses + 1;");
		var java = result.Files["java"]["swim/code/Sample.java"];
		java.Should().Contain("synchronized (this._adding) {");
		java.Should().Contain("Atomics.compareExchange(() -> this._made, held$ -> this._made = held$, fresh, null)");
		java.Should().Contain("Atomics.addLong(() -> this._uses, held$ -> this._uses = held$, 1L)");
		result.Files["java"].Keys.Any(path => path.EndsWith("runtime/Atomics.java", StringComparison.Ordinal)).Should().BeTrue();
		result.Files["ts"].Keys.Any(path => path.EndsWith("runtime/atomics.ts", StringComparison.Ordinal)).Should().BeFalse();
	}

	/// <summary>
	/// The feature cancellation_token_source reads and writes its state with Volatile, so Java's worker sees a Cancel of
	/// another thread through Atomics, which a build that uses only a source writes, and TypeScript reads a plain field.
	/// </summary>
	[VerifyTest]
	public void TheSourceOfATokenReadsItsStateThroughAtomicsInJava()
	{
		var result = Transpile([new SourceFile("Sample.cs", """
			internal static class Sample
			{
				public static bool Stopped(CancellationTokenSource source)
				{
					source.Cancel();
					return source.Token.IsCancellationRequested;
				}
			}
			""")]);

		result.Problems.Should().BeEmpty();
		var java = result.Files["java"].Single(file => file.Key.EndsWith("runtime/CancellationTokenSource.java", StringComparison.Ordinal)).Value;
		java.Should().Contain("Atomics.readBoolean(() -> this._canceled)");
		java.Should().Contain("Atomics.writeBoolean(held$ -> this._canceled = held$, true);");
		result.Files["java"].Keys.Any(path => path.EndsWith("runtime/Atomics.java", StringComparison.Ordinal)).Should().BeTrue();
		var ts = result.Files["ts"].Single(file => file.Key.EndsWith("runtime/cancellation_token_source.ts", StringComparison.Ordinal)).Value;
		ts.Should().Contain("if (this._canceled) {");
	}
}
