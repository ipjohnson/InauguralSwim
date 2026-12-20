namespace InauguralSwim.Tests.Samples;

/// <summary>
/// A base class that names the classes that extend it, as STM's Theme names its themes and ShapeIntersect its nested
/// shapes, so TypeScript writes them in the base's module.
/// </summary>
internal abstract class Livery
{
	public static Livery Named(string name) => name switch
	{
		"dark" => new DarkLivery(),
		"dim" => new DimLivery(3),
		"night" => new NightLivery(),
		_ => new PlainLivery(),
	};

	public abstract int Ink { get; }

	public virtual int Paper => 255;

	public int Contrast() => Paper - Ink;

	public static Livery Flat(int ink) => new FlatLivery(ink);

	private sealed class FlatLivery(int ink) : Livery
	{
		public override int Ink => ink;
	}
}

internal sealed class PlainLivery : Livery
{
	public override int Ink => 0;
}

internal class DarkLivery : Livery
{
	public override int Ink => 240;

	public override int Paper => 16;
}

/// <summary>A class that a class its base names extends, which the base names too.</summary>
internal sealed class NightLivery : DarkLivery
{
	public override int Paper => 0;
}

internal sealed class DimLivery(int step) : Livery
{
	public override int Ink => 100 + step;

	public override int Paper => Livery.Named("dark").Paper + step;
}

/// <summary>A statement of a block, as STM's BlockStatement: a base without a constructor.</summary>
internal abstract class Daub
{
	public int Uses { get; set; }
}

/// <summary>A class with two constructors that extends a class, as STM's BlockEdge: one constructor calls the other.</summary>
internal sealed class DaubPair : Daub
{
	public DaubPair(int first, int second)
		: this([first, second])
	{
	}

	public DaubPair(List<int> inks)
	{
		Inks = inks;
		Uses = inks.Count;
	}

	public List<int> Inks { get; }
}

/// <summary>A base whose constructor takes a parameter, which a class with two constructors extends.</summary>
internal class Pigment
{
	public Pigment(int ink)
	{
		Ink = ink;
	}

	public int Ink { get; }
}

internal sealed class NamedPigment : Pigment
{
	public NamedPigment(string name)
		: this(name, name.Length)
	{
	}

	public NamedPigment(string name, int ink)
		: base(ink * 2)
	{
		Name = name;
	}

	public string Name { get; }
}

/// <summary>A class with one constructor that extends a class with two, as STM's MermaidResourceLimitException.</summary>
internal sealed class DeepPigment : Pigment
{
	public DeepPigment(int ink, int depth)
		: base(ink + depth)
	{
		Depth = depth;
	}

	public int Depth { get; }
}

/// <summary>An exception with two constructors, as STM's MermaidParseException, which a class extends.</summary>
internal class LiveryException : Exception
{
	public LiveryException(List<string> names)
		: base(MessageFor(names)) => Names = names;

	public LiveryException(string name)
		: this([name])
	{
	}

	public List<string> Names { get; }

	private static string MessageFor(List<string> names) => names.Count > 0 ? "No livery " + names[0] : "No livery";
}

internal sealed class LiveryLimitException : LiveryException
{
	public LiveryLimitException(string name, int limit)
		: base(name + " over " + limit)
	{
		Limit = limit;
	}

	public int Limit { get; }
}

/// <summary>An interface that a type test names, as STM's ILookRules.</summary>
internal interface IGlossed
{
	int Gloss();
}

/// <summary>An interface that extends one a type test names, so its classes pass that test too.</summary>
internal interface IVarnished : IGlossed
{
	int Coats();
}

internal class Lacquer : IVarnished
{
	public int Gloss() => 4;

	public int Coats() => 2;
}

/// <summary>A class that implements the interfaces through the class it extends.</summary>
internal sealed class ThickLacquer : Lacquer
{
}

internal sealed class Sheen : IGlossed
{
	public int Gloss() => 9;
}

internal sealed class Matte
{
}

internal static class Liveries
{
	public static int ProbeInterfaceTests()
	{
		var things = new List<object?> { new Lacquer(), new ThickLacquer(), new Matte(), new Sheen(), null, "text" };
		var total = 0;
		foreach (var thing in things)
		{
			total *= 3;
			if (thing is IGlossed glossed)
				total += glossed.Gloss();
			var varnished = thing as IVarnished;
			if (varnished is not null)
				total += varnished.Coats();
			if (thing is not IVarnished)
				total++;
		}

		return total;
	}


	public static int ProbeBaseNamesDerived()
	{
		var total = 0;
		foreach (var name in new[] { "plain", "dark", "dim", "night" })
		{
			var palette = Livery.Named(name);
			total = (total * 7) + palette.Contrast();
		}

		return total + Livery.Flat(5).Contrast();
	}

	public static int ProbeConstructorsOfDerived()
	{
		var pair = new DaubPair(3, 4);
		var listed = new DaubPair([5, 6, 7]);
		var named = new NamedPigment("teal");
		var given = new NamedPigment("red", 9);
		var deep = new DeepPigment(2, 5);
		Pigment plain = new Pigment(11);
		var total = pair.Uses + (pair.Inks[1] * 10) + (listed.Uses * 100) + named.Ink + (given.Ink * 3) + given.Name.Length + deep.Ink + deep.Depth + plain.Ink;
		try
		{
			throw new LiveryException("mauve");
		}
		catch (LiveryException e)
		{
			total += e.Message.Length + e.Names.Count;
		}

		try
		{
			throw new LiveryLimitException("ochre", 4);
		}
		catch (LiveryException e)
		{
			total += (e.Message.Length * 2) + e.Names[0].Length + (e is LiveryLimitException limit ? limit.Limit : 0);
		}

		return total;
	}
}
