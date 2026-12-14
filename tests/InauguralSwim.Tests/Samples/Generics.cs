namespace InauguralSwim.Tests.Samples;

/// <summary>A generic interface: a getter of its type parameter and methods, one of which takes a value of it.</summary>
internal interface IHolder<T>
{
	T Value { get; }

	int Changes();

	int Score(T item);
}

/// <summary>A generic delegate of the sources.</summary>
internal delegate TResult Mapper<T, TResult>(T value);

/// <summary>
/// A generic class that implements a generic interface: a field and an auto-property of its type parameter, a generic
/// method, and the delegates of .NET that take and give its type parameter.
/// </summary>
internal class Box<T> : IHolder<T>
{
	private T _value;
	private int _changes;

	public Box(T value)
	{
		_value = value;
		Last = value;
	}

	public T Last { get; set; }

	public T Value => _value;

	public int Changes() => _changes;

	public virtual int Score(T item) => item is null ? -1 : _changes * 10;

	public void Put(T value)
	{
		Last = _value;
		_value = value;
		_changes++;
	}

	public TResult Map<TResult>(Mapper<T, TResult> mapper) => mapper(_value);

	public bool Matches(Predicate<T> test) => test(_value);

	public void Each(Action<T> action)
	{
		action(Last);
		action(_value);
	}

	public T Pick(Func<T, T, T> choose) => choose(Last, _value);
}

/// <summary>A class that extends a generic class with a class of the sources as its type argument, and overrides a member that takes it.</summary>
internal sealed class ShapeBox : Box<Shape>
{
	public ShapeBox(Shape shape)
		: base(shape)
	{
	}

	public override int Score(Shape item) => item.Area() + Changes();
}

/// <summary>A class that implements a generic interface with a class of the sources as its type argument.</summary>
internal sealed class Shelf : IHolder<Rect>
{
	private readonly Rect _rect;

	public Shelf(Rect rect)
	{
		_rect = rect;
	}

	public Rect Value => _rect;

	public int Changes() => 0;

	public int Score(Rect item) => item.Width * 100 + _rect.Height;
}

/// <summary>A generic class whose type parameter is constrained to class and to an interface of the sources, with default of it.</summary>
internal sealed class Heaviest<T>
	where T : class, IShape
{
	private T? _best;

	public T? Best => _best;

	public void Offer(T item)
	{
		if (_best is null || item.Area() > _best.Area())
			_best = item;
	}

	public T? Reset()
	{
		var held = _best;
		_best = default;
		return held;
	}
}

/// <summary>Sums what an action gives it, as an instance method that becomes an Action.</summary>
internal sealed class Tally
{
	public int Sum { get; private set; }

	public void Add(int value) => Sum = unchecked(Sum * 31 + value);

	public void Tick() => Sum += 1;
}

/// <summary>Generic methods, with Func, Comparison and Predicate, and the constraint notnull.</summary>
internal static class Generics
{
	public static T Pick<T>(bool first, T a, T b) => first ? a : b;

	public static T Same<T>(T value) => Pick(true, value, value);

	public static TResult Apply<T, TResult>(T value, Func<T, TResult> map) => map(value);

	public static T Larger<T>(T a, T b, Comparison<T> comparison) => comparison(a, b) >= 0 ? a : b;

	public static int Count<T>(IHolder<T> holder, Predicate<T> test) => test(holder.Value) ? 1 : 0;

	public static int Total<T>(T item, Func<int> start)
		where T : notnull, IShape => start() + item.Area();

	public static int CompareInts(int a, int b) => a - b;

	public static int Twice(int value) => value * 2;
}
