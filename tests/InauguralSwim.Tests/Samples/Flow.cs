namespace InauguralSwim.Tests.Samples;

internal delegate void Visit(int value);

internal delegate int Draw();

/// <summary>An exception of the sources, with a property of its own.</summary>
internal class ParseFailure : Exception
{
	public ParseFailure(string message, int at)
		: base(message)
	{
		At = at;
	}

	public int At { get; }
}

/// <summary>An exception that derives from another of the sources.</summary>
internal sealed class EmptyInput : ParseFailure
{
	public EmptyInput()
		: base("empty input", 0)
	{
	}
}

/// <summary>
/// A resource that using disposes of. It counts in a log what is made, what is disposed of and what is spent, and a
/// local function of an instance method reads its fields.
/// </summary>
internal sealed class Till : IDisposable
{
	private readonly int[] _log;

	public Till(int[] log)
	{
		_log = log;
		_log[0]++;
	}

	public void Spend(int amount)
	{
		if (amount < 0)
			throw new ArgumentException("A negative amount.");
		_log[2] += amount;
	}

	public int Weighted(int factor)
	{
		return Scale(_log[2]);

		int Scale(int value) => value * factor + _log[0];
	}

	public void Dispose() => _log[1]++;
}

/// <summary>
/// Local functions, static and capturing, lambdas that change the locals they capture, patterns, switches with when,
/// exceptions of the sources and of .NET caught and thrown again, and using.
/// </summary>
internal static class Flow
{
	/// <summary>A capturing local function that calls a static one, both after the return.</summary>
	public static int SumOfSquares(int[] values)
	{
		var total = 0;
		foreach (var value in values)
			Add(value);
		return total + Twice(1);

		void Add(int value) => total += Square(value);
		static int Square(int value) => value * value;
		static int Twice(int value) => value * 2;
	}

	/// <summary>A recursive local function that captures a parameter.</summary>
	public static int Digits(int value, int radix)
	{
		return Count(value);

		int Count(int rest) => rest < radix ? 1 : 1 + Count(rest / radix);
	}

	/// <summary>A lambda that changes two captured locals and reads a parameter.</summary>
	public static int Counted(int[] values, int limit)
	{
		var count = 0;
		var largest = int.MinValue;
		Visit visit = value =>
		{
			if (value > limit)
				count++;
			largest = Math.Max(largest, value);
		};
		foreach (var value in values)
			visit(value);
		return count * 1000 + largest;
	}

	/// <summary>A lambda that outlives its method and changes the local it captures each time it runs.</summary>
	public static Draw Counter(int start)
	{
		var next = start;
		return () => next++;
	}

	/// <summary>Relational and logical patterns of constants in a switch expression.</summary>
	public static int Classify(int value) => value switch
	{
		< 0 => -1,
		0 => 0,
		> 0 and < 10 => 1,
		(>= 10 and <= 99) or 1000 => 2,
		_ => 3,
	};

	public static bool IsLetter(char c) => c is (>= 'a' and <= 'z') or (>= 'A' and <= 'Z');

	public static bool IsNotDigit(char c) => c is not (>= '0' and <= '9');

	public static int Bucket(double value) => value switch
	{
		< 0.5 => 0,
		< 1.5 => 1,
		_ => 2,
	};

	/// <summary>A property pattern of one level on a string, and on a nullable value.</summary>
	public static bool IsShort(string? text) => text is { Length: > 0 and < 4 };

	public static int OrZero(int? value) => value is > 0 and var positive ? positive : 0;

	/// <summary>Type patterns, property patterns with and without a type and a local, and when, in a switch statement.</summary>
	public static int Score(IShape? shape)
	{
		switch (shape)
		{
			case Square square when square.Width > 3:
				return 4000 + square.Width;
			case Rect { Width: > 2, Height: < 5 } rect:
				return rect.Width * 10 + rect.Height;
			case Circle { Radius: var radius } when radius > 1:
				return 300 + radius;
			case Circle:
				return 3;
			case null:
				return -1;
			default:
				return 0;
		}
	}

	/// <summary>A type pattern and a property pattern with a type in a switch expression.</summary>
	public static int Corners(IShape shape) => shape switch
	{
		Square { Width: 1 } => 1,
		Rect rect when rect.Width == rect.Height => rect.Corners * 10,
		Rect rect => rect.Corners,
		Dot => -1,
		_ => 0,
	};

	/// <summary>A switch over an int with a local of the value and when.</summary>
	public static int Steps(int value)
	{
		switch (value % 7)
		{
			case 0:
				return 0;
			case var rest when rest > 3:
				return rest * 2;
			case > 0 and var small:
				return small;
			default:
				return -1;
		}
	}

	/// <summary>Throws an exception of the sources, or the one derived from it.</summary>
	public static int Parse(string text)
	{
		if (text.Length == 0)
			throw new EmptyInput();
		var value = 0;
		for (var i = 0; i < text.Length; i++)
		{
			var c = text[i];
			if (c is < '0' or > '9')
				throw new ParseFailure("not a digit: " + c, i);
			value = value * 10 + (c - '0');
		}

		return value;
	}

	/// <summary>Catches the derived exception before its base, reads the base's message and property, and runs finally each time.</summary>
	public static int TryParse(string text, int[] log)
	{
		try
		{
			return Parse(text);
		}
		catch (EmptyInput)
		{
			log[0]++;
			return -1;
		}
		catch (ParseFailure failure)
		{
			log[1] += failure.At;
			return -100 - failure.Message.Length;
		}
		finally
		{
			log[2]++;
		}
	}

	/// <summary>The message of an exception of the sources that a catch clause caught.</summary>
	public static string Problem(string text)
	{
		try
		{
			Parse(text);
			return "none";
		}
		catch (ParseFailure failure)
		{
			return failure.Message;
		}
	}

	/// <summary>Throws again from a catch clause, with throw; and with throw of the caught exception, to a try around it.</summary>
	public static int Rethrown(string text, int[] log)
	{
		try
		{
			try
			{
				return Parse(text);
			}
			catch (EmptyInput empty)
			{
				log[0] += 10;
#pragma warning disable CA2200 // The sample throws the caught exception by its name, which every target writes as it writes throw;.
				throw empty;
#pragma warning restore CA2200
			}
			catch (ParseFailure failure)
			{
				log[0] += failure.At;
				throw;
			}
		}
		catch (ParseFailure again)
		{
			return again.At * 10 + (again is EmptyInput ? 1 : 2);
		}
	}

	/// <summary>
	/// Catches the exceptions of .NET that each target has its own of, ArgumentNullException as the ArgumentException it
	/// derives from, Math.Clamp's, and one that only a catch of every exception catches.
	/// </summary>
	public static int Guarded(int which)
	{
		try
		{
			switch (which)
			{
				case 0:
					throw new ArgumentException("bad argument");
				case 1:
					throw new InvalidOperationException("bad state");
				case 2:
					throw new IndexOutOfRangeException("bad index");
				case 3:
					throw new ArgumentNullException(nameof(which));
				case 4:
					return Math.Clamp(which, 5, 3);
				case 5:
					throw new FormatException("bad format");
				default:
					return which;
			}
		}
		catch (ArgumentException)
		{
			return 10;
		}
		catch (InvalidOperationException)
		{
			return 20;
		}
		catch (IndexOutOfRangeException)
		{
			return 30;
		}
		catch
		{
			return 40;
		}
	}

	/// <summary>A catch of InvalidOperationException that an exception of another type passes through, to a catch of Exception.</summary>
	public static int Passed(int which)
	{
		try
		{
			try
			{
				if (which > 0)
					throw new IndexOutOfRangeException("past the end");
				throw new InvalidOperationException("not now");
			}
			catch (InvalidOperationException)
			{
				return 1;
			}
		}
		catch (Exception)
		{
			return 2;
		}
	}

	/// <summary>A using declaration and a using statement, whose resources are disposed of when the code they hold throws too.</summary>
	public static int Used(int[] log, int amount)
	{
		try
		{
			using var till = new Till(log);
			till.Spend(amount);
			using (var second = new Till(log))
			{
				second.Spend(1);
			}

			return till.Weighted(3);
		}
		catch (ArgumentException)
		{
			return -log[1];
		}
	}

	/// <summary>A lambda and a local function that assign locals of the method around them, which only the method reads.</summary>
	public static int ProbeCapturedWrites()
	{
		var count = 0;
		var last = -1;
		Action set = () => { count = 5; };
		set();
		Note(7);
		return count * 100 + last;

		void Note(int value) => last = value;
	}
}
