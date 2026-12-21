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
  An item that is a tuple is a local for each element, as of a list.
- **What stays refused.** With the rule `call`: `TryPeek`, `Contains`, `ToArray`, `EnsureCapacity`, `TrimExcess`, and a
  constructor other than `new()`. With the rule `static-state`: a static field of a queue. With the rule `linq`: LINQ over
  a queue. The other collections of .NET but `Stack<T>`, `LinkedList<T>`, `SortedSet<T>` and `SortedDictionary<TKey, TValue>` are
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
| `s.TryPop(out var x)` of a class `Node` | `s.tryPop(x, null)`, with `absent` a `T \| null` | `s.tryPop(x, null)`, with `absent` a `T?` | `s.tryPop(x, null)` |
| `foreach (var x in s)` | a `for` from the top over an index, of `s.at(i)` | the same | the same |

- **The stack is a list whose end is the top**, as .NET's is an array: `Push` and `Pop` take constant time but when the
  list grows. A slot above the top holds the element a `Pop` left, until a `Push` writes over it, as a queue's slot does.
- **`Pop` and `Peek` of an empty stack throw `InvalidOperationException`**, and `TryPop` and `TryPeek` write .NET's
  default of the element type, which the transpiler passes after the out value, as `TryDequeue` takes it.
- **The out value and the default of `TryPop`, `TryPeek` and `TryDequeue` are a `T?`**, as those of `TryGetValue` of the
  features of [Dictionaries and sets](dictionaries-and-sets.md) are, because the default of a class is null where the
  element type is not nullable. So TypeScript's parameter is a `T | null` and Dart's a `T?`, and Java's is a `T`. A local
  that `out var` declares is read as the element type after a true, as C# reads it.
- **`foreach` reads the stack and its count once**, from the top, as .NET enumerates it.
- **What stays refused.** With the rule `call`: `Contains`, `ToArray`, `EnsureCapacity`, `TrimExcess`, and a constructor
  other than `new()`. With the rule `static-state`: a static field of a stack.

`LinkedList<T>` is the class `LinkedList<T>` of the feature `linked_list`, and `LinkedListNode<T>` the class
`LinkedListNode<T>` of the feature `linked_list_node`, C# of the subset in `src/InauguralSwim/Runtime/csharp/LinkedList.cs`
and `LinkedListNode.cs`. Each target writes them as `linked_list.ts` and `linked_list_node.ts`, `linked_list.dart` and
`linked_list_node.dart`, and `LinkedList.java` and `LinkedListNode.java` in its runtime, as `CSharpFeatureTests` holds
them to .NET's. A feature of C# is one class, so each type is a feature, and each uses the other. Each member is the
class's member of its name and of the same parameters, a node where .NET's takes a node and a value where it takes a value.

| C# | TypeScript | Dart | Java |
|---|---|---|---|
| `new LinkedList<string>()`, `new LinkedList<string>(list)` | `new LinkedList<string>().of()`, `new LinkedList<string>().ofIEnumerable(list)` | `LinkedList<String>.of()`, `LinkedList<String>.ofIEnumerable(list)` | `new LinkedList<String>()`, `new LinkedList<String>(list)` |
| `l.Count`, `l.First`, `l.Last` | `l.count`, `l.first`, `l.last` | the same | `l.count()`, `l.first()`, `l.last()` |
| `l.AddFirst(x)`, `l.AddLast(x)`, `l.AddBefore(n, x)`, `l.AddAfter(n, x)` | `l.addFirst(x)` and so on, each giving the new node | the same | the same |
| `l.Remove(n)`, `l.RemoveFirst()`, `l.RemoveLast()`, `l.Clear()` | `l.remove(n)`, `l.removeFirst()`, `l.removeLast()`, `l.clear()` | the same | the same |
| `n.Value`, `n.Value = x`, `n.Next`, `n.Previous`, `n.List` | `n.value`, `n.value = x`, `n.next`, `n.previous`, `n.list` | the same | `n.value`, `n.value = x`, `n.next()`, `n.previous()`, `n.list()` |
| `foreach (var x in l)` | a `for` over an index, of `l.at(i)` | the same | the same |

- **The list is nodes linked both ways**, as .NET's is: each member that adds or removes takes constant time. `First`
  and `Last` are null when it is empty, and `Next` of the last node and `Previous` of the first are null. A node that
  `Remove`, `RemoveFirst`, `RemoveLast` or `Clear` takes out belongs to no list and links to no node, as in .NET.
- **`RemoveFirst` and `RemoveLast` of an empty list throw `InvalidOperationException`**, and so do `Remove`, `AddBefore`
  and `AddAfter` of a node of another list or of none, as .NET's do.
- **`foreach` reads the list and its count once**, from the first node, over the feature's `At`, which keeps the node it
  read last, so each step reads one node. The body does not add or remove, as in .NET, which throws where it does.
- **What stays refused.** With the rule `call`: `AddFirst`, `AddLast`, `AddBefore` and `AddAfter` of a node, `Remove`
  of a value, `Contains`, `Find`, `FindLast` and `CopyTo`, by their parameters. With the rule `static-state`: a static
  field of a linked list.

`tests/InauguralSwim.Tests/Samples/QueueWork.cs` walks links breadth first, grows a ring with its head in the middle,
enumerates it, empties it with `TryDequeue` and throws from `Dequeue` of an empty queue, and holds null in a queue of
strings, and the probe `TranspileProbe.ProbeOutsAndQueues` gives .NET's results in every target. Its probe
`QueueWork.ProbeTupleQueue` walks a grid with a queue of tuples, whose `Dequeue` and `Peek` give a tuple of the caller's
unit, enumerates it with `foreach`, and gives .NET's results in every target. `Samples/StackWork.cs` pushes, pops, peeks,
enumerates and empties stacks of ints, of strings that may be null and of lists, walks a tree in pre-order with one,
and throws from `Pop` of an empty stack, and the probe `TranspileProbe.ProbeStacksAndSpans` gives .NET's results in every target.
Its probe `StackWork.ProbeClassStacks` walks a tree of a class with `TryPop` of a stack and `TryDequeue` of a queue, as
STM's treemap does, and reads `TryPop`, `TryPeek` and `TryDequeue` of an empty stack and queue of that class, which write
null, and gives .NET's results in every target.
`Samples/CollectionViews.cs` fills a `LinkedList<string>` from a list, from each end and around its nodes, walks it by
`foreach` and by its nodes both ways, sets a node's value, empties it from its first node, and throws from
`RemoveFirst` of an empty list and from `AddAfter` of a node of another list, and the probe `CollectionViews.Probe` gives
.NET's results in every target. `Samples/OutValues.cs` passes out values of each
type, and the probe `TranspileProbe.ProbeOutsAndQueues` gives them. `Samples/OptionalOuts.cs` passes out values of a
nullable enum, a nullable struct that is not readonly, a `bool?`, a `double?`, an `int?`, a `uint` and a span of chars,
through locals that out var declares, locals declared before, out parameters passed on and discards, reads
`TryGetValue` of dictionaries of an `int?` and of a nullable enum, whose missing key writes null, and the probe
`OptionalOuts.ProbeOptionalOuts` gives .NET's results in every target.
