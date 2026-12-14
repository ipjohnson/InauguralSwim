using System.Globalization;
using InauguralSwim.Tests.Helpers;
using InauguralSwim.Tests.Samples;

namespace InauguralSwim.Tests.Probe;

/// <summary>
/// What the transpiler's tests run in .NET and in each target: every probe gives one <c>int</c>, and a target passes
/// when it gives .NET's. It is the top unit of the tests' three, over the samples and the helpers.
/// </summary>
internal static class TranspileProbe
{
	public const int Count = 26;

	public static int Run(int index) => index switch
	{
		0 => RandomInts(1),
		1 => RandomInts(-7),
		2 => RandomBounded(42),
		3 => RandomDoubles(2026),
		4 => Words(),
		5 => Numbers(5),
		6 => Sorted(9),
		7 => Arrays(3),
		8 => Kinds(),
		9 => Lists(),
		10 => Ports(),
		11 => Delegates(),
		12 => NonFinite(),
		13 => Tables(),
		14 => Bulk(),
		15 => Sorts(),
		16 => JavaMaths(),
		17 => RandomLongs(),
		18 => Members(),
		19 => Bound(),
		20 => Formats(),
		21 => FrameworkBound(),
		22 => Clamps(),
		23 => Inheritance(),
		24 => Texts(),
		_ => Ints(),
	};

	// Doubles whose exact values are near a half of the last place, exact ties, and negatives that round to zero, and the
	// numbers of decimals each is written with.
	private static readonly double[] Amounts = [3.14159, -2.71828, 1234.5678, 1.005, 99.995, 1e-7, 42.0, 123456789.987654, 0.125, 2.5, -0.5, -0.001];
	private static readonly int[] Places = [0, 1, 2, 3, 6];

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	private static int RandomInts(int seed)
	{
		var random = new JavaRandom(seed);
		var sum = 0;
		for (var i = 0; i < 1000; i++)
			sum = Mix(sum, random.NextInt());
		return sum;
	}

	private static int RandomBounded(int seed)
	{
		var random = new JavaRandom(seed);
		var sum = 0;
		for (var i = 0; i < 1000; i++)
		{
			sum = Mix(sum, random.NextIntBounded(10));
			sum = Mix(sum, random.NextIntBounded(16));
			sum = Mix(sum, random.NextIntBounded(1 + (i * 7919) % 100000));
			sum = Mix(sum, random.NextBoolean() ? 1 : 0);
		}
		return sum;
	}

	private static int RandomDoubles(int seed)
	{
		var random = new JavaRandom(seed);
		var sum = 0;
		for (var i = 0; i < 1000; i++)
		{
			var scaled = random.NextDouble() * 67108864.0;
			var top = Math.Floor(scaled);
			sum = Mix(sum, (int)top);
			sum = Mix(sum, (int)((scaled - top) * 134217728.0));
			sum = Mix(sum, (int)(random.NextFloat() * 16777216.0));
		}
		return sum;
	}

	private static int Words()
	{
		ReadOnlySpan<char> source = "  flowchart TD;  A_1 --> B2 : the label of 42  ";
		var trimmed = SpanText.Trim(source);
		var label = SpanText.After(trimmed, ':');
		ReadOnlySpan<char> expected = "the label of 42";
		var sum = SpanText.SequenceEqual(label, expected) ? 1 : 0;
		var missing = SpanText.After(trimmed, '#');
		sum = Mix(sum, missing.Length);
		sum = Mix(sum, SpanText.IndexOf(trimmed, ';'));
		var reader = new WordReader(trimmed);
		while (reader.MoveNext())
		{
			var word = reader.Current;
			sum = Mix(sum, word.Length);
			sum = Mix(sum, SpanText.Hash(word));
		}
		return sum;
	}

	private static int Numbers(int seed)
	{
		var random = new JavaRandom(seed);
		Span<char> buffer = stackalloc char[11];
		var sum = 0;
		for (var i = 0; i < 500; i++)
		{
			var value = random.NextInt();
			if (i == 0)
				value = -2147483648;
			if (i == 1)
				value = 0;
			var written = SpanText.FormatInt(value, buffer);
			var digits = buffer.Slice(0, written);
			sum = Mix(sum, SpanText.Hash(digits));
			sum = Mix(sum, SpanText.ParseInt(digits) == value ? written : -1);
		}
		return sum;
	}

	private static int Sorted(int seed)
	{
		var random = new JavaRandom(seed);
		Span<int> items = stackalloc int[64];
		Span<int> scratch = stackalloc int[64];
		for (var i = 0; i < items.Length; i++)
			items[i] = i * 37 % 1000;
		SampleSort.Shuffle(items, random);
		SampleSort.Sort(items, scratch, SampleSort.CompareByLastDigit);
		var sum = 0;
		for (var i = 0; i < items.Length; i++)
			sum = Mix(sum, items[i]);
		return sum;
	}

	private static int Arrays(int seed)
	{
		var random = new JavaRandom(seed);
		var values = new double[32];
		for (var i = 0; i < values.Length; i++)
			values[i] = random.NextDouble();
		ReadOnlySpan<double> all = values;
		var total = SpanText.Sum(all);
		var tail = SpanText.Sum(all.Slice(16));
		var root = Math.Sqrt(total - tail);
		return Mix((int)(total * 1000000.0), (int)(root * 1000000.0));
	}

	private static int Kinds()
	{
		var sum = 0;
		for (var i = 0; i < 9; i++)
		{
			var kind = (NodeKind)i;
			sum = Mix(sum, Switches.Weight(kind));
			sum = Mix(sum, (int)Switches.Next(kind));
			sum = Mix(sum, (int)(Switches.Scale(i) * 10.0));
		}

		foreach (var kind in Switches.Kinds)
			sum = Mix(sum, (int)kind + (kind == NodeKind.ExternalPort ? 100 : 0));
		ReadOnlySpan<char> text = "a-e-x;";
		foreach (var c in text)
			sum = Mix(sum, Switches.Classify(c));
		var values = new int[12];
		for (var i = 0; i < values.Length; i++)
			values[i] = i * 7 - 20;
		return Mix(sum, Switches.Tally(values));
	}

	private static int Lists()
	{
		var empty = new IntList();
		var sized = new IntList(0);
		var seed = new int[5];
		for (var i = 0; i < seed.Length; i++)
			seed[i] = i * i;
		var copied = new IntList(seed, 0);
		var counted = new IntList(seed, 3);
		var sum = Mix(empty.Count, sized.Count);
		sum = Mix(sum, copied.Count);
		sum = Mix(sum, counted.Count);
		for (var i = 0; i < 9; i++)
		{
			sized.Add(i * 5 - 3);
			copied.Add(i);
		}

		seed[4] = 99;
		sum = Mix(sum, sized.Sum());
		sum = Mix(sum, copied.Sum());
		sum = Mix(sum, copied.Get(4));
		return Mix(sum, sized.Get(8));
	}

	private static int Ports()
	{
		var table = new PortTable(5, 16, false, 40);
		var sum = Mix(0, table.First is null ? 1 : 0);
		table.Add("north", 12);
		table.Add("south", 7);
		table.Add("east", 22);
		table.Add("west", 31);
		table.Add("north", 3);
		sum = Mix(sum, table.RankOf("north"));
		sum = Mix(sum, table.RankOf("up"));
		sum = Mix(sum, table.CountOther("north"));
		sum = Mix(sum, table.EmptyBuckets());
		var first = table.First;
		sum = Mix(sum, first is not null ? first.Rank : -1);
		sum = Mix(sum, PortTable.SameLabel("a", "a") ? 1 : 0);
		sum = Mix(sum, PortTable.SameLabel(null, "a") ? 1 : 0);
		sum = Mix(sum, PortTable.SameLabel(null, null) ? 1 : 0);
		sum = Mix(sum, PortTable.SameLabel("north", "No" + "rth") ? 1 : 0);
		table.Clear();
		sum = Mix(sum, table.EmptyBuckets());
		return Mix(sum, table.First == null ? 1 : 0);
	}

	private static int Delegates()
	{
		var table = new PortTable(4, 4, true, 50);
		var sum = SortedBy(table.ByRank(), 1);
		sum = Mix(sum, SortedBy(table.Nearest(), 2));
		sum = Mix(sum, SortedBy(table.ByBucket(), 3));
		sum = Mix(sum, SortedBy(table.Remembered(), 4));
		IntComparison byRank = table.CompareRanks;
		return Mix(sum, byRank(3, 8));
	}

	private static int SortedBy(IntComparison comparison, int seed)
	{
		var random = new JavaRandom(seed);
		Span<int> items = stackalloc int[24];
		Span<int> scratch = stackalloc int[24];
		for (var i = 0; i < items.Length; i++)
			items[i] = random.NextIntBounded(100);
		SampleSort.Sort(items, scratch, comparison);
		var sum = 0;
		for (var i = 0; i < items.Length; i++)
			sum = Mix(sum, items[i]);
		return sum;
	}

	private static int NonFinite()
	{
		var values = new double[4];
		values[0] = -2.5;
		values[1] = 7.25;
		values[2] = 0.0;
		values[3] = 3.0;
		ReadOnlySpan<double> all = values;
		var sum = Mix(0, Extremes.Describe(Extremes.Smallest(all)));
		sum = Mix(sum, Extremes.Describe(Extremes.Largest(all)));
		sum = Mix(sum, Extremes.Describe(Extremes.Smallest(all.Slice(0, 0))));
		sum = Mix(sum, Extremes.Describe(Extremes.Largest(all.Slice(4))));
		sum = Mix(sum, Extremes.Describe(Extremes.Missing()));
		sum = Mix(sum, Extremes.Describe(-Extremes.Unbounded));
		sum = Mix(sum, Extremes.Missing() == Extremes.Missing() ? 1 : 0);
		for (var i = 0; i < values.Length; i++)
			sum = Mix(sum, Extremes.Describe(values[i]));
		for (var i = 0; i < 16; i++)
			sum = Mix(sum, Extremes.Stepped(i));
		return Mix(sum, (int)Math.Ceiling(-0.5) + Math.Sign(-0.0));
	}

	private static int Tables()
	{
		var sum = 0;
		for (var i = 0; i < 10; i++)
			sum = Mix(sum, Extremes.PrimeAt(i));
		ReadOnlySpan<char> text = "a;b,c|d";
		foreach (var c in text)
			sum = Mix(sum, Extremes.SeparatorAt(c));
		return sum;
	}

	private static int Bulk()
	{
		var list = new IntList(3);
		for (var i = 0; i < 10; i++)
			list.Add(i * 3 + 1);
		var sum = Mix(list.Count, list.Sum());
		list.ShiftRight(2);
		sum = Mix(sum, list.Sum());
		list.FillRange(1, 3, -4);
		sum = Mix(sum, list.Sum());
		list.ClearFrom(7);
		sum = Mix(sum, list.Sum());
		Span<int> work = stackalloc int[16];
		work.Fill(7);
		work.Slice(3, 4).Clear();
		list.CopyInto(work.Slice(5));
		for (var i = 0; i < work.Length; i++)
			sum = Mix(sum, work[i]);
		list.FillAll(2);
		sum = Mix(sum, list.Sum());
		list.Reset();
		sum = Mix(sum, list.Count);
		ReadOnlySpan<char> word = "layered";
		Span<char> buffer = stackalloc char[10];
		buffer.Fill('*');
		word.CopyTo(buffer.Slice(2));
		buffer.Slice(0, 1).Clear();
		sum = Mix(sum, SpanText.Hash(buffer));
		var weights = new double[5];
		Array.Fill(weights, 0.25);
		weights.AsSpan(1, 2).Fill(1.5);
		var copy = new double[6];
		weights.CopyTo(copy, 1);
		Array.Clear(copy, 0, 2);
		ReadOnlySpan<double> all = copy;
		return Mix(sum, (int)(SpanText.Sum(all) * 100.0));
	}

	/// <summary>The comparisons StableSort asks through SortScratch, and the orders it leaves, for a total and a cyclic order.</summary>
	private static int Sorts()
	{
		var scratch = new SortScratch();
		var random = new JavaRandom(11);
		var sum = 0;
		for (var length = 0; length < 70; length += 3)
		{
			var keys = new int[length];
			for (var i = 0; i < length; i++)
				keys[i] = random.NextIntBounded(1 + length / 2);
			for (var cyclic = 0; cyclic < 2; cyclic++)
			{
				var asked = new AskedComparisons(keys);
				var ids = new int[length];
				for (var i = 0; i < length; i++)
					ids[i] = i;
				IntComparison compare = asked.ByKey;
				if (cyclic == 1)
					compare = asked.ByCycle;
				scratch.Sort(ids, compare);
				sum = Mix(sum, asked.Sum);
				for (var i = 0; i < length; i++)
					sum = Mix(sum, ids[i]);
			}
		}

		return Mix(sum, scratch.SortLength);
	}

	private static int JavaMaths()
	{
		var values = new double[15];
		values[0] = -2.5;
		values[1] = -1.5;
		values[2] = -0.5;
		values[3] = -0.2;
		values[4] = 0.0;
		values[5] = 0.49999999999999994;
		values[6] = 0.5;
		values[7] = 1.5;
		values[8] = 2.5;
		values[9] = 3.7;
		values[10] = -3.7;
		values[11] = -values[4];
		values[12] = double.NaN;
		values[13] = double.PositiveInfinity;
		values[14] = double.NegativeInfinity;
		var sum = 0;
		for (var i = 0; i < values.Length; i++)
		{
			var value = values[i];
			if (i < 12)
				sum = Mix(sum, Code(JavaMath.Round(value)));
			sum = Mix(sum, Code(JavaMath.Signum(value)));
			sum = Mix(sum, Code(JavaMath.Abs(value)));
			sum = Mix(sum, Code(JavaMath.Floor(value)));
			sum = Mix(sum, Code(JavaMath.Ceil(value)));
			sum = Mix(sum, Code(JavaMath.Sqrt(value)));
			for (var j = 0; j < values.Length; j++)
			{
				sum = Mix(sum, JavaMath.Compare(value, values[j]));
				sum = Mix(sum, Code(JavaMath.Max(value, values[j])));
				sum = Mix(sum, Code(JavaMath.Min(value, values[j])));
			}
		}

		sum = Mix(sum, JavaMath.MaxInt(-3, 2) + JavaMath.MinInt(-3, 2) * 10 + JavaMath.AbsInt(-7) * 100);
		return Mix(sum, JavaMath.CompareInt(-2147483648, 2147483647) + JavaMath.CompareInt(4, 4) * 3);
	}

	/// <summary>A double as an int that tells the zeros, NaN and the infinities apart.</summary>
	private static int Code(double value)
	{
		if (double.IsNaN(value))
			return 7777777;
		if (value == double.PositiveInfinity)
			return 8888888;
		if (value == double.NegativeInfinity)
			return -8888888;
		if (value == 0.0)
			return 1.0 / value > 0.0 ? 0 : -9999999;
		return (int)Math.Floor(value * 1024.0);
	}

	/// <summary>The native FixedText, which each target writes by hand, and PriceText, which the targets transpile over it.</summary>
	private static int Formats()
	{
		var sum = 0;
		for (var p = 0; p < Places.Length; p++)
		{
			var text = new FixedText(Places[p]);
			sum = Mix(sum, text.Digits);
			for (var a = 0; a < Amounts.Length; a++)
				sum = MixText(sum, text.Format(Amounts[a]));
		}

		for (var cents = -250; cents <= 250; cents += 125)
		{
			var price = PriceText.ToString(cents);
			sum = MixText(sum, price);
			sum = Mix(sum, price.Length);
		}

		return sum;
	}

	private static int MixText(int sum, string text)
	{
		for (var i = 0; i < text.Length; i++)
			sum = Mix(sum, text[i]);
		return sum;
	}

	/// <summary>ELK's use of java.util.Random: nextLong from the root graph's Random, then setSeed of it before each try.</summary>
	private static int RandomLongs()
	{
		var sum = 0;
		for (var seed = 1; seed < 10; seed++)
		{
			var random = new JavaRandom(seed);
			for (var i = 0; i < 100; i++)
			{
				var value = random.NextLong();
				sum = Mix(sum, value.High);
				sum = Mix(sum, value.Low);
				if (i % 3 == 0)
					random.SetSeedLong(value);
				sum = Mix(sum, random.NextBoolean() ? 1 : 0);
				sum = Mix(sum, random.NextIntBounded(1000));
			}
		}

		var fixedSeed = new JavaRandom(1);
		fixedSeed.SetSeedLong(new JavaLong(-2147483648, 0));
		sum = Mix(sum, fixedSeed.NextInt());
		fixedSeed.SetSeedLong(new JavaLong(-1, -1));
		sum = Mix(sum, fixedSeed.NextInt());
		fixedSeed.SetSeedLong(new JavaLong(305419896, -1698898192));
		return Mix(sum, fixedSeed.NextInt());
	}

	/// <summary>
	/// Accounts and the ledger: auto-properties, object initializers, a named argument, out parameters, overloads, a
	/// constructor that calls another, a nested type and arrays with elements.
	/// </summary>
	private static int Members()
	{
		var savings = new Account("savings") { Balance = 50 };
		Account checking = new("checking", limit: 20) { Balance = 5, Opened = 2 };
		var sum = Mix(savings.Limit, savings.Opened);
		sum = Mix(sum, checking.Limit + checking.Opened * 1000);
		checking.Limit = -5;
		sum = Mix(sum, checking.Limit);
		checking.Limit = 30;
		if (checking.TryWithdraw(20, out var left))
			sum = Mix(sum, left);
		sum = Mix(sum, savings.TryWithdraw(500, out left) ? 1 : 0);
		sum = Mix(sum, left);
		sum = Mix(sum, checking.Moves + savings.Moves * 10);
		sum = Mix(sum, checking.Next is null ? 1 : 0);
		savings.Next = checking;
		sum = Mix(sum, savings.Next.Balance);
		var entry = savings.Post(7);
		sum = Mix(sum, entry.Amount + entry.Weight);
		var credited = savings.Post(9, credit: true);
		sum = Mix(sum, credited.Amount * 100 + credited.Note.Length);
		sum = Mix(sum, savings.Last.Amount);
		var doubled = Ledger.Twice(savings.Post(4, "fee"));
		sum = Mix(sum, doubled.Weight);
		sum = Mix(sum, Ledger.Scale(4));
		sum = Mix(sum, (int)(Ledger.Scale(3.0) * 10.0));
		sum = Mix(sum, Ledger.Scale(4, by: 5));
		sum = Mix(sum, Ledger.TryFirstDigit("ab7c", out var digit) ? digit : -2);
		sum = Mix(sum, Ledger.TryFirstDigit("abc", out digit) ? digit : digit * 10);
		sum = Mix(sum, Ledger.TryParseDigit('4', out _) ? 1 : 0);
		Account[] accounts = [savings, checking, new Account("spare", 0)];
		int[] weights = [3, 1, 4];
		sum = Mix(sum, Ledger.Total(accounts) * weights[2]);
		if (Ledger.TryFind(accounts, "spare", out var found) && found is not null)
			sum = Mix(sum, found.Limit + found.Opened);
		sum = Mix(sum, Ledger.TryFind(accounts, "none", out found) ? 1 : 0);
		sum = Mix(sum, Ledger.Open("cash", 12).Balance);
		sum = Mix(sum, new Account("temp", 7).Limit);
		return Mix(sum, new[] { 1, 2, weights[0] + 2 }[2]);
	}

	/// <summary>Calls of members with a binding, which each target writes as its own expression.</summary>
	private static int Bound()
	{
		var label = new Label("flow");
		var sum = Mix(0, Bits.LeadingZeros(1));
		sum = Mix(sum, Bits.LeadingZeros(-1) + Bits.LeadingZeros(0) * 2);
		sum = Mix(sum, Bits.LeadingZeros(label.Text.Length << 20) * Math.Max(2, 3));

		// Square writes its argument twice, so a call of Next is read once into a local.
		var squared = Bits.Square(label.Next());
		sum = Mix(sum, squared);
		sum = Mix(sum, Bits.Square(label.Next() + 2));
		sum = Mix(sum, label.Reads);
		sum = Mix(sum, (int)(Bits.Pi * 1000000.0));
		sum = Mix(sum, label.Upper() == "FLOW" ? 1 : 0);
		sum = Mix(sum, new Label("Swim").Upper().Length);
		return Mix(sum, (int)Math.Floor(Bits.Pi));
	}

	private static int FrameworkBound()
	{
		var sum = 0;
		for (var i = -6; i <= 10; i++)
			sum = Mix(sum, Framework.Clamped(i));
		var joined = Framework.Joined([3, -12, 40]);
		sum = Mix(sum, joined.Length);
		sum = Mix(sum, joined == "3, -12, 40" ? 1 : 0);
		sum = Mix(sum, Framework.Joined([]).Length);

		// A half rounds to the even neighbour, and 2.675 is a little under its half in a double.
		double[] values = [2.5, 3.5, -2.5, 0.125, 2.675, 1.005, -0.0049, 12345.6789, 0.1 + 0.2];
		for (var digits = 0; digits <= 4; digits++)
		{
			for (var i = 0; i < values.Length; i++)
				sum = Mix(sum, (int)(Framework.Rounded(values[i], digits) * 100000.0));
		}

		return Mix(sum, Framework.Rounded(1e17 + 0.5, 2) == 1e17 + 0.5 ? 1 : 0);
	}

	/// <summary>
	/// Math.Clamp of int and of double for each value and pair of bounds in order, which the feature math_clamp of C# writes
	/// and Dart's own clamp writes of int. NaN, -0.0 and the infinities are kept as .NET keeps them.
	/// </summary>
	private static int Clamps()
	{
		int[] ints = [int.MinValue, -7, 0, 3, 9, int.MaxValue];
		var sum = 0;
		for (var i = 0; i < ints.Length; i++)
		{
			for (var j = 0; j < ints.Length; j++)
			{
				for (var k = j; k < ints.Length; k++)
					sum = Mix(sum, Framework.ClampedBetween(ints[i], ints[j], ints[k]));
			}
		}

		double[] doubles = [double.NegativeInfinity, -2.5, -0.0, 0.0, 0.5, 3.0, double.PositiveInfinity, double.NaN];
		for (var i = 0; i < doubles.Length; i++)
		{
			for (var j = 0; j < doubles.Length; j++)
			{
				for (var k = 0; k < doubles.Length; k++)
				{
					if (!(doubles[j] > doubles[k]))
						sum = Mix(sum, ClampCode(Framework.ClampedBetween(doubles[i], doubles[j], doubles[k])));
				}
			}
		}

		return sum;
	}

	/// <summary>CsvText's strings, built, searched, split, joined and parsed, each mixed in by its units.</summary>
	private static int Texts()
	{
		var sum = MixText(0, CsvText.Row("ada", 36, 'x', true));
		sum = MixText(sum, CsvText.Row("", -2, '`', false));
		sum = MixText(sum, CsvText.Mixed(7, 'm', false, null));
		sum = MixText(sum, CsvText.Mixed(-12, '0', true, "may"));
		sum = Mix(sum, CsvText.SumOf("a, 1 ,x\nb,\t-20\n\nc,+300 , z\nd,4x\ne,2147483648\nf", 1));
		sum = Mix(sum, CsvText.SumOf("", 0));
		var line = "name=ada;age=36;;city=;x";
		sum = MixText(sum, CsvText.ValueOf(line, "age") ?? "missing");
		sum = MixText(sum, CsvText.ValueOf(line, "city") ?? "missing");
		sum = MixText(sum, CsvText.ValueOf(line, "zip") ?? "missing");
		sum = Mix(sum, CsvText.Searches("bananas"));
		sum = Mix(sum, CsvText.Searches(""));
		sum = Mix(sum, CsvText.Searches("an"));
		sum = MixText(sum, CsvText.Rejoined(" a ,b,, c\u0085 ,\u00A0d\uFEFF ", ','));
		sum = MixText(sum, CsvText.Rejoined("", ';'));
		sum = MixText(sum, CsvText.Rejoined(";;", ';'));
		sum = MixText(sum, CsvText.Holes("-"));
		sum = MixText(sum, CsvText.Holes(null));
		string[] words = ["a", "an", "the", "", "four", "The"];
		for (var i = 0; i < words.Length; i++)
		{
			sum = Mix(sum, CsvText.Weight(words[i]));
			sum = MixText(sum, CsvText.Describe(words[i]));
		}

		sum = MixText(sum, CsvText.Describe(null));
		sum = MixText(sum, CsvText.Describe("y"));
		var first = new Tag("first");
		var second = new Tag(null);
		first.Next = second;
		sum = MixText(sum, CsvText.Lookup(first, "  padded "));
		sum = MixText(sum, CsvText.Lookup(second, null));
		sum = MixText(sum, CsvText.Lookup(null, ""));
		second.Next = first;
		sum = MixText(sum, CsvText.Lookup(second, "x"));
		sum = MixText(sum, CsvText.Reversed("stressed"));
		sum = MixText(sum, CsvText.Reversed("a\uD83D\uDE00b"));
		sum = MixText(sum, CsvText.Listed([3, -12, 40]));
		return MixText(sum, CsvText.Listed([]));
	}

	/// <summary>The text of ints and int.Parse and int.TryParse of text, which only the digits 0 to 9 and .NET's white space parse.</summary>
	private static int Ints()
	{
		int[] values = [0, 7, -7, 10, -2147483648, 2147483647, 1000000];
		var sum = 0;
		for (var i = 0; i < values.Length; i++)
		{
			var text = values[i].ToString();
			sum = MixText(sum, text);
			sum = Mix(sum, int.Parse(text) == values[i] ? 1 : 0);
			sum = Mix(sum, int.Parse(text, CultureInfo.InvariantCulture) == values[i] ? 1 : 0);
			sum = MixText(sum, values[i].ToString(CultureInfo.InvariantCulture));
		}

		string?[] inputs =
		[
			"0", "-0", "+7", " 42 ", "\t-13\n", "\r\v\f9\u000B", "2147483647", "2147483648", "-2147483648", "-2147483649", "007", "  -000123",
			"", " ", "-", "+", "+-1", "- 1", "1 2", "12a", "0x10", "1e3", "1,000", "1_000", "\u0663", "\u00A012", "12\u00A0", "5\0", "5 \0\0", "5\0 ",
			"99999999999", "99999999999x", "\uFF11", "1.0", null,
		];
		for (var i = 0; i < inputs.Length; i++)
		{
			var parsed = int.TryParse(inputs[i], out var value);
			sum = Mix(sum, parsed ? 1 : 0);
			sum = Mix(sum, value);
			if (int.TryParse(inputs[i], CultureInfo.InvariantCulture, out var invariant) != parsed || invariant != value)
				sum = Mix(sum, -1);
			if (parsed)
				sum = Mix(sum, unchecked(int.Parse(inputs[i]!) + int.Parse(inputs[i]!, CultureInfo.InvariantCulture)));
		}

		return sum;
	}

	/// <summary>A double as an int that tells NaN, -0.0, 0.0 and the infinities apart.</summary>
	private static int ClampCode(double value)
	{
		if (double.IsNaN(value))
			return 1;
		if (value == 0.0)
			return 1.0 / value < 0.0 ? 2 : 3;
		if (value > 1e9)
			return 4;
		if (value < -1e9)
			return 5;
		return (int)(value * 1000.0) * 8 + 6;
	}

	/// <summary>
	/// Shapes through their interface and their abstract base: overrides, base calls, a virtual property with a setter,
	/// overloads of a virtual method, type tests, patterns, as and casts, and a constructor that calls its base's
	/// without base().
	/// </summary>
	private static int Inheritance()
	{
		IShape[] shapes = [new Rect(2, 3), new Square(4), new Circle(2), new Dot()];
		var sum = Shapes.Total(shapes);
		foreach (var shape in shapes)
		{
			shape.Label = 5;
			sum = Mix(sum, shape.Label);
			sum = Mix(sum, Shapes.Corners(shape));
			sum = Mix(sum, Shapes.Radius(shape));
			sum = Mix(sum, Shapes.IsRound(shape) ? 1 : 0);
			if (shape is Shape based)
			{
				based.Move(3);
				based.Move(1, 2);
				sum = Mix(sum, based.Weight + based.X * 100);
				sum = Mix(sum, based.Fit(12) + based.Fit(3, 4) * 7);
				sum = Mix(sum, Shapes.Weigh(shape));
				sum = Mix(sum, Shapes.Side(based));
			}
		}

		ICornered cornered = new Square(5);
		sum = Mix(sum, cornered.Corners + cornered.Area());
		var counter = new Counter();
		Counter doubler = new Doubler(3);
		sum = Mix(sum, counter.Next() + doubler.Next() * 10 + doubler.Next() * 100);
		return Mix(sum, doubler.Count);
	}
}

/// <summary>Comparers that mix each comparison they are asked into a sum, so a probe sees the order of the comparisons.</summary>
internal sealed class AskedComparisons
{
	private readonly int[] _keys;
	private int _sum;

	public AskedComparisons(int[] keys)
	{
		_keys = keys;
	}

	public int Sum => _sum;

	public int ByKey(int left, int right)
	{
		_sum = unchecked(_sum * 31 + left * 1000 + right);
		return _keys[left] - _keys[right];
	}

	/// <summary>The keys modulo 3 as a cycle, 0 before 1 before 2 before 0, which is not a total order.</summary>
	public int ByCycle(int left, int right)
	{
		_sum = unchecked(_sum * 31 + left * 1000 + right);
		var a = _keys[left] % 3;
		var b = _keys[right] % 3;
		return a == b ? 0 : (a + 1) % 3 == b ? -1 : 1;
	}
}
