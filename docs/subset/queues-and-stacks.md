# Queues and stacks

`Queue<T>` is the class `Queue<T>` of the feature `queue`, C# of the subset in `src/InauguralSwim/Runtime/csharp/Queue.cs`,
which every target transpiles as it transpiles the sources and writes as `queue.ts`, `queue.dart` and `Queue.java` in its
runtime. TypeScript has no queue, Java's `ArrayDeque` refuses null, and one C# source gives .NET's results in every
target, as `CSharpFeatureTests` holds it to .NET's `Queue<T>`. Each member is the class's member of its name.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `Queue<int>`, `new Queue<int>()` | `Queue<number>`, `new Queue<number>()` | `Queue<int>`, `Queue<int>()` | `Queue<Integer>`, `new Queue<Integer>()` |
| `q.Enqueue(x)`, `q.Dequeue()`, `q.Peek()`, `q.Clear()` | `q.enqueue(x)`, `q.dequeue()`, `q.peek()`, `q.clear()` | the same | the same, as `(int) q.dequeue()` where it is compared |
| `q.Count` | `q.count` | `q.count` | `q.count()` |
| `q.TryDequeue(out var x)` of ints | `q.tryDequeue(x, 0)`, with `x` a `number[]` | `q.tryDequeue(x, 0)`, with `x` a `List<int>` | `q.tryDequeue(x, 0)`, with `x` an `Integer[]` |
| `foreach (var x in q)` | a `for` over an index, of `q.at(i)` | the same | the same |

- **The queue is a ring buffer**, as .NET's is: `Enqueue` writes at the tail and `Dequeue` reads at the head, each in
  constant time but when the ring grows to twice its size, from 4. The ring is a list, because Java makes no array of a
  type parameter. **The cost** is a list's: in Java each int is a box, as [Lists](lists.md) gives.
- **A slot the queue does not hold holds an element it held or the one whose `Enqueue` grew the ring**, because the subset
  has no default of a type parameter to write there, where .NET writes the default. So the queue keeps such an object
  alive until an `Enqueue` writes over its slot or the queue is collected. Nothing reads it.
- **`Dequeue` and `Peek` of an empty queue throw `InvalidOperationException`**, which a catch of it catches in every target
  as [Exceptions](exceptions.md) gives. `TryDequeue` of an empty queue writes .NET's default of the element type, which the
  transpiler passes after the out value, as `TryGetValue` takes it: 0, false, `'\0'`, the zero of a struct, or null. Its
  out value is an out parameter of a type parameter, so a local of an int it writes is the array that
  [an out parameter of a type parameter](types-members-and-statements.md) gives.
- **`foreach` reads the queue and its count once**, as a `for` from the head over the feature's `At`, and allocates
  nothing. The body does not enqueue or dequeue, as in .NET, which throws where it does. The output does not check it.
- **What stays refused.** With the rule `call`: `TryPeek`, `Contains`, `ToArray`, `EnsureCapacity`, `TrimExcess`, and a
  constructor other than `new()`. With the rule `static-state`: a static field of a queue. With the rule `linq`: LINQ over
  a queue. The other collections of .NET but `Stack<T>`, `SortedSet<T>` and `SortedDictionary<TKey, TValue>` are
  refused with the rule `type`.

`Stack<T>` is the class `Stack<T>` of the feature `stack`, C# of the subset in `src/InauguralSwim/Runtime/csharp/Stack.cs`,
which every target writes as `stack.ts`, `stack.dart` and `Stack.java` in its runtime, as `CSharpFeatureTests` holds it
to .NET's `Stack<T>`. Each member is the class's member of its name. TypeScript's arena of `stackalloc` is `stackArena`,
so the two do not share a name.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `Stack<int>`, `new Stack<int>()` | `Stack<number>`, `new Stack<number>()` | `Stack<int>`, `Stack<int>()` | `Stack<Integer>`, `new Stack<Integer>()` |
| `s.Push(x)`, `s.Pop()`, `s.Peek()`, `s.Clear()` | `s.push(x)`, `s.pop()`, `s.peek()`, `s.clear()` | the same | the same |
| `s.Count` | `s.count` | `s.count` | `s.count()` |
| `s.TryPop(out var x)`, `s.TryPeek(out var x)` of ints | `s.tryPop(x, 0)`, `s.tryPeek(x, 0)` | the same | the same |
| `foreach (var x in s)` | a `for` from the top over an index, of `s.at(i)` | the same | the same |

- **The stack is a list whose end is the top**, as .NET's is an array: `Push` and `Pop` take constant time but when the
  list grows. A slot above the top holds the element a `Pop` left, until a `Push` writes over it, as a queue's slot does.
- **`Pop` and `Peek` of an empty stack throw `InvalidOperationException`**, and `TryPop` and `TryPeek` write .NET's
  default of the element type, which the transpiler passes after the out value, as `TryDequeue` takes it.
- **`foreach` reads the stack and its count once**, from the top, as .NET enumerates it.
- **What stays refused.** With the rule `call`: `Contains`, `ToArray`, `EnsureCapacity`, `TrimExcess`, and a constructor
  other than `new()`. With the rule `static-state`: a static field of a stack.

`tests/InauguralSwim.Tests/Samples/QueueWork.cs` walks links breadth first, grows a ring with its head in the middle,
enumerates it, empties it with `TryDequeue` and throws from `Dequeue` of an empty queue, and holds null in a queue of
strings, and the probe `TranspileProbe.ProbeOutsAndQueues` gives .NET's results in every target. `Samples/StackWork.cs` pushes, pops, peeks,
enumerates and empties stacks of ints, of strings that may be null and of lists, walks a tree in pre-order with one,
and throws from `Pop` of an empty stack, and the probe `TranspileProbe.ProbeStacksAndSpans` gives .NET's results in every target. `Samples/OutValues.cs` passes out values of each
type, and the probe `TranspileProbe.ProbeOutsAndQueues` gives them. `Samples/OptionalOuts.cs` passes out values of a
nullable enum, a nullable struct that is not readonly, a `bool?`, a `double?`, an `int?`, a `uint` and a span of chars,
through locals that out var declares, locals declared before, out parameters passed on and discards, reads
`TryGetValue` of dictionaries of an `int?` and of a nullable enum, whose missing key writes null, and the probe
`OptionalOuts.ProbeOptionalOuts` gives .NET's results in every target.
