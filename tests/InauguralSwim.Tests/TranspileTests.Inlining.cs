using System.Runtime.CompilerServices;

namespace InauguralSwim.Tests;

/// <summary>
/// Holds that no target writes a hint to inline a member, and the rule of <see cref="MarkInlined"/> for a target with
/// <see cref="Profile.InlineHints"/>, as docs/subset/what-was-measured-and-what-was-not.md gives them.
/// </summary>
public sealed partial class TranspileTests
{
	private const string InliningSource = """
		using System;

		internal abstract class Shape
		{
			public abstract int Sides { get; }

			public virtual int Doubled() => Sides * 2;
		}

		internal sealed class Square : Shape
		{
			public override int Sides => 4;

			public override int Doubled() => base.Doubled() + 0;
		}

		internal static class Sample
		{
			public static int Small(int value) => value + 1;

			public static int ShortLoop(ReadOnlySpan<char> text)
			{
				var i = 0;
				while (i < text.Length && text[i] == ' ')
				{
					i++;
				}

				return i;
			}

			public static int LongLoop(int a, int b)
			{
				var sum = 0;
				for (var i = 0; i < a; i++)
				{
					sum += (i * a) + (i * b) - (a * b) + (i * 3) + (i * 5) + (i * 7) + (a * 11) + (b * 13);
				}

				return sum;
			}

			public static int NoLoop(int a, int b)
			{
				var sum = 0;
				var i = a - b;
				if (i < a)
				{
					sum += (i * a) + (i * b) - (a * b) + (i * 3) + (i * 5) + (i * 7) + (a * 11) + (b * 13);
				}

				return sum;
			}

			public static int LongBody(int a, int b) => NoLoop(a * 2, b) + (a * 3) + (a * 5) + (a * 7) + (a * 11) + (a * 13) + (a * 17) + (a * 19)
				+ (b * 3) + (b * 5) + (b * 7) + (b * 11) + (b * 13) + (b * 17) + (b * 19);

			public static int Recursive(int n) => n <= 1 ? 1 : n * Recursive(n - 1);

			public static int Tried(int n)
			{
				try
				{
					return Small(n);
				}
				finally
				{
					Small(n);
				}
			}

			public static int Stacked(int n)
			{
				Span<int> values = stackalloc int[4];
				values[0] = n;
				return values[0];
			}

			public static int Either(ReadOnlySpan<char> text) => ShortLoop(text) + (text.EndsWith("ab") ? 1 : 0);

			public static int All(char[] chars, bool flag) => Small(1) + LongBody(1, 2) + LongLoop(1, 2) + Recursive(3) + Tried(1) + Stacked(2) + Either("  a") + Either(chars)
				+ Either(flag ? "a".AsSpan() : chars) + new Square().Doubled();
		}
		""";

	private const string InlinePragma = "@pragma('vm:prefer-inline')";

	/// <summary>
	/// With <see cref="Profile.InlineHints"/>, Dart's pragma is on a member of up to 60 expressions and statements, or 40
	/// with a loop, the entry of a method with bodies per kind of its spans among them, and not on a longer one, one that
	/// calls itself or one with a try, which a stackalloc is.
	/// </summary>
	[VerifyTest]
	[RowSource(nameof(InliningRows))]
	public void ASmallMemberIsMarkedWithInlineHints(string file, string signature, bool isInlined)
	{
		var target = new DartTarget();
		ProfileOf(target) = target.Profile with { InlineHints = true };
		var result = Transpiler.Run([new Unit("code", [], [new SourceFile("Inlining.cs", InliningSource)])], [target]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		var dart = result.Files["dart"][file];
		dart.Should().Contain($"\t{signature}");
		dart.Contains($"\t{InlinePragma}\n\t{signature}", StringComparison.Ordinal).Should().Be(isInlined, dart);
	}

	public static readonly (string File, string Signature, bool IsInlined)[] InliningRows =
	[
		("code/sample.dart", "static int small(", true),
		("code/sample.dart", "static int shortLoopOnText(", true),
		("code/sample.dart", "static int shortLoopOnChars(", true),
		("code/sample.dart", "static int noLoop(", true),
		("code/sample.dart", "static int either(Object ", true),
		("code/sample.dart", "static int longLoop(", false),
		("code/sample.dart", "static int longBody(", false),
		("code/sample.dart", "static int recursive(", false),
		("code/sample.dart", "static int tried(", false),
		("code/sample.dart", "static int stacked(", false),
		("code/square.dart", "int doubled(", true),
		("code/shape.dart", "int get sides;", false),
		("runtime/char_span.dart", "static bool endsWithOnCharsText(", true),
	];

	/// <summary>
	/// No target writes a hint, in the units or in the runtime. V8 and the JVM inline by the calls they see run, and an
	/// executable of Dart with the pragmas crashed, as issue 236 gives.
	/// </summary>
	[VerifyTest]
	public void NoMemberCarriesAHint()
	{
		var result = Transpile([new SourceFile("Inlining.cs", InliningSource)]);

		result.Problems.Should().BeEmpty($"{string.Join('\n', result.Problems)}");
		foreach (var text in result.Files.Values.SelectMany(files => files.Values))
			text.Should().NotContain("inline");
	}

	/// <summary>The profile of a target of Dart, which no option changes.</summary>
	[UnsafeAccessor(UnsafeAccessorKind.Field, Name = "<Profile>k__BackingField")]
	private static extern ref Profile ProfileOf(DartTarget target);
}
