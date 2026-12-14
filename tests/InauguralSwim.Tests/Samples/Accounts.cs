namespace InauguralSwim.Tests.Samples;

/// <summary>
/// An account: auto-properties with get, set and init, a setter with a body, a constructor that calls another, an out
/// parameter, optional parameters and a nested type.
/// </summary>
internal sealed class Account
{
	private int _limit;

	public Account(string name)
		: this(name, 100)
	{
		Opened = 1;
	}

	public Account(string name, int limit)
	{
		Name = name;
		Limit = limit;
	}

	public string Name { get; }

	public int Balance { get; set; }

	public int Opened { get; init; }

	public int Moves { get; private set; }

	public Account? Next { get; set; }

	public Entry Last { get; private set; } = new();

	/// <summary>A limit below 0 is 0.</summary>
	public int Limit
	{
		get => _limit;
		set
		{
			_limit = value < 0 ? 0 : value;
		}
	}

	public bool TryWithdraw(int amount, out int left)
	{
		if (amount > Balance + Limit)
		{
			left = Balance;
			return false;
		}

		Balance -= amount;
		Moves++;
		left = Balance;
		return true;
	}

	public Entry Post(int amount, string note = "move", bool credit = false)
	{
		Last = new() { Amount = credit ? amount : -amount, Note = note };
		return Last;
	}

	/// <summary>A line of an account, which the output names AccountEntry.</summary>
	internal sealed class Entry
	{
		public int Amount { get; init; }

		public string Note { get; init; } = "";

		public int Weight => Amount * Note.Length;
	}
}

/// <summary>Overloads of a method, out parameters passed on, discards and objects made with initializers.</summary>
internal static class Ledger
{
	public static int Scale(int value) => value * 3;

	public static double Scale(double value) => value * 1.5;

	public static int Scale(int value, int by) => value * by;

	public static bool TryParseDigit(char c, out int digit)
	{
		digit = c - '0';
		return digit >= 0 && digit <= 9;
	}

	public static bool TryFirstDigit(string text, out int digit)
	{
		for (var i = 0; i < text.Length; i++)
		{
			if (TryParseDigit(text[i], out digit))
				return true;
		}

		digit = -1;
		return false;
	}

	public static bool TryFind(Account[] accounts, string name, out Account? found)
	{
		foreach (var account in accounts)
		{
			if (account.Name == name)
			{
				found = account;
				return true;
			}
		}

		found = null;
		return false;
	}

	public static int Total(Account[] accounts)
	{
		var sum = 0;
		foreach (var account in accounts)
			sum += account.Balance;
		return sum;
	}

	public static Account Open(string name, int balance) => new Account(name) { Balance = balance };

	public static Account.Entry Twice(Account.Entry entry)
	{
		return new Account.Entry { Amount = entry.Amount * 2, Note = entry.Note };
	}
}
