namespace InauguralSwim.Tests.Samples;

/// <summary>A shape an object holds, which a test of its class finds.</summary>
internal sealed class Bead(double x)
{
	public double X { get; } = x;
}

/// <summary>A group an object holds, whose children are objects of their own.</summary>
internal sealed class Bundle
{
	public List<object> Children { get; } = [];
}

/// <summary>A value compared by its override of Equals, which object.Equals calls.</summary>
internal sealed class Emblem(string name)
{
	public string Name { get; } = name;

	public override bool Equals(object? obj) => obj is Emblem other && other.Name == Name;

	public override int GetHashCode() => Name.Length;
}

/// <summary>A place on a sheet, a struct that is not readonly, which a clone of its sheet copies.</summary>
internal struct Quill
{
	public int Row;
	public int Column;
}

/// <summary>A node as STM's flowchart clones it with MemberwiseClone: its fields copied, and its list shared.</summary>
internal sealed class Sheet
{
	public string Name { get; set; } = "";

	public int? Width { get; init; }

	public double Scale { get; set; } = 1;

	public Quill At;

	public List<string> Lines { get; set; } = [];

	public Sheet? Parent { get; set; }

	public Sheet Clone() => (Sheet)MemberwiseClone();

	public Sheet Twin() => (Sheet)this.MemberwiseClone();
}

/// <summary>
/// object as a type, as STM's renderers and its reader of JSON use it: fields, parameters, locals, lists and tuples of
/// objects that hold a class of the sources, a string, a double, a bool or null, the tests of is, as, switch and patterns
/// that find which, the casts back, object.Equals, and MemberwiseClone.
/// </summary>
internal static class Objects
{
	public static int Probe()
	{
		var sum = Values();
		sum = Mix(sum, Groups());
		sum = Mix(sum, Tuples());
		sum = Mix(sum, Equality());
		sum = Mix(sum, Clones());
		return sum;
	}

	private static int Mix(int sum, int value) => unchecked(sum * 31 + value);

	private static int Text(string text)
	{
		var sum = text.Length;
		foreach (var c in text)
			sum = Mix(sum, c);
		return sum;
	}

	/// <summary>What an object holds, as a pattern of a switch expression finds it.</summary>
	private static string Display(object? value) => value switch
	{
		null => "null",
		bool flag => flag ? "true" : "false",
		double number => number.ToString(System.Globalization.CultureInfo.InvariantCulture),
		Bead bead => "bead " + bead.X.ToString(System.Globalization.CultureInfo.InvariantCulture),
		_ => (string)value,
	};

	private static bool Read(string text, out object? value)
	{
		if (text.Length == 0)
		{
			value = null;
			return false;
		}

		value = text[0] switch
		{
			't' => true,
			'f' => false,
			'#' => double.Parse(text[1..], System.Globalization.CultureInfo.InvariantCulture),
			'.' => new Bead(text.Length),
			_ => text,
		};
		return true;
	}

	/// <summary>The patterns of a parameter's object that declare a local of a double or a string, and the casts back.</summary>
	private static int Cast(object? value)
	{
		var sum = 0;
		if (value is double number && number > 0)
			sum = Mix(sum, (int)(number * 8));
		if (value is string named)
			sum = Mix(sum, Text(named));
		if (value is bool)
			sum = Mix(sum, (bool)value ? 11 : 12);
		if (value is double)
			sum = Mix(sum, (int)((double)value * 16));
		return sum;
	}

	/// <summary>Values read into an out object, shown, tested with is and as, and cast back.</summary>
	private static int Values()
	{
		var sum = 0;
		object? last = null;
		string[] texts = ["true", "false", "#2.5", "#-0.125", ".abc", "word", ""];
		foreach (var text in texts)
		{
			if (!Read(text, out var value))
			{
				sum = Mix(sum, value is null ? 7 : 8);
				continue;
			}

			sum = Mix(sum, Text(Display(value)));
			sum = Mix(sum, value is string ? 1 : 0);
			sum = Mix(sum, value is bool ? 2 : 0);
			sum = Mix(sum, value is double ? 3 : 0);
			sum = Mix(sum, value is Bead ? 4 : 0);
			sum = Mix(sum, value is not string ? 5 : 0);
			var word = value as string;
			sum = Mix(sum, word?.Length ?? -1);
			var bead = value as Bead;
			sum = Mix(sum, bead is null ? -1 : (int)bead.X);
			sum = Mix(sum, Cast(value));
			last = value;
		}

		sum = Mix(sum, last is string ? Text((string)last) : -1);
		object boxed = 1.5;
		object flag = true;
		object text2 = "two";
		sum = Mix(sum, Text(Display(boxed) + Display(flag) + Display(text2) + Display(null)));
		return sum;
	}

	private static Bundle Group(Bundle parent)
	{
		var group = new Bundle();
		parent.Children.Add(group);
		return group;
	}

	private static int Walk(Bundle bundle, int depth)
	{
		var sum = depth;
		foreach (var child in bundle.Children)
		{
			if (child is Bundle inner)
			{
				sum = Mix(sum, Walk(inner, depth + 1));
				continue;
			}

			switch (child)
			{
				case Bead bead:
					sum = Mix(sum, (int)(bead.X * 10));
					break;
				case string text:
					sum = Mix(sum, Text(text));
					break;
				default:
					sum = Mix(sum, Text(Display(child)));
					break;
			}

			var bead2 = child as Bead;
			sum = Mix(sum, bead2 is null ? -1 : (int)bead2.X);
		}

		return sum;
	}

	/// <summary>A tree of objects in lists, walked with a test of each child's class.</summary>
	private static int Groups()
	{
		var root = new Bundle();
		root.Children.Add(new Bead(1.5));
		var group = Group(root);
		group.Children.Add("leaf");
		group.Children.Add(new Bead(2));
		Group(group).Children.Add(false);
		root.Children.Add(0.25);
		var children = new List<object?> { "a", null, new Bead(3) };
		var sum = Walk(root, 0);
		foreach (var child in children)
			sum = Mix(sum, Text(Display(child)));
		return Mix(sum, root.Children.Count);
	}

	/// <summary>Tuples that hold an object, sorted, and taken apart with a switch on the object.</summary>
	private static int Tuples()
	{
		var items = new List<(int Id, object Item)>();
		items.Add((3, new Bead(4)));
		items.Add((1, "first"));
		items.Add((2, new Bundle()));
		items.Sort(static (a, b) => a.Id.CompareTo(b.Id));
		var sum = 0;
		foreach (var (id, item) in items)
		{
			sum = Mix(sum, id);
			switch (item)
			{
				case Bead bead:
					sum = Mix(sum, (int)bead.X);
					break;
				case Bundle bundle:
					sum = Mix(sum, 100 + bundle.Children.Count);
					break;
				case string text:
					sum = Mix(sum, Text(text));
					break;
			}
		}

		return sum;
	}

	private static int Sum(Sheet sheet)
	{
		var sum = Text(sheet.Name);
		sum = Mix(sum, sheet.Width ?? -1);
		sum = Mix(sum, (int)(sheet.Scale * 4));
		sum = Mix(sum, sheet.At.Row * 10 + sheet.At.Column);
		sum = Mix(sum, sheet.Lines.Count);
		return Mix(sum, sheet.Parent is null ? 0 : Text(sheet.Parent.Name));
	}

	/// <summary>Clones made with MemberwiseClone, changed apart from their original, with the list they share.</summary>
	private static int Clones()
	{
		var root = new Sheet { Name = "root" };
		var sheet = new Sheet { Name = "a", Width = 3, Scale = 2.5, Parent = root };
		sheet.At.Row = 1;
		sheet.At.Column = 2;
		sheet.Lines.Add("one");
		var copy = sheet.Clone();
		copy.Name = "b";
		copy.Scale = 0.5;
		copy.At.Row = 7;
		copy.Lines.Add("two");
		var twin = copy.Twin();
		twin.Lines = ["three"];
		twin.At.Column = 9;
		var sum = Sum(sheet);
		sum = Mix(sum, Sum(copy));
		sum = Mix(sum, Sum(twin));
		sum = Mix(sum, ReferenceEquals(sheet.Lines, copy.Lines) ? 1 : 0);
		sum = Mix(sum, ReferenceEquals(sheet.Parent, twin.Parent) ? 1 : 0);
		sum = Mix(sum, ReferenceEquals(sheet, copy) ? 1 : 0);
		return sum;
	}

	private static Emblem? Find(Emblem tag, string name) => tag.Name == name ? tag : null;

	/// <summary>object.Equals of objects of a class that overrides Equals, with null on either side.</summary>
	private static int Equality()
	{
		var one = new Emblem("a");
		var same = new Emblem("a");
		var other = new Emblem("b");
		var none = Find(other, "c");
		var alsoNone = Find(other, "d");
		var sum = 0;
		sum = Mix(sum, Equals(one, same) ? 1 : 0);
		sum = Mix(sum, Equals(one, other) ? 1 : 0);
		sum = Mix(sum, Equals(one, none) ? 1 : 0);
		sum = Mix(sum, Equals(none, one) ? 1 : 0);
		sum = Mix(sum, Equals(none, alsoNone) ? 1 : 0);
		sum = Mix(sum, Equals(one, one) ? 1 : 0);
		return sum;
	}
}
