namespace InauguralSwim;

/// <summary>
/// Writes Dart for the VM and for ahead-of-time compilation, where an int has 64 bits: arithmetic inside
/// <c>unchecked</c> wraps with <c>toSigned(32)</c>, division is <c>~/</c>, and the remainder is <c>remainder</c>,
/// because Dart's <c>%</c> never gives a negative number. <paramref name="parts"/> holds the parts' folders and
/// the runtime's folder, relative to the libraries: empty, or <c>src/</c> in a package. With <paramref name="feature"/>
/// it writes the file of a feature of C#, a library of its own that imports another feature from the file beside it.
/// </summary>
internal sealed class DartEmitter(string parts = "", bool feature = false) : Emitter
{
	private const string Written = "// Written by InauguralSwim from C#. Do not edit.";

	// The return type of the method or the function being written.
	private IrType? _returns;

	// The instance members of Dart's Object, which no static member of a class may be named.
	private static readonly HashSet<string> ObjectMembers = ["hashCode", "noSuchMethod", "runtimeType", "toString"];

	private const string Ignored =
		"// ignore_for_file: non_constant_identifier_names, unused_local_variable, unnecessary_this, constant_identifier_names, unnecessary_non_null_assertion, unnecessary_cast, dead_null_aware_expression, unnecessary_null_comparison, invalid_null_aware_operator, equal_elements_in_set";

	private const string TypedDataLibrary = "dart:typed_data";

	private const string TargetKey = "dart";

	/// <summary>
	/// A unit's library, <c>&lt;unit&gt;.dart</c>. It holds the imports, and each type is a part of it in
	/// <c>&lt;parts&gt;&lt;unit&gt;/&lt;type&gt;.dart</c>, so the types share the library's scope and its private names. It
	/// imports what its parts use: dart:typed_data, what the bindings they call and the bound types they write import, each
	/// feature of the runtime, each unit whose types they name, with a prefix when they write a type of it qualified,
	/// and each native type of its own. An import is written once, so the
	/// bindings that import dart:math as math share one. A native type's file is a library of its own beside the parts,
	/// which the unit exports. <paramref name="runtime"/> is the name of the runtime package it imports the features from,
	/// or null when it imports them from the runtime's folder.
	/// </summary>
	public static string Library(LoweredUnit unit, string parts, string? runtime = null)
	{
		var references = References.Of(unit.Files());
		var bound = references.BindingImports(TargetKey).Select(ImportLine).ToList();
		var platform = Platform(references, bound);
		string[] packages =
		[
			.. bound.Where(line => !IsPlatform(line))
				.Concat(runtime is null ? [] : Features(references).Select(feature => $"import '{FeatureImport(parts, runtime, feature)}';"))
				.Distinct().Order(StringComparer.Ordinal),
		];
		var foreign = references.Types.Where(type => type.Unit != unit.Unit).ToList();
		string[] own =
		[
			.. (runtime is null ? Features(references).Order(StringComparer.Ordinal).Select(feature => FeatureImport(parts, runtime, feature)) : [])
				.Concat(foreign.Where(type => !unit.Qualified.Contains((type.Unit, type.Name))).Select(type => type.Unit).Distinct().Select(used => $"{used}.dart"))
				.Concat(references.Types.Where(type => type.IsNative && type.Unit == unit.Unit).Select(type => $"{parts}{unit.Unit}/{FileName(type.Name)}"))
				.Select(library => $"import '{library}';"),
			.. foreign.Where(type => unit.Qualified.Contains((type.Unit, type.Name))).Select(type => type.Unit).Distinct().Select(used => $"import '{used}.dart' as {Prefix(used)};"),
		];
		string[] natives = [.. unit.Natives.Select(native => $"{parts}{unit.Unit}/{FileName(native.Identifier)}")];
		return string.Join('\n', [
			Written,
			.. platform,
			.. platform.Length > 0 ? [""] : Array.Empty<string>(),
			.. packages,
			.. packages.Length > 0 ? [""] : Array.Empty<string>(),
			.. own,
			.. own.Length > 0 ? [""] : Array.Empty<string>(),
			.. natives.Select(library => $"export '{library}';"),
			.. natives.Length > 0 ? [""] : Array.Empty<string>(),
			.. unit.Files().Select(file => $"part '{parts}{unit.Unit}/{FileName(file.Identifier)}';"),
			""]);
	}

	/// <summary>
	/// The prefix of the import of a unit whose types a library writes qualified: the unit's name and <c>$</c>, which no name
	/// of C# holds, so no local hides it.
	/// </summary>
	private static string Prefix(string unit) => unit + "$";

	/// <summary>A type of another unit by the prefix of its unit's import.</summary>
	protected override string QualifiedName(TypeReference reference) => $"{Prefix(reference.Unit)}.{reference.Name}";

	/// <summary>The imports of the platform's libraries: dart:typed_data when the tree writes a typed list, and those of the bindings.</summary>
	private static string[] Platform(References references, List<string> bound)
	{
		var typedData = references.Allocations.Count > 0
			|| references.Written.Any(type => type.Kind == Kind.Array && IsTyped(type.Element));
		return [.. (typedData ? [$"import '{TypedDataLibrary}';"] : Array.Empty<string>()).Concat(bound.Where(IsPlatform)).Distinct().Order(StringComparer.Ordinal)];
	}

	/// <summary>The import of a binding, its library and what follows it, as Dart writes it: <c>dart:math as math</c> is <c>import 'dart:math' as math;</c>.</summary>
	private static string ImportLine(string import)
	{
		var space = import.IndexOf(' ', StringComparison.Ordinal);
		return space < 0 ? $"import '{import}';" : $"import '{import[..space]}'{import[space..]};";
	}

	private static bool IsPlatform(string line) => line.StartsWith("import 'dart:", StringComparison.Ordinal);

	protected override string TargetName => TargetKey;

	/// <summary>
	/// The library of a feature's file, which a unit's library imports: relative to it in the runtime's folder, or the
	/// feature's library of the runtime package. Every import of the runtime is formed here.
	/// </summary>
	private static string FeatureImport(string parts, string? runtime, string feature) =>
		runtime is null ? $"{parts}{DartTarget.RuntimeFolderName}/{feature}.dart" : $"package:{runtime}/{feature}.dart";

	/// <summary>The features of the runtime that a tree uses, as this emitter writes them.</summary>
	internal static IEnumerable<string> Features(References references) => references.Features(TargetKey, FeatureOf, Feature.StackArena);

	/// <summary>The feature an intrinsic is written with, or null when Dart's own API writes it.</summary>
	private static string? FeatureOf(Intrinsic intrinsic) => intrinsic.Function switch
	{
		IntrinsicKind.Chars => Feature.StringChars,
		IntrinsicKind.CharOf or IntrinsicKind.CharsOf or IntrinsicKind.TextOfEither or IntrinsicKind.CopyChars => Feature.TextOrChars,
		IntrinsicKind.CopyValue or IntrinsicKind.CopyValues => Feature.StructValue,
		IntrinsicKind.EmptyArray when IsTyped(intrinsic.Type.Element) || intrinsic.Type.Element == Kind.Long => Feature.ArrayEmpty,
		IntrinsicKind.DictionaryGet => Feature.DictionaryGet,
		IntrinsicKind.FloatRound => Feature.FloatRound,
		IntrinsicKind.DictionaryTryGetValue => Feature.DictionaryTryGetValue,
		IntrinsicKind.DictionaryGetValueOrDefault when intrinsic.Arguments[2] is not NullLiteral => Feature.DictionaryGetValueOrDefault,
		IntrinsicKind.DoubleParse or IntrinsicKind.DoubleTryParse => Feature.DoubleParse,
		IntrinsicKind.OrderedDictionaryIndexOf or IntrinsicKind.OrderedDictionaryGetAt => Feature.OrderedDictionary,
		IntrinsicKind.DictionaryPairs => Feature.DictionaryPairs,
		IntrinsicKind.Utf8Decode or IntrinsicKind.Utf8Encode or IntrinsicKind.Utf8EncodeInto or IntrinsicKind.Utf8ByteCount => Feature.EncodingUtf8,
		_ => null,
	};

	/// <summary>A type's file in snake case, as Dart names files: <c>RrkScratch</c> is <c>rrk_scratch.dart</c>.</summary>
	public static string FileName(string type)
	{
		var name = new System.Text.StringBuilder();
		for (var at = 0; at < type.Length; at++)
		{
			var isWordStart = at > 0 && char.IsUpper(type[at])
				&& (!char.IsUpper(type[at - 1]) || (at + 1 < type.Length && char.IsLower(type[at + 1])));
			if (isWordStart)
				name.Append('_');
			name.Append(char.ToLowerInvariant(type[at]));
		}

		return name.Append(".dart").ToString();
	}

	/// <summary>
	/// A type's part names its unit's library. The file of a feature of C# is a library, which imports the platform's
	/// libraries, those of the bindings it calls, and each other feature it uses from the file beside it.
	/// </summary>
	protected override void Header(Module module)
	{
		Line(Written);
		Line(Ignored);
		if (!feature)
		{
			Line($"part of '{(parts.Length == 0 ? "" : "../")}../{module.Unit}.dart';");
			return;
		}

		var references = References.Of([module]);
		var bound = references.BindingImports(TargetKey).Select(ImportLine).ToList();
		string[][] groups =
		[
			Platform(references, bound),
			[.. bound.Where(line => !IsPlatform(line)).Distinct().Order(StringComparer.Ordinal)],
			[.. Features(references).Where(used => used != module.Unit).Order(StringComparer.Ordinal).Select(used => $"import '{used}.dart';")],
		];
		foreach (var group in groups.Where(group => group.Length > 0))
		{
			Line();
			foreach (var line in group)
				Line(line);
		}
	}

	protected override string TypeName(IrType type)
	{
		var name = type.Kind switch
		{
			Kind.Void => "void",
			Kind.Bool => "bool",
			Kind.Double => "double",
			Kind.String => "String",
			Kind.Array => type.Element is Kind.Object or Kind.Array ? $"List<{TypeName(type.ElementType())}>" : ArrayName(type.Element),
			Kind.List => $"List<{TypeName(type.ElementType())}>",
			Kind.Map => $"Map<{TypeName(type.KeyType())}, {TypeName(type.ValueType())}>",
			Kind.Set => $"Set<{TypeName(type.ElementType())}>",
			Kind.Tuple => $"({string.Join(", ", type.Elements!.Select(TypeName))})",
			Kind.Any or Kind.TextOrChars => "Object",
			Kind.BigInteger => "BigInt",
			Kind.Object or Kind.Delegate => ReferenceText(type.Reference!),
			Kind.Parameter => type.Reference!.Name,
			Kind.Function => FunctionName(type.Reference!),
			_ => "int",
		};
		return type.Nullable ? name + "?" : name;
	}

	/// <summary>A delegate of .NET as a function type.</summary>
	private string FunctionName(TypeReference function)
	{
		var (parameters, returned) = FunctionSignature(function);
		return $"{TypeName(returned)} Function({string.Join(", ", parameters.Select(TypeName))})";
	}

	private static string ArrayName(Kind element) => element switch
	{
		Kind.Char => "Uint16List",
		Kind.Int => "Int32List",
		Kind.Byte => "Uint8List",
		Kind.UInt => "Uint32List",
		Kind.Double => "Float64List",
		Kind.Long => "List<int>",
		Kind.String => "List<String?>",
		_ => "List<bool>",
	};

	/// <summary>Whether Dart holds an array of the element in a list of <c>dart:typed_data</c>.</summary>
	private static bool IsTyped(Kind element) => element is Kind.Char or Kind.Int or Kind.Byte or Kind.Double;

	/// <summary>The type of an element of an array, as a list's type argument.</summary>
	private string ElementText(IrType array) => array.Element switch
	{
		Kind.Object => Named(array.Reference!) + "?",
		Kind.String => "String?",
		Kind.Bool => "bool",
		_ => "int",
	};

	protected override void Delegate(DelegateDecl declaration) =>
		Line($"typedef {declaration.Identifier}{TypeParameters(declaration.TypeParameters)} = {TypeName(declaration.ReturnType)} Function({Parameters(declaration.Parameters)});");

	protected override void Class(ClassDecl declaration)
	{
		var modifier = declaration.IsStatic ? "abstract final" : declaration.Kind switch
		{
			ClassKind.Open => "base",
			ClassKind.Abstract => "abstract base",
			ClassKind.Interface => "abstract interface",
			_ => "final",
		};
		// An exception of the sources implements Dart's Exception, which has no message, so the class holds its own.
		var isRootException = declaration.IsException && declaration.Base is null;
		var extends = declaration.Base is { } extended ? " extends " + ReferenceText(extended) : "";
		var implemented = declaration.Interfaces.Select(ReferenceText).Concat(isRootException ? ["Exception"] : []).ToList();
		var implements = implemented.Count > 0 ? " implements " + string.Join(", ", implemented) : "";
		Open($"{modifier} class {declaration.Identifier}{TypeParameters(declaration.TypeParameters)}{extends}{implements}");
		if (isRootException)
			Line("final String message;");
		foreach (var field in declaration.Fields)
		{
			var type = TypeName(field.Type);
			if (field.Initializer is { } initializer)
			{
				var modifiers = field.IsStatic ? (initializer is Literal ? "static const " : "static final ") : field.IsReadOnly ? "final " : "";
				Line($"{modifiers}{type} {field.Identifier} = {Expression(initializer)};");
			}
			// C# gives a readonly field its default when a constructor does not assign it, and `late final` throws there.
			else if (Default(field.Type) is null)
			{
				Line($"late {(field.IsReadOnly ? "final " : "")}{type} {field.Identifier};");
			}
			else
			{
				Line($"{type} {field.Identifier} = {Default(field.Type)};");
			}
		}

		// A call of the base's constructor is in the initializer list, and one without arguments is implicit.
		foreach (var constructor in declaration.Constructors)
		{
			Line();
			if (constructor.IsZero)
			{
				Line($"{declaration.Identifier}();");
				continue;
			}

			var body = constructor.Body;
			var initializer = "";
			if (body is [BaseCall call, ..])
			{
				body = body.Skip(1).ToList();
				initializer = call.Constructor is { } named ? $" : super.{named}({List(call.Arguments)})" : call.Arguments.Count > 0 ? $" : super({List(call.Arguments)})" : "";
			}
			else if (body is [ThisCall redirected, ..])
			{
				// A constructor that only calls another, which calls its base's, redirects to it.
				Line($"{declaration.Identifier}{(constructor.Name is null ? "" : "." + constructor.Name)}({Parameters(constructor.Parameters)}) : this.{redirected.Constructor}({List(redirected.Arguments)});");
				continue;
			}
			else if (body is [ExceptionCall exception, ..])
			{
				body = body.Skip(1).ToList();
				initializer = $" : message = {Expression(exception.Message)}";
			}

			Open($"{declaration.Identifier}{(constructor.Name is null ? "" : "." + constructor.Name)}({Parameters(constructor.Parameters)}){initializer}");
			Statements(body);
			Close();
		}

		if (declaration.IsValue || declaration.IsStruct || declaration.IsCloned)
			ValueMembers(declaration);

		foreach (var method in declaration.Methods)
		{
			var modifiers = method.IsStatic ? "static " : "";
			var name = method.IsStatic ? Static(method.Identifier) : method.Identifier;
			var signature = method.IsGetter
				? $"{TypeName(method.ReturnType)} get {name}"
				: method.IsSetter
					? $"set {name}({Parameters(method.Parameters)})"
					: $"{TypeName(method.ReturnType)} {name}{TypeParameters(method.TypeParameters)}({Parameters(method.Parameters)})";
			Line();
			if (method.IsOverride)
				Line("@override");
			if (method.IsAbstract)
			{
				Line($"{signature};");
				continue;
			}

			if (method.IsInlined)
				Line("@pragma('vm:prefer-inline')");
			Open($"{modifiers}{signature}");
			_returns = method.ReturnType;
			Statements(method.Body);
			_returns = null;
			Close();
			ObjectMemberOf(method);
		}

		Close();
	}

	/// <summary>
	/// Dart's <c>==</c> or <c>hashCode</c>, which its Map and Set call, of a method that overrides object's Equals or
	/// GetHashCode: each calls the method. The method takes the name it has in C#, because <c>==</c> is an operator and
	/// <c>hashCode</c> a getter of every object.
	/// </summary>
	private void ObjectMemberOf(MethodDecl method)
	{
		if (method.Overrides == ObjectMember.None)
			return;
		Line();
		Line("@override");
		Line(method.Overrides switch
		{
			ObjectMember.Equals => $"bool operator ==(Object other) => {method.Identifier}(other);",
			ObjectMember.EqualsOfType => $"bool operator ==(Object other) => other is {TypeName(method.Parameters[0].Type with { Nullable = false })} && {method.Identifier}(other);",
			_ => $"int get hashCode => {method.Identifier}();",
		});
	}

	/// <summary>
	/// The members of a value type: <c>==</c> and <c>hashCode</c>, which compare and hash the instance fields as C#
	/// compares a record's, and <c>copy</c>, which a with expression calls. The copy is a constructor of its own, which
	/// copies each field that a constructor may write, so a class that had no constructor declares the one Dart gave it.
	/// A struct that is not readonly has <c>copy</c> only, which the output calls where C# copies it. A field that holds
	/// such a struct is copied too.
	/// </summary>
	private void ValueMembers(ClassDecl declaration)
	{
		var name = declaration.Identifier;
		var fields = ValueFields(declaration);
		var extendsRecord = declaration.ComparesClass && declaration.Base is not null;
		if (declaration.Constructors.Count == 0)
		{
			Line();
			Line($"{name}();");
		}

		// A record that extends a record copies its base's fields in the base's _copy.
		Line();
		Open($"{name}._copy({SelfType(declaration)} other){(extendsRecord ? " : super._copy(other)" : "")}");
		foreach (var field in fields.Where(field => !(field.IsReadOnly && field.Initializer is not null)))
			Line($"this.{field.Identifier} = other.{field.Identifier}{(HoldsStruct(field) ? ".copy()" : "")};");
		Close();
		Line();
		if (declaration.Kind == ClassKind.Abstract)
		{
			Line($"{SelfType(declaration)} copy();");
		}
		else
		{
			Open($"{SelfType(declaration)} copy()");
			Line($"return {SelfType(declaration)}._copy(this);");
			Close();
		}

		if (!declaration.IsValue)
			return;
		if (!declaration.Methods.Any(method => method.Overrides == ObjectMember.EqualsOfType))
		{
			var test = extendsRecord ? $"super == other && other is {name}" : declaration.ComparesClass ? $"other.runtimeType == runtimeType && other is {name}" : $"other is {name}";
			Line();
			Line("@override");
			Open("bool operator ==(Object other)");
			Line($"return {test}{string.Concat(fields.Select(field => " && " + FieldEquals(field)))};");
			Close();
		}

		if (declaration.Methods.Any(method => method.Overrides == ObjectMember.GetHashCode))
			return;
		Line();
		Line("@override");
		var values = (extendsRecord ? ["super.hashCode"] : new List<string>()).Concat(fields.Select(field => "this." + field.Identifier)).ToList();
		Line(values.Count switch
		{
			0 => "int get hashCode => 0;",
			1 => $"int get hashCode => {values[0]}.hashCode;",
			<= 20 => $"int get hashCode => Object.hash({string.Join(", ", values)});",
			_ => $"int get hashCode => Object.hashAll([{string.Join(", ", values)}]);",
		});
	}

	private static string FieldEquals(FieldDecl field) => ValueEquals("this." + field.Identifier, "other." + field.Identifier, field.Type);

	/// <summary>
	/// Whether two values of a type are equal as C# compares a record's fields: a tuple, which is a record, by its elements,
	/// because a record's <c>==</c> finds NaN unequal to itself.
	/// </summary>
	private static string ValueEquals(string mine, string other, IrType type) => type switch
	{
		{ Kind: Kind.Double, Nullable: false } => $"({mine} == {other} || ({mine}.isNaN && {other}.isNaN))",
		{ Kind: Kind.Double } => $"({mine} == {other} || (({mine}?.isNaN ?? false) && ({other}?.isNaN ?? false)))",
		{ Kind: Kind.Tuple, Nullable: false } => $"({string.Join(" && ", type.Elements!.Select((element, i) => ValueEquals($"{mine}.${i + 1}", $"{other}.${i + 1}", element)))})",
		{ Kind: Kind.Tuple } => $"({mine} == null ? {other} == null : {other} != null && {ValueEquals($"{mine}!", $"{other}!", type with { Nullable = false })})",
		_ => $"{mine} == {other}",
	};

	private string Parameters(IReadOnlyList<Parameter> parameters) =>
		ParameterList(parameters, parameter => $"{TypeName(parameter.Type)} {parameter.Identifier}");

	private static string? Default(IrType type) => type switch
	{
		{ Nullable: true } => "null",
		{ Kind: Kind.Int or Kind.Long or Kind.UInt or Kind.ULong or Kind.Char or Kind.Packed } => "0",
		{ Kind: Kind.BigInteger } => "BigInt.zero",
		{ Kind: Kind.Double } => "0.0",
		{ Kind: Kind.Bool } => "false",
		_ => null,
	};

	protected override string Declaration(Declare declaration) => declaration.Value is null
		? $"{TypeName(declaration.Type)} {declaration.Identifier}"
		: $"{TypeName(declaration.Type)} {declaration.Identifier} = {Expression(declaration.Value)}";

	protected override void Stack(StackAllocate allocation)
	{
		// The arena's array is read after the allocation, which may have replaced it with a longer one.
		var name = allocation.Identifier;
		var suffix = Suffix(allocation.Element);
		Line($"int {name}_n = {Expression(allocation.Count)};");
		Line($"int {name}_o = stack.alloc{suffix}({name}_n);");
		Line($"{ArrayName(allocation.Element)} {name}_a = stack.{suffix.ToLowerInvariant()};");
		Line($"final {name}_ma = {name}_a;");
		Line($"final {name}_mo = {name}_o;");
		Open("try");
		Statements(allocation.Body);
		Close(" finally {");
		Line($"\tstack.free{suffix}({name}_ma, {name}_mo);");
		Line("}");
	}

	protected override string ThrowText(string message, TypeReference? error) => $"throw {(error is null ? "Exception" : ReferenceName(error))}({Quote(message)})";

	protected override string RethrowText(Rethrow rethrow) => "rethrow";

	// Dart's RangeError, which IndexOutOfRangeException is, extends ArgumentError, and .NET's ArgumentException is not its base.
	protected override string CatchTest(IrType type, string caught)
	{
		var name = ReferenceName(type.Reference!);
		return name == "ArgumentError" ? $"{caught} is ArgumentError && {caught} is! RangeError" : $"{caught} is {name}";
	}

	protected override void LocalFunctionStatement(LocalFunction function)
	{
		var returns = _returns;
		_returns = function.ReturnType;
		var body = LambdaBody(new Lambda(function.Parameters, function.ReturnType, function.Body, IrType.Void), out var isExpression);
		_returns = returns;
		var header = $"{TypeName(function.ReturnType)} {function.Identifier}{TypeParameters(function.TypeParameters)}({Parameters(function.Parameters)})";
		Line(isExpression ? $"{header} => {body};" : $"{header} {body}");
	}

	protected override string DollarText => "\\$";

	protected override string CharText(char value) => ((int)value).ToString(System.Globalization.CultureInfo.InvariantCulture);

	// The Dart VM's int has 64 bits and wraps as a long does. Dart's own minimum is not a literal.
	protected override string LongText(long value) => value == long.MinValue ? "(-9223372036854775807 - 1)" : base.LongText(value);

	/// <summary>
	/// A long is the VM's int, which wraps as C#'s long does, and a uint is an int from 0 to 2^32, which a result that C#
	/// wraps is cut back to. A ulong is the VM's int of the same bits, whose order flips the sign bit, and whose division,
	/// remainder and right shift are unsigned. Dart does not mask a shift's count, so the count is masked as C# masks it.
	/// </summary>
	protected override string BinaryText(Binary binary)
	{
		string? leftText = null;
		string? rightText = null;
		string Left() => leftText ??= Operand(binary.Left);
		string Right() => rightText ??= Operand(binary.Right);
		var mask = binary.Type.Kind is Kind.Long or Kind.ULong ? 63 : 31;
		string Count() => binary.Op is BinaryOp.ShiftLeft or BinaryOp.ShiftRight && binary.Type.Kind is Kind.Long or Kind.UInt or Kind.ULong
			? (binary.Right is Literal ? Masked(binary.Right, mask) : $"({Masked(binary.Right, mask)})")
			: Right();
		if (binary.Left.Type.Kind == Kind.ULong && binary.Right.Type.Kind == Kind.ULong
			&& binary.Op is BinaryOp.Less or BinaryOp.LessOrEqual or BinaryOp.Greater or BinaryOp.GreaterOrEqual)
		{
			var sign = LongText(long.MinValue);
			return $"({Left()} ^ {sign}) {Symbol(binary.Op)} ({Right()} ^ {sign})";
		}

		if (binary.Type.Kind == Kind.ULong && binary.Op is BinaryOp.Divide or BinaryOp.Remainder)
		{
			var operation = binary.Op == BinaryOp.Divide ? " ~/ " : ".remainder(";
			var closing = binary.Op == BinaryOp.Divide ? "" : ")";
			return $"(BigInt.from({Expression(binary.Left)}).toUnsigned(64){operation}BigInt.from({Expression(binary.Right)}).toUnsigned(64){closing}).toSigned(64).toInt()";
		}

		return binary.Op switch
		{
			BinaryOp.ShiftRight when binary.Type.Kind == Kind.ULong => $"{Left()} >>> {Count()}",
			_ when binary.Wrap && binary.Type.Kind == Kind.Int => $"({Left()} {Symbol(binary.Op)} {Right()}).toSigned(32)",
			_ when binary.Wrap && binary.Type.Kind == Kind.UInt => $"({Left()} {Symbol(binary.Op)} {Count()}).toUnsigned(32)",
			BinaryOp.ShiftLeft or BinaryOp.ShiftRight when binary.Type.Kind is Kind.Long or Kind.UInt or Kind.ULong => $"{Left()} {Symbol(binary.Op)} {Count()}",
			BinaryOp.Divide when binary.Type.Kind is Kind.Int or Kind.Long or Kind.UInt or Kind.BigInteger => $"{Left()} ~/ {Right()}",
			BinaryOp.Remainder => $"{Left()}.remainder({Expression(binary.Right)})",
			_ => Infix(Left(), binary.Op, Right()),
		};
	}

	protected override string UnaryText(Unary unary) => unary switch
	{
		{ Op: UnaryOp.Negate, Wrap: true, Type.Kind: Kind.Int } => $"(-{Operand(unary.Operand)}).toSigned(32)",
		{ Op: UnaryOp.BitNot, Type.Kind: Kind.UInt } => $"(~{Operand(unary.Operand)}).toUnsigned(32)",
		_ => base.UnaryText(unary),
	};

	protected override string TypeTestText(TypeTest test) => $"{Operand(test.Operand)} is {ReferenceName(test.Tested)}";

	// Dart promotes a local after a test and not a field or a getter, so the cast is written, and unnecessary_cast is ignored.
	protected override string TypeAsText(TypeAs test) =>
		$"{Operand(test.Operand)} is {ReferenceName(test.Tested)} ? {Operand(test.Operand)} as {ReferenceName(test.Tested)} : null";

	protected override string CastText(Cast cast) => cast.Narrowed ? Operand(cast.Operand) : $"{Operand(cast.Operand)} as {TypeName(cast.Type)}";

	protected override string NewText(New creation) =>
		$"{ReferenceText(creation.Owner)}{(creation.Constructor is null ? "" : "." + creation.Constructor)}({List(creation.Arguments)})";

	protected override string CharAtText(CharAt at) => $"{Operand(at.Text)}.codeUnitAt({Expression(at.Index)})";

	/// <summary>A static member's name, with a <c>_</c> after the name of a member of Object.</summary>
	private static string Static(string name) => ObjectMembers.Contains(name) ? name + "_" : name;

	protected override string CallText(Call call) => base.CallText(call.Target is null ? call with { Method = Static(call.Method) } : call);

	protected override string MethodReferenceText(MethodReference reference) =>
		base.MethodReferenceText(reference.Target is null ? reference with { Method = Static(reference.Method) } : reference);

	/// <summary>A value of a type parameter is cast, because <c>!</c> throws for null, which a type argument that holds null lets it be.</summary>
	protected override string NonNullText(NonNull nonNull) => nonNull.Type.Kind == Kind.Parameter ? $"({Operand(nonNull.Operand)} as {TypeName(nonNull.Type)})" : base.NonNullText(nonNull);

	protected override string NewArrayText(NewArray creation) => creation.Type.Element switch
	{
		// A list's capacity, which a growable list has no form of.
		_ when creation.Type.Kind == Kind.List => $"<{TypeName(creation.Type.ElementType())}>[]",
		Kind.Array when creation.Type.ElementType() is { IsPrimitive: true } value => $"List<{TypeName(value)}>.filled({Expression(creation.Count)}, {value.Kind switch { Kind.Double => "0.0", Kind.Bool => "false", _ => "0" }})",
		Kind.Array => $"List<{TypeName(creation.Type.ElementType())}>.filled({Expression(creation.Count)}, null)",
		Kind.Bool => $"List<bool>.filled({Expression(creation.Count)}, false)",
		Kind.Long => $"List<int>.filled({Expression(creation.Count)}, 0)",
		Kind.String => $"List<String?>.filled({Expression(creation.Count)}, null)",
		Kind.Object when creation.Type.Reference!.IsStruct => $"List<{Named(creation.Type.Reference)}>.generate({Expression(creation.Count)}, (_) => {Named(creation.Type.Reference)}(), growable: false)",
		Kind.Object => $"List<{Named(creation.Type.Reference!)}?>.filled({Expression(creation.Count)}, null)",
		_ => $"{ArrayName(creation.Type.Element)}({Expression(creation.Count)})",
	};

	protected override string ArrayLiteralText(ArrayLiteral literal) => literal.Type.Element switch
	{
		_ when literal.Type.Kind == Kind.Map => $"<{TypeName(literal.Type.KeyType())}, {TypeName(literal.Type.ValueType())}>{{}}",
		_ when literal.Type.Kind == Kind.Set => $"<{TypeName(literal.Type.ElementType())}>{{{List(literal.Elements)}}}",
		_ when literal.Type.Kind == Kind.List => $"<{TypeName(literal.Type.ElementType())}>[{List(literal.Elements)}]",
		Kind.Array => $"<{TypeName(literal.Type.ElementType())}>[{List(literal.Elements)}]",
		Kind.Bool or Kind.Long => $"{ArrayName(literal.Type.Element)}.of([{List(literal.Elements)}], growable: false)",
		Kind.Object => $"<{Named(literal.Type.Reference!)}{(literal.Type.Reference!.IsStruct ? "" : "?")}>[{List(literal.Elements)}]",
		Kind.String => $"<String?>[{List(literal.Elements)}]",
		_ => $"{ArrayName(literal.Type.Element)}.fromList([{List(literal.Elements)}])",
	};

	private string MapArguments(IrType map) => $"{TypeName(map.KeyType())}, {TypeName(map.ValueType())}";

	/// <summary>A loop over a map or a set. A map's pairs are its entries, whose key and value a pattern declares.</summary>
	protected override string ForEachHeader(ForEachLoop loop)
	{
		if (loop.Over != Iterated.Entries)
		{
			var source = loop.Over switch
			{
				Iterated.Keys => Operand(loop.Collection) + ".keys",
				Iterated.Values => Operand(loop.Collection) + ".values",
				_ => Expression(loop.Collection),
			};
			return $"for (final {TypeName(loop.Item!.Type)} {loop.Item.Identifier} in {source})";
		}

		string[] fields =
		[
			.. loop.Item is null ? [] : new[] { "key: " + loop.Item.Identifier },
			.. loop.Value is null ? [] : new[] { "value: " + loop.Value.Identifier },
		];
		return $"for (final MapEntry({string.Join(", ", fields)}) in {Operand(loop.Collection)}.entries)";
	}

	/// <summary>An interpolated string, in which a char is its unit, a bool is .NET's text and a string that is null is empty.</summary>
	protected override string ConcatText(Concat concat)
	{
		var text = new System.Text.StringBuilder("\"");
		foreach (var (constant, value) in Pieces(concat))
		{
			if (constant is not null)
			{
				text.Append(Quote(constant)[1..^1]);
				continue;
			}

			var part = value!.Type switch
			{
				{ Kind: Kind.Char } => $"String.fromCharCode({Expression(value)})",
				{ Kind: Kind.Bool } => $"{Operand(value)} ? \"True\" : \"False\"",
				{ Kind: Kind.String, Nullable: true } => $"{Operand(value)} ?? \"\"",
				_ => Expression(value),
			};
			text.Append("${").Append(part).Append('}');
		}

		return text.Append('"').ToString();
	}

	/// <summary>
	/// A dictionary whose values may be null, returned as one whose values are not, as C# returns it with <c>!</c>. Dart
	/// holds the type arguments of a map when it runs, so the map is returned through a view of the method's type.
	/// </summary>
	protected override string ReturnText(Expr value) =>
		_returns is { Kind: Kind.Map } returns && value.Type.Kind == Kind.Map && value.Type.ValueType().Nullable && !returns.ValueType().Nullable
			? $"{Operand(value)}{(value.Type.Nullable ? "?." : ".")}cast<{TypeName(returns.KeyType())}, {TypeName(returns.ValueType())}>()"
			: base.ReturnText(value);

	protected override string LambdaText(Lambda lambda)
	{
		var returns = _returns;
		_returns = lambda.ReturnType;
		var body = LambdaBody(lambda, out var isExpression);
		_returns = returns;
		return $"({Parameters(lambda.Parameters)}){(isExpression ? " => " : " ")}{body}";
	}

	protected override string NonFiniteText(double value) => double.IsNaN(value) ? "double.nan" : value > 0 ? "double.infinity" : "double.negativeInfinity";

	protected override string ConvertText(Convert conversion) => conversion.Conversion switch
	{
		Conversion.IntToDouble or Conversion.LongToDouble or Conversion.UIntToDouble => Operand(conversion.Operand) + ".toDouble()",
		Conversion.DoubleToInt or Conversion.DoubleToLong or Conversion.DoubleToUInt => Operand(conversion.Operand) + ".toInt()",
		Conversion.IntToChar => $"{Operand(conversion.Operand)} & 0xFFFF",
		Conversion.IntToSByte => Operand(conversion.Operand) + ".toSigned(8)",
		Conversion.IntToByte => $"{Operand(conversion.Operand)} & 0xFF",
		Conversion.IntToShort => Operand(conversion.Operand) + ".toSigned(16)",
		Conversion.IntToUShort => $"{Operand(conversion.Operand)} & 0xFFFF",
		Conversion.LongToInt or Conversion.UIntToInt => Operand(conversion.Operand) + ".toSigned(32)",
		Conversion.IntToUInt or Conversion.LongToUInt or Conversion.ULongToUInt => Operand(conversion.Operand) + ".toUnsigned(32)",
		Conversion.ULongToInt => Operand(conversion.Operand) + ".toSigned(32)",
		Conversion.ULongToDouble => $"BigInt.from({Expression(conversion.Operand)}).toUnsigned(64).toDouble()",
		Conversion.IntToBigInteger or Conversion.LongToBigInteger or Conversion.UIntToBigInteger => $"BigInt.from({Expression(conversion.Operand)})",
		Conversion.ULongToBigInteger => $"BigInt.from({Expression(conversion.Operand)}).toUnsigned(64)",
		Conversion.BigIntegerToInt or Conversion.BigIntegerToLong => Operand(conversion.Operand) + ".toInt()",
		_ => Expression(conversion.Operand),
	};

	protected override string TupleNewText(TupleNew tuple) => $"({List(tuple.Elements)})";

	protected override string TupleItemText(TupleItem item) => $"{Operand(item.Tuple)}.${item.Index + 1}";

	protected override string ValueEqualsText(ValueEquals equals) => $"{Operand(equals.Left)} == {Operand(equals.Right)}";

	protected override string IntrinsicText(Intrinsic intrinsic)
	{
		var arguments = List(intrinsic.Arguments);
		return intrinsic.Function switch
		{
			IntrinsicKind.Fill =>
				$"{Operand(intrinsic.Arguments[0])}.fillRange({Expression(intrinsic.Arguments[1])}, {End(intrinsic.Arguments[1], intrinsic.Arguments[2])}, {Expression(intrinsic.Arguments[3])})",
			IntrinsicKind.Copy =>
				$"{Operand(intrinsic.Arguments[2])}.setRange({Expression(intrinsic.Arguments[3])}, {End(intrinsic.Arguments[3], intrinsic.Arguments[4])}, {Expression(intrinsic.Arguments[0])}, {Expression(intrinsic.Arguments[1])})",
			IntrinsicKind.Chars => $"chars({arguments})",
			IntrinsicKind.CharOf => $"charOf({arguments})",
			IntrinsicKind.CharsOf => $"charsOf({arguments})",
			IntrinsicKind.TextOfEither => $"textOf({arguments})",
			IntrinsicKind.CopyChars => $"copyChars({arguments})",
			IntrinsicKind.CopyValue => $"copyValue({arguments})",
			IntrinsicKind.CopyValues => $"copyValues({arguments})",
			IntrinsicKind.StringOf => $"String.fromCharCodes({Expression(intrinsic.Arguments[0])}, {Expression(intrinsic.Arguments[1])}, {End(intrinsic.Arguments[1], intrinsic.Arguments[2])})",
			IntrinsicKind.EmptyArray when IsTyped(intrinsic.Type.Element) || intrinsic.Type.Element == Kind.Long => "empty" + Suffix(intrinsic.Type.Element),
			IntrinsicKind.EmptyArray when intrinsic.Type.Element == Kind.UInt => "Uint32List(0)",
			IntrinsicKind.EmptyArray when intrinsic.Type.Element == Kind.Array => $"{TypeName(intrinsic.Type with { Nullable = false })}.empty()",
			IntrinsicKind.EmptyArray => $"const <{ElementText(intrinsic.Type)}>[]",
			IntrinsicKind.Clone => $"{Operand(intrinsic.Arguments[0])}.sublist(0)",
			IntrinsicKind.CopyOfRange => $"{Operand(intrinsic.Arguments[0])}.sublist({RangeOf(intrinsic)})",
			IntrinsicKind.Substring => $"{Operand(intrinsic.Arguments[0])}.substring({RangeOf(intrinsic)})",
			IntrinsicKind.Same => $"identical({arguments})",
			IntrinsicKind.Pack => $"{Operand(intrinsic.Arguments[0])} * {PackFactor} + {Operand(intrinsic.Arguments[1])}",
			IntrinsicKind.PackedOffset => $"{Operand(intrinsic.Arguments[0])} ~/ {PackFactor}",
			IntrinsicKind.ListToArray when IsTyped(intrinsic.Type.Element) => $"{ArrayName(intrinsic.Type.Element)}.fromList({arguments})",
			IntrinsicKind.ListToArray => $"{TypeName(intrinsic.Type with { Nullable = false })}.of({arguments}, growable: false)",
			IntrinsicKind.Spread => "..." + Operand(intrinsic.Arguments[0]),

			// A typed list is a List of its elements, and Dart's generics are covariant. A list of elements that may be null is cast
			// to the list's element type, with a view that checks each element it reads.
			IntrinsicKind.ArrayAsList when TypeName(intrinsic.Arguments[0].Type.ElementType()) != TypeName(intrinsic.Type.ElementType()) =>
				$"{Operand(intrinsic.Arguments[0])}{(intrinsic.Arguments[0].Type.Nullable ? "?." : ".")}cast<{TypeName(intrinsic.Type.ElementType())}>()",
			IntrinsicKind.ArrayAsList or IntrinsicKind.ListAsBaseList => Operand(intrinsic.Arguments[0]),
			IntrinsicKind.ListSet => throw new InvalidOperationException("Dart writes an element of a list with []."),
			IntrinsicKind.NewGenericArray or IntrinsicKind.GenericArrayOf => throw new InvalidOperationException("Dart makes a list of a generic type with filled."),
			// Dart would infer the type arguments from the context, as num where the value is an operand of +.
			IntrinsicKind.DictionaryGet => $"dictionaryGet<{MapArguments(intrinsic.Arguments[0].Type)}>({arguments})",
			IntrinsicKind.DictionaryGetValueOrDefault when intrinsic.Arguments[2] is NullLiteral => $"{Operand(intrinsic.Arguments[0])}[{Expression(intrinsic.Arguments[1])}]",
			IntrinsicKind.DictionaryGetValueOrDefault => $"dictionaryGetValueOrDefault<{MapArguments(intrinsic.Arguments[0].Type)}>({arguments})",
			IntrinsicKind.DictionaryTryGetValue => $"dictionaryTryGetValue<{MapArguments(intrinsic.Arguments[0].Type)}>({arguments})",
			IntrinsicKind.DictionaryCopy => $"{TypeName(intrinsic.Type)}.of({Expression(intrinsic.Arguments[0])})",
			IntrinsicKind.IdentityHash => $"identityHashCode({arguments})",
			IntrinsicKind.FloatRound => $"floatRound({arguments})",
			IntrinsicKind.DictionaryKeys => $"{Operand(intrinsic.Arguments[0])}.keys",
			IntrinsicKind.DictionaryValues => $"{Operand(intrinsic.Arguments[0])}.values",
			IntrinsicKind.DictionaryPairs => $"dictionaryPairs<{MapArguments(intrinsic.Arguments[0].Type)}>({arguments})",
			IntrinsicKind.OrderedDictionaryIndexOf => $"orderedDictionaryIndexOf<{MapArguments(intrinsic.Arguments[0].Type)}>({arguments})",
			IntrinsicKind.OrderedDictionaryGetAt => $"orderedDictionaryGetAt<{MapArguments(intrinsic.Arguments[0].Type)}>({arguments})",
			IntrinsicKind.DictionarySet => $"{Operand(intrinsic.Arguments[0])}[{Expression(intrinsic.Arguments[1])}] = {Expression(intrinsic.Arguments[2])}",
			IntrinsicKind.DoubleParse or IntrinsicKind.DoubleTryParse => $"{DoubleParseFunction(intrinsic)}({arguments})",
			IntrinsicKind.Utf8Decode or IntrinsicKind.Utf8Encode or IntrinsicKind.Utf8EncodeInto or IntrinsicKind.Utf8ByteCount => $"{Utf8Function(intrinsic)}({arguments})",
			IntrinsicKind.IsString => $"{Operand(intrinsic.Arguments[0])} is String",
			IntrinsicKind.IsBool => $"{Operand(intrinsic.Arguments[0])} is bool",
			IntrinsicKind.IsDouble => $"{Operand(intrinsic.Arguments[0])} is double",
			_ => $"{Operand(intrinsic.Arguments[0])} % {PackFactor}",
		};
	}
}
