namespace InauguralSwim;

/// <summary>
/// What a target's language has. Each capability selects the passes of <see cref="Pass.All"/> that rewrite the tree of
/// Ir.cs for the target before its emitter prints it. A capability is here only when a pass reads it.
/// </summary>
internal sealed record Profile
{
	/// <summary>
	/// A class has several constructors and several methods of one name that differ by the types of their parameters, as
	/// Java's do. With them a constructor that takes an earlier constructor's types in the output takes a parameter that
	/// tells it apart. Without them each of a type's several constructors is named, and so is each overload of a method,
	/// and two that take the same types in the output are allowed.
	/// </summary>
	public required bool Overloads { get; init; }

	/// <summary>
	/// A property with a setter is assigned as a field is, <c>x.value = 1</c>, as in TypeScript and Dart. Without it the
	/// setter is a method, <c>x.setValue(1)</c>, and an assignment to it is a statement of its own.
	/// </summary>
	public required bool Properties { get; init; }

	/// <summary>
	/// A constructor's body may call another constructor of its type, as Java's <c>this(...)</c> and TypeScript's named
	/// constructors may. Without it the body of a constructor that another calls is a method that both call.
	/// </summary>
	public required bool ConstructorCalls { get; init; }

	/// <summary>
	/// An interface is a type when the program runs, so an object can be tested for one, as Dart's and Java's are. Without
	/// it, as in TypeScript, which erases an interface, a type test and <c>as</c> of an interface read a getter that each
	/// class that implements the interface has.
	/// </summary>
	public required bool InterfaceTypes { get; init; }

	/// <summary>
	/// A class's base is defined before the class whatever the order its files load in, as in a Dart library and on the
	/// JVM. Without it, as in TypeScript, whose modules run their imports first, a class whose base names it, directly or
	/// through the types it names, is written in its base's file.
	/// </summary>
	public required bool BaseImportCycles { get; init; }

	/// <summary>
	/// The language has a tuple type and its literal, as TypeScript's <c>[number, string]</c> and Dart's records are.
	/// Without it each shape of tuple that a method returns is a class of its unit.
	/// </summary>
	public required bool Tuples { get; init; }

	/// <summary>
	/// The language has <c>??</c>, which reads its left once. Without it <c>a ?? b</c> is a conditional that reads its
	/// left twice.
	/// </summary>
	public required bool Coalesce { get; init; }

	/// <summary>
	/// A function may be declared in a block, as TypeScript's arrow functions and Dart's local functions may. Without it
	/// each local function is a method of its class, which takes the locals and parameters it captures as parameters.
	/// </summary>
	public required bool LocalFunctions { get; init; }

	/// <summary>
	/// A lambda reads and writes a local of the member around it that changes, as TypeScript's and Dart's closures do.
	/// Without it, as in Java, whose lambdas capture only a local that does not change, each such local is an array of one
	/// element.
	/// </summary>
	public required bool MutableCaptures { get; init; }

	/// <summary>
	/// A local of an inner block, and a parameter or a local of a lambda, may have the name of a local around it, which it
	/// hides, as in TypeScript and Dart. Without it, as in Java, which refuses such a local, it takes a name of its own. A target
	/// without it has no <see cref="LocalFunctions"/> either.
	/// </summary>
	public required bool Shadowing { get; init; }

	/// <summary>
	/// A list's element is read and written with <c>[]</c>, as an array's is, as in TypeScript and Dart. Without it an
	/// element is read with <c>get</c> and written with <c>set</c>, so an assignment to one is a statement of its own.
	/// </summary>
	public required bool ListIndexer { get; init; }

	/// <summary>
	/// <c>&amp;</c>, <c>|</c> and <c>^</c> of bools give a bool and evaluate both sides, and so do <c>&amp;=</c>, <c>|=</c>
	/// and <c>^=</c>, as in Dart and Java. Without it, as in TypeScript, whose bitwise operators give a number, each is
	/// written with <c>&amp;&amp;</c>, <c>||</c>, <c>!==</c> and a conditional, and each compound assignment in full.
	/// </summary>
	public required bool BoolOperators { get; init; }

	/// <summary>
	/// The language's own map and set compare a key with the key's own equality, as Dart's <c>==</c> and <c>hashCode</c>
	/// and Java's <c>equals</c> and <c>hashCode</c> do. Without it, as TypeScript's Map and Set compare an object by its
	/// reference, a map or a set whose keys C# compares by value is a type of the feature value_keys.
	/// </summary>
	public required bool KeyEquality { get; init; }

	/// <summary>
	/// The language makes an array of a type parameter or of a generic type, as TypeScript and Dart do. Without it, as in
	/// Java, whose <c>new</c> makes no such array, each is made through the feature generic_array.
	/// </summary>
	public required bool GenericArrays { get; init; }

	/// <summary>
	/// A statement may be any expression, as <c>box.value;</c>, as in TypeScript and Dart. Without it, as in Java, whose
	/// statement is a call, an assignment, <c>++</c>, <c>--</c> or <c>new</c>, a statement that reads another value
	/// declares a local that holds it.
	/// </summary>
	public required bool ValueStatements { get; init; }

	/// <summary>
	/// Code runs on several threads that share objects, as Java's does, so <c>Volatile</c>, <c>Interlocked</c> and
	/// <c>lock</c> are written with the language's own synchronization. Without it, as in TypeScript and Dart, whose code of
	/// one worker or isolate runs on one thread, each of the first two is a plain read or write and a lock is its body.
	/// </summary>
	public required bool Threads { get; init; }

	/// <summary>
	/// A static field's value is made after the types it names are defined, as in Dart, whose static fields are made on
	/// their first read, and on the JVM, which initializes a class on its first use. Without it, as in TypeScript, whose
	/// class makes its static fields when its module runs, a module of the unit that the class's module imports may not
	/// have run yet, so a static field whose value names another type of its unit is a getter that makes the value on its
	/// first read.
	/// </summary>
	public required bool LazyStaticFields { get; init; }

	/// <summary>
	/// The static fields of a class may hold values of any size, as in TypeScript and Dart. Without it, as on the JVM,
	/// which makes every static field of a class in one method of at most 64 KB, a class with large tables makes each in a
	/// method of its own.
	/// </summary>
	public required bool LargeStaticValues { get; init; }

	/// <summary>
	/// An out or ref argument of a local passes through a static scratch cell, which the callee writes right before it
	/// returns and the caller reads right after the call, as in TypeScript, whose code runs on one thread and whose engine
	/// makes each array of one element. Without it, as in Dart, whose AOT compiler removes the array of a callee it inlines,
	/// and in Java, whose threads would share a static cell, each is an array of one element.
	/// </summary>
	public required bool OutCells { get; init; }

	/// <summary>
	/// The packed number of a returned span is an integer of the language, as Dart's 64-bit int and Java's long are.
	/// Without it, as in TypeScript, whose number is a double past 31 bits, which each caller divides, a call of a member
	/// that only slices what it reads is written as the slice's offset and length, and a member that does more passes them
	/// through static scratch cells.
	/// </summary>
	public required bool PackedSpans { get; init; }

	/// <summary>
	/// A <c>byte[]</c> and a span of bytes are the language's own array of bytes, of <see cref="Kind.Byte"/>, as
	/// TypeScript's <c>Uint8Array</c>, Dart's <c>Uint8List</c> and Java's <c>byte[]</c> are. Without it each is an array
	/// of ints, which the pass bytes-as-ints writes.
	/// </summary>
	public required bool ByteArrays { get; init; }

	/// <summary>
	/// The language's own byte is signed, from -128 to 127, as Java's is, so the pass bytes-as-signed masks each read of an
	/// element of an array of bytes with <c>&amp; 0xFF</c> and casts each write to the byte. It acts only with
	/// <see cref="ByteArrays"/>. Without it, as in TypeScript and Dart, whose <c>Uint8Array</c> and <c>Uint8List</c> hold 0
	/// to 255, an element is read and written as it stands.
	/// </summary>
	public required bool SignedBytes { get; init; }

	/// <summary>
	/// <c>StartsWith</c> of a span of chars and a short literal runs faster as one compare per char than as a call of the
	/// feature char_span, as measured in Node and in Dart's AOT code. Without it, as in Java, where the compares took as
	/// long or longer, it is the call.
	/// </summary>
	public required bool InPlacePrefixes { get; init; }

	/// <summary>
	/// <c>IndexOfAny</c> of a span of chars and a constant set of more than 3 chars runs faster as one read of a table per
	/// char than as a loop over the set, as measured in Node, in Dart's AOT code and on the JVM. Without it, it is the loop of
	/// the feature char_span.
	/// </summary>
	public required bool SetTables { get; init; }

	/// <summary>
	/// A member may carry a hint that the compiler inlines it, which a compiler that compiles ahead of time needs for a
	/// small member of a hot loop, as Dart's <c>@pragma('vm:prefer-inline')</c>. No target has it now, so no member carries
	/// one. The engines of TypeScript and Java inline by the calls they see run. Dart has it off since 2026-12-31, because
	/// an executable of <c>dart compile exe</c> with the pragmas crashed, as issue #236 of ipjohnson/InauguralSwim gives.
	/// </summary>
	public required bool InlineHints { get; init; }
}
