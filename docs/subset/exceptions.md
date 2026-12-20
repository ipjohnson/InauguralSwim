# Exceptions

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `class Failure : Exception`, `: base(message)` | `class Failure extends Error`, `super(message);` | `class Failure implements Exception` with `final String message;`, `: message = message` | `class Failure extends RuntimeException`, `super(message);` |
| `: base()`, no `: base`, no constructor | `super("Exception of type 'Space.Failure' was thrown.");` | `: message = "Exception of type 'Space.Failure' was thrown."` | `super("Exception of type 'Space.Failure' was thrown.");` |
| `class NotDrawn(string kind) : NotSupportedException($"{kind} is not drawn.")` | `class NotDrawn extends Error`, `super(...)` | `class NotDrawn implements Exception`, `: message = ...` | `class NotDrawn extends RuntimeException`, `super(...)` |
| `: base(message, inner)`, a parameter `Exception inner` | `super(message);`, `inner: unknown` | `: message = message`, `Object inner` | `super(message);`, `RuntimeException inner` |
| `failure.Message` | `failure.message` | `failure.message` | `failure.getMessage()` |
| `throw new Failure("x")`, `throw failure;` | `throw new Failure("x");` | `throw Failure("x");` | `throw new Failure("x");` |
| `ArgumentException` | `ArgumentException` of the feature `exceptions` | `ArgumentError` | `IllegalArgumentException` |
| `InvalidOperationException` | `InvalidOperationException` of the feature `exceptions` | `StateError` | `IllegalStateException` |
| `IndexOutOfRangeException` | `IndexOutOfRangeException` of the feature `exceptions` | `RangeError` | `IndexOutOfBoundsException` |
| `KeyNotFoundException` | `KeyNotFoundException` of the feature `exceptions` | `KeyNotFoundException` of the feature `exceptions` | `java.util.NoSuchElementException` |
| `DecoderFallbackException`, `EncoderFallbackException` | the class of each of the feature `exceptions`, which extends `ArgumentException` | the same, which extends `ArgumentError` | `Exceptions.DecoderFallbackException` and `Exceptions.EncoderFallbackException` of the feature `exceptions`, which extend `IllegalArgumentException` |
| `FormatException`, `new FormatException(text)` | `FormatException` of the feature `exceptions`, `new FormatException(text)` | `FormatException`, Dart's own, `FormatException(text)` | `Exceptions.FormatException` of the feature `exceptions`, `new Exceptions.FormatException(text)` |
| `InvalidDataException`, `new InvalidDataException(text)` | `InvalidDataException` of the feature `exceptions`, `new InvalidDataException(text)` | the same, without `new` | `Exceptions.InvalidDataException` of the feature `exceptions`, `new Exceptions.InvalidDataException(text)` |
| `JsonException`, `new JsonException(text)` | `JsonException` of the feature `exceptions`, `new JsonException(text)` | the same, without `new` | `Exceptions.JsonException` of the feature `exceptions`, `new Exceptions.JsonException(text)` |
| another exception of .NET, as `new TimeoutException("x")` | `throw new Error("TimeoutException: x")` | `throw Exception("TimeoutException: x")` | `throw new RuntimeException("TimeoutException: x")` |
| `try { } catch (Failure f) { } catch (ArgumentException) { } catch { } finally { }` | `try { } catch (e) { if (e instanceof Failure) { } else if (e instanceof ArgumentException) { } else { } } finally { }` | the same, with `is` | a catch clause of each type, and of `RuntimeException` for every exception |
| `throw;` | `throw e;` | `rethrow;` | `throw e;` |
| `x ?? throw new Failure("x")`, `c ? v : throw ...`, `_ => throw ...` | `x ?? (() => { throw new Failure("x"); })()` | `x ?? (throw Failure("x"))` | `ThrowExpression.<Foo>raise(new Failure("x"))` of the feature `throw_expression` |
| `ArgumentNullException.ThrowIfNull(x)` | `if (x === null) { throw new ArgumentException("ArgumentNullException: x"); }` | the same, with `ArgumentError` | the same, with `IllegalArgumentException` |
| `ArgumentException.ThrowIfNullOrEmpty(s)`, `ThrowIfNullOrWhiteSpace(s)` | `if (s === null) { throw new ArgumentException("ArgumentNullException: s"); } if (!s) { throw new ArgumentException("ArgumentException: s"); }`, the second test `CharIsWhiteSpace.isNullOrWhiteSpace(s)` | the same, with `ArgumentError` and Dart's test of `IsNullOrEmpty` | the same, with `IllegalArgumentException` and Java's test of `IsNullOrEmpty` |
| `ArgumentOutOfRangeException.ThrowIfNegative(n)`, `ThrowIfGreaterThan(n, m)` | `if (n < 0) { throw new ArgumentException("ArgumentOutOfRangeException: n"); }`, `if (n > m) ...` | the same, with `ArgumentError` | the same, with `IllegalArgumentException` |
| `using (var r = new R()) { }`, `using var r = new R();` | `let r: R = new R(); try { } finally { r.dispose(); }` | the same | the same |

- **An exception of the sources is a class that derives from `Exception`**, directly or through another of the
  sources, and each target writes it as an exception of its own. A constructor that calls `base(message)` gives it
  the sources' message. One that calls `base()` or no other constructor, and a class that declares no constructor,
  give it .NET's message of its type, `Exception of type 'Space.Outer+Failure' was thrown.`, with the full name of the
  type that reflection gives, which the output writes as a literal. `base(message, inner)` gives it the message, and
  the inner exception is not kept, because the subset reads no inner exception. `Exception` as the type of a
  parameter, a field or a local is the target's type of every exception it throws: `unknown`, which a catch clause
  of TypeScript gives, `Object` in Dart and `RuntimeException` in Java. When `ts` or `dart` is a target, it has one
  constructor, which the rule `overload` holds, as for a class that extends another. A class of the sources may extend
  an exception of .NET that is not bound or replaced and derives from none that is, as `NotSupportedException`, as it
  extends `Exception`, because only a catch of every exception catches that exception of .NET, as below. Its
  constructor calls `base(message)` or `base(message, inner)`, and `base()` and a class without a constructor are
  refused with the rule `exception`, because .NET's message of `base()` is that exception's own text. A member whose name in the
  output is one of the target's exception, as `message`, `name`, `stack` or `getMessage`, is refused with the rule
  `exception`. Java writes `serialVersionUID`, because `Throwable` is serializable, and each instance field `transient`,
  because a type of the sources is not. It costs nothing.
- **`ArgumentException`, `InvalidOperationException`, `IndexOutOfRangeException` and `KeyNotFoundException` are each
  target's own**, bound in the built-in binding file, which writes their type and their constructor of a message.
  A new bound exception made as a value by another constructor, as `Make() => new ArgumentException(text, name)`, is
  made by its constructor of a message, with the text of its type and its constant message, as a throw of it is, and
  its values are not evaluated, as there.
  TypeScript has none of its own, so the feature `exceptions` declares a class of each that extends `Error`. Dart has no
  `KeyNotFoundException`, so the feature declares one there too. A new exception of .NET that derives from
  one of them, as `ArgumentNullException`, is thrown as that one, so a catch of it catches it as .NET's does.
  `DecoderFallbackException` and `EncoderFallbackException`, which the feature `utf8_encoding` throws, are bound too,
  to a class of each of the feature `exceptions` that extends the target's `ArgumentException`, as
  [UTF-8, Ascii and Rune](utf-8-ascii-and-rune.md) gives. `FormatException`, `InvalidDataException` and `JsonException` are
  bound with their constructor of a message, so a catch of each catches them, and of nothing else, as in .NET: TypeScript's are
  classes of the feature `exceptions` that extend `Error`, Dart's `FormatException` is its own and its
  `InvalidDataException` and `JsonException` the feature's, and Java's are classes of `Exceptions` that extend `RuntimeException`. The
  feature `double_parse` and `int.Parse` throw the bound `FormatException`, and the features of [JSON](json.md) throw the
  bound `JsonException`, as .NET's do. Another new exception of .NET is the target's error of throw,
  with the text of its type and its constant message, which only a catch of every exception catches. A new bound
  exception made with another constructor, as `new InvalidDataException(text, inner)`, is thrown as one of its type with
  the text of its type and its constant message, because an inner exception is not read in the subset.
- **`ArgumentNullException.ThrowIfNull(x)` is a statement of its own**, which throws `ArgumentNullException` as a new
  exception of .NET is thrown, so a catch of `ArgumentException` catches it. It tests a reference: a value is refused
  with the rule `call`.
- **The ThrowIf methods of `ArgumentException` and `ArgumentOutOfRangeException` are statements of their own** too, each
  an `if` that throws as a new exception of .NET is thrown, so a catch of `ArgumentException` catches each, as in .NET.
  `ThrowIfNullOrEmpty` and `ThrowIfNullOrWhiteSpace` throw `ArgumentNullException` for null and `ArgumentException` for
  an empty string or one of white space, as `string.IsNullOrEmpty` and `string.IsNullOrWhiteSpace` give it.
  `ThrowIfZero`, `ThrowIfNegative`, `ThrowIfNegativeOrZero`, `ThrowIfEqual`, `ThrowIfNotEqual`, `ThrowIfGreaterThan`,
  `ThrowIfGreaterThanOrEqual`, `ThrowIfLessThan` and `ThrowIfLessThanOrEqual` test an int or a long. A double is refused
  with the rule `call`, because .NET tests its sign, so -0.0 is negative, and orders NaN below every number. The tested
  value is read into a local when it is not a name, and the name the exception gives is the argument's text or a
  constant `paramName`. A `paramName` without a side effect that is not a constant, as a parameter that holds a name,
  gives no name: the text is the exception's type alone. The subset reads no `Message` of an exception of .NET, so the
  name is in the text only, and `ThrowIfNull` of `ArgumentNullException` gives no name in the same way. Of constants, whose result C# knows, the output writes nothing, or throws in `if (true)`, because
  tsc refuses a test of constants, as `!""`, and Java a statement after a `throw`. A call that is not a statement, and a
  `paramName` with a side effect, are refused with the rule `call`. Their cost is the test, as in .NET.
- **`Message` is read of an exception of the sources.** .NET writes its own text for its exceptions, which the targets
  do not, so `Message` of one of .NET is refused with the rule `exception`, a bound one's included: the text of a
  `FormatException` that `int.Parse` throws differs between .NET and the targets. Throw and catch an exception of a
  class of the sources where a message is read.
- **A catch clause catches an exception of the sources, a bound exception of .NET, or every exception**, as `catch` and
  `catch (Exception)` do. TypeScript and Dart test the one exception they catch against each clause's type in C#'s
  order, and throw it again when none matches. Dart's `RangeError` extends `ArgumentError`, so a clause of
  `ArgumentException` tests `e is ArgumentError && e is! RangeError`. Java writes a clause for each, and catches every
  exception as `RuntimeException`, because every exception the output throws is unchecked. A filter, a clause of
  another exception of .NET, and the name of a clause of `Exception` that is read other than to throw it are refused
  with the rule `exception`. **The cost** is a type test for each clause before the one that matches in
  TypeScript and Dart, which is what their engines do for a catch of a type.
- **`throw;` and `throw e;` of the caught exception throw it again**, in Dart with `rethrow`. A member or a lambda whose
  body is `=> throw ...` throws as a statement does.
- **A throw expression throws as a throw statement does**, as the right of `??`, a branch of a conditional or an arm of a
  switch expression, and is of the type of the expression around it. Dart writes its own `throw`. TypeScript calls an
  arrow function that throws, whose type is `never`. Java has none, so it calls `ThrowExpression.raise` of the feature
  `throw_expression`, which throws the exception and is of the type its type argument gives. Java writes `x ?? throw`
  with a left that has a side effect as `Objects.requireNonNullElseGet(x, () -> ...)`, so the exception is made of
  constants there, as a new exception of .NET with its constant message is, or the rule `coalesce` refuses it, because a
  Java lambda reads only a local that does not change. `throw e` of the caught exception is refused with the rule
  `exception`. **The cost** is a call where .NET throws, in TypeScript and Java, which only runs when it throws.
- **An exception that .NET throws itself is the target's**: an index past an array's end throws in Dart and Java, as
  `RangeError` and `IndexOutOfBoundsException`, which a catch of `IndexOutOfRangeException` catches, and does not throw
  in TypeScript. As with an index, .NET's tests hold it.
- **`using` is a try whose finally calls `Dispose`**, of each resource in turn, the last innermost, as C# does, and of
  the rest of the block for a using declaration. A resource is an object of a class or a struct of the sources that
  implements `IDisposable` with a public `Dispose`, which is a method of the type in the targets. A resource that may be
  null is tested first. An interface, a type of .NET and `await using` are refused with the rule `statement`. It costs
  nothing.

`Flow.cs` holds an exception of the sources and one derived from it, caught in order, its message and property read,
`finally`, `throw;` and `throw e;` to a try around them, the three exceptions of .NET, `ArgumentNullException` and
`Math.Clamp`'s caught as `ArgumentException`, one caught only by a catch of every exception, and a using declaration and
a using statement whose code throws.

`Checked.cs` hashes with `HashCode`, through a `ref` parameter and a copy, against `HashCode.Combine` of the same
values, compares a class with `IEquatable<T>` of itself by its `Equals(T)` and its override of `Equals`, throws and
catches `FormatException` of its own, of `int.Parse` and of `double.Parse`, `InvalidDataException` from a method that
makes it and thrown again, and `DecoderFallbackException` of strict UTF-8, and calls each ThrowIf method of
`ArgumentException` and `ArgumentOutOfRangeException`. The probes `Checked.ProbeHashCodes`, `Checked.ProbeEquatables`
and `Checked.ProbeExceptions` give .NET's results in every target. .NET's `HashCode` takes a seed at random, so
`ProbeHashCodes` gives whether hashes are equal, not the hashes.

`Indexers.cs` holds an indexer of a key read, assigned, compound-assigned and stepped, a generic one, one of two
indexes of a readonly struct, and one whose switch arm throws, throw expressions after `??` with a left with and
without a side effect, in a conditional and in a switch arm, lifted arithmetic and orderings of `int?` and `double?`,
sbyte casts, steps and compound assignments that wrap, and `Invoke` and `?.Invoke` of delegates. The probe
`TranspileProbe.ProbeIndexersAndThrows` gives .NET's results in every target.

`Callbacks.cs` throws and catches an exception that declares no constructor, one whose primary constructor calls
`base()` and one that calls `base(message, inner)`, and reads the message of each. Its probe
`Callbacks.ProbeBaseMessages` gives .NET's results in every target. `AppText.cs` throws from `ThrowIfNull` and
`ThrowIfNullOrWhiteSpace` with a name a parameter holds, and its probe `AppText.ProbeThrownNames` gives .NET's results
in every target.

`tests/InauguralSwim.Tests/Samples/Lineages.cs` throws an exception of the sources that extends `NotSupportedException`,
catches it by its class and by a catch of every exception, and reads its message, and the probe `Lineages.ProbeNotDrawn`
gives .NET's results in every target.
