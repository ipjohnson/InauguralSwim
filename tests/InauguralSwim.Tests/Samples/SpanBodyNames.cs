namespace InauguralSwim.Tests.Samples;

/// <summary>
/// Methods whose spans receive both kinds beside members that have the name of a body per kind, as <c>SumOnText</c>, in
/// their class, its bases, its derived classes and its interfaces, and beside other local functions and locals. An
/// overload that takes a string, an object or an array in the place of a span is called only where C# calls it. A sample
/// the transpiler's tests run in every target.
/// </summary>
internal static class SpanBodyNames
{
	private static int Mix(int sum, int value) => unchecked((sum * 31) + value);

	private static int Total(ReadOnlySpan<char> text)
	{
		var sum = 0;
		foreach (var c in text)
			sum += c;
		return sum;
	}

	private class Counter
	{
		public int Sum(ReadOnlySpan<char> text) => Total(text);

		public virtual int SumOnText(ReadOnlySpan<char> text) => text.Length;
	}

	private class Lengths
	{
		public virtual int SumOnText(ReadOnlySpan<char> text) => text.Length;

		public int Both(string text, char[] chars) => (SumOnText(text) * 10) + SumOnText(chars);
	}

	private sealed class DerivedCounter : Lengths
	{
		public int Sum(ReadOnlySpan<char> text) => Total(text);
	}

	private class Adder
	{
		public int Add(ReadOnlySpan<char> text) => Total(text);
	}

	private interface IAddOnChars
	{
		int AddOnChars(ReadOnlySpan<char> text);
	}

	private sealed class DerivedAdder : Adder, IAddOnChars
	{
		public int AddOnText(ReadOnlySpan<char> text) => text.Length;

		public int AddOnChars(ReadOnlySpan<char> text) => text.Length + 1;
	}

	/// <summary>A field, properties, a setter, a constructor and overloads whose names in the output are those of bodies.</summary>
	private sealed class Members
	{
		private int _text;

		public readonly int sumOnText = 5;

		public Members(int text) => _text = text;

		public Members(OnText text) => _text = text.Size;

		public int SumOnText2 => 6;

		public int SumOnChars { get; set; } = 7;

		public int OnChars
		{
			get => _text;
			set => _text = value + 1;
		}

		public int Sum(ReadOnlySpan<char> text) => Total(text);

		public int Set(ReadOnlySpan<char> text) => Total(text) + 1;

		public int Of(ReadOnlySpan<char> text) => Total(text) + 2;

		public int Scale(ReadOnlySpan<char> text) => Total(text) + 3;

		public int Scale(ReadOnlySpan<char> text, int by) => Total(text) * by;

		public int ScaleOnTextCharSpan(int value) => value;
	}

	private sealed class OnText
	{
		public readonly int Size = 8;
	}

	/// <summary>Overloads that take a string or an object where a span is, with its offset and its length.</summary>
	private class Overloads
	{
		public readonly int Made;

		public Overloads(ReadOnlySpan<char> text) => Made = Total(text);

		public Overloads(string text, int start, int length) => Made = text.Length + start + length;

		public Overloads(object text, int start, int length) => Made = start - length;

		public virtual int Read(ReadOnlySpan<char> text) => Total(text);

		public int Read(string text, int start, int length) => text.Length + start + length;
	}

	private sealed class DerivedOverloads : Overloads
	{
		public DerivedOverloads(ReadOnlySpan<char> text)
			: base(text)
		{
		}

		public override int Read(ReadOnlySpan<char> text) => Total(text) + 1;
	}

	/// <summary>A method named as a body beside the method, which each target calls for its own calls.</summary>
	public static int ProbeBodyNameOfAnotherMethod()
	{
		char[] chars = ['a', 'b'];
		var counter = new Counter();
		var sum = Mix(counter.Sum("abd"), counter.Sum(chars));
		return Mix(Mix(sum, counter.SumOnText("abd")), counter.SumOnText(chars));
	}

	/// <summary>A method named as a body in the base of the method's class, and in a class and an interface below it.</summary>
	public static int ProbeBodyNameOfAnInheritedMethod()
	{
		char[] chars = ['a', 'b'];
		var counter = new DerivedCounter();
		var sum = Mix(counter.Sum("abd"), counter.Sum(chars));
		sum = Mix(Mix(sum, counter.Both("abd", chars)), counter.SumOnText("abd"));
		var adder = new DerivedAdder();
		IAddOnChars below = adder;
		sum = Mix(Mix(sum, adder.Add("abd")), adder.Add(chars));
		sum = Mix(Mix(sum, adder.AddOnText("abd")), adder.AddOnText(chars));
		return Mix(Mix(sum, below.AddOnChars("abd")), below.AddOnChars(chars));
	}

	/// <summary>A local function and a local named as the bodies of a local function.</summary>
	public static int ProbeBodyNameOfALocalFunction()
	{
		char[] chars = ['a', 'b'];
		var text = "abd";
		var sumOnChars = 4;
		var mixed = Mix(Sum(text), Sum(chars));
		mixed = Mix(Mix(mixed, SumOnText(text)), SumOnText(chars));
		return Mix(mixed, sumOnChars);

		static int Sum(ReadOnlySpan<char> value) => Total(value);

		static int SumOnText(ReadOnlySpan<char> value) => value.Length;
	}

	/// <summary>Fields, properties, constructors and overloads named as bodies.</summary>
	public static int ProbeBodyNameOfAnotherMember()
	{
		char[] chars = ['a', 'b'];
		var members = new Members(new OnText());
		members.SumOnChars = 9;
		var sum = Mix(members.OnChars, new Members(3).OnChars);
		members.OnChars = 1;
		sum = Mix(Mix(sum, members.OnChars), members.sumOnText + members.SumOnText2 + members.SumOnChars);
		sum = Mix(Mix(sum, members.Sum("abd")), members.Sum(chars));
		sum = Mix(Mix(sum, members.Set("abd")), members.Set(chars));
		sum = Mix(Mix(sum, members.Of("abd")), members.Of(chars));
		sum = Mix(Mix(sum, members.Scale("abd")), members.Scale(chars));
		return Mix(Mix(sum, members.Scale("abd", 2)), members.Scale(chars, 3) + members.ScaleOnTextCharSpan(4));
	}

	/// <summary>A string passed as a span to a virtual method and to constructors that have an overload of a string or an object, a start and a length.</summary>
	public static int ProbeOverloadInThePlaceOfASpan()
	{
		char[] chars = ['a', 'b'];
		var text = "abd";
		Overloads derived = new DerivedOverloads(text);
		var sum = Mix(derived.Read(text.AsSpan()), derived.Read(chars));
		sum = Mix(Mix(sum, derived.Read(text, 0, 3)), derived.Made + new DerivedOverloads(chars).Made);
		sum = Mix(Mix(sum, new Overloads(text).Made), new Overloads(chars).Made);
		return Mix(Mix(sum, new Overloads(text, 0, 3).Made), new Overloads(derived, 1, 5).Made);
	}

	/// <summary>A local function inside another, each of which has a body per kind.</summary>
	public static int ProbeNestedLocalFunctions()
	{
		char[] chars = ['a', 'b'];
		return Mix(Outer("abd"), Outer(chars));

		static int Outer(ReadOnlySpan<char> value)
		{
			return Mix(Inner(value), Inner(value[1..]));

			static int Inner(ReadOnlySpan<char> rest) => Mix(rest.Length, Total(rest));
		}
	}
}
