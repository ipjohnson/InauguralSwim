using System.Globalization;
using InauguralSwim.Tests.Helpers;
using InauguralSwim.Tests.Samples;

namespace InauguralSwim.Tests.Probe;

/// <summary>
/// Probes of the transpiler's tests. A new sample does not add to them, because its probe is in its own file. A probe is a
/// public static method of a type of the samples or of this unit, with no parameters, that returns <c>int</c> and whose
/// name starts with <c>Probe</c>. The tests run each in .NET and in each target, and a target passes when it gives .NET's
/// <c>int</c> for each probe by name. This is the top unit of the tests' three, over the samples and the helpers.
/// </summary>
internal static class TranspileProbe
{
	public static int ProbeRandomInts1() => RandomInts(1);

	public static int ProbeRandomIntsMinus7() => RandomInts(-7);

	public static int ProbeRandomBounded42() => RandomBounded(42);

	public static int ProbeRandomDoubles2026() => RandomDoubles(2026);

	public static int ProbeWords() => Words();

	public static int ProbeNumbers5() => Numbers(5);

	public static int ProbeSorted9() => Sorted(9);

	public static int ProbeArrays3() => Arrays(3);

	public static int ProbeKinds() => Kinds();

	public static int ProbeLists() => Lists();

	public static int ProbePorts() => Ports();

	public static int ProbeDelegates() => Delegates();

	public static int ProbeNonFinite() => NonFinite();

	public static int ProbeTables() => Tables();

	public static int ProbeBulk() => Bulk();

	public static int ProbeSorts() => Sorts();

	public static int ProbeJavaMaths() => JavaMaths();

	public static int ProbeRandomLongs() => RandomLongs();

	public static int ProbeMembers() => Members();

	public static int ProbeBound() => Bound();

	public static int ProbeFormats() => Formats();

	public static int ProbeFrameworkBound() => FrameworkBound();

	public static int ProbeClamps() => Clamps();

	public static int ProbeInheritance() => Inheritance();

	public static int ProbeLongs() => Longs();

	public static int ProbeRecords() => Records();

	public static int ProbeTuples() => Tuples();

	public static int ProbeNullables() => Nullables();

	public static int ProbeTexts() => Texts();

	public static int ProbeInts() => Ints();

	public static int ProbeFlows() => Flows();

	public static int ProbeGeneric() => Generic();

	public static int ProbeFrameworkLists() => FrameworkLists();

	public static int ProbeSpans() => Spans();

	public static int ProbeCalls() => Calls();

	public static int ProbeStructCopies() => StructCopies();

	public static int ProbeDictionaries() => Dictionaries();

	public static int ProbeBools() => Bools();

	public static int ProbeOutsAndQueues() => OutsAndQueues();

	public static int ProbeValueKeyed() => ValueKeyed();

	public static int ProbeValueKeyHashes() => ValueKeys.Hashes();

	public static int ProbeOptional() => Optional();

	public static int ProbeCasings() => Casings();

	public static int ProbeParsedNumbers() => ParsedTexts(ParsedDoubles.Numbers(), nulls: true);

	public static int ProbeParsedDigits() => ParsedTexts(ParsedDoubles.Digits());

	public static int ProbeParsedExtremes() => ParsedTexts(ParsedDoubles.Extremes());

	public static int ProbeParsedSymbols() => ParsedTexts(ParsedDoubles.Symbols());

	public static int ProbeParsedMalformed() => ParsedTexts(ParsedDoubles.Malformed());

	public static int ProbeParsedGrouped() => ParsedTexts(ParsedDoubles.Grouped());

	public static int ProbeParsedHalves() => ParsedHalves();

	public static int ProbeParsedWhiteSpace() => ParsedWhiteSpace();

	public static int ProbePrimaryConstructors() => PrimaryConstructors();

	public static int ProbeLayoutIdioms() => LayoutIdioms();

	public static int ProbeListMembers() => ListMembers();

	public static int ProbeStacksAndSpans() => StacksAndSpans();

	public static int ProbeIndexersAndThrows() => IndexersAndThrows();

	public static int ProbeGatherings() => Gatherings();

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

	/// <summary>long and uint: a sum past 2^53, a generator and a hash that wrap, and the operators and conversions of each.</summary>
	private static int Longs()
	{
		var total = LongMath.SumOfCubes(20000);
		var sum = Mix(0, total > LongMath.DoubleExact ? 1 : 0);
		sum = Mix(sum, LongMath.High(total));
		sum = Mix(sum, LongMath.Low(total));
		sum = Mix(sum, (int)(total % 1000000007));
		sum = Mix(sum, (int)(total / 4000000000000L));
		sum = Mix(sum, (int)(LongMath.Ratio(total, 3) / 1e9));
		var state = 42L;
		for (var i = 0; i < 100; i++)
		{
			state = LongMath.Next(state);
			sum = Mix(sum, LongMath.High(state));
			sum = Mix(sum, LongMath.Low(state));
			sum = Mix(sum, LongMath.Bits(LongMath.Fold(state)));
		}

		sum = Mix(sum, (int)LongMath.Divide(-7, 2) * 10 + (int)LongMath.Rest(-7, 3));
		sum = Mix(sum, LongMath.High(LongMath.Shifted(-3, 40)) + LongMath.Low(LongMath.Shifted(5, 67)));
		sum = Mix(sum, LongMath.High(LongMath.Truncated(-2.75e10 / 7)) + LongMath.Low(LongMath.Truncated(1e15 + 0.75)));
		sum = Mix(sum, LongMath.High(long.MinValue));
		sum = Mix(sum, LongMath.Low(long.MaxValue));
		sum = Mix(sum, LongMath.High(LongMath.Unsigned(-1)) * 10 + LongMath.Low(LongMath.Unsigned(-1)));
		ReadOnlySpan<char> word = "swim";
		sum = Mix(sum, LongMath.Bits(LongMath.Fnv(word)));
		sum = Mix(sum, LongMath.Bits(LongMath.Fnv(word.Slice(4))));
		sum = Mix(sum, LongMath.Below(3000000000u, 5) ? 1 : 0);
		sum = Mix(sum, LongMath.Below(5, 3000000000u) ? 1 : 0);
		sum = Mix(sum, LongMath.Bits(LongMath.Halve(4000000000u)));
		sum = Mix(sum, LongMath.Bits(LongMath.Spread(0x80000001u)));
		sum = Mix(sum, LongMath.Bits(LongMath.Grown(2147483000u)));
		var mixed = LongMath.Mixed(4000000000u, -5);
		sum = Mix(sum, LongMath.High(mixed) * 7 + LongMath.Low(mixed));
		uint big = 4294967295;
		double asDouble = big;
		return Mix(sum, (int)(asDouble / 1000.0));
	}

	/// <summary>Records and readonly structs compared by value, and copies made with with expressions.</summary>
	private static int Records()
	{
		var origin = new Point(0, 0);
		var a = new Point(3, -4);
		var b = origin.Moved(3, -4);
		var sum = Mix(0, a == b ? 1 : 0);
		sum = Mix(sum, a != b ? 1 : 0);
		sum = Mix(sum, a.Equals(origin) ? 1 : 0);
		var c = a with { Y = 4 };
		sum = Mix(sum, c.Manhattan * 10 + a.Manhattan);
		sum = Mix(sum, a == c ? 1 : 0);
		sum = Mix(sum, a.Y);
		Point? none = null;
		sum = Mix(sum, none is null ? 1 : 0);

		var price = new Money(9007199254740993, "EUR");
		var total = price.Plus(new Money(2, "EUR"));
		var expected = new Money(9007199254740995, "EUR");
		var dollars = expected with { Currency = "USD" };
		sum = Mix(sum, total == expected ? 1 : 0);
		sum = Mix(sum, total == dollars ? 1 : 0);
		sum = Mix(sum, LongMath.Low(total.Cents) + price.Currency.Length);

		var unit = new Interval(0.0, 1.0);
		var wide = unit.Widened(0.5);
		var shared = unit;
		sum = Mix(sum, (int)(wide.Width * 10.0));
		sum = Mix(sum, unit.Equals(new Interval(-0.0, 1.0)) ? 1 : 0);
		sum = Mix(sum, unit.Equals(wide) ? 1 : 0);
		sum = Mix(sum, shared.Equals(unit) ? 1 : 0);
		var nan = new Interval(double.NaN, 1.0);
		sum = Mix(sum, nan.Equals(new Interval(double.NaN, 1.0)) ? 1 : 0);

		var marker = new Marker("peak", a, double.NaN, null);
		var same = new Marker("peak", new Point(3, -4), double.NaN, null);
		var ranked = same with { Rank = 2 };
		sum = Mix(sum, marker == same ? 1 : 0);
		sum = Mix(sum, marker == ranked ? 1 : 0);
		sum = Mix(sum, ranked.Rank ?? -1);
		var zero = new Marker("z", origin, 0.0, 1);
		var negative = zero with { Weight = -0.0 };
		sum = Mix(sum, zero == negative ? 1 : 0);

		var settings = new Settings { Depth = 5 };
		var again = new Settings { Depth = 5 };
		var scaled = settings with { Scale = 2.5 };
		sum = Mix(sum, settings == again ? 1 : 0);
		sum = Mix(sum, settings == scaled ? 1 : 0);
		return Mix(sum, scaled.Depth * 100 + (int)(scaled.Scale * 10.0) + scaled.Mode.Length);
	}

	/// <summary>Tuples that methods return, deconstructed and read by element, tuple locals and swaps.</summary>
	private static int Tuples()
	{
		var (quotient, remainder) = Pairs.DivMod(47, 5);
		var sum = Mix(quotient, remainder);
		sum = Mix(sum, Pairs.DivMod(-47, 5).Remainder);
		int[] values = [4, -9, 17, 3];
		var range = Pairs.Range(values);
		sum = Mix(sum, range.Least * 1000 + range.Most * 10 + range.Count);
		var (_, most, _) = Pairs.Range([]);
		sum = Mix(sum, most);
		var named = Pairs.Named("swim", 5);
		sum = Mix(sum, named.Name.Length + LongMath.Low(named.Total) + LongMath.High(named.Total));
		sum = Mix(sum, Pairs.Gcd(1071, 462));
		var pair = (Left: 1, Right: 2);
		var copy = pair;
		copy.Left = 10;
		(pair.Left, pair.Right) = (pair.Right, pair.Left);
		sum = Mix(sum, pair.Left * 100 + pair.Right * 10 + copy.Left);
		pair = (7, pair.Left);
		sum = Mix(sum, pair.Left * 10 + pair.Right);
		var nearest = Pairs.Nearest(new Point(5, 5), new Point(-1, 2));
		sum = Mix(sum, nearest.Index * 100 + nearest.At.X);
		int q;
		int r;
		(q, r) = Pairs.BySeven(100);
		return Mix(sum, q * 10 + r);
	}

	/// <summary>int?, double? and bool?: HasValue, Value, GetValueOrDefault and ??, in fields, returns and locals.</summary>
	private static int Nullables()
	{
		var gauge = new Gauge();
		var sum = Mix(0, gauge.Last.HasValue ? 1 : 0);
		sum = Mix(sum, gauge.LastOr(-1));
		gauge.Record(12);
		gauge.Record(-3);
		var last = gauge.Last;
		sum = Mix(sum, last ?? 0);
		sum = Mix(sum, gauge.Reads);
		sum = Mix(sum, (int)(gauge.Scaled(4) * 10.0));
		gauge.Calibration = 2.5;
		sum = Mix(sum, (int)(gauge.Scaled(4) * 10.0));
		int[] values = [5, 8, 13];
		var found = Gauge.IndexOf(values, 13);
		var missing = Gauge.IndexOf(values, 4);
		sum = Mix(sum, found.HasValue ? found.Value : -1);
		sum = Mix(sum, missing.HasValue ? 1 : 0);
		sum = Mix(sum, missing ?? -7);
		var ratio = Gauge.Ratio(7, 2);
		sum = Mix(sum, ratio is null ? -1 : (int)(ratio.Value * 100.0));
		sum = Mix(sum, Gauge.Ratio(1, 0).HasValue ? 1 : 0);
		var order = Gauge.Order(3, 3);
		var before = Gauge.Order(2, 3);
		sum = Mix(sum, order.HasValue ? 1 : 0);
		sum = Mix(sum, before.GetValueOrDefault() ? 1 : 0);
		sum = Mix(sum, Gauge.Total(4, null) + Gauge.Total(null, 6) * 3);
		int? counted = null;
		for (var i = 0; i < 3; i++)
			counted = (counted ?? 0) + i;
		return Mix(sum, counted.GetValueOrDefault(-1));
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

	/// <summary>
	/// Flow's local functions, lambdas that change what they capture, patterns, switches with when, exceptions caught,
	/// thrown again and passed through, and using.
	/// </summary>
	private static int Flows()
	{
		var sum = Mix(0, Flow.SumOfSquares([1, 2, 3]));
		sum = Mix(sum, Flow.Digits(12345, 10) * 10 + Flow.Digits(255, 16));
		sum = Mix(sum, Flow.Counted([5, -2, 9, 12], 6));
		var draw = Flow.Counter(7);
		var other = Flow.Counter(-3);
		sum = Mix(sum, draw() * 100 + draw() * 10 + other() + draw());
		int[] values = [-5, 0, 3, 10, 99, 100, 1000, 1001];
		foreach (var value in values)
			sum = Mix(sum, Flow.Classify(value) + Flow.Steps(value) * 10);
		var text = "aZ5 ~";
		for (var i = 0; i < text.Length; i++)
			sum = Mix(sum, (Flow.IsLetter(text[i]) ? 1 : 0) + (Flow.IsNotDigit(text[i]) ? 2 : 0));
		sum = Mix(sum, Flow.Bucket(0.25) + Flow.Bucket(1.0) * 10 + Flow.Bucket(7.5) * 100);
		sum = Mix(sum, (Flow.IsShort("abc") ? 1 : 0) + (Flow.IsShort("") ? 2 : 0) + (Flow.IsShort(null) ? 4 : 0) + (Flow.IsShort("abcd") ? 8 : 0));
		sum = Mix(sum, Flow.OrZero(5) + Flow.OrZero(-5) + Flow.OrZero(null));
		IShape?[] shapes = [new Square(5), new Square(2), new Rect(3, 4), new Rect(3, 6), new Circle(2), new Circle(1), new Dot(), null, new Square(1)];
		foreach (var shape in shapes)
		{
			sum = Mix(sum, Flow.Score(shape));
			if (shape is not null)
				sum = Mix(sum, Flow.Corners(shape));
		}

		int[] log = [0, 0, 0];
		sum = Mix(sum, Flow.TryParse("1234", log));
		sum = Mix(sum, Flow.TryParse("", log));
		sum = Mix(sum, Flow.TryParse("12x4", log));
		sum = Mix(sum, log[0] * 100 + log[1] * 10 + log[2]);
		sum = MixText(sum, Flow.Problem("7a"));
		sum = MixText(sum, Flow.Problem("77"));
		int[] thrown = [0];
		sum = Mix(sum, Flow.Rethrown("98-", thrown) + Flow.Rethrown("", thrown) * 1000 + Flow.Rethrown("42", thrown) * 100000);
		sum = Mix(sum, thrown[0]);
		for (var which = 0; which < 7; which++)
			sum = Mix(sum, Flow.Guarded(which));
		sum = Mix(sum, Flow.Passed(0) * 10 + Flow.Passed(1));
		int[] ledger = [0, 0, 0];
		sum = Mix(sum, Flow.Used(ledger, 4));
		sum = Mix(sum, Flow.Used(ledger, -1));
		return Mix(sum, ledger[0] * 100 + ledger[1] * 10 + ledger[2]);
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

	/// <summary>
	/// Spans of a readonly record struct, of long and of strings: sliced, searched, returned, filled, cleared and copied,
	/// and made from an array that is not a name and from a call that returns a span inside an expression.
	/// </summary>
	private static int Spans()
	{
		var readings = SpanValues.Make(12);
		var sum = Mix(0, LongMath.Low(SpanValues.Total(readings)));
		sum = Mix(sum, LongMath.High(SpanValues.Total(readings.AsSpan(2, 5))));
		sum = Mix(sum, LongMath.Low(SpanValues.Total(readings.AsSpan()[7..])));
		sum = Mix(sum, LongMath.Low(SpanValues.Total(SpanValues.Make(6))));
		sum = Mix(sum, SpanValues.From(readings, 10).Length);
		sum = Mix(sum, LongMath.Low(SpanValues.Total(SpanValues.From(readings, 20))));
		sum = Mix(sum, SpanValues.Total(default) == 0 ? 1 : 0);
		var tail = SpanValues.From(readings, 7);
		sum = Mix(sum, tail.Length * 100 + SpanValues.Find(tail, readings[9]));
		sum = Mix(sum, SpanValues.Find(readings.AsSpan(0, 3), readings[9]));
		foreach (var reading in SpanValues.From(readings, 28))
			sum = Mix(sum, reading.At);

		Span<long> values = SpanValues.Squares(10);
		SpanValues.Sums(values[1..]);
		sum = Mix(sum, LongMath.High(SpanValues.Largest(values)));
		values.Slice(5, 3).Fill(-1L);
		values[..2].Clear();
		var copies = new long[4];
		values.Slice(6).CopyTo(copies);
		foreach (var value in values)
			sum = Mix(sum, LongMath.High(value) * 7 + LongMath.Low(value));
		foreach (var copy in copies)
			sum = Mix(sum, LongMath.Low(copy));
		ReadOnlySpan<long> none = default;
		sum = Mix(sum, none.Length + (none.IsEmpty ? 1 : 0));

		string[] words = ["one", "three", "five", "eleven"];
		sum = Mix(sum, SpanValues.Letters(words));
		return Mix(sum, SpanValues.Letters(words.AsSpan(1, 2)));
	}

	/// <summary>
	/// A generic class and generic methods used with int, double, char and bool and with classes of the sources: a generic
	/// interface and delegate, Func, Action, Predicate and Comparison, constraints, and two values that Java holds boxed
	/// compared as numbers.
	/// </summary>
	private static int Generic()
	{
		var ints = new Box<int>(1000);
		ints.Put(2000);
		ints.Put(3000);
		ints.Last += 5;
		var sum = Mix(0, ints.Value + ints.Last + ints.Changes());
		sum = Mix(sum, Generics.Pick(true, 1000, 5) == Generics.Pick(false, 5, 1000) ? 1 : 0);
		sum = Mix(sum, ints.Value == ints.Last ? 1 : 0);
		sum = Mix(sum, ints.Map(value => value / 7));
		sum = Mix(sum, (int)(ints.Map(value => value * 0.5) * 10.0));
		sum = Mix(sum, ints.Matches(value => value > 2500) ? 1 : 0);
		sum = Mix(sum, ints.Pick((a, b) => a > b ? a : b));
		sum = Mix(sum, ints.Score(5));
		var tally = new Tally();
		ints.Each(tally.Add);
		Action tick = tally.Tick;
		tick();
		sum = Mix(sum, tally.Sum);
		sum = Mix(sum, Generics.Larger(1000, 999, Generics.CompareInts));
		sum = Mix(sum, Generics.Apply(21, Generics.Twice));
		sum = Mix(sum, Generics.Apply(4, value => value * 0.25) > 0.9 ? 1 : 0);
		sum = Mix(sum, Generics.Same('x'));
		sum = Mix(sum, Generics.Pick(false, true, false) ? 1 : 0);

		var rect = new Rect(2, 3);
		var shapes = new Box<Shape>(rect);
		shapes.Put(new Circle(2));
		sum = Mix(sum, shapes.Value.Area() + shapes.Last.Area());
		sum = Mix(sum, shapes.Map(shape => shape.Area() * 2));
		sum = Mix(sum, shapes.Matches(shape => shape is Circle) ? 1 : 0);
		var picked = Generics.Pick<Shape>(false, rect, new Square(3));
		sum = Mix(sum, picked.Area());
		sum = Mix(sum, Generics.Larger<Shape>(rect, picked, (a, b) => a.Area() - b.Area()).Area());
		var boxed = new ShapeBox(new Square(4));
		boxed.Put(rect);
		sum = Mix(sum, boxed.Score(rect));
		IHolder<Shape> holder = boxed;
		sum = Mix(sum, holder.Score(new Circle(1)) + holder.Changes());
		var shelf = new Shelf(rect);
		sum = Mix(sum, Generics.Count(shelf, item => item.Width > 1));
		sum = Mix(sum, shelf.Score(new Rect(4, 5)));
		var heaviest = new Heaviest<Shape>();
		heaviest.Offer(rect);
		heaviest.Offer(new Circle(3));
		heaviest.Offer(new Square(2));
		sum = Mix(sum, heaviest.Best is null ? -1 : heaviest.Best.Area());
		var best = heaviest.Reset();
		sum = Mix(sum, (best is null ? 0 : best.Area()) + (heaviest.Best is null ? 7 : 0));
		return Mix(sum, Generics.Total(new Circle(2), () => 5));
	}

	/// <summary>Bools combined with &amp;, | and ^ and their compound assignments, whose right side counts its calls.</summary>
	private static int Bools()
	{
		var flags = new Flags();
		var sum = Mix(0, flags.Combine());
		sum = Mix(sum, flags.Calls);
		for (var i = 0; i < 8; i++)
			sum = Mix(sum, Flags.Plain((i & 1) != 0, (i & 2) != 0, (i & 4) != 0));
		List<bool> marks = [true, false, true, false];
		for (var i = 0; i < 8; i++)
			sum = Mix(sum, flags.Mark(i % 4, i % 3 == 0, marks));
		foreach (var mark in marks)
			sum = Mix(sum, mark ? 1 : 0);
		return Mix(sum, flags.Calls);
	}

	/// <summary>Structs that are not readonly, each copy changed and the original read after it.</summary>
	private static int StructCopies()
	{
		var a = new Spot { X = 1, Y = 2 };
		var b = a;
		b.Move(3, 3);
		var sum = Mix(a.Weight, b.Weight);
		var moved = Structs.Moved(a);
		sum = Mix(sum, a.Weight * 1000 + moved.Weight);
		Structs.Shift(ref a);
		sum = Mix(sum, a.X);
		sum = Mix(sum, Structs.Unpacked(a));
		sum = Mix(sum, Structs.Listed(a));

		var walk = new Walk();
		walk.Advance(2);
		var saved = walk;
		walk.Advance(3);
		sum = Mix(sum, saved.Total * 1000 + walk.Total);
		sum = Mix(sum, saved.At.X * 100 + walk.At.X);
		sum = Mix(sum, Structs.Run(walk, 4));
		sum = Mix(sum, walk.Total);
		IStepper boxed = walk;
		boxed.Advance(10);
		sum = Mix(sum, walk.Total * 1000 + boxed.Total);

		var trail = new Trail();
		trail.Record(b);
		b.Move(1, 1);
		sum = Mix(sum, trail.Last.Weight * 1000 + b.Weight);
		var last = trail.Last;
		last.Move(9, 9);
		sum = Mix(sum, trail.Last.Weight);
		trail.Nudge(0);
		var kept = trail.At(0);
		kept.Move(20, 20);
		sum = Mix(sum, trail.At(0).Weight * 1000 + kept.Weight);
		sum = Mix(sum, trail.Start());

		var spots = new Spot[2];
		spots[1].Move(4, 5);
		var second = spots[1];
		second.Move(1, 1);
		sum = Mix(sum, Structs.Sum(spots) * 1000 + second.Weight);
		Spot[] listed = [a, b];
		a.Move(1, 1);
		listed[1].Move(2, 2);
		sum = Mix(sum, listed[0].Weight * 1000 + a.Weight);
		sum = Mix(sum, listed[1].Weight * 1000 + b.Weight);

		Spot zero = default;
		Spot assigned;
		assigned.X = 7;
		assigned.Y = 8;
		return Mix(sum, zero.Weight * 1000 + assigned.Weight);
	}

	/// <summary>
	/// List of ints and of a class of the sources: filled, sorted with a comparison, searched and enumerated, through its
	/// interfaces too, and arrays of arrays.
	/// </summary>
	private static int FrameworkLists()
	{
		var squares = ListWork.Squares(10);
		var sum = Mix(squares.Count, ListWork.Sum(squares));
		List<int> picked = [5, -3, 12, 7, 5, 0];
		picked.AddRange(squares);
		picked.Insert(2, 99);
		picked.RemoveAt(0);
		picked.Sort((a, b) => a - b);
		sum = Mix(sum, ListWork.Weighted(picked));
		picked.Sort(ListWork.CompareDescending);
		sum = Mix(sum, ListWork.Weighted(picked));
		sum = Mix(sum, picked.IndexOf(12) * 100 + picked.IndexOf(1000));
		sum = Mix(sum, (picked.Contains(49) ? 10 : 0) + (picked.Contains(50) ? 1 : 0));
		sum = Mix(sum, picked[picked.Count - 2] == picked[picked.Count - 1] ? 1 : 0);
		picked[0] = picked[1] + 1000;
		picked[2] += 7;
		picked[3]++;
		picked.Reverse();
		ListWork.Rotate(picked);
		sum = Mix(sum, ListWork.Weighted(picked));
		sum = Mix(sum, ListWork.Weighted(ListWork.Counts(picked)));
		var array = picked.ToArray();
		sum = Mix(sum, array.Length * 1000 + array[0] + ListWork.Last(picked));
		var copy = new List<int>(picked);
		picked.AddRange(picked);
		sum = Mix(sum, picked.Count);
		picked.Clear();
		sum = Mix(sum, picked.Count * 100 + copy.Count + ListWork.Sum([1, 2, 3]));

		List<Racer> racers = [new Racer("ada", 7, 61), new Racer("bo", 2, 64), new Racer("cy", 9, 61)];
		racers.Add(new Racer("lin", 3, 58));
		racers.Insert(1, new Racer("max", 5, 70));
		racers.Sort(ListWork.ByLap);
		foreach (var racer in racers)
			sum = Mix(sum, racer.Number * 100 + racer.Lap);
		var found = ListWork.Find(racers, "lin");
		sum = Mix(sum, found is null ? -1 : racers.IndexOf(found));
		sum = Mix(sum, racers.Contains(new Racer("ada", 7, 61)) ? 1 : 0);
		racers[0].Lap += 10;
		racers.Sort((a, b) => b.Number - a.Number);
		IList<Racer> view = racers;
		view.RemoveAt(view.Count - 1);
		sum = Mix(sum, view.Count * 100 + view[0].Number + ListWork.Last(racers).Number);
		var names = new List<string>();
		foreach (var racer in view)
			names.Add(racer.Name);
		sum = Mix(sum, names.IndexOf("lin") * 10 + (names.Contains("bo") ? 1 : 0));
		var fastest = racers.ToArray();
		sum = Mix(sum, fastest.Length * 100 + fastest[0]!.Lap);
		var standings = new Standings();
		foreach (var racer in racers)
			standings.Enter(racer);
		sum = Mix(sum, standings.Racers.Count * 100 + (standings.Leader is null ? -1 : standings.Leader.Number));

		List<List<int>> rows = [[1, 2], [], [3]];
		rows[1].Add(4);
		foreach (var row in rows)
			sum = Mix(sum, row.Count * 10 + ListWork.Sum(row));
		var triangle = ListWork.Triangle(7);
		foreach (var line in triangle)
			sum = Mix(sum, ListWork.Weighted(new List<int>(line.Length)) + line[line.Length / 2]);
		List<int> times = [61, 64];
		var laps = new Laps("ada", times);
		var same = new Laps("ada", times);
		var copied = new Laps("ada", [61, 64]);
		sum = Mix(sum, (laps == same ? 10 : 0) + (laps == copied ? 1 : 0));
		Array.Clear(triangle);
		triangle[0] = [5, 6];
		sum = Mix(sum, triangle[0][1]);
		int[][] grid = [[1, 2, 3], [4]];
		string[][] words = [["a", "b"], ["c"]];
		return Mix(sum, grid[0][2] * 100 + grid[1].Length * 10 + words[1][0]!.Length);
	}

	/// <summary>
	/// Dictionaries and sets enumerated in the order of insertion, a missing key that throws KeyNotFoundException, Add of a
	/// key twice that throws ArgumentException, and a set and a dictionary of objects by their references.
	/// </summary>
	private static int Dictionaries()
	{
		var counts = DictionaryWork.Count(["the", "cat", "the", "hat", "a", "cat", "the"]);
		var sum = Mix(counts.Count, DictionaryWork.Weighted(counts));
		sum = MixText(sum, DictionaryWork.Listed(counts));
		sum = Mix(sum, DictionaryWork.ReadOnly(counts));
		sum = Mix(sum, DictionaryWork.Missing(counts, "dog"));
		sum = Mix(sum, DictionaryWork.Missing(counts, "cat"));
		sum = Mix(sum, DictionaryWork.Twice(counts, "dog"));
		sum = Mix(sum, DictionaryWork.Twice(counts, "the"));
		sum = MixText(sum, DictionaryWork.Listed(counts));
		sum = Mix(sum, counts.Count);
		counts.Clear();
		sum = Mix(sum, counts.Count + DictionaryWork.Missing(counts, "a"));
		sum = Mix(sum, DictionaryWork.Compound("mississippi"));
		sum = Mix(sum, DictionaryWork.Sets([4, 3, 4, 9, 1], 3));
		sum = Mix(sum, DictionaryWork.ByReference());
		sum = Mix(sum, DictionaryWork.Suits([Suit.Hearts, Suit.Clubs, Suit.Hearts, Suit.Spades, Suit.Clubs]));
		sum = Mix(sum, DictionaryWork.Nested());
		sum = Mix(sum, DictionaryWork.Records());

		var roster = new Roster();
		sum = Mix(sum, roster.Enter(new Racer("ada", 7, 61)) ? 1 : 0);
		sum = Mix(sum, roster.Enter(new Racer("bo", 2, 64)) ? 1 : 0);
		sum = Mix(sum, roster.Enter(new Racer("ada", 9, 70)) ? 1 : 0);
		var found = roster.Find(2);
		var lost = roster.Find(9);
		sum = Mix(sum, roster.Count * 100 + (found is null ? -1 : found.Lap) + (lost is null ? 7 : 0));
		foreach (var number in roster.ByNumber.Keys)
			sum = Mix(sum, number);
		return Mix(sum, roster.ByNumber[7].Lap);
	}

	/// <summary>
	/// Out values of a string, a long, a list, an array, a readonly struct, a dictionary and a type parameter, a queue that
	/// grows as a ring, and an OrderedDictionary and a dictionary and a set made with the ordinal comparer.
	/// </summary>
	private static int OutsAndQueues()
	{
		var sum = OutValues.Run();
		int[][] links = [[1, 2], [3], [3, 4], [0], []];
		sum = Mix(sum, QueueWork.Walk(links, 0));
		sum = Mix(sum, QueueWork.Walk(links, 4));
		sum = Mix(sum, QueueWork.Ring());
		sum = MixText(sum, QueueWork.Names());
		return MixText(sum, QueueWork.Ordered(["the", "cat", "the", "hat", "a", "cat", "the"]));
	}

	/// <summary>
	/// A set of (int, int), dictionaries keyed by a record and by tuples, and a set of a readonly record struct, each read
	/// by an equal new key and enumerated in the order of insertion.
	/// </summary>
	private static int ValueKeyed()
	{
		var sum = ValueKeys.Pairs([1, 4, 2, 4, 1, 3]);
		sum = Mix(sum, ValueKeys.Pairs([4, 1, 1, 4]));
		sum = Mix(sum, ValueKeys.Records());
		sum = Mix(sum, ValueKeys.Others());
		return Mix(sum, ValueKeys.Tiles());
	}

	/// <summary>
	/// The members of .NET of FrameworkCalls, each held to the bits of .NET's results: Math.Round on ties, a fused
	/// multiply-add whose separate product and sum round differently, scaling into the subnormals, CompareTo with NaN, and
	/// Array.Sort of doubles with -0.0, 0.0 and NaN, whose order .NET's introsort fixes.
	/// </summary>
	private static int Calls()
	{
		var sum = 0;
		double[] ties = [0.5, 1.5, 2.5, -0.5, -1.5, -2.5, 0.49999999999999994, 4503599627370495.5, -4503599627370495.5, 1e300, -0.0, 3.7, -3.7, double.NaN, double.PositiveInfinity];
		foreach (var value in ties)
		{
			sum = Mix(sum, Exact(FrameworkCalls.Rounded(value)));
			sum = Mix(sum, Exact(FrameworkCalls.Truncated(value)));
			sum = Mix(sum, FrameworkCalls.DoubleKinds(value));
			foreach (var other in ties)
				sum = Mix(sum, FrameworkCalls.Compared(value, other));
		}

		int[] exponents = [-1080, -1074, -1060, -1023, -5, 0, 7, 1023, 1030, 2100];
		foreach (var exponent in exponents)
		{
			sum = Mix(sum, Exact(FrameworkCalls.Scaled(1.0000000000000002, exponent)));
			sum = Mix(sum, Exact(FrameworkCalls.Scaled(-3.5, exponent)));
			sum = Mix(sum, Exact(FrameworkCalls.Scaled(1.5e-300, exponent)));
		}

		double[] factors = [0.1, -0.3, 1.0000000000000002, 0.9999999999999999, 3.0, 1e308, 1e-308, 2.2250738585072014E-308, 4.9e-324, 7.0, -1.25, double.MaxValue];
		var random = new JavaRandom(77);
		foreach (var x in factors)
		{
			foreach (var y in factors)
			{
				sum = Mix(sum, Exact(FrameworkCalls.Fused(x, y, -(x * y))));
				sum = Mix(sum, Exact(FrameworkCalls.Fused(x, y, 1.0)));
				sum = Mix(sum, Exact(FrameworkCalls.Fused(x, y, random.NextDouble() - 0.5)));
				sum = Mix(sum, Exact(FrameworkCalls.Fused(x, y, -0.0)));
			}
		}

		for (var i = 0; i < 200; i++)
		{
			var a = (random.NextDouble() - 0.5) * 1e6;
			var b = random.NextDouble() * 3.0;
			sum = Mix(sum, Exact(FrameworkCalls.Fused(a, b, -(a * b))));
		}

		int[] ints = [int.MinValue, -2, 0, 3, int.MaxValue];
		foreach (var value in ints)
		{
			foreach (var other in ints)
				sum = Mix(sum, FrameworkCalls.Compared(value, other));
		}

		string?[] texts = [null, "", "a", "ab", "b", "\0", "B", "abc", "\0a", "a\0", "abcd", "abc\0x"];
		foreach (var first in texts)
		{
			foreach (var second in texts)
				sum = Mix(sum, FrameworkCalls.Ordinal(first, second));
		}

		for (var c = 0; c < 128; c += 3)
			sum = Mix(sum, FrameworkCalls.CharKinds((char)c));

		for (var length = 0; length < 90; length += 7)
		{
			var keys = new int[length];
			var values = new double[length];
			for (var i = 0; i < length; i++)
			{
				keys[i] = random.NextIntBounded(1 + length / 3) - length / 6;
				var pick = random.NextIntBounded(6);
				values[i] = pick == 0 ? 0.0 : pick == 1 ? -0.0 : pick == 2 ? double.NaN : keys[i] * 0.5;
			}

			var copy = FrameworkCalls.Copy(keys);
			FrameworkCalls.Sort(keys);
			FrameworkCalls.SortRun(copy, length / 4, length / 2);
			var doubles = FrameworkCalls.Copy(values);
			FrameworkCalls.Sort(values);
			var first = length < 2 ? 0 : 1;
			var inner = length < 2 ? 0 : length - 2;
			FrameworkCalls.SortSpan(doubles.AsSpan(first, inner));
			for (var i = 0; i < length; i++)
			{
				sum = Mix(sum, keys[i]);
				sum = Mix(sum, copy[i]);
				sum = Mix(sum, Exact(values[i]));
				sum = Mix(sum, Exact(doubles[i]));
			}

			sum = Mix(sum, FrameworkCalls.Find(keys, 0));
			sum = Mix(sum, FrameworkCalls.Find(values, double.NaN, 0, length));
			sum = Mix(sum, FrameworkCalls.Find(values, 0.0, length / 2, length - length / 2));
			sum = Mix(sum, FrameworkCalls.Resized(keys, length / 2 + 1).Length);
		}

		var grown = FrameworkCalls.Resized([4, 5, 6], 5);
		sum = Mix(sum, grown[2] * 10 + grown[4] + grown.Length);
		var same = new[] { 1, 2 };
		sum = Mix(sum, FrameworkCalls.Resized(same, 2) == same ? 1 : 0);
		sum = Mix(sum, FrameworkCalls.Resized(same, 1)[0] + FrameworkCalls.Resized(same, 0).Length);
		var names = new NameTable();
		sum = Mix(sum, names.Capacity);
		string[] added = ["a", "b", "c", "d", "e"];
		foreach (var name in added)
		{
			names.Add(name);
			sum = Mix(sum, names.Capacity);
		}

		names.Trim();
		sum = Mix(sum, names.Capacity);
		sum = Mix(sum, FrameworkCalls.Grown(names, 5) * 10 + names.Lengths[2] + names.Lengths[4]);
		sum = Mix(sum, FrameworkCalls.Find(["x", null, "y", "x"], "x", 1) + FrameworkCalls.Find(["x", null], null, 0));
		sum = Mix(sum, FrameworkCalls.NoInts().Length + FrameworkCalls.NoTexts().Length + (FrameworkCalls.NoInts() == FrameworkCalls.NoInts() ? 10 : 20));
		var point = new Point(1, 2);
		var equal = new Point(1, 2);
		sum = Mix(sum, (FrameworkCalls.Same(point, point) ? 1 : 0) + (FrameworkCalls.Same(point, equal) ? 2 : 0) + (point == equal ? 4 : 0) + (FrameworkCalls.Same(null, null) ? 8 : 0));
		sum = Mix(sum, FrameworkCalls.Width(point));
		sum = Mix(sum, Thrown(() => FrameworkCalls.Width(null)));
		sum = Mix(sum, Thrown(() => FrameworkCalls.Resized(same, -1).Length));
		sum = Mix(sum, Thrown(() => FrameworkCalls.Find(same, 1, 3)));
		return Mix(sum, Thrown(() => FrameworkCalls.Find([1.0, 2.0], 1.0, 1, 2)));
	}

	/// <summary>
	/// Casing's strings and chars of ASCII, Latin-1, Greek, the Turkish i, a titlecase letter, a surrogate pair and a lone
	/// surrogate, upper-cased and lower-cased with the invariant culture.
	/// </summary>
	private static int Casings()
	{
		string[] texts =
		[
			"Hello, World 42", "Stra\u00DFe \u00E9t\u00E9 \u00FF \u00B5", "\u03A3\u03AF\u03C3\u03C5\u03C6\u03BF\u03C2", "\u0130stanbul \u0131 i I",
			"\U00010428\U00010400 a\uD801", "\u01C5ungla", "",
		];
		var sum = 0;
		foreach (var text in texts)
		{
			sum = MixText(sum, Casing.UpperText(text));
			sum = MixText(sum, Casing.LowerText(text));
			sum = MixText(sum, Casing.UpperEach(text));
			sum = MixText(sum, Casing.Title(text));
		}

		var chars = "aZ\u00E9\u00DF\u00FF\u00B5\u03C2\u03A3\u0131\u0130\u01C5\uD801\uDC28";
		for (var i = 0; i < chars.Length; i++)
		{
			sum = Mix(sum, Casing.UpperChar(chars[i]));
			sum = Mix(sum, Casing.LowerChar(chars[i]));
		}

		sum = Mix(sum, Casing.SameIgnoringCase("Stra\u00DFe", "STRA\u00DFE") ? 1 : 0);
		return Mix(sum, Casing.SameIgnoringCase("stra\u00DFe", "STRASSE") ? 1 : 0);
	}

	/// <summary>Optionals' nullable structs, enums and tuples, its switch over a string and the bits of doubles.</summary>
	private static int Optional()
	{
		var box = new Frame(1, 4, 2, 3);
		var sum = Mix(0, Optionals.Valid(1, 4, 2, 3).HasValue ? 1 : 0);
		sum = Mix(sum, Optionals.Valid(4, 1, 2, 3) is null ? 1 : 0);
		sum = Mix(sum, (int)Optionals.WidthOr(Optionals.Valid(1, 4, 2, 3), -1) + (int)Optionals.WidthOr(null, -1) * 10);
		sum = Mix(sum, (int)Optionals.Or(null).Width + (int)Optionals.Or(box).Width * 10);
		sum = Mix(sum, Optionals.Wide(box) + Optionals.Wide(new Frame(0, 1, 0, 1)) * 10 + Optionals.Wide(null) * 100);
		sum = Mix(sum, Optionals.Same(box, box) + Optionals.Same(new Frame(0, 1, 0, 1), box) * 10 + Optionals.Same(null, box) * 100);
		sum = Mix(sum, Optionals.Code(Optionals.SideOf(0, 2, box)) + Optionals.Code(Optionals.SideOf(5, 2, box)) * 10);
		sum = Mix(sum, Optionals.Code(Optionals.SideOf(2, 1, box)) + Optionals.Code(Optionals.SideOf(2, 2.5, box)) * 10);
		var side = Optionals.SideOf(2, 2.5, box);
		sum = Mix(sum, (side ?? FrameSide.Bottom) == FrameSide.Bottom ? 1 : 0);
		sum = Mix(sum, Optionals.Divided(47, 5));
		sum = Mix(sum, Optionals.Divided(-47, 5));
		sum = Mix(sum, Optionals.Divided(3, 0));
		sum = Mix(sum, Optionals.QuotientOr(47, 5) + Optionals.QuotientOr(1, 0) * 100);
		sum = Mix(sum, (int)Optionals.WidthOf(box) + (int)Optionals.WidthOf(null) * 10);
		sum = Mix(sum, Optionals.Highest([3, 9, 2, 9, 4]));
		sum = Mix(sum, Optionals.Highest([]));
		sum = Mix(sum, Optionals.Ran([4, 5, -2, 7, -8]));
		sum = Mix(sum, Optionals.Ran([1, 2]));
		sum = Mix(sum, Optionals.Word("one") + Optionals.Word("two") * 10 + Optionals.Word(null) * 100 + Optionals.Word("One") * 1000);
		sum = Mix(sum, Optionals.Named(FrameSide.Left) + Optionals.Named(FrameSide.Top) * 10 + Optionals.Named(null) * 100 + Optionals.Named(FrameSide.Bottom) * 1000);
		sum = Mix(sum, Optionals.Deeper(7) + (int)Optionals.Wider(box) * 1000);
		sum = Mix(sum, Optionals.Find("abcabc", 'c') + Optionals.Find("abc", 'a') * 1000);
		sum = Mix(sum, Optionals.Copied("hey", 4) + Optionals.Copied("hey", 3) * 7 + Optionals.Copied("", 1) * 11);
		sum = MixText(sum, Optionals.Joined("a--b", "!"));
		sum = MixText(sum, Optionals.Joined("ab", null));
		sum = Mix(sum, Optionals.Spaces(" a\tb\u00A0c\u2003d\uFEFFe\u200Bf\u3000\u0085\u001F\r\n"));
		sum = Mix(sum, Optionals.Equal("ab", "ab") + Optionals.Equal("ab", "aB") * 10 + Optionals.Equal(null, null) * 100 + Optionals.Equal(null, "") * 1000);
		double[] values = [1.0, -2.5, 0.1, double.MaxValue, double.Epsilon, -0.0, double.PositiveInfinity, double.NegativeInfinity, 123456789.987654];
		foreach (var value in values)
		{
			var bits = Optionals.Bits(value);
			sum = Mix(sum, (int)(bits >> 32));
			sum = Mix(sum, unchecked((int)bits));
			sum = Mix(sum, Optionals.High(value));
			sum = Mix(sum, Exact(Optionals.FromBits(bits)));
			sum = Mix(sum, Exact(Optionals.WithLow(value, 12345)));
		}

		sum = Mix(sum, Exact(Optionals.FromBits(1)));
		sum = Mix(sum, Exact(Optionals.FromBits(long.MinValue)));
		return Mix(sum, Exact(Optionals.FromBits(0x7FEFFFFFFFFFFFFF)));
	}

	/// <summary>
	/// Each way of ParsedDoubles to parse each text, with NumberStyles.Float and with the style of an overload without
	/// one: whether TryParse of the string and of a span takes it and its value, and Parse's value or its throw. With
	/// <paramref name="nulls"/>, null too, which TryParse does not take and Parse throws ArgumentNullException for.
	/// </summary>
	private static int ParsedTexts(string[] texts, bool nulls = false)
	{
		var sum = 0;
		for (var i = 0; i < texts.Length; i++)
		{
			for (var g = 0; g < 2; g++)
			{
				var grouped = g == 1;
				var parsed = ParsedDoubles.TryRead(texts[i], grouped, out var value);
				sum = Mix(Mix(sum, parsed ? 1 : 0), Exact(value));
				parsed = ParsedDoubles.TryReadSpan(texts[i], grouped, out var spanValue);
				sum = Mix(Mix(sum, parsed ? 1 : 0), Exact(spanValue));
				for (var way = 0; way < 3; way++)
					sum = Mix(sum, ParseCode(texts[i], grouped, way));
			}
		}

		if (nulls)
		{
			sum = Mix(sum, ParsedDoubles.TryRead(null, false, out var none) ? 1 : 0);
			sum = Mix(Mix(sum, Exact(none)), ParseCode(null, true, 0));
		}

		return sum;
	}

	/// <summary>Exact of what a way of double.Parse gives, or -1 for an ArgumentException and -2 for another exception.</summary>
	private static int ParseCode(string? text, bool grouped, int way)
	{
		try
		{
			if (way == 0)
				return Exact(ParsedDoubles.Read(text, grouped));
			return Exact(way == 1 ? ParsedDoubles.ReadSpan(text!, grouped) : ParsedDoubles.ReadChars(text!, grouped));
		}
		catch (ArgumentException)
		{
			return -1;
		}
		catch
		{
			return -2;
		}
	}

	/// <summary>The texts around each halfway point, and texts of more than 800 digits.</summary>
	private static int ParsedHalves()
	{
		var halves = ParsedDoubles.Halves();
		var exponents = ParsedDoubles.HalfExponents();
		var sum = 0;
		for (var i = 0; i < halves.Length; i++)
			sum = Mix(sum, ParsedTexts(ParsedDoubles.Around(halves[i], exponents[i])));
		return Mix(sum, ParsedTexts(ParsedDoubles.LongTexts()));
	}

	/// <summary>Primary constructors of classes, of a derived class, of an exception and of a struct, and a record's initializer.</summary>
	private static int PrimaryConstructors()
	{
		var sum = Primaries.Meters();
		sum = Mix(sum, Primaries.Dials());
		return Mix(sum, Primaries.Walkers());
	}

	/// <summary>GetValueOrDefault, TryAdd, the constructors of dictionaries and sets, ??=, ^n and patterns of values with a side effect.</summary>
	private static int LayoutIdioms()
	{
		var sum = Lookups.Defaults();
		sum = Mix(sum, Lookups.Copies());
		sum = Mix(sum, Lookups.Coalesced());
		sum = Mix(sum, Lookups.FromTheEnd());
		return Mix(sum, Lookups.Tested());
	}

	/// <summary>Indexers, throw expressions, lifted operators of nullable values, sbyte arithmetic that wraps, and Invoke of a delegate.</summary>
	private static int IndexersAndThrows()
	{
		var sum = Indexed.Counts();
		sum = Mix(sum, Indexed.Slotted());
		sum = Mix(sum, Indexed.Thrown());
		sum = Mix(sum, Indexed.Lifted());
		sum = Mix(sum, Indexed.Bytes());
		return Mix(sum, Indexed.Invoked());
	}

	/// <summary>
	/// The members of List&lt;T&gt; that search, filter, convert and cut a list, Count in a property pattern, and foreach over
	/// enumerators of the sources, strings and deconstructed records.
	/// </summary>
	private static int ListMembers()
	{
		var sum = ListCalls.Searches();
		sum = Mix(sum, ListCalls.Filters());
		sum = Mix(sum, ListCalls.Ranges());
		sum = Mix(sum, ListCalls.Patterns());
		return Mix(sum, ListCalls.Walks());
	}

	/// <summary>
	/// Stack&lt;T&gt;, ImmutableArray&lt;T&gt;, an assignment to an entry of a dictionary whose value is returned, spans that
	/// getters return as slices of an array field, static tables as spans, and local functions as delegates.
	/// </summary>
	private static int StacksAndSpans()
	{
		var sum = StackWork.Piles();
		sum = Mix(sum, StackWork.Walks([[1, 4], [2, 3], [], [], [5], []]));
		sum = Mix(sum, StackWork.Immutables(false));
		sum = Mix(sum, StackWork.Immutables(true));
		sum = Mix(sum, StackWork.Marks());
		sum = Mix(sum, SpanTables.Slices());
		sum = Mix(sum, SpanTables.Tables(0.75));
		sum = Mix(sum, SpanTables.Tables(1.5));
		return Mix(sum, SpanTables.Locals(["delta", "a", "bb", "ccc", "eeeeee"]));
	}

	/// <summary>
	/// Collection expressions with spreads, collection initializers, object initializers of elements and of a conditional's
	/// branches, and spans of collection expressions, constant strings and static tables.
	/// </summary>
	private static int Gatherings()
	{
		var sum = Gathered.Spreads();
		sum = Mix(sum, Gathered.Initializers());
		sum = Mix(sum, Gathered.Placed());
		return Mix(sum, Gathered.Spans());
	}

	/// <summary>
	/// TryParse of each UTF-16 unit before and after a number, and around NaN: a number takes .NET's white space, and a
	/// symbol takes Unicode's.
	/// </summary>
	private static int ParsedWhiteSpace()
	{
		var sum = 0;
		for (var c = 0; c < 65536; c++)
		{
			var unit = (char)c;
			var code = ParsedDoubles.TryRead(unit + "1", false, out _) ? 1 : 0;
			code += ParsedDoubles.TryRead("2" + unit, false, out _) ? 2 : 0;
			code += ParsedDoubles.TryRead(unit + "NaN" + unit, false, out _) ? 4 : 0;
			if (code != 0)
				sum = Mix(sum, c * 8 + code);
		}

		return sum;
	}

	/// <summary>What a call gives, or 4242 when it throws ArgumentException.</summary>
	private static int Thrown(Func<int> call)
	{
		try
		{
			return call();
		}
		catch (ArgumentException)
		{
			return 4242;
		}
	}

	/// <summary>
	/// The bits of a double as an int: its sign, its exponent and its significand, read with arithmetic that every target
	/// does exactly. NaN, the infinities and the zeros have codes of their own.
	/// </summary>
	private static int Exact(double value)
	{
		if (double.IsNaN(value))
			return 1;
		if (value == double.PositiveInfinity)
			return 2;
		if (value == double.NegativeInfinity)
			return 3;
		if (value == 0.0)
			return 1.0 / value > 0.0 ? 4 : 5;
		var a = Math.Abs(value);
		var exponent = 0;
		while (a >= 9007199254740992.0)
		{
			a *= 0.5;
			exponent++;
		}

		while (a < 4503599627370496.0)
		{
			a *= 2.0;
			exponent--;
		}

		var high = Math.Floor(a / 67108864.0);
		var low = a - high * 67108864.0;
		return Mix(Mix(Mix(value < 0.0 ? 7 : 6, (int)high), (int)low), exponent);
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
