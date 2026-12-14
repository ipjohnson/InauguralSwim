namespace InauguralSwim.Tests.Samples;

/// <summary>What a shape gives: a getter, a property with a setter and two methods.</summary>
internal interface IShape
{
	string Name { get; }

	int Label { get; set; }

	int Area();

	int Scaled(int by);
}

/// <summary>An interface that extends another.</summary>
internal interface ICornered : IShape
{
	int Corners { get; }
}

/// <summary>
/// An abstract base that implements the interface: a constructor that derived types call, an abstract method, virtual
/// members, a virtual property with a setter, and overloads of a virtual method and of a method that is not.
/// </summary>
internal abstract class Shape : IShape
{
	private readonly string _name;
	private int _label;

	protected Shape(string name, int x)
	{
		_name = name;
		X = x;
	}

	public string Name => _name;

	public int X { get; private set; }

	public virtual int Label
	{
		get => _label;
		set => _label = value;
	}

	public virtual int Weight => Area() + X;

	public abstract int Area();

	public virtual int Scaled(int by) => Area() * by;

	public virtual int Fit(int size) => size / Area();

	public virtual int Fit(int width, int height) => width * height - Area();

	public void Move(int by) => X += by;

	public void Move(int by, int times) => X += by * times;
}

/// <summary>An open class that extends the abstract one, implements an interface that extends another and calls base.</summary>
internal class Rect : Shape, ICornered
{
	public Rect(int width, int height, int x = 0)
		: base("rect", x)
	{
		Width = width;
		Height = height;
	}

	public int Width { get; }

	public int Height { get; }

	public int Corners => 4;

	public override int Area() => Width * Height;

	public override int Scaled(int by) => base.Scaled(by) + 1;

	public override int Fit(int size) => size / Width;
}

/// <summary>A sealed class that extends the open one, whose base's constructor takes the default of its last parameter.</summary>
internal sealed class Square : Rect
{
	public Square(int side)
		: base(side, side)
	{
	}

	public override int Label
	{
		get => base.Label * 2;
		set => base.Label = value + 1;
	}

	public override int Weight => base.Weight + Corners;
}

/// <summary>A sealed class that extends the abstract one.</summary>
internal sealed class Circle : Shape
{
	public Circle(int radius)
		: base("circle", 1)
	{
		Radius = radius;
	}

	public int Radius { get; }

	public override int Area() => 3 * Radius * Radius;

	public override int Fit(int size) => size / (2 * Radius);
}

/// <summary>A class that implements the interface without the base.</summary>
internal sealed class Dot : IShape
{
	private int _label;

	public string Name => "dot";

	public int Label
	{
		get => _label;
		set => _label = value - 1;
	}

	public int Area() => 0;

	public int Scaled(int by) => by;
}

/// <summary>An open class whose constructor takes nothing, which a derived constructor calls without base().</summary>
internal class Counter
{
	public Counter()
	{
		Count = 1;
	}

	public int Count { get; protected set; }

	public virtual int Next()
	{
		Count += 1;
		return Count;
	}
}

internal sealed class Doubler : Counter
{
	public Doubler(int start)
	{
		Count = Count + start;
	}

	public override int Next()
	{
		Count *= 2;
		return Count;
	}
}

/// <summary>Calls through the interface and the base, type tests, patterns, as and casts.</summary>
internal static class Shapes
{
	public static int Total(IShape[] shapes)
	{
		var sum = 0;
		foreach (var shape in shapes)
			sum += shape.Area() * 1000 + shape.Scaled(2) * 10 + shape.Name.Length;
		return sum;
	}

	public static int Corners(IShape shape)
	{
		if (shape is Rect rect)
			return rect.Corners * 10 + rect.Width;
		if (shape is not Circle circle)
			return -1;
		return circle.Radius;
	}

	public static int Radius(IShape shape)
	{
		var circle = shape as Circle;
		return circle is null ? 0 : circle.Radius;
	}

	public static int Side(Shape shape) => shape is Square ? ((Square)shape).Width : -2;

	public static int Weigh(IShape shape) => ((Shape)shape).Weight;

	public static bool IsRound(IShape shape) => shape is Circle && !(shape is Rect);
}
