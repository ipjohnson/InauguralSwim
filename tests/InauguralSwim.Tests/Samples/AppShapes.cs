namespace InauguralSwim.Tests.Samples;

/// <summary>A token of <see cref="ShapeScanner"/>, a readonly struct whose zero a field holds until it is assigned.</summary>
internal readonly record struct ShapeToken(int Kind, int Start);

internal abstract class ShapeItem
{
	public string? Label { get; set; }

	public string Name { get; set; } = "";
}

internal sealed class ShapeNote : ShapeItem
{
	public string? Text { get; set; }
}

internal sealed class ShapeCall : ShapeItem
{
	/// <summary>A property whose name TypeScript reserves in a class.</summary>
	public string? Constructor { get; set; }
}

/// <summary>A record whose readonly field an init accessor writes.</summary>
internal sealed record ShapeMark(int Size)
{
	private readonly string? _owner;

	public string? Owner
	{
		get => _owner;
		init => _owner = value;
	}
}

/// <summary>A list over an array that is null until it holds an item, which returns a span of it.</summary>
internal sealed class ShapeInts
{
	private int[]? _items;
	private int _count;

	public ReadOnlySpan<int> AsSpan() => _items is null ? [] : _items.AsSpan(0, _count);

	public void Add(int item)
	{
		_items ??= new int[8];
		_items[_count++] = item;
	}
}

/// <summary>The pairs of a text's digits and their places, through an enumerator whose Current is a tuple.</summary>
internal readonly struct ShapeDigits(string text)
{
	private readonly string _text = text;

	public Enumerator GetEnumerator() => new(_text);

	public struct Enumerator(string text)
	{
		private readonly string _text = text;
		private int _next;

		public (int Place, int Digit) Current { get; private set; }

		public bool MoveNext()
		{
			while (_next < _text.Length)
			{
				var c = _text[_next++];
				if (c is >= '0' and <= '9')
				{
					Current = (_next - 1, c - '0');
					return true;
				}
			}

			return false;
		}
	}
}

/// <summary>A scanner whose getter a method compares with one constant, moves, and compares with another.</summary>
internal sealed class ShapeScanner
{
	/// <summary>A constant named as a type of the sources, which hides the type in its class in Dart.</summary>
	public const string ShapeNote = "note";

	/// <summary>A static field whose value a method of its own class makes from another type of the unit.</summary>
	private static readonly ShapeMark Default = MakeDefault();

	private readonly string _text;
	private int _at;
	private ShapeToken _last;

	public ShapeScanner(string text)
	{
		_text = text;
	}

	public int Peek => _at < _text.Length ? _text[_at] : -1;

	public int Kind { get; private set; }

	private static ShapeMark MakeDefault() => new(7) { Owner = "default" };

	public static int DefaultSize() => Default.Size + (Default.Owner ?? "").Length;

	/// <summary>The kind of the token the scanner never read, the zero of its struct.</summary>
	public int LastKind() => _last.Kind + _last.Start;

	public int Scan()
	{
		var found = 0;
		if (Peek != 'a')
		{
			return -1;
		}

		_at++;
		if (Peek == 'b')
		{
			_at++;
			found += 1;
		}

		Kind = 1;
		Advance();
		if (Kind == 2)
		{
			found += 10;
		}

		_last = new ShapeToken(found, _at);
		return found;
	}

	private void Advance()
	{
		Kind = Peek == 'c' ? 2 : 3;
	}

	/// <summary>A method whose name in camel case is a type of Dart.</summary>
	public static string Bool(bool value) => value ? "true" : "false";

	/// <summary>A method whose name in camel case is a function of the runtime.</summary>
	public string Chars() => _text;
}

/// <summary>
/// Shapes that SplashTheMusical's core project holds, each of which a target's compiler or its run refused before: a
/// member compared with two constants around a call that changes it, a null that a call or a loop assigns again, the
/// state of a when clause, a tuple that an enumerator gives, a struct's zero as a field and as a default, a readonly
/// field that an init accessor writes, the names constructor, bool and chars, and a constant named as a type.
/// </summary>
internal static class AppShapes
{
	private static bool IsBlank(string? text) => text is not null && text.Trim().Length == 0;

	private static double? Number(string text) => text.Length == 0 ? null : text.Length * 0.5;

	private static void Find(List<int> values, int wanted, ref List<int>? found)
	{
		foreach (var value in values)
		{
			if (value == wanted)
			{
				found ??= [];
				found.Add(value);
			}
		}
	}

	/// <summary>A dictionary whose values may be null, returned as one whose values are not once none is.</summary>
	private static IReadOnlyDictionary<string, string> Known(Dictionary<string, string?> values)
	{
		foreach (var (_, value) in values)
		{
			if (value is null)
			{
				return new Dictionary<string, string>();
			}
		}

		return values!;
	}

	private static int Start(ShapeToken token = default) => token.Kind + token.Start + 1;

	private static int Fold(Func<int, int, int, int> pick) => pick(1, 2, 3);

	public static int Blank(List<ShapeItem> items)
	{
		var blank = 0;
		foreach (var item in items)
		{
			switch (item)
			{
				case ShapeNote { Text: not null } note when IsBlank(note.Text):
					blank += 1;
					break;
				case ShapeCall call when IsBlank(call.Label) || IsBlank(call.Name):
					blank += 10;
					break;
				case ShapeCall call when call.Constructor is not null:
					blank += 100;
					break;
			}
		}

		return blank;
	}

	private static int Mix(int result, int value) => unchecked((result * 31) + value);

	public static int Probe()
	{
		var scanner = new ShapeScanner("abc");
		var result = scanner.LastKind();
		result = Mix(result, scanner.Scan());
		result = Mix(result, scanner.LastKind());
		result = Mix(result, ShapeScanner.DefaultSize());
		result = Mix(result, ShapeScanner.Bool(true).Length + scanner.Chars().Length + ShapeScanner.ShapeNote.Length);

		// A null that a call assigns through ref, and a null that a loop assigns again.
		List<int>? found = null;
		Find([1, 2, 1], 1, ref found);
		if (found is null)
		{
			return -1;
		}

		result = Mix(result, found.Count);
		ShapeMark? widest = null;
		for (var size = 1; size < 4; size++)
		{
			var mark = new ShapeMark(size) { Owner = "o" };
			widest = widest is { } w && w.Size > mark.Size ? w : mark;
		}

		result = Mix(result, (widest?.Size ?? 0));

		// An element that is tested for a class, and the state of a when clause.
		var items = new List<ShapeItem> { new ShapeNote { Text = " " }, new ShapeCall { Name = "n" }, new ShapeCall { Name = "m", Label = "", Constructor = "c" } };
		result = Mix(result, ((items[0] as ShapeNote)?.Text?.Length ?? 9));
		result = Mix(result, Blank(items));

		// A pattern that tests a nullable value against null before it compares it.
		if (Number("abcd") is { } half and >= 1 and <= 3)
		{
			result = Mix(result, (int)(half * 2));
		}

		// A tuple that an enumerator's Current gives.
		foreach (var pair in new ShapeDigits("a1b22"))
		{
			result = Mix(result, (pair.Place * 10) + pair.Digit);
		}

		// A span of an array field that may be null.
		var ints = new ShapeInts();
		result = Mix(result, ints.AsSpan().Length);
		ints.Add(5);
		ints.Add(6);
		foreach (var value in ints.AsSpan())
		{
			result = Mix(result, value);
		}

		result = Mix(result, Start() + Fold(static (_, second, _) => second));
		var known = new Dictionary<string, string?> { ["a"] = "bc" };
		var unknown = new Dictionary<string, string?> { ["a"] = null };
		result = Mix(result, Known(known)["a"].Length + Known(unknown).Count);
		return result;
	}
}
