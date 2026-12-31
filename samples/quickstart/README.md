# Quickstart

A small C# library of logic, which InauguralSwim writes as a TypeScript, a Dart and a Java package. `src/Luhn.cs` checks
the Luhn digit of card numbers, and `src/RunningStats.cs` keeps the mean, the variance and the range of a run of numbers.
`src/RunningStats.DotNet.cs` adds `AddRange` and `ToString`, which are marked `[DotNetOnly]`, so no target has them.
`src/Bearing.cs` gives the angle of a line with `JsMath.Atan2`, which gives the same double in .NET and in each target.
`swim.json` lists the one unit `logic`, read from `src`, and the three targets, each with a package name.

## The commands

Build the library, then write its targets:

```bash
cd samples/quickstart
dotnet build
dotnet build -t:SwimBuild
```

`Quickstart.csproj` references three packages, and needs no tool installed. InauguralSwim.Build carries the transpiler.
It runs `swim check` after compile, and `swim build` on `dotnet build -t:SwimBuild`. InauguralSwim.Annotations adds the
attributes of the escape hatches, such as `[DotNetOnly]`, as a source file. InauguralSwim.Portable adds `JsMath` as
source files, and each target writes it in its runtime folder. A construct outside the subset fails the
build with an error at its file and line, which an editor shows at that line:

```text
/path/to/quickstart/src/Totals.cs(10): error SWIMlinq: Enumerable.Sum is LINQ, which is not in the subset. Write a loop.
```

`dotnet build -t:SwimBuild` writes a package of each language under `out`, and each builds with its own tools:

```bash
cd out/ts && npm install && npx tsc
cd out/dart && dart pub get && dart analyze
cd out/java && mvn package
```

The TypeScript package exports `quickstart/logic`, the Dart package is imported as `package:quickstart/logic.dart`, and
the Java classes are in the package `com.example.quickstart.logic` of the artifact `com.example:quickstart`.

`dotnet pack` writes the library's own package, which lists no InauguralSwim package as a dependency. Each reference
sets `PrivateAssets="all"`, and the pack fails without it. The library's assembly has no InauguralSwim attribute on any
type or member, because the attributes are marked `[Conditional]`, and it references no assembly of InauguralSwim.
`JsMath` and the attributes are internal classes of the assembly.

`Directory.Build.props` and `Directory.Packages.props` are empty. They keep the build settings of the InauguralSwim
repository out of the sample, and a project of your own does not need them.

## One type in each language

`Luhn` in C#:

```csharp
namespace Quickstart;

/// <summary>The Luhn checksum of card and account numbers.</summary>
public static class Luhn
{
	/// <summary>Whether the number ends with its check digit. A character that is not a digit makes it invalid.</summary>
	public static bool IsValid(ReadOnlySpan<char> number)
	{
		var sum = Sum(number, false);
		return number.Length > 1 && sum >= 0 && sum % 10 == 0;
	}

	/// <summary>The digit that makes the payload valid when it is appended, or -1 when the payload holds a character that is not a digit.</summary>
	public static int CheckDigit(ReadOnlySpan<char> payload)
	{
		var sum = Sum(payload, true);
		return sum < 0 ? -1 : (10 - sum % 10) % 10;
	}

	private static int Sum(ReadOnlySpan<char> digits, bool doubleLast)
	{
		var sum = 0;
		var twice = doubleLast;
		for (var i = digits.Length - 1; i >= 0; i--)
		{
			var c = digits[i];
			if (c < '0' || c > '9')
				return -1;
			var digit = c - '0';
			if (twice)
			{
				digit *= 2;
				if (digit > 9)
					digit -= 9;
			}
			sum += digit;
			twice = !twice;
		}
		return sum;
	}
}
```

A span parameter is three in every target: the string or the array of chars, the offset into it and the length. A public
method tests which of the two it received and calls the body for it, so a string is not copied.
[docs/subset/spans.md](../../docs/subset/spans.md) gives the lowering of each construct.

`out/ts/src/logic/Luhn.ts`:

```ts
// Written by InauguralSwim from C#. Do not edit.

export class Luhn {

	static isValid(number_a: string | Uint16Array, number_o: number, number_n: number): boolean {
		if (typeof number_a === "string") {
			return Luhn.isValidOnText(number_a as string, number_o, number_n);
		} else {
			return Luhn.isValidOnChars(number_a as Uint16Array, number_o, number_n);
		}
	}

	static isValidOnText(number_a: string, number_o: number, number_n: number): boolean {
		let sum: number = Luhn.sumOnText(number_a, number_o, number_n, false);
		return ((number_n > 1) && (sum >= 0)) && ((sum % 10) === 0);
	}

	static isValidOnChars(number_a: Uint16Array, number_o: number, number_n: number): boolean {
		let sum: number = Luhn.sumOnChars(number_a, number_o, number_n, false);
		return ((number_n > 1) && (sum >= 0)) && ((sum % 10) === 0);
	}

	static checkDigit(payload_a: string | Uint16Array, payload_o: number, payload_n: number): number {
		if (typeof payload_a === "string") {
			return Luhn.checkDigitOnText(payload_a as string, payload_o, payload_n);
		} else {
			return Luhn.checkDigitOnChars(payload_a as Uint16Array, payload_o, payload_n);
		}
	}

	static checkDigitOnText(payload_a: string, payload_o: number, payload_n: number): number {
		let sum: number = Luhn.sumOnText(payload_a, payload_o, payload_n, true);
		return (sum < 0) ? (-1) : ((10 - (sum % 10)) % 10);
	}

	static checkDigitOnChars(payload_a: Uint16Array, payload_o: number, payload_n: number): number {
		let sum: number = Luhn.sumOnChars(payload_a, payload_o, payload_n, true);
		return (sum < 0) ? (-1) : ((10 - (sum % 10)) % 10);
	}

	private static sumOnText(digits_a: string, digits_o: number, digits_n: number, doubleLast: boolean): number {
		let sum: number = 0;
		let twice: boolean = doubleLast;
		for (let i: number = digits_n - 1; i >= 0; i--) {
			let c: number = digits_a.charCodeAt(digits_o + i);
			if ((c < 48) || (c > 57)) {
				return -1;
			}
			let digit: number = c - 48;
			if (twice) {
				digit *= 2;
				if (digit > 9) {
					digit -= 9;
				}
			}
			sum += digit;
			twice = !twice;
		}
		return sum;
	}

	private static sumOnChars(digits_a: Uint16Array, digits_o: number, digits_n: number, doubleLast: boolean): number {
		let sum: number = 0;
		let twice: boolean = doubleLast;
		for (let i: number = digits_n - 1; i >= 0; i--) {
			let c: number = digits_a[digits_o + i];
			if ((c < 48) || (c > 57)) {
				return -1;
			}
			let digit: number = c - 48;
			if (twice) {
				digit *= 2;
				if (digit > 9) {
					digit -= 9;
				}
			}
			sum += digit;
			twice = !twice;
		}
		return sum;
	}
}
```

`out/dart/lib/src/logic/luhn.dart`:

```dart
// Written by InauguralSwim from C#. Do not edit.
// ignore_for_file: non_constant_identifier_names, unused_local_variable, unnecessary_this, constant_identifier_names, unnecessary_non_null_assertion, unnecessary_cast, dead_null_aware_expression, unnecessary_null_comparison, invalid_null_aware_operator, equal_elements_in_set
part of '../../logic.dart';

abstract final class Luhn {

	@pragma('vm:prefer-inline')
	static bool isValid(Object number_a, int number_o, int number_n) {
		if (number_a is String) {
			return Luhn.isValidOnText(number_a, number_o, number_n);
		} else {
			return Luhn.isValidOnChars(number_a as Uint16List, number_o, number_n);
		}
	}

	@pragma('vm:prefer-inline')
	static bool isValidOnText(String number_a, int number_o, int number_n) {
		int sum = Luhn.sumOnText(number_a, number_o, number_n, false);
		return ((number_n > 1) && (sum >= 0)) && ((sum.remainder(10)) == 0);
	}

	@pragma('vm:prefer-inline')
	static bool isValidOnChars(Uint16List number_a, int number_o, int number_n) {
		int sum = Luhn.sumOnChars(number_a, number_o, number_n, false);
		return ((number_n > 1) && (sum >= 0)) && ((sum.remainder(10)) == 0);
	}

	@pragma('vm:prefer-inline')
	static int checkDigit(Object payload_a, int payload_o, int payload_n) {
		if (payload_a is String) {
			return Luhn.checkDigitOnText(payload_a, payload_o, payload_n);
		} else {
			return Luhn.checkDigitOnChars(payload_a as Uint16List, payload_o, payload_n);
		}
	}

	@pragma('vm:prefer-inline')
	static int checkDigitOnText(String payload_a, int payload_o, int payload_n) {
		int sum = Luhn.sumOnText(payload_a, payload_o, payload_n, true);
		return (sum < 0) ? (-1) : ((10 - (sum.remainder(10))).remainder(10));
	}

	@pragma('vm:prefer-inline')
	static int checkDigitOnChars(Uint16List payload_a, int payload_o, int payload_n) {
		int sum = Luhn.sumOnChars(payload_a, payload_o, payload_n, true);
		return (sum < 0) ? (-1) : ((10 - (sum.remainder(10))).remainder(10));
	}

	static int sumOnText(String digits_a, int digits_o, int digits_n, bool doubleLast) {
		int sum = 0;
		bool twice = doubleLast;
		for (int i = digits_n - 1; i >= 0; i--) {
			int c = digits_a.codeUnitAt(digits_o + i);
			if ((c < 48) || (c > 57)) {
				return -1;
			}
			int digit = c - 48;
			if (twice) {
				digit *= 2;
				if (digit > 9) {
					digit -= 9;
				}
			}
			sum += digit;
			twice = !twice;
		}
		return sum;
	}

	static int sumOnChars(Uint16List digits_a, int digits_o, int digits_n, bool doubleLast) {
		int sum = 0;
		bool twice = doubleLast;
		for (int i = digits_n - 1; i >= 0; i--) {
			int c = digits_a[digits_o + i];
			if ((c < 48) || (c > 57)) {
				return -1;
			}
			int digit = c - 48;
			if (twice) {
				digit *= 2;
				if (digit > 9) {
					digit -= 9;
				}
			}
			sum += digit;
			twice = !twice;
		}
		return sum;
	}
}
```

`out/java/src/main/java/com/example/quickstart/logic/Luhn.java`:

```java
// Written by InauguralSwim from C#. Do not edit.
package com.example.quickstart.logic;

public final class Luhn {

	private Luhn() {
	}

	public static boolean isValid(Object number_a, int number_o, int number_n) {
		if (number_a instanceof String) {
			return Luhn.isValidOnText((String) number_a, number_o, number_n);
		} else {
			return Luhn.isValidOnChars((char[]) number_a, number_o, number_n);
		}
	}

	public static boolean isValidOnText(String number_a, int number_o, int number_n) {
		int sum = Luhn.sumOnText(number_a, number_o, number_n, false);
		return ((number_n > 1) && (sum >= 0)) && ((sum % 10) == 0);
	}

	public static boolean isValidOnChars(char[] number_a, int number_o, int number_n) {
		int sum = Luhn.sumOnChars(number_a, number_o, number_n, false);
		return ((number_n > 1) && (sum >= 0)) && ((sum % 10) == 0);
	}

	public static int checkDigit(Object payload_a, int payload_o, int payload_n) {
		if (payload_a instanceof String) {
			return Luhn.checkDigitOnText((String) payload_a, payload_o, payload_n);
		} else {
			return Luhn.checkDigitOnChars((char[]) payload_a, payload_o, payload_n);
		}
	}

	public static int checkDigitOnText(String payload_a, int payload_o, int payload_n) {
		int sum = Luhn.sumOnText(payload_a, payload_o, payload_n, true);
		return (sum < 0) ? (-1) : ((10 - (sum % 10)) % 10);
	}

	public static int checkDigitOnChars(char[] payload_a, int payload_o, int payload_n) {
		int sum = Luhn.sumOnChars(payload_a, payload_o, payload_n, true);
		return (sum < 0) ? (-1) : ((10 - (sum % 10)) % 10);
	}

	private static int sumOnText(String digits_a, int digits_o, int digits_n, boolean doubleLast) {
		int sum = 0;
		boolean twice = doubleLast;
		for (int i = digits_n - 1; i >= 0; i--) {
			char c = digits_a.charAt(digits_o + i);
			if ((c < (char) 48) || (c > (char) 57)) {
				return -1;
			}
			int digit = c - (char) 48;
			if (twice) {
				digit *= 2;
				if (digit > 9) {
					digit -= 9;
				}
			}
			sum += digit;
			twice = !twice;
		}
		return sum;
	}

	private static int sumOnChars(char[] digits_a, int digits_o, int digits_n, boolean doubleLast) {
		int sum = 0;
		boolean twice = doubleLast;
		for (int i = digits_n - 1; i >= 0; i--) {
			char c = digits_a[digits_o + i];
			if ((c < (char) 48) || (c > (char) 57)) {
				return -1;
			}
			int digit = c - (char) 48;
			if (twice) {
				digit *= 2;
				if (digit > 9) {
					digit -= 9;
				}
			}
			sum += digit;
			twice = !twice;
		}
		return sum;
	}
}
```
