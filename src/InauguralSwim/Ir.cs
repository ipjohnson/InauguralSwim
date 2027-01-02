namespace InauguralSwim;

/// <summary>
/// The tree the front end lowers C# into, the passes rewrite per target and the emitters print. A span is already three
/// values here, an array, an offset and a length, so no emitter knows what a span is.
/// </summary>
internal enum Kind
{
	Void,
	Bool,
	Int,

	/// <summary>A 64-bit integer, C#'s <c>long</c>.</summary>
	Long,

	/// <summary>An unsigned 32-bit integer, C#'s <c>uint</c>.</summary>
	UInt,

	/// <summary>An unsigned 64-bit integer, C#'s <c>ulong</c>.</summary>
	ULong,

	/// <summary>An integer of any size, .NET's <c>System.Numerics.BigInteger</c>.</summary>
	BigInteger,
	Double,
	Char,
	String,

	/// <summary>A returned span: its offset and its length in one number. docs/subset/spans.md gives the packing.</summary>
	Packed,
	Array,
	Object,
	Delegate,

	/// <summary>A type parameter, whose <see cref="IrType.Reference"/> holds its name and no unit.</summary>
	Parameter,

	/// <summary>
	/// <c>Func</c>, <c>Action</c>, <c>Predicate</c> or <c>Comparison</c> of .NET, whose <see cref="IrType.Reference"/>
	/// holds that name, no unit, and the type arguments as C# gives them.
	/// </summary>
	Function,

	/// <summary>
	/// The tuple a method returns, whose element types are <see cref="IrType.Elements"/>. Its <see cref="IrType.Reference"/>
	/// names its shape, such as <c>TupleIntString</c>, in the unit of the method that returns it.
	/// </summary>
	Tuple,

	/// <summary>
	/// <c>List&lt;T&gt;</c>, or <c>IList&lt;T&gt;</c>, <c>IReadOnlyList&lt;T&gt;</c> or <c>IEnumerable&lt;T&gt;</c>, which a list
	/// or an array reaches in the subset, the array by <see cref="IntrinsicKind.ArrayAsList"/>: an array in TypeScript, a
	/// <c>List</c> in Dart and a <c>java.util.List</c> in Java. Its element type is the one of <see cref="IrType.Elements"/>.
	/// </summary>
	List,

	/// <summary>
	/// <c>Dictionary&lt;TKey, TValue&gt;</c> or <c>IReadOnlyDictionary&lt;TKey, TValue&gt;</c>: a <c>Map</c> in TypeScript and
	/// Dart and a <c>LinkedHashMap</c> in Java, each of which enumerates in the order of insertion. Its key type and its
	/// value type are the two of <see cref="IrType.Elements"/>.
	/// </summary>
	Map,

	/// <summary>
	/// C#'s <c>object</c>, which is only the type of the parameter of an override of <c>Equals(object)</c>: <c>unknown</c> in
	/// TypeScript, <c>Object</c> in Dart and Java.
	/// </summary>
	Any,

	/// <summary>
	/// C#'s <c>byte</c> as the element of an array, of <c>byte[]</c> and of a span of bytes, which a target whose profile has
	/// <see cref="Profile.ByteArrays"/> holds in its own array of bytes. An element read is an int from 0 to 255, so no
	/// value of the tree is of this kind, and the pass bytes-as-ints makes it <see cref="Int"/> for another target.
	/// </summary>
	Byte,

	/// <summary>
	/// <c>HashSet&lt;T&gt;</c>: a <c>Set</c> in TypeScript and Dart and a <c>LinkedHashSet</c> in Java. Its element type is
	/// the one of <see cref="IrType.Elements"/>.
	/// </summary>
	Set,

	/// <summary>
	/// The array of a span of chars that may be over a string or over an array of chars: <c>string | Uint16Array</c> in
	/// TypeScript, <c>Object</c> in Dart and Java. <see cref="IntrinsicKind.IsString"/> tells the two apart.
	/// </summary>
	TextOrChars,
}

/// <summary>
/// A type that the tree names. A type of the sources has its unit: an emitter writes its name, and a file that writes it
/// imports it from <see cref="Unit"/>. <see cref="IsNative"/> is a type each target takes from its native folder. A type
/// of .NET with a binding has <see cref="Bound"/>, the type each target writes and its import, and no unit. The class of a
/// feature of C# that a binding calls has <see cref="Feature"/>, and a file imports it from the feature's file.
/// <see cref="IsInterface"/> is an interface of the sources, which TypeScript imports as a type only. <see cref="IsValue"/>
/// is a record or a readonly struct, whose objects are compared by their fields. <see cref="IsStruct"/> is a struct that is
/// not readonly, which the output copies where C# copies it. <see cref="IsEquatable"/> is a class of the sources that
/// overrides <c>Equals</c> and <c>GetHashCode</c>, or derives from one that does. <see cref="Arguments"/> are the type arguments of a generic
/// type. Two references are equal when their arguments are.
/// </summary>
internal sealed record TypeReference(
	string Name, string Unit, bool IsDelegate, bool IsNative = false, IReadOnlyDictionary<string, TypeBinding>? Bound = null, string? Feature = null,
	bool IsInterface = false, bool IsValue = false, bool IsStruct = false, bool IsEquatable = false)
{
	public IReadOnlyList<IrType> Arguments { get; init; } = [];

	public bool Equals(TypeReference? other) =>
		other is not null && Name == other.Name && Unit == other.Unit && IsDelegate == other.IsDelegate && IsNative == other.IsNative && Bound == other.Bound
		&& Feature == other.Feature && IsInterface == other.IsInterface && IsValue == other.IsValue && IsStruct == other.IsStruct && IsEquatable == other.IsEquatable
		&& Arguments.SequenceEqual(other.Arguments);

	public override int GetHashCode() => HashCode.Combine(Name, Unit, Arguments.Count);

	/// <summary>The type without its arguments, as a file imports it.</summary>
	public TypeReference Erased() => Arguments.Count == 0 ? this : this with { Arguments = [] };
}

/// <summary>
/// A type parameter of a class, an interface, a method, a local function or a delegate, with its
/// <see cref="Constraint"/>, an interface or a class of the sources, or null.
/// </summary>
internal sealed record TypeParameter(string Name, IrType? Constraint);

/// <summary>
/// <see cref="Reference"/> is the class or delegate of an object, a delegate, or an array of objects.
/// <see cref="Nullable"/> is a reference that may be null, which TypeScript and Dart write in the type, or an int, a double
/// or a bool that may be null. <see cref="Elements"/> are the element types of a tuple, and two tuple types of the same
/// elements are equal.
/// </summary>
internal readonly record struct IrType(Kind Kind, Kind Element = Kind.Void, TypeReference? Reference = null, bool Nullable = false, IReadOnlyList<IrType>? Elements = null)
{
	public static readonly IrType Void = new(Kind.Void);
	public static readonly IrType Bool = new(Kind.Bool);
	public static readonly IrType Int = new(Kind.Int);
	public static readonly IrType Long = new(Kind.Long);
	public static readonly IrType UInt = new(Kind.UInt);
	public static readonly IrType ULong = new(Kind.ULong);
	public static readonly IrType BigInteger = new(Kind.BigInteger);
	public static readonly IrType Double = new(Kind.Double);
	public static readonly IrType Char = new(Kind.Char);
	public static readonly IrType String = new(Kind.String);
	public static readonly IrType Packed = new(Kind.Packed);
	public static readonly IrType TextOrChars = new(Kind.TextOrChars);

	/// <summary>
	/// An array of one element that holds an out or ref value or a part of an out or ref span, which the callee writes
	/// and the caller reads, as <see cref="BoxOf"/> and the arrays of an out local are. TypeScript writes it as a plain
	/// array, made as a literal of its zero. Two types that differ only here are equal.
	/// </summary>
	public bool IsBox { get; init; }

	public static IrType ArrayOf(Kind element) => new(Kind.Array, element);

	public static IrType ListOf(IrType element, bool nullable = false) => new(Kind.List, Nullable: nullable, Elements: [element]);

	public static IrType MapOf(IrType key, IrType value, bool nullable = false) => new(Kind.Map, Nullable: nullable, Elements: [key, value]);

	public static IrType SetOf(IrType element, bool nullable = false) => new(Kind.Set, Nullable: nullable, Elements: [element]);

	/// <summary>
	/// An array whose <see cref="Elements"/> holds the type of its elements: an array of arrays, of lists, maps or sets, of
	/// a type parameter, of a generic class or of tuples.
	/// </summary>
	public static IrType ArrayOfType(IrType element, bool nullable = false) => new(Kind.Array, Kind.Array, Nullable: nullable, Elements: [element]);

	/// <summary>
	/// The array of one element that holds an out value of a type that has no array of <see cref="ArrayOf"/>, such as a
	/// list, a map, a set, a type parameter, a delegate or a generic class, as an array of arrays holds its arrays. An int,
	/// a long, a double, a char or a bool here is the value of an out parameter of a type parameter, which Java holds boxed.
	/// </summary>
	public static IrType BoxOf(IrType element) => new(Kind.Array, Kind.Array, Elements: [element]);

	/// <summary>
	/// Whether the type is an array of <see cref="ArrayOfType"/> or <see cref="BoxOf"/> whose element type Java writes with
	/// type arguments or as a type parameter, or an array of such arrays, which Java's <c>new</c> does not make.
	/// </summary>
	public bool IsGenericArray => Kind == Kind.Array && Element == Kind.Array && Elements![0] is var element
		&& (element.Kind is Kind.List or Kind.Map or Kind.Set or Kind.Function or Kind.Parameter
			|| (element.Kind is Kind.Object or Kind.Delegate && element.Reference!.Arguments.Count > 0)
			|| element.IsGenericArray);

	/// <summary>
	/// Whether the type is a number, a char or a bool that each target holds unboxed and that cannot be null, which Java
	/// boxes as a type argument.
	/// </summary>
	public bool IsPrimitive => !Nullable && Kind is Kind.Int or Kind.Long or Kind.UInt or Kind.ULong or Kind.Double or Kind.Char or Kind.Bool;

	/// <summary>
	/// What an element of an array or a list holds. An array of objects, of strings or of arrays holds null until it is
	/// written, in every target. An array of structs holds a struct in each element from when it is made. A list and a set
	/// hold what C# gives as their type argument. A <see cref="BoxOf"/> of an int, a long, a double, a char or a bool holds
	/// the value's zero until it is written.
	/// </summary>
	public IrType ElementType() => Kind is Kind.List or Kind.Set ? Elements![0] : Element switch
	{
		Kind.Object when Reference is { IsStruct: true } => new IrType(Kind.Object, Reference: Reference),
		Kind.Object => new IrType(Kind.Object, Reference: Reference, Nullable: true),
		Kind.String => new IrType(Kind.String, Nullable: true),
		Kind.Array when Elements![0].IsPrimitive => Elements[0],
		Kind.Array => Elements![0] with { Nullable = true },
		Kind.Byte => Int,
		_ => new IrType(Element),
	};

	/// <summary>The key type of a map.</summary>
	public IrType KeyType() => Elements![0];

	/// <summary>The value type of a map.</summary>
	public IrType ValueType() => Elements![1];

	/// <summary>
	/// Whether C# compares a key of the type by value where a target may compare it by reference: a tuple, a record or a
	/// readonly struct, or an object of a class that overrides Equals and GetHashCode, or a type parameter, which may be any
	/// of those.
	/// </summary>
	public bool IsComparedByValue => Kind is Kind.Tuple or Kind.Parameter || (Kind == Kind.Object && Reference is { IsValue: true } or { IsEquatable: true });

	/// <summary>Whether the type is an int, a uint, a char, a double or a bool that may be null, which Java boxes.</summary>
	public bool IsNullableValue => Nullable && Kind is Kind.Int or Kind.UInt or Kind.Char or Kind.Double or Kind.Bool;

	public bool Equals(IrType other) =>
		Kind == other.Kind && Element == other.Element && Reference == other.Reference && Nullable == other.Nullable
		&& (Elements ?? []).SequenceEqual(other.Elements ?? []);

	public override int GetHashCode() => HashCode.Combine(Kind, Element, Reference, Nullable, Elements?.Count ?? 0);
}

internal enum BinaryOp
{
	Add,
	Subtract,
	Multiply,
	Divide,
	Remainder,
	ShiftLeft,
	ShiftRight,
	BitAnd,
	BitOr,
	BitXor,
	And,
	Or,
	Equal,
	NotEqual,
	Less,
	LessOrEqual,
	Greater,
	GreaterOrEqual,
}

internal enum UnaryOp
{
	Negate,
	Not,
	BitNot,
}

internal enum Conversion
{
	IntToDouble,
	DoubleToInt,
	IntToChar,
	IntToLong,
	LongToInt,
	LongToDouble,
	DoubleToLong,
	IntToUInt,
	UIntToInt,
	UIntToLong,
	LongToUInt,
	UIntToDouble,
	DoubleToUInt,

	IntToULong,
	LongToULong,
	UIntToULong,
	ULongToInt,
	ULongToUInt,
	ULongToLong,
	ULongToDouble,
	IntToBigInteger,
	LongToBigInteger,
	UIntToBigInteger,
	ULongToBigInteger,
	BigIntegerToInt,
	BigIntegerToLong,

	/// <summary>An int to C#'s <c>sbyte</c>, which keeps its low 8 bits as a signed number, held as an int.</summary>
	IntToSByte,

	/// <summary>An int to C#'s <c>byte</c>, which keeps its low 8 bits as a number from 0 to 255, held as an int.</summary>
	IntToByte,

	/// <summary>An int to C#'s <c>short</c>, which keeps its low 16 bits as a signed number, held as an int.</summary>
	IntToShort,

	/// <summary>An int to C#'s <c>ushort</c>, which keeps its low 16 bits as a number from 0 to 65535, held as an int.</summary>
	IntToUShort,

	/// <summary>
	/// An int written to an element of the language's own signed array of bytes, Java's <c>(byte)</c>, which keeps its low
	/// 8 bits. The pass bytes-as-signed writes it, and masks each read of the element back to 0 to 255 with
	/// <see cref="IntToByte"/>.
	/// </summary>
	IntToByteElement,
}

internal enum IntrinsicKind
{
	/// <summary>Writes a value to a run of an array: the array, the offset, the length and the value.</summary>
	Fill,

	/// <summary>Copies a run of an array, as memmove does: the source, its offset, the target, its offset and the length.</summary>
	Copy,

	/// <summary>
	/// A copy of a value of a type parameter that may hold a struct that is not readonly: the struct's copy, or the value
	/// itself, which the feature struct_value tells apart. The value.
	/// </summary>
	CopyValue,

	/// <summary>
	/// <see cref="Copy"/> of an array of a type parameter that may hold a struct that is not readonly, which copies each
	/// struct with <see cref="CopyValue"/>: the source, its offset, the target, its offset and the length.
	/// </summary>
	CopyValues,

	/// <summary>The UTF-16 units of a string as an array, which is one copy.</summary>
	Chars,

	/// <summary>A new string of a run of an array of chars: the array, the offset and the length.</summary>
	StringOf,
	EmptyArray,

	/// <summary>A new array of the elements of an array, which <c>Array.Clone</c> makes.</summary>
	Clone,

	/// <summary>A new array of a run of an array, which <c>ToArray</c> of a span makes: the array, the offset and the length.</summary>
	CopyOfRange,

	/// <summary>A new string of a run of a string, which a range of a string makes: the string, the offset and the length.</summary>
	Substring,

	/// <summary>Whether two references are of one object, which <c>object.ReferenceEquals</c> tests.</summary>
	Same,
	Pack,
	PackedOffset,
	PackedLength,

	/// <summary>
	/// A new array of a list's elements, <c>List&lt;T&gt;.ToArray()</c>, whose type is the array: the list, and for a target
	/// without generic arrays, the <see cref="NewGenericArray"/> of no elements that Java's <c>toArray</c> takes.
	/// </summary>
	ListToArray,

	/// <summary>
	/// An array as a list of its elements, which C# makes where an array converts to <c>IList&lt;T&gt;</c>,
	/// <c>IReadOnlyList&lt;T&gt;</c> or <c>IEnumerable&lt;T&gt;</c>, whose type is the list: the array. The list is the
	/// array, or a view of it, so it sees a later write to an element of the array, and the array sees a write to the list.
	/// </summary>
	ArrayAsList,

	/// <summary>
	/// A list as a list of a base type or an interface of its elements, which C# makes by the variance of
	/// <c>IEnumerable&lt;out T&gt;</c> and <c>IReadOnlyList&lt;out T&gt;</c>, whose type is the list it becomes: the list.
	/// The list it becomes is read only, and it sees a later change to the list.
	/// </summary>
	ListAsBaseList,

	/// <summary>
	/// A new array of an <see cref="IrType.IsGenericArray"/> type, for a target without generic arrays: the count.
	/// <see cref="GenericArraysAsFeature"/> makes each.
	/// </summary>
	NewGenericArray,

	/// <summary>
	/// An array with its elements of an <see cref="IrType.IsGenericArray"/> type, for a target without generic arrays: the
	/// elements. <see cref="GenericArraysAsFeature"/> makes each.
	/// </summary>
	GenericArrayOf,

	/// <summary>
	/// The elements of a list, a set or an array, in their order, as an element of a list's or a set's
	/// <see cref="ArrayLiteral"/>, which a collection expression's spread <c>.. items</c> is: the collection.
	/// </summary>
	Spread,

	/// <summary>
	/// Writes an element of a list, for a target that indexes a list with a method: the list, the index and the value.
	/// <see cref="ListElementsAsCalls"/> makes each such assignment one.
	/// </summary>
	ListSet,

	/// <summary>
	/// The value of a dictionary's key, which throws .NET's <c>KeyNotFoundException</c> as the target's when the dictionary
	/// has no such key: the dictionary and the key.
	/// </summary>
	DictionaryGet,

	/// <summary>Writes the value of a dictionary's key, a statement of its own: the dictionary, the key and the value.</summary>
	DictionarySet,

	/// <summary>
	/// <c>TryGetValue</c>, which writes the value, or .NET's default of the value's type when the key is not found, to an
	/// out argument's array and gives whether the key was found: the dictionary, the key, the array and the default.
	/// </summary>
	DictionaryTryGetValue,

	/// <summary>
	/// The array of one element that the feature dictionary_try_get_value exports, which a target with
	/// <see cref="Profile.OutCells"/> passes to <see cref="DictionaryTryGetValue"/> in place of a new one and reads right
	/// after the call.
	/// </summary>
	DictionaryValueCell,

	/// <summary>
	/// <c>GetValueOrDefault</c> of a dictionary, which gives the value of a key, or the default when the dictionary has no
	/// such key: the dictionary, the key and the default, which is null or .NET's default of the value's type when the call
	/// names none.
	/// </summary>
	DictionaryGetValueOrDefault,

	/// <summary>A new dictionary of the keys and values of another, in its order: the dictionary.</summary>
	DictionaryCopy,

	/// <summary>The keys of a dictionary in its order, the collection a <see cref="Spread"/> adds: the dictionary.</summary>
	DictionaryKeys,

	/// <summary>The values of a dictionary in its order, the collection a <see cref="Spread"/> adds: the dictionary.</summary>
	DictionaryValues,

	/// <summary>
	/// The key and the value of each entry of a dictionary in its order, each a new tuple of two, the collection a
	/// <see cref="Spread"/> adds: the dictionary.
	/// </summary>
	DictionaryPairs,

	/// <summary>
	/// <c>IndexOf</c> of an <c>OrderedDictionary</c>, the index of a key in the order of insertion or -1: the dictionary and
	/// the key.
	/// </summary>
	OrderedDictionaryIndexOf,

	/// <summary>
	/// <c>GetAt</c> of an <c>OrderedDictionary</c>, a new tuple of the key and the value at an index in the order of
	/// insertion, which throws for an index outside the dictionary: the dictionary and the index.
	/// </summary>
	OrderedDictionaryGetAt,

	/// <summary>
	/// <c>double.Parse</c> with the invariant culture, which throws as .NET's does: the string, or the array, the offset and
	/// the length of a span of chars, then the bits of the <c>NumberStyles</c>.
	/// </summary>
	DoubleParse,

	/// <summary>
	/// <c>double.TryParse</c> with the invariant culture, which writes the value, or 0, to an out argument's array and gives
	/// whether the text is a number: the arguments of <see cref="DoubleParse"/>, then the array.
	/// </summary>
	DoubleTryParse,

	/// <summary>
	/// The Float64Array of one element that the feature double_parse exports, which a target with
	/// <see cref="Profile.OutCells"/> passes to <see cref="DoubleTryParse"/> in place of a new one and reads right after
	/// the call.
	/// </summary>
	DoubleParsedCell,

	/// <summary>
	/// <c>Encoding.UTF8.GetString</c>, the text of a run of an array of bytes with one U+FFFD for each maximal part of an
	/// invalid sequence, which throws as .NET's does for a run out of the array: the array, the offset and the length.
	/// </summary>
	Utf8Decode,

	/// <summary><c>Encoding.UTF8.GetBytes</c> of a string, a new array of its bytes with EF BF BD for a lone surrogate: the string.</summary>
	Utf8Encode,

	/// <summary>
	/// <c>Encoding.UTF8.GetBytes</c> of a span of chars into a span of bytes, which gives the count of bytes it writes and
	/// throws, writing nothing, when they do not fit: the string or the array of the chars, their offset and length, and
	/// the array of the bytes, its offset and length.
	/// </summary>
	Utf8EncodeInto,

	/// <summary>
	/// <c>Encoding.UTF8.GetByteCount</c> of a string or a span of chars: the string or the array of the chars, their offset
	/// and their length.
	/// </summary>
	Utf8ByteCount,

	/// <summary><c>o is string</c> of an <c>object</c>, which is false for null: the object.</summary>
	IsString,

	/// <summary>
	/// An element of a span of chars whose array is <see cref="Kind.TextOrChars"/>, read from either kind: the array and the
	/// index. The feature text_or_chars writes it.
	/// </summary>
	CharOf,

	/// <summary>
	/// The array of chars of a span whose array is <see cref="Kind.TextOrChars"/>: the array itself, or a copy of the
	/// string's UTF-16 units. The feature text_or_chars writes it.
	/// </summary>
	CharsOf,

	/// <summary>
	/// The string of a run of a span whose array is <see cref="Kind.TextOrChars"/>: a substring, or a new string of the
	/// array's chars. The array, the offset and the length. The feature text_or_chars writes it.
	/// </summary>
	TextOfEither,

	/// <summary>
	/// Copies a run of a span of chars over a string or of <see cref="Kind.TextOrChars"/> to an array of chars: the source,
	/// its offset, the target, its offset and the length. The feature text_or_chars writes it.
	/// </summary>
	CopyChars,

	/// <summary><c>o is bool</c> of an <c>object</c>, which is false for null: the object.</summary>
	IsBool,

	/// <summary>
	/// <c>o is double</c> of an <c>object</c>, which is false for null: the object. An object holds no other number, so
	/// TypeScript's one number type is the double's.
	/// </summary>
	IsDouble,

	/// <summary>
	/// <c>RuntimeHelpers.GetHashCode</c>, the hash of an object's identity, which is the same for each call on one object:
	/// the object.
	/// </summary>
	IdentityHash,

	/// <summary>
	/// <c>(float)x</c> of a double that C# converts back to a double, which rounds it to the nearest float: the double.
	/// </summary>
	FloatRound,
}

internal abstract record Expr(IrType Type);

internal sealed record Literal(object Value, IrType Type) : Expr(Type);

internal sealed record NullLiteral(IrType Type) : Expr(Type);

/// <summary>A reference C# knows is not null here, which TypeScript and Dart assert with <c>!</c>.</summary>
internal sealed record NonNull(Expr Operand, IrType Type) : Expr(Type);

/// <summary>
/// A local or a parameter. <see cref="Held"/> is a local or a parameter that a lambda or a local function captures and
/// that changes, which a target whose lambdas capture no local that changes holds in an array of one element or in the
/// class of the feature captured_local.
/// </summary>
internal sealed record Name(string Identifier, IrType Type) : Expr(Type)
{
	public bool Held { get; init; }
}

internal sealed record ThisRef(IrType Type) : Expr(Type);

/// <summary><c>base</c> as the object of a call of a method or of a getter or a setter, which each target writes as <c>super</c>.</summary>
internal sealed record BaseRef(IrType Type) : Expr(Type);

/// <summary>
/// <c>x is T</c> of a class or an interface of the sources, which is false for null. <see cref="Place"/> is where it is in
/// the C#, which a pass that refuses it reports.
/// </summary>
internal sealed record TypeTest(Expr Operand, TypeReference Tested, Place Place) : Expr(IrType.Bool)
{
	/// <summary>
	/// The getter that each class that implements <see cref="Tested"/> has, in a target that erases an interface, which
	/// the test reads. Null in every other test.
	/// </summary>
	public string? Mark { get; init; }
}

/// <summary>
/// <c>x as T</c> of a class or an interface of the sources: <see cref="Operand"/> when it is a <c>T</c>, and null
/// otherwise. The operand has no side effect, because a target may write it twice.
/// </summary>
internal sealed record TypeAs(Expr Operand, TypeReference Tested, IrType Type, Place Place) : Expr(Type)
{
	/// <summary>The getter that the test reads, as a <see cref="TypeTest.Mark"/>.</summary>
	public string? Mark { get; init; }
}

/// <summary><c>(T)x</c> from a class or an interface of the sources to one that derives from it.</summary>
internal sealed record Cast(Expr Operand, IrType Type) : Expr(Type)
{
	/// <summary>
	/// A cast to <c>string</c> of a local or a parameter of <see cref="Kind.TextOrChars"/> where a test of
	/// <see cref="IntrinsicKind.IsString"/> holds, which Dart has promoted, so it writes the name alone.
	/// </summary>
	public bool Narrowed { get; init; }
}

/// <summary>A field. A static one has no <see cref="Target"/>.</summary>
internal sealed record FieldRef(Expr? Target, TypeReference Owner, string Field, IrType Type) : Expr(Type);

/// <summary>
/// <see cref="Wrap"/> is arithmetic that a target must wrap to the width of its type: int and uint arithmetic inside
/// <c>unchecked</c>, long arithmetic inside it, and a left shift of a long or a uint, which C# never checks.
/// </summary>
internal sealed record Binary(BinaryOp Op, Expr Left, Expr Right, bool Wrap, IrType Type) : Expr(Type);

internal sealed record Unary(UnaryOp Op, Expr Operand, bool Wrap, IrType Type) : Expr(Type);

/// <summary>
/// <see cref="Place"/> is where a step, an assignment or a compound assignment of a property with a setter or of an
/// element of a list, or a compound assignment of a bool, is in the C#, which a pass that refuses it reports. It is null
/// for any other.
/// </summary>
internal sealed record Step(Expr Target, bool Increment, bool Prefix, IrType Type, Place? Place = null) : Expr(Type);

internal sealed record Assign(Expr Target, Expr Value, IrType Type, Place? Place = null) : Expr(Type);

internal sealed record CompoundAssign(BinaryOp Op, Expr Target, Expr Value, IrType Type, Place? Place = null) : Expr(Type);

internal sealed record Conditional(Expr Test, Expr WhenTrue, Expr WhenFalse, IrType Type) : Expr(Type);

/// <summary>
/// Strings joined, of <c>+</c> and of an interpolation. A part is a string, which is empty when it is null, a char, an
/// int, or a bool, whose text is <c>True</c> or <c>False</c> as .NET writes it.
/// </summary>
internal sealed record Concat(IReadOnlyList<Expr> Parts) : Expr(IrType.String);

/// <summary>
/// A call of a method or of a getter. A static one has no <see cref="Target"/>. <see cref="Signature"/> is the
/// <see cref="MethodDecl.Signature"/> of the method C# calls, which tells its overloads apart.
/// </summary>
internal sealed record Call(
	Expr? Target, TypeReference Owner, string Method, IReadOnlyList<Expr> Arguments, bool IsGetter, IrType Type, IReadOnlyList<string>? Signature = null) : Expr(Type)
{
	/// <summary>The type arguments of a call of a generic method, as C# gives or infers them.</summary>
	public IReadOnlyList<IrType> TypeArguments { get; init; } = [];

	/// <summary>A call of a <see cref="MethodDecl.IsFunction"/>.</summary>
	public bool IsFunction { get; init; }
}

/// <summary>
/// An int, a double, a char or a bool that C# holds where a type parameter is: what a generic member or a generic delegate
/// gives, a field of a generic type, or a parameter of a lambda of a generic delegate. Java holds it boxed and reads it
/// unboxed, so two of them compare as numbers. It is a value that is read, and never a statement.
/// </summary>
internal sealed record Unbox(Expr Operand, IrType Type) : Expr(Type);

/// <summary>
/// A call of a member with a binding, which each target writes as its <see cref="Binding"/> of <see cref="Bindings"/>.
/// <see cref="Target"/> is the receiver of an instance member. Each argument is one value.
/// </summary>
internal sealed record BoundCall(string Member, Expr? Target, IReadOnlyList<Expr> Arguments, IReadOnlyDictionary<string, Binding> Bindings, IrType Type) : Expr(Type)
{
	/// <summary>The type arguments of the member's generic type, as of <c>List&lt;int&gt;</c>, which a generic method of a feature of C# takes.</summary>
	public IReadOnlyList<IrType> TypeArguments { get; init; } = [];
}

/// <summary>
/// The static method of the class of a feature of C# that a binding calls in place of a member of .NET, with the
/// <see cref="Call.Signature"/> of a call of it. <see cref="FeatureCalls"/> makes each call a <see cref="Call"/> of it.
/// <see cref="IsGeneric"/> is a method with a type parameter for each of the generic type that declares the member, which
/// a call gives the <see cref="BoundCall.TypeArguments"/> of.
/// </summary>
internal sealed record FeatureCall(TypeReference Owner, string Method, IReadOnlyList<string> Signature, bool IsGeneric = false);

internal sealed record Invoke(Expr Delegate, IReadOnlyList<Expr> Arguments, IrType Type) : Expr(Type);

/// <summary>A method as a delegate. A static one has no <see cref="Target"/>. <see cref="Signature"/> is as a <see cref="Call"/>'s.</summary>
internal sealed record MethodReference(Expr? Target, TypeReference Owner, string Method, IrType Type, IReadOnlyList<string>? Signature = null) : Expr(Type)
{
	/// <summary>A <see cref="MethodDecl.IsFunction"/> as a delegate.</summary>
	public bool IsFunction { get; init; }
}

/// <summary>A lambda, which captures <c>this</c> and the locals and parameters of the member around it.</summary>
internal sealed record Lambda(IReadOnlyList<Parameter> Parameters, IrType ReturnType, IReadOnlyList<Stmt> Body, IrType Type) : Expr(Type);

/// <summary>
/// <see cref="Signature"/> is the <see cref="ConstructorDecl.Signature"/> of the constructor C# calls.
/// <see cref="Constructor"/> is that constructor's <see cref="ConstructorDecl.Name"/>.
/// </summary>
internal sealed record New(TypeReference Owner, IReadOnlyList<string> Signature, IReadOnlyList<Expr> Arguments, IrType Type, string? Constructor = null) : Expr(Type);

internal sealed record NewArray(Expr Count, IrType Type) : Expr(Type);

/// <summary>An array with its elements.</summary>
internal sealed record ArrayLiteral(IReadOnlyList<Expr> Elements, IrType Type) : Expr(Type);

/// <summary>An element of an array or of a list, whose <see cref="Array"/> is the list.</summary>
internal sealed record Element(Expr Array, Expr Index, IrType Type) : Expr(Type);

/// <summary>The length of an array, of a string or of a list.</summary>
internal sealed record Length(Expr Operand) : Expr(IrType.Int);

internal sealed record CharAt(Expr Text, Expr Index) : Expr(IrType.Char);

internal sealed record Convert(Conversion Conversion, Expr Operand, IrType Type) : Expr(Type);

internal sealed record Intrinsic(IntrinsicKind Function, IReadOnlyList<Expr> Arguments, IrType Type) : Expr(Type);

/// <summary>A tuple that a method returns, made of its elements.</summary>
internal sealed record TupleNew(IReadOnlyList<Expr> Elements, IrType Type) : Expr(Type);

/// <summary>The element at <see cref="Index"/>, from 0, of a tuple that a call returned.</summary>
internal sealed record TupleItem(Expr Tuple, int Index, IrType Type) : Expr(Type);

/// <summary>
/// <c>left ?? right</c>, which reads <see cref="Right"/> only when <see cref="Left"/> is null. <see cref="Place"/> is where
/// it is in the C#, which a pass that rewrites it reports when it cannot. <see cref="Lazy"/> is one that a target without
/// <c>??</c> writes with the right in a lambda, which it calls only when the left is null.
/// </summary>
internal sealed record Coalesce(Expr Left, Expr Right, IrType Type, Place Place, bool Lazy = false) : Expr(Type);

/// <summary>Whether two values of a value type of the sources, a record or a readonly struct, hold equal fields.</summary>
internal sealed record ValueEquals(Expr Left, Expr Right) : Expr(IrType.Bool);

/// <summary>A call of the local function <see cref="Function"/> of the member being lowered.</summary>
internal sealed record LocalCall(string Function, IReadOnlyList<Expr> Arguments, IrType Type) : Expr(Type);

/// <summary>The <c>Message</c> of an exception of a class of the sources.</summary>
internal sealed record MessageOf(Expr Exception) : Expr(IrType.String);

/// <summary>
/// A throw expression, as the right of <c>??</c>, a branch of a conditional or an arm of a switch expression, which
/// throws <see cref="Thrown"/>, a <see cref="Throw"/> or a <see cref="ThrowValue"/>, and gives no value. Its type is the
/// one the expression around it gives.
/// </summary>
internal sealed record ThrowExpr(Stmt Thrown, IrType Type) : Expr(Type);

/// <summary>
/// <see cref="Effects"/> in order, then <see cref="Value"/>, which the expression gives: TypeScript's comma expression.
/// Only <see cref="OutsAsCells"/> makes one, for a target with <see cref="Profile.OutCells"/>.
/// </summary>
internal sealed record Sequence(IReadOnlyList<Expr> Effects, Expr Value) : Expr(Value.Type);

/// <summary>What an <see cref="Atomic"/> does to its location.</summary>
internal enum AtomicOp
{
	/// <summary><c>Volatile.Read</c> and <c>Interlocked.Read</c>, which give the location's value.</summary>
	Read,

	/// <summary><c>Volatile.Write</c>, which writes the value and gives nothing.</summary>
	Write,

	/// <summary><c>Interlocked.Exchange</c>, which writes the value and gives the one it replaced.</summary>
	Exchange,

	/// <summary>
	/// <c>Interlocked.CompareExchange</c>, which writes the value when the location holds the comparand, a reference by
	/// its identity, and gives the value it held.
	/// </summary>
	CompareExchange,

	/// <summary><c>Interlocked.Add</c>, <c>Increment</c> and <c>Decrement</c>, which add the value and give the sum.</summary>
	Add,
}

/// <summary>
/// <c>Volatile</c> or <c>Interlocked</c> of a location, a <see cref="FieldRef"/> of <c>this</c> or of a type, or an
/// <see cref="Element"/> of an array. <see cref="Values"/> are the value written or added, then the comparand. Its type
/// is the location's, or void for <see cref="AtomicOp.Write"/>. <see cref="AtomicsAsPlain"/> writes it as plain reads
/// and writes for a target whose code runs on one thread.
/// </summary>
internal sealed record Atomic(AtomicOp Op, Expr Location, IReadOnlyList<Expr> Values, IrType Type) : Expr(Type);

internal abstract record Stmt;

/// <summary>
/// <c>lock (x) { }</c>: <see cref="Body"/>, which runs while the thread holds <see cref="Monitor"/>.
/// <see cref="AtomicsAsPlain"/> writes it as its body for a target whose code runs on one thread.
/// </summary>
internal sealed record LockStatement(Expr Monitor, IReadOnlyList<Stmt> Body) : Stmt;

/// <summary>
/// A local. <see cref="Held"/> is where a local is declared that a lambda or a local function captures and that changes
/// after it is declared, as a <see cref="Name"/> that is held, and is null for any other local.
/// </summary>
internal sealed record Declare(string Identifier, IrType Type, Expr? Value) : Stmt
{
	public Place? Held { get; init; }

	/// <summary>
	/// A local that C# passes as <c>out</c>, or by <c>ref</c> to a parameter of <see cref="Passing.Ref"/>, which is this
	/// array of one element for its whole life.
	/// </summary>
	public bool IsBox { get; init; }
}

internal sealed record Evaluate(Expr Expression) : Stmt;

internal sealed record IfElse(Expr Test, Stmt Then, Stmt? Else) : Stmt;

internal sealed record WhileLoop(Expr Test, Stmt Body) : Stmt;

internal sealed record DoLoop(Stmt Body, Expr Test) : Stmt;

internal sealed record ForLoop(IReadOnlyList<Declare> Declarations, IReadOnlyList<Expr> Initializers, Expr? Test, IReadOnlyList<Expr> Incrementors, Stmt Body) : Stmt;

/// <summary>What a <see cref="ForEachLoop"/> runs over.</summary>
internal enum Iterated
{
	/// <summary>The elements of a set.</summary>
	Elements,

	/// <summary>The keys of a dictionary, its <c>Keys</c>.</summary>
	Keys,

	/// <summary>The values of a dictionary, its <c>Values</c>.</summary>
	Values,

	/// <summary>The pairs of a dictionary, each a key and its value.</summary>
	Entries,
}

/// <summary>
/// <c>foreach</c> over a set or a dictionary, in the order the target's set or map enumerates. <see cref="Item"/> is the
/// local of each element, key or value, and of each key of <see cref="Iterated.Entries"/>, where <see cref="Value"/> is the
/// local of its value. Either of those two is null when the body reads none. <see cref="Entry"/> is the name of each pair
/// in a target that reads a key and a value of it.
/// </summary>
internal sealed record ForEachLoop(Expr Collection, Iterated Over, Parameter? Item, Parameter? Value, string Entry, Stmt Body) : Stmt;

internal sealed record ReturnValue(Expr? Value) : Stmt;

internal sealed record BreakLoop : Stmt;

internal sealed record ContinueLoop : Stmt;

internal sealed record Block(IReadOnlyList<Stmt> Statements) : Stmt;

/// <summary>
/// <c>throw new X(...)</c> of an exception of .NET, with the text of its type and its constant message. <see cref="Error"/>
/// is the bound exception the target throws, ArgumentException, InvalidOperationException or IndexOutOfRangeException,
/// which the exception of .NET is or derives from, and is null for the target's error of throw.
/// </summary>
internal sealed record Throw(string Message, TypeReference? Error = null) : Stmt;

/// <summary><c>throw value;</c> of an exception of a class of the sources or of a bound exception of .NET.</summary>
internal sealed record ThrowValue(Expr Value) : Stmt;

/// <summary><c>throw;</c> in a catch clause, which throws the exception the clause caught, <see cref="Identifier"/>.</summary>
internal sealed record Rethrow(string Identifier) : Stmt;

/// <summary>
/// <c>try</c> with its catch clauses, in C#'s order, and its <c>finally</c>, which is null when it has none.
/// <see cref="Caught"/> is the name of the exception in a target that writes the clauses as one catch.
/// </summary>
internal sealed record TryStatement(IReadOnlyList<Stmt> Body, IReadOnlyList<CatchClause> Catches, IReadOnlyList<Stmt>? Finally, string Caught) : Stmt;

/// <summary>
/// A catch clause of the exceptions of <see cref="Type"/>, a class of the sources or a bound exception of .NET, or of
/// every exception when it is null. <see cref="Identifier"/> is the exception's name in the clause, which C# gives, or
/// the <see cref="TryStatement.Caught"/> of its try when C# gives none.
/// </summary>
internal sealed record CatchClause(IrType? Type, string Identifier, IReadOnlyList<Stmt> Body);

/// <summary>
/// <c>: base(message)</c>, the first statement of a constructor of a class that extends .NET's <c>Exception</c>, which
/// gives the exception its message.
/// </summary>
internal sealed record ExceptionCall(Expr Message) : Stmt;

/// <summary>
/// A local function, which is declared where its block declares the locals it captures. <see cref="Captures"/> are the
/// locals and the parameters of the member around it that its body names. <see cref="IsStatic"/> is a function that
/// reads no member of <c>this</c>: a static local function, or one in a static member.
/// </summary>
internal sealed record LocalFunction(
	string Identifier, IReadOnlyList<Parameter> Parameters, IrType ReturnType, IReadOnlyList<Stmt> Body, IReadOnlyList<Capture> Captures, bool IsStatic, Place Place) : Stmt
{
	/// <summary>The type parameters of a generic local function, which each target infers from the arguments of a call.</summary>
	public IReadOnlyList<TypeParameter> TypeParameters { get; init; } = [];

	/// <summary>The entry of a local function whose bodies take its spans per kind, as <see cref="MethodDecl.SpanEntry"/>.</summary>
	public SpanEntry? SpanEntry { get; init; }

	/// <summary>A body of a local function per kind of its spans, as <see cref="MethodDecl.IsSpanBody"/>.</summary>
	public bool IsSpanBody { get; init; }
}

/// <summary>A local or a parameter that a local function captures, which is <see cref="Held"/> as its <see cref="Name"/> is.</summary>
internal sealed record Capture(string Identifier, IrType Type, bool Held);

/// <summary>
/// <c>stackalloc</c>: the span <see cref="Identifier"/> of <see cref="Count"/> zeroed elements, which lives for
/// <see cref="Body"/>, the rest of the block that declares it.
/// </summary>
internal sealed record StackAllocate(string Identifier, Kind Element, Expr Count, IReadOnlyList<Stmt> Body) : Stmt;

/// <summary>
/// <c>: this(...)</c>, the first statement of a constructor that calls another of its type. <see cref="Signature"/> and
/// <see cref="Constructor"/> are as a <see cref="New"/>'s.
/// </summary>
internal sealed record ThisCall(TypeReference Owner, IReadOnlyList<string> Signature, IReadOnlyList<Expr> Arguments, string? Constructor = null) : Stmt;

/// <summary>
/// <c>: base(...)</c>, the first statement of a constructor of a class whose base is a class of the sources. A constructor
/// that names no other calls its base's as C# does, with the defaults of its optional parameters.
/// <see cref="Constructor"/> is the base constructor's <see cref="ConstructorDecl.Name"/>, as a <see cref="New"/>'s.
/// </summary>
internal sealed record BaseCall(TypeReference Owner, IReadOnlyList<string> Signature, IReadOnlyList<Expr> Arguments, string? Constructor = null) : Stmt;

/// <summary>
/// A parameter. <see cref="Held"/> is a parameter that a lambda or a local function captures and that changes, as a
/// <see cref="Name"/> that is held, and is null for any other parameter.
/// </summary>
internal sealed record Parameter(string Identifier, IrType Type)
{
	public HeldParameter? Held { get; init; }

	/// <summary>
	/// An <c>out</c> or a <c>ref</c> parameter whose type is an array of one element, which the callee writes and the
	/// caller reads. It is <see cref="Passing.Value"/> for any other parameter, and for the three arrays of an out or ref
	/// span.
	/// </summary>
	public Passing Passed { get; init; }
}

/// <summary>How C# passes a parameter that the output holds in an array of one element.</summary>
internal enum Passing
{
	Value,
	Out,
	Ref,
}

/// <summary>
/// What a target whose lambdas capture no local that changes needs of a held parameter: <see cref="Identifier"/>, the name
/// it gives the parameter, whose own name is then a local that holds it, and <see cref="Place"/>, where it is declared.
/// </summary>
internal sealed record HeldParameter(string Identifier, Place Place);

/// <summary>A field. <see cref="Place"/> is where it is declared in the C#, which is null for a field a pass adds.</summary>
internal sealed record FieldDecl(string Identifier, IrType Type, bool IsStatic, bool IsReadOnly, bool IsPrivate, Expr? Initializer, Place? Place = null)
{
	/// <summary>
	/// The field of a static property that returns a <c>ReadOnlySpan</c> of constants, whose array no code of the sources
	/// writes. The array of another readonly field may be written.
	/// </summary>
	public bool IsData { get; init; }

	/// <summary>A static field that a base class declares too, each class with its own, which TypeScript writes <c>override</c>.</summary>
	public bool IsOverride { get; init; }

	/// <summary>A private field that a <see cref="MethodDecl.IsFunction"/> of its class reads, which TypeScript marks <c>@internal</c> in place of <c>private</c>.</summary>
	public bool IsInternal { get; init; }
}

/// <summary>
/// A method, a getter or a setter. A setter takes one parameter, <c>value</c>, and returns nothing.
/// <see cref="Signature"/> is the C# type of each parameter by name, as <see cref="ConstructorDecl.Signature"/> is.
/// </summary>
internal sealed record MethodDecl(
	string Identifier, IReadOnlyList<Parameter> Parameters, IrType ReturnType, bool IsStatic, bool IsPrivate, bool IsGetter, IReadOnlyList<Stmt> Body,
	bool IsSetter = false, IReadOnlyList<string>? Signature = null, Place? Place = null)
{
	/// <summary>A member of an interface, or an abstract member of a class, which has no body.</summary>
	public bool IsAbstract { get; init; }

	/// <summary>A member that overrides one of its base class, as C#'s <c>override</c>.</summary>
	public bool IsOverride { get; init; }

	/// <summary>A virtual member, which an override of a class that extends its class may replace.</summary>
	public bool IsVirtual { get; init; }

	/// <summary>The member of <c>object</c> the method overrides, <c>Equals(object)</c> or <c>GetHashCode()</c>, which the targets' maps and sets call.</summary>
	public ObjectMember Overrides { get; init; }

	/// <summary>The type parameters of a generic method.</summary>
	public IReadOnlyList<TypeParameter> TypeParameters { get; init; } = [];

	/// <summary>A getter that a pass made of a field, which keeps the field's name, so a read of the field reads it.</summary>
	public bool IsField { get; init; }

	/// <summary>
	/// A method that only direct calls of the run's sources reach: one that is neither virtual, abstract nor an override,
	/// implements no member of an interface, and is not visible outside its assembly, or that is private in a feature of
	/// C#, whose other members a binding calls from units of another run. A static getter is one by the same rule. An
	/// instance getter and a setter never are.
	/// </summary>
	public bool IsDirect { get; init; }

	/// <summary>A static method or getter that a target writes as a function of its class's file, outside the class.</summary>
	public bool IsFunction { get; init; }

	/// <summary>A private method that a function of its class calls, as <see cref="FieldDecl.IsInternal"/> is for a field.</summary>
	public bool IsInternal { get; init; }

	/// <summary>
	/// A body of a method of a feature of C# that takes one or more of its spans of chars as a string, its offset and its
	/// length. A run writes it only when a call reaches it.
	/// </summary>
	public bool IsTextBody { get; init; }

	/// <summary>
	/// The entry of a method of the sources whose bodies take its spans of either kind per kind, which tests the kind of each
	/// and calls the body of those kinds. Null for another method.
	/// </summary>
	public SpanEntry? SpanEntry { get; init; }

	/// <summary>A body of a method of the sources that takes its spans of either kind as one kind each, which only its entry and calls of known kinds reach.</summary>
	public bool IsSpanBody { get; init; }
}

/// <summary>
/// What the entry of a method or a local function with a body per kind of its spans tests: the index in its parameters of
/// the array of each span parameter it tests, and whether it tests span fields of <c>this</c> too, after them.
/// <see cref="IsPublished"/> is the entry of a method that a caller outside the run may call. A body's name, which
/// <see cref="BodyName"/> gives, is <see cref="Method"/> with <c>On</c>, <c>Text</c> or <c>Chars</c> for each, in that
/// order, and <see cref="Number"/> unless it is 0, as <c>WriteOnText</c> and <c>WriteOnText2</c>.
/// </summary>
internal sealed record SpanEntry(string Method, IReadOnlyList<int> Parameters, bool ReadsFields, bool IsPublished = false)
{
	/// <summary>0, or the number that sets the bodies' names apart from the names of the source.</summary>
	public int Number { get; init; }

	public string BodyName(IEnumerable<bool> texts) =>
		Method + "On" + string.Concat(texts.Select(text => text ? "Text" : "Chars")) + (Number == 0 ? "" : Number.ToString(System.Globalization.CultureInfo.InvariantCulture));
}

/// <summary>
/// A constructor as C# has it. <see cref="Signature"/> is the C# type of each parameter by name, which tells a type's
/// constructors apart: <c>Int</c>, <c>Double</c>, <c>Char</c>, <c>Bool</c>, <c>String</c>, an array as <c>IntArray</c>,
/// a span as <c>IntSpan</c>, an <c>out</c> parameter as <c>OutInt</c>, and any other type by its own name. <see cref="Name"/> is null until a pass names the
/// constructor for a target without constructor overloads.
/// </summary>
internal sealed record ConstructorDecl(IReadOnlyList<Parameter> Parameters, IReadOnlyList<string> Signature, IReadOnlyList<Stmt> Body, Place Place, string? Name = null)
{
	/// <summary>
	/// The zero of a struct with constructors, without parameters and with an empty body, so its fields hold their zeros.
	/// It has no <see cref="Name"/> in any target, so <c>new S()</c> makes it as it makes a struct without constructors.
	/// </summary>
	public bool IsZero { get; init; }
}

/// <summary>A member of <c>object</c> that a method of a class of the sources overrides.</summary>
internal enum ObjectMember
{
	None,

	/// <summary><c>Equals(object)</c>, which every target names <c>equals</c>.</summary>
	Equals,

	/// <summary><c>GetHashCode()</c>, which TypeScript and Java name <c>hashCode</c> and Dart <c>getHashCode</c>.</summary>
	GetHashCode,

	/// <summary>
	/// <c>Equals(T)</c> of a record or a readonly struct <c>T</c>, which every target names <c>equals</c>, and which the
	/// type's equality calls in place of the comparison of its fields.
	/// </summary>
	EqualsOfType,
}

/// <summary>What a class may be extended or made as.</summary>
internal enum ClassKind
{
	/// <summary>A sealed class, a static class, a ref struct or an enum, which no class extends.</summary>
	Sealed,

	/// <summary>A class that is neither sealed nor abstract, which a class may extend.</summary>
	Open,
	Abstract,

	/// <summary>An interface, whose members are all abstract.</summary>
	Interface,
}

internal sealed record ClassDecl(
	string Identifier, bool IsStatic, IReadOnlyList<FieldDecl> Fields, IReadOnlyList<ConstructorDecl> Constructors, IReadOnlyList<MethodDecl> Methods)
{
	public ClassKind Kind { get; init; }

	/// <summary>The class of the sources it extends, or null.</summary>
	public TypeReference? Base { get; init; }

	/// <summary>The interfaces of the sources it implements, or that an interface extends.</summary>
	public IReadOnlyList<TypeReference> Interfaces { get; init; } = [];

	/// <summary>
	/// The class of its unit whose file holds this class after it, in a target that writes a class whose base names it in
	/// its base's file. Null when its file is its own.
	/// </summary>
	public TypeReference? Host { get; init; }

	/// <summary>Where it is declared in the C#, which a pass that refuses it reports.</summary>
	public Place? Place { get; init; }

	/// <summary>The type parameters of a generic class or interface.</summary>
	public IReadOnlyList<TypeParameter> TypeParameters { get; init; } = [];

	/// <summary>
	/// A record or a readonly struct, whose objects are equal when their instance fields are, and which each target gives
	/// the members <c>equals</c> and <c>copy</c>.
	/// </summary>
	public bool IsValue { get; init; }

	/// <summary>
	/// A record that extends a record or that a record extends, whose equality compares the classes of the objects too, as
	/// C#'s <c>EqualityContract</c> does. One that extends a record compares its own fields after its base's equality.
	/// </summary>
	public bool ComparesClass { get; init; }

	/// <summary>
	/// A struct that is not readonly, which each target gives the member <c>copy</c>, and which the output copies where C#
	/// copies it.
	/// </summary>
	public bool IsStruct { get; init; }

	/// <summary>A class that calls <c>MemberwiseClone</c>, which each target gives the member <c>copy</c> of a struct.</summary>
	public bool IsCloned { get; init; }

	/// <summary>
	/// A class that derives from .NET's <c>Exception</c>: directly when it has no <see cref="Base"/>, or through a class of
	/// the sources. Each target writes it as an exception of its own.
	/// </summary>
	public bool IsException { get; init; }
}

internal sealed record DelegateDecl(string Identifier, IReadOnlyList<Parameter> Parameters, IrType ReturnType, Place? Place = null)
{
	/// <summary>The type parameters of a generic delegate.</summary>
	public IReadOnlyList<TypeParameter> TypeParameters { get; init; } = [];
}

/// <summary>
/// A class each target takes from its native folder, written by hand, at <see cref="Place"/> in the C#. The transpiler
/// does not lower its body.
/// </summary>
internal sealed record NativeType(string Identifier, Place Place);

/// <summary>
/// A name of a TargetName attribute: the name <see cref="Name"/> of the type <see cref="Type"/>, or of its member
/// <see cref="Member"/>, in the target <see cref="Target"/>, or in every target when it is null. Types and members are
/// by their names in C#.
/// </summary>
internal sealed record OutputName(string Type, string? Member, string? Target, string Name);

/// <summary>What one unit declares.</summary>
internal sealed record LoweredUnit(string Unit, IReadOnlyList<ClassDecl> Classes, IReadOnlyList<DelegateDecl> Delegates)
{
	/// <summary>The unit's native types, which the targets write no file for.</summary>
	public IReadOnlyList<NativeType> Natives { get; init; } = [];

	/// <summary>The names TargetName gives the unit's types and their members.</summary>
	public IReadOnlyList<OutputName> Names { get; init; } = [];

	/// <summary>
	/// Whether the unit is a feature of C#, whose <see cref="Unit"/> is the feature's name. Each target writes its one
	/// class as the feature's file in its runtime.
	/// </summary>
	public bool IsFeature { get; init; }

	/// <summary>The units this unit uses, whose types its files may name.</summary>
	public IReadOnlyList<string> Uses { get; init; } = [];

	/// <summary>
	/// The types of other units that the unit's files write qualified, by their unit and their name in the output: those
	/// whose name is a type of this unit too, or of another unit it uses. <see cref="Qualify"/> gives them.
	/// </summary>
	public IReadOnlySet<(string Unit, string Name)> Qualified { get; init; } = new HashSet<(string Unit, string Name)>();

	/// <summary>
	/// The file of each class of the run's units that has a <see cref="ClassDecl.Host"/>, by its unit and its name in the
	/// output: the name of its host. <see cref="Qualify"/> gives them.
	/// </summary>
	public IReadOnlyDictionary<(string Unit, string Name), string> Hosts { get; init; } = new Dictionary<(string Unit, string Name), string>();

	/// <summary>
	/// Each type as the one declaration of a file, delegates first. A class with a <see cref="ClassDecl.Host"/> is in its
	/// host's file, after the host and after its own base.
	/// </summary>
	public IEnumerable<Module> Files()
	{
		var hosted = Classes.Where(declaration => declaration.Host is not null).ToLookup(declaration => declaration.Host!.Name, StringComparer.Ordinal);
		return Delegates.Select(declaration => new Module(Unit, [], [declaration]) { Qualified = Qualified, Hosts = Hosts })
			.Concat(Classes.Where(declaration => declaration.Host is null)
				.Select(declaration => new Module(Unit, [declaration, .. BasesFirst([.. hosted[declaration.Identifier]])], []) { Qualified = Qualified, Hosts = Hosts }));
	}

	/// <summary>The classes of one host, each after the class among them that it extends.</summary>
	private static List<ClassDecl> BasesFirst(List<ClassDecl> hosted)
	{
		var ordered = new List<ClassDecl>();
		while (hosted.Count > 0)
		{
			var next = hosted.Find(declaration => !hosted.Exists(other => other != declaration && other.Identifier == declaration.Base?.Name)) ?? hosted[0];
			hosted.Remove(next);
			ordered.Add(next);
		}

		return ordered;
	}

	/// <summary>
	/// The units with the types of other units that each writes qualified. A type's name is its own within its unit only,
	/// and a unit sees its own types and those of the units it uses by their names.
	/// </summary>
	public static IReadOnlyList<LoweredUnit> Qualify(IReadOnlyList<LoweredUnit> units)
	{
		var names = units.ToDictionary(unit => unit.Unit, unit => unit.TypeNames().ToHashSet(StringComparer.Ordinal), StringComparer.Ordinal);
		var hosts = units.SelectMany(unit => unit.Classes.Where(declaration => declaration.Host is not null).Select(declaration => (Key: (unit.Unit, declaration.Identifier), declaration.Host!.Name)))
			.ToDictionary(pair => pair.Key, pair => pair.Name);
		return
		[
			.. units.Select(unit => unit with
			{
				Hosts = hosts,
				Qualified = unit.Uses.Where(names.ContainsKey)
					.SelectMany(used => names[used].Where(name => names[unit.Unit].Contains(name) || unit.Uses.Any(other => other != used && names.GetValueOrDefault(other)?.Contains(name) == true))
						.Select(name => (used, name)))
					.ToHashSet(),
			}),
		];
	}

	/// <summary>The name of each type the unit declares, its native types included.</summary>
	public IEnumerable<string> TypeNames() =>
		Classes.Select(declaration => declaration.Identifier).Concat(Delegates.Select(declaration => declaration.Identifier)).Concat(Natives.Select(native => native.Identifier));
}

/// <summary>What one file holds: one type of a unit, and after a class the classes it is the <see cref="ClassDecl.Host"/> of.</summary>
internal sealed record Module(string Unit, IReadOnlyList<ClassDecl> Classes, IReadOnlyList<DelegateDecl> Delegates)
{
	/// <summary>The file of each class of the run's units that is in its host's file, as <see cref="LoweredUnit.Hosts"/> gives them.</summary>
	public IReadOnlyDictionary<(string Unit, string Name), string> Hosts { get; init; } = new Dictionary<(string Unit, string Name), string>();

	/// <summary>The name of the file that declares a type of the sources: its host's, or its own.</summary>
	public string FileOf(TypeReference reference) => Hosts.GetValueOrDefault((reference.Unit, reference.Name), reference.Name);

	/// <summary>Whether the file declares the type.</summary>
	public bool Declares(TypeReference reference) =>
		reference.Unit == Unit && (Classes.Any(declaration => declaration.Identifier == reference.Name) || Delegates.Any(declaration => declaration.Identifier == reference.Name));

	/// <summary>The types of other units that the file writes qualified, as <see cref="LoweredUnit.Qualified"/> gives them.</summary>
	public IReadOnlySet<(string Unit, string Name)> Qualified { get; init; } = new HashSet<(string Unit, string Name)>();

	/// <summary>Whether the file writes a type of the sources qualified by its unit.</summary>
	public bool IsQualified(TypeReference reference) => reference.Feature is null && reference.Bound is null && reference.Unit != Unit && Qualified.Contains((reference.Unit, reference.Name));

	public string Identifier => Delegates is [var declaration] ? declaration.Identifier : Classes[0].Identifier;
}

/// <summary>Where a declaration is in the C#, which a pass that refuses it reports.</summary>
internal sealed record Place(string File, int Line);

/// <summary>A construct the transpiler does not lower, with the place and the rule of docs/subset.md.</summary>
public sealed record Problem(string File, int Line, string Rule, string Text)
{
	public override string ToString() => $"{File}:{Line}: {Rule}: {Text}";
}
