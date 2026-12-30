# Local functions and lambdas

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `void Add(int v) => total += v;`, `static int Square(int v) => v * v;` | `const add = (v: number): void => { total += v; };` | `void add(int v) => total += v;` | `private static void sum_add(int v, int[] total)`, a method of the class |
| `Add(value)` | `add(value)` | `add(value)` | `Sample.sum_add(value, total)` |
| `static void Pop<T>(List<T> list) { ... }`, `Pop(names)` | `const pop = <T>(list: T[]): void => { ... };`, `pop(names)` | `void pop<T>(List<T> list) { ... }`, `pop(names)` | `private static <T> void sum_pop(java.util.List<T> list)`, `Sample.sum_pop(names)` |
| `problems.Add` as an `Action<int>` | `(v: number): void => { problems.push(v); }` | `(int v) => problems.add(v)` | `(v) -> problems.add(v)` |
| `Draw(new Counter(1).Next)` | `let d: Counter = new Counter(1); draw(d.next.bind(d))` | `Counter d = Counter(1); draw(d.next)` | `Counter d = new Counter(1); draw(d::next)` |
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
  that name with `Fn` after it, as `positionFn`, and when one has that name too, it is refused. A local function of the
  member declared after another of the same name, in another block, is that name with a number after it, from 2, as
  `fits2`, so Java's methods of the two have names of their own.
- **A generic local function** takes its type parameters, with their constraints, as [Generics](generics.md) gives
  them. TypeScript writes them before the arrow function's parameters, Dart after its name and Java before its
  method's return type, and each infers the type arguments of a call from its arguments. So each type parameter is in
  the type of a parameter, as `T` of `List<T>`, or the function is refused with the rule `local-function`.
- **A cast of a lambda to a delegate type is the lambda**, as `var f = (Func<string, int>)(s => s.Length);` is
  `let f = (s: string): number => s.length;` in TypeScript, because the cast only gives the lambda its type.
  `Samples/TokenKinds.cs` calls one, and `TokenKinds.ProbeCasts` gives .NET's result in every target.
- **A local function as a delegate**, as `sorted.Sort(ByLength)`, is a lambda of fresh parameters that calls it, so Java
  passes the captures of its method there. A method with a binding, as `string.CompareOrdinal` or `problems.Add`, is
  made a delegate the same way, with the binding's template in the lambda. C# reads the object of an instance method
  once, where it makes the delegate, so an object other than `this` or a local or a parameter that does not change is
  read into a local before the statement, where that keeps C#'s order. A method of the sources whose object has a side
  effect, as `new Counter(1).Next`, is read into a local the same way, because TypeScript's `bind` names the object
  twice. Where the local would change what runs first, as in a loop's condition, the delegate is refused with the rule
  `expression`. `Contains`, `IndexOf`, `LastIndexOf` and `Remove` of a list or a set compare elements, so only
  `Contains` of a `List<T>` or a `HashSet<T>` of ints, chars, strings, bools, longs, enums, or objects of a class of the
  sources that is not a record and does not override `Equals`, as `nodes.FindAll(allNodes.Contains)`, is made a
  delegate, whose elements every target compares as .NET does. Its object is a local or a parameter that does not
  change, or `this`.
- **Java has no local functions**, so `LocalFunctionsAsMethods` makes each a private method of its class, named after its
  member and itself, as `sum_add`, which is static when the function is or its member is. A local function inside a
  lambda of a field's value is named after the field, as `_f_g`. The method takes the function's
  parameters and then each local and parameter it captures, and each call passes them, so the method reads each as it
  is at the call, as the function does. The method of a function of a generic method takes the method's type parameters,
  with their constraints, before the function's own, so the function may name them, and a call infers them from its
  arguments. **The cost** is one argument for each capture on each call.
- **A lambda or a local function may name a parameter or a local as a local around it is named**, as
  `rules.Find(rule => rule.Weight == weight) is not { } rule` does. TypeScript and Dart hide the outer local, as C# does.
  Java refuses that, so `NameLocals` names the inner one `rule_2` there, and a local of a local function `total_2` when
  a function it calls captures the outer `total`. The probes `RepeatedLocals.ProbeLambdas` and
  `RepeatedLocals.ProbeFunctions` give .NET's results in every target.
- **A lambda and a local function capture the locals and the parameters of the member around them.** TypeScript's and
  Dart's closures capture a local as it is, so a write by either is seen by the other. Java's capture only a local that
  does not change, so `HoldCapturedLocals` makes each captured local that changes after its declaration a holder for
  its whole life, and each read and write is of the holder's element or field. A number, a char, a bool, a string and
  an object of a class or a delegate that is not generic are held in an array of one element, as an out local is, as
  `int[] next = new int[] {start};` and `next[0]++`. A `ulong` is held in a `long[]`, as Java holds the `ulong` as a
  `long`. Every other type, as a list, a dictionary, a set, an array, a type parameter, a generic class, a `Func`, a
  tuple or a nullable value, is held in `CapturedLocal<T>` of the feature captured_local, whose field `value` is the
  local, as `CapturedLocal<java.util.List<Integer>> current = new CapturedLocal<java.util.List<Integer>>(...);` and
  `current.value.add(value)`. Java makes no array of such a type with `new`, and the holder needs no cast, so a type
  parameter with a constraint is held as one without. A local that a pattern declares is held too, because the output
  assigns it in the test. A local that a deconstruction declares, as `var (low, high) = Split(values);`, is held only
  when it changes, as another local is, and the locals of `foreach (var (key, value) in pairs)` never change. The method
  that `LocalFunctionsAsMethods` makes of a local function takes the holder of a capture that is held, as
  `CapturedLocal<java.util.List<Integer>> seen`, and the value of one that is not, as `java.util.List<Integer> low`, and
  each call passes the same. A parameter of a method, a constructor, a lambda or a local function that changes and that a
  lambda or a local function inside it captures is held the same way: Java gives the parameter a fresh name, as
  `t1_p`, and the body starts with a local of the parameter's own name that holds it, after a constructor's call of
  another constructor, which reads the parameter itself. **The cost** is an array of one element or an object of
  `CapturedLocal` in Java for each such local each time it is declared, which a JIT may remove where the lambda does
  not escape. That was not measured. A value that `CapturedLocal` holds is boxed, as a nullable value already is.
- **A tuple local is a local of its own for each element**, so a lambda captures each element it reads, and a local
  function takes each element as a capture, which Java's method takes as a parameter of its own.
- **What is refused**, with the rule `lambda` or `local-function`: a capture of a span, or of a tuple local that
  changes after it is declared, as by `pair.Item1++`, whose elements Java's lambdas do not capture; a capture of
  a local that a `for` statement's header declares by a lambda, which C# shares between the loop's rounds and
  TypeScript and Dart make anew for each, where a local of a `foreach` in the loop's body is the round's own; a capture
  of a catch clause's exception that changes. A tuple local passed as out is its array, which a lambda captures. With
  the rule `local-function`: an async, extern or unsafe local function, a generic local function of a type parameter
  in no parameter's type, and a generic local function or one of a ref, out, span or tuple value as a delegate. A local
  function that
  returns a span returns a slice of one of its span parameters, as [A span that a method
  returns](spans.md#a-span-that-a-method-returns) gives, and one that returns a tuple returns its object, as a method
  does. With the rule `binding`: a generic method with a binding, or one of a ref, out, span or tuple value, as a
  delegate, `Contains` of other elements, which .NET compares with `Equals`, `Contains` of a field or of another object,
  and `IndexOf`, `LastIndexOf` and `Remove` of a list or a set as a delegate.

`tests/InauguralSwim.Tests/Samples/Flow.cs` holds a capturing local function, static local functions, a recursive one,
one of an instance method that reads a field, a lambda that changes two locals and one that outlives its method, and
the probe `TranspileProbe.ProbeFlows` gives .NET's results in every target. Its probe `Flow.ProbeCapturedWrites` holds a
lambda and a local function that assign locals only their method reads. `Samples/SpanTables.cs` names a local function as a local is
named, passes a static one and a capturing one as delegates, and passes `string.CompareOrdinal` to `Sort`, and the
probe `TranspileProbe.ProbeStacksAndSpans` gives .NET's results in every target. `Samples/Callbacks.cs` captures
parameters that change in a lambda, a lambda inside a lambda, a local function and two constructors, one of which calls
the other, and a `foreach` local inside a `for` statement, and its probes `Callbacks.ProbeChangingParameters` and
`Callbacks.ProbeForEachInFor` give .NET's results in every target. It also reads the spans that getters return as slices of an array
field in loops' conditions and steps, and static tables as spans. `Samples/AppText.cs` holds generic local functions of
one and two type parameters, two local functions named `Fits` in two blocks of a member, a tuple local that a lambda and
a local function capture, a local function whose `Substring` reads properties into locals, `List.Add` and a method of a
new object as delegates, and its probes `AppText.ProbeGenericLocalFunctions`, `AppText.ProbeRepeatedLocalNames`,
`AppText.ProbeCapturedTuple`, `AppText.ProbeLocalSubstrings` and `AppText.ProbeAppDelegates` give .NET's results in
every target. `Samples/CapturedGenerics.cs` changes captured locals of lists, of a nullable list, of a list that a
pattern declares, of a dictionary, of a type parameter, of one constrained to a class, of a generic class, of a
nullable int and of a ulong, and a captured parameter of a list, and its probes
`CapturedGenerics.ProbeCapturedLists`, `CapturedGenerics.ProbeCapturedTypeParameters` and
`CapturedGenerics.ProbeCapturedValues` give .NET's results in every target. `Samples/CapturedDeconstructions.cs`
holds local functions that capture lists a deconstruction declares that do not change, a list, an int and a type
parameter it declares that change, and one that calls another, and lambdas that capture the locals of a foreach that
deconstructs its elements, and its probes `CapturedDeconstructions.ProbeCapturedDeconstructedLocals` and
`CapturedDeconstructions.ProbeCapturedDeconstructedLoops` give .NET's results in every target.
