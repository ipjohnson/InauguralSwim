namespace InauguralSwim;

/// <summary>
/// Writes Dart for the VM and for ahead-of-time compilation, where an int has 64 bits: arithmetic inside
/// <c>unchecked</c> wraps with <c>toSigned(32)</c>, division is <c>~/</c>, and the remainder is <c>remainder</c>,
/// because Dart's <c>%</c> never gives a negative number. <paramref name="parts"/> holds the parts' folders and
/// the runtime, relative to the libraries: empty, or <c>src/</c> in a package.
/// </summary>
internal sealed class DartEmitter(string parts = "") : Emitter
{
	private const string Written = "// Written by InauguralSwim from C#. Do not edit.";

	private const string MathLibrary = "dart:math";

	private const string TypedDataLibrary = "dart:typed_data";

	private const string TargetKey = "dart";

	/// <summary>
	/// A unit's library, <c>&lt;unit&gt;.dart</c>. It holds the imports, and each type is a part of it in
	/// <c>&lt;parts&gt;&lt;unit&gt;/&lt;type&gt;.dart</c>, so the types share the library's scope and its private names. It
	/// imports what its parts use: dart:math, dart:typed_data, what the bindings they call import, the runtime, each unit
	/// whose types they name, and each native type of its own. An import is written once, so a binding that imports
	/// dart:math as math shares the import of the intrinsics. A native type's file is a library of its own beside the
	/// parts, which the unit exports.
	/// </summary>
	public static string Library(LoweredUnit unit, string parts)
	{
		var references = References.Of(unit.Files());
		var libraries = references.Intrinsics.Select(LibraryOf).OfType<string>().ToHashSet(StringComparer.Ordinal);
		if (references.Allocations.Count > 0)
			libraries.UnionWith([TypedDataLibrary, DartTarget.RuntimeName]);
		if (references.Written.Any(type => type.Kind == Kind.Array && type.Element is Kind.Char or Kind.Int or Kind.Double))
			libraries.Add(TypedDataLibrary);
		var bound = references.BindingImports(TargetKey).Select(ImportLine).ToList();
		string[] platform =
		[
			.. new[] { MathLibrary, TypedDataLibrary }.Where(libraries.Contains).Select(library => library == MathLibrary ? $"import '{library}' as math;" : $"import '{library}';")
				.Concat(bound.Where(IsPlatform)).Distinct().Order(StringComparer.Ordinal),
		];
		string[] packages = [.. bound.Where(line => !IsPlatform(line)).Distinct().Order(StringComparer.Ordinal)];
		string[] own =
		[
			.. libraries.Contains(DartTarget.RuntimeName) ? [parts + DartTarget.RuntimeName] : Array.Empty<string>(),
			.. references.Types.Select(type => type.Unit).Where(used => used != unit.Unit).Distinct().Select(used => $"{used}.dart"),
			.. references.Types.Where(type => type.IsNative && type.Unit == unit.Unit).Select(type => $"{parts}{unit.Unit}/{FileName(type.Name)}"),
		];
		string[] natives = [.. unit.Natives.Select(native => $"{parts}{unit.Unit}/{FileName(native.Identifier)}")];
		return string.Join('\n', [
			Written,
			.. platform,
			.. platform.Length > 0 ? [""] : Array.Empty<string>(),
			.. packages,
			.. packages.Length > 0 ? [""] : Array.Empty<string>(),
			.. own.Select(library => $"import '{library}';"),
			.. own.Length > 0 ? [""] : Array.Empty<string>(),
			.. natives.Select(library => $"export '{library}';"),
			.. natives.Length > 0 ? [""] : Array.Empty<string>(),
			.. unit.Files().Select(file => $"part '{parts}{unit.Unit}/{FileName(file.Identifier)}';"),
			""]);
	}

	/// <summary>The import of a binding, its library and what follows it, as Dart writes it: <c>dart:math as math</c> is <c>import 'dart:math' as math;</c>.</summary>
	private static string ImportLine(string import)
	{
		var space = import.IndexOf(' ', StringComparison.Ordinal);
		return space < 0 ? $"import '{import}';" : $"import '{import[..space]}'{import[space..]};";
	}

	private static bool IsPlatform(string line) => line.StartsWith("import 'dart:", StringComparison.Ordinal);

	protected override string TargetName => TargetKey;

	/// <summary>The library other than the unit's own that an intrinsic is written with, or null when it needs none.</summary>
	private static string? LibraryOf(Intrinsic intrinsic) => intrinsic.Function switch
	{
		IntrinsicKind.Sqrt or IntrinsicKind.Min or IntrinsicKind.Max => MathLibrary,
		IntrinsicKind.Chars or IntrinsicKind.EmptyArray => DartTarget.RuntimeName,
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

	protected override void Header(Module module)
	{
		Line(Written);
		Line("// ignore_for_file: non_constant_identifier_names, unused_local_variable, unnecessary_this, constant_identifier_names, unnecessary_non_null_assertion");
		Line($"part of '{(parts.Length == 0 ? "" : "../")}../{module.Unit}.dart';");
	}

	protected override string TypeName(IrType type)
	{
		var name = type.Kind switch
		{
			Kind.Void => "void",
			Kind.Bool => "bool",
			Kind.Double => "double",
			Kind.String => "String",
			Kind.Array => type.Element == Kind.Object ? $"List<{type.Reference!.Name}?>" : ArrayName(type.Element),
			Kind.Object or Kind.Delegate => type.Reference!.Name,
			_ => "int",
		};
		return type.Nullable ? name + "?" : name;
	}

	private static string ArrayName(Kind element) => element switch
	{
		Kind.Char => "Uint16List",
		Kind.Int => "Int32List",
		Kind.Double => "Float64List",
		_ => "List<bool>",
	};

	protected override void Delegate(DelegateDecl declaration) =>
		Line($"typedef {declaration.Identifier} = {TypeName(declaration.ReturnType)} Function({Parameters(declaration.Parameters)});");

	protected override void Class(ClassDecl declaration)
	{
		Open($"{(declaration.IsStatic ? "abstract final" : "final")} class {declaration.Identifier}");
		foreach (var field in declaration.Fields)
		{
			var type = TypeName(field.Type);
			if (field.Initializer is { } initializer)
			{
				var modifiers = field.IsStatic ? (initializer is Literal ? "static const " : "static final ") : field.IsReadOnly ? "final " : "";
				Line($"{modifiers}{type} {field.Identifier} = {Expression(initializer)};");
			}
			else if (field.IsReadOnly || Default(field.Type) is null)
			{
				Line($"late {(field.IsReadOnly ? "final " : "")}{type} {field.Identifier};");
			}
			else
			{
				Line($"{type} {field.Identifier} = {Default(field.Type)};");
			}
		}

		foreach (var constructor in declaration.Constructors)
		{
			Line();
			Open($"{declaration.Identifier}{(constructor.Name is null ? "" : "." + constructor.Name)}({Parameters(constructor.Parameters)})");
			Statements(constructor.Body);
			Close();
		}

		foreach (var method in declaration.Methods)
		{
			var modifiers = method.IsStatic ? "static " : "";
			var signature = method.IsGetter
				? $"{TypeName(method.ReturnType)} get {method.Identifier}"
				: method.IsSetter
					? $"set {method.Identifier}({Parameters(method.Parameters)})"
					: $"{TypeName(method.ReturnType)} {method.Identifier}({Parameters(method.Parameters)})";
			Line();
			Open($"{modifiers}{signature}");
			Statements(method.Body);
			Close();
		}

		Close();
	}

	private string Parameters(IReadOnlyList<Parameter> parameters) =>
		ParameterList(parameters, parameter => $"{TypeName(parameter.Type)} {parameter.Identifier}");

	private static string? Default(IrType type) => type.Kind switch
	{
		Kind.Int or Kind.Char or Kind.Packed => "0",
		Kind.Double => "0.0",
		Kind.Bool => "false",
		_ when type.Nullable => "null",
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

	protected override string ThrowText(string message) => $"throw StateError({Quote(message)})";

	protected override string DollarText => "\\$";

	protected override string CharText(char value) => ((int)value).ToString(System.Globalization.CultureInfo.InvariantCulture);

	protected override string BinaryText(Binary binary)
	{
		var left = Operand(binary.Left);
		var right = Operand(binary.Right);
		return binary.Op switch
		{
			_ when binary.Wrap => $"({left} {Symbol(binary.Op)} {right}).toSigned(32)",
			BinaryOp.Divide when binary.Type.Kind == Kind.Int => $"{left} ~/ {right}",
			BinaryOp.Remainder => $"{left}.remainder({Expression(binary.Right)})",
			_ => base.BinaryText(binary),
		};
	}

	protected override string UnaryText(Unary unary) =>
		unary is { Op: UnaryOp.Negate, Wrap: true } ? $"(-{Operand(unary.Operand)}).toSigned(32)" : base.UnaryText(unary);

	protected override string NewText(New creation) =>
		$"{creation.Owner.Name}{(creation.Constructor is null ? "" : "." + creation.Constructor)}({List(creation.Arguments)})";

	protected override string CharAtText(CharAt at) => $"{Operand(at.Text)}.codeUnitAt({Expression(at.Index)})";

	protected override string NewArrayText(NewArray creation) => creation.Type.Element switch
	{
		Kind.Bool => $"List<bool>.filled({Expression(creation.Count)}, false)",
		Kind.Object => $"List<{creation.Type.Reference!.Name}?>.filled({Expression(creation.Count)}, null)",
		_ => $"{ArrayName(creation.Type.Element)}({Expression(creation.Count)})",
	};

	protected override string ArrayLiteralText(ArrayLiteral literal) => literal.Type.Element switch
	{
		Kind.Bool => $"List<bool>.of([{List(literal.Elements)}], growable: false)",
		Kind.Object => $"<{literal.Type.Reference!.Name}?>[{List(literal.Elements)}]",
		_ => $"{ArrayName(literal.Type.Element)}.fromList([{List(literal.Elements)}])",
	};

	protected override string LambdaText(Lambda lambda)
	{
		var body = LambdaBody(lambda, out var isExpression);
		return $"({Parameters(lambda.Parameters)}){(isExpression ? " => " : " ")}{body}";
	}

	protected override string NonFiniteText(double value) => double.IsNaN(value) ? "double.nan" : value > 0 ? "double.infinity" : "double.negativeInfinity";

	protected override string ConvertText(Convert conversion) => conversion.Conversion switch
	{
		Conversion.IntToDouble => Operand(conversion.Operand) + ".toDouble()",
		Conversion.DoubleToInt => Operand(conversion.Operand) + ".toInt()",
		_ => $"{Operand(conversion.Operand)} & 0xFFFF",
	};

	protected override string IntrinsicText(Intrinsic intrinsic)
	{
		var arguments = List(intrinsic.Arguments);
		return intrinsic.Function switch
		{
			IntrinsicKind.Floor => Operand(intrinsic.Arguments[0]) + ".floorToDouble()",
			IntrinsicKind.Ceiling => Operand(intrinsic.Arguments[0]) + ".ceilToDouble()",
			IntrinsicKind.Sign when intrinsic.Arguments[0].Type.Kind == Kind.Double => Operand(intrinsic.Arguments[0]) + ".sign.toInt()",
			IntrinsicKind.Sign => Operand(intrinsic.Arguments[0]) + ".sign",
			IntrinsicKind.IsNaN => Operand(intrinsic.Arguments[0]) + ".isNaN",
			IntrinsicKind.Fill =>
				$"{Operand(intrinsic.Arguments[0])}.fillRange({Expression(intrinsic.Arguments[1])}, {End(intrinsic.Arguments[1], intrinsic.Arguments[2])}, {Expression(intrinsic.Arguments[3])})",
			IntrinsicKind.Copy =>
				$"{Operand(intrinsic.Arguments[2])}.setRange({Expression(intrinsic.Arguments[3])}, {End(intrinsic.Arguments[3], intrinsic.Arguments[4])}, {Expression(intrinsic.Arguments[0])}, {Expression(intrinsic.Arguments[1])})",
			IntrinsicKind.Sqrt => $"math.sqrt({arguments})",
			IntrinsicKind.Abs => Operand(intrinsic.Arguments[0]) + ".abs()",
			IntrinsicKind.Min => $"math.min({arguments})",
			IntrinsicKind.Max => $"math.max({arguments})",
			IntrinsicKind.Chars => $"chars({arguments})",
			IntrinsicKind.EmptyArray => "empty" + Suffix(intrinsic.Type.Element),
			IntrinsicKind.Pack => $"{Operand(intrinsic.Arguments[0])} * {PackFactor} + {Operand(intrinsic.Arguments[1])}",
			IntrinsicKind.PackedOffset => $"{Operand(intrinsic.Arguments[0])} ~/ {PackFactor}",
			_ => $"{Operand(intrinsic.Arguments[0])} % {PackFactor}",
		};
	}
}
