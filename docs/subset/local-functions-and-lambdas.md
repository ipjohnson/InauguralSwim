# Local functions and lambdas

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `void Add(int v) => total += v;`, `static int Square(int v) => v * v;` | `const add = (v: number): void => { total += v; };` | `void add(int v) => total += v;` | `private static void sum_add(int v, int[] total)`, a method of the class |
| `Add(value)` | `add(value)` | `add(value)` | `Sample.sum_add(value, total)` |
| `f.Invoke(x)`, `f?.Invoke(x);` | `f(x)`, `if (f !== null) { f!(x); }` | `f(x)`, `if (f != null) { f!(x); }` | `f.apply(x)`, `if (f != null) { f.apply(x); }` |
| `var count = 0; Visit visit = v => count++;` | `let count: number = 0; let visit: Visit = (v: number): void => { count++; };` | `int count = 0; Visit visit = (int v) => count++;` | `int[] count = new int[] {0}; Visit visit = (int v) -> count[0]++;` |
| `int Scale(int by) { by++; Func<int, int> f = v => v * by; ... }` | the same, `by++;` | the same, `by++;` | `int scale(int t1_p) { int[] by = new int[] {t1_p}; by[0]++; ... }` |
| `words.FindAll(kept.Contains)` of a local set of strings | `words.filter((t1_v: string): boolean => kept.has(t1_v))` | `words.where((String t1_v) => kept.contains(t1_v)).toList()` | `words.stream().filter((t1_v) -> kept.contains(t1_v))...` |

- **A local function is declared where its block declares the last local it captures**, itself or through the local
  functions it calls, in TypeScript and Dart. Dart names no local before its declaration, and C# calls a local function
  after the locals it reads are assigned, so a statement that calls the function before that, or two local functions
  that call each other, are refused with the rule `local-function`. A function that captures nothing is declared at the
  top of its block, so a call before its declaration in C# is one after it in the output. Its name is in camel case, as
  a method's is, so it does not hide a type. When a local or a parameter of its member has that name, the function is
  that name with `Fn` after it, as `positionFn`, and when one has that name too, it is refused.
- **A cast of a lambda to a delegate type is the lambda**, as `var f = (Func<string, int>)(s => s.Length);` is
  `let f = (s: string): number => s.length;` in TypeScript, because the cast only gives the lambda its type.
  `Samples/TokenKinds.cs` calls one, and `TokenKinds.ProbeCasts` gives .NET's result in every target.
- **A local function as a delegate**, as `sorted.Sort(ByLength)`, is a lambda of fresh parameters that calls it, so Java
  passes the captures of its method there. A static method with a binding, as `string.CompareOrdinal`, is made a
  delegate the same way, with the binding's template in the lambda. So is `Contains` of a `List<T>` or a `HashSet<T>`
  of ints, chars, strings, bools, longs, enums, or objects of a class of the sources that is not a record and does not
  override `Equals`, as `nodes.FindAll(allNodes.Contains)`, whose elements every target compares as .NET does. Its
  object is a local or a parameter that does not change, or `this`, because the lambda reads it at each call where C#
  reads it once, when it makes the delegate.
- **Java has no local functions**, so `LocalFunctionsAsMethods` makes each a private method of its class, named after its
  member and itself, as `sum_add`, which is static when the function is or its member is. A local function inside a
  lambda of a field's value is named after the field, as `_f_g`. The method takes the function's
  parameters and then each local and parameter it captures, and each call passes them, so the method reads each as it
  is at the call, as the function does. **The cost** is one argument for each capture on each call.
- **A lambda and a local function capture the locals and the parameters of the member around them.** TypeScript's and
  Dart's closures capture a local as it is, so a write by either is seen by the other. Java's capture only a local that
  does not change, so `HoldCapturedLocals` makes each captured local that changes after its declaration an array of one
  element for its whole life, as an out local is, and each read and write is of its element. A local that a pattern
  declares is held too, because the output assigns it in the test. A parameter of a method, a constructor, a lambda or
  a local function that changes and that a lambda or a local function inside it captures is held the same way: Java
  gives the parameter a fresh name, as `t1_p`, and the body starts with a local of the parameter's own name that holds
  it, after a constructor's call of another constructor, which reads the parameter itself. **The cost** is an array of one element in Java for
  each such local each time it is declared, which a JIT may remove where the lambda does not escape. That was not
  measured. A held local or parameter of a nullable value has no array in Java and is refused with the rule `lambda`
  when `java` is a target.
- **What is refused**, with the rule `lambda` or `local-function`: a capture of a span or a tuple local; a capture of
  a local that a `for` statement's header declares by a lambda, which C# shares between the loop's rounds and
  TypeScript and Dart make anew for each, where a local of a `foreach` in the loop's body is the round's own; a capture
  of a catch clause's exception that changes. A tuple local passed as out is its array, which a lambda captures. With
  the rule `local-function`: a generic, async, extern or unsafe local function, a generic local function or one of a
  ref, out, span or tuple value as a delegate, and two local functions of one name in a member. A local function that
  returns a span returns a slice of one of its span parameters, as [A span that a method
  returns](spans.md#a-span-that-a-method-returns) gives, and one that returns a tuple returns its object, as a method
  does. With the rule `binding`: another instance method with a binding as a delegate, `Contains` of other elements,
which .NET compares with `Equals`, and `Contains` of a field or of another object.

`tests/InauguralSwim.Tests/Samples/Flow.cs` holds a capturing local function, static local functions, a recursive one,
one of an instance method that reads a field, a lambda that changes two locals and one that outlives its method, and
the probe `TranspileProbe.ProbeFlows` gives .NET's results in every target. Its probe `Flow.ProbeCapturedWrites` holds a
lambda and a local function that assign locals only their method reads. `Samples/SpanTables.cs` names a local function as a local is
named, passes a static one and a capturing one as delegates, and passes `string.CompareOrdinal` to `Sort`, and the
probe `TranspileProbe.ProbeStacksAndSpans` gives .NET's results in every target. `Samples/Callbacks.cs` captures
parameters that change in a lambda, a lambda inside a lambda, a local function and two constructors, one of which calls
the other, and a `foreach` local inside a `for` statement, and its probes `Callbacks.ProbeChangingParameters` and
`Callbacks.ProbeForEachInFor` give .NET's results in every target. It also reads the spans that getters return as slices of an array
field in loops' conditions and steps, and static tables as spans.
