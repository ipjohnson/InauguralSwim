namespace InauguralSwim;

/// <summary>
/// Writes Java. Its int wraps and its char is a UTF-16 unit, as C#'s are, so arithmetic is written as it stands. A
/// packed span is a long, and <c>stackalloc</c> is a new array, which the JVM's allocator makes cheap. A unit is a
/// package under the root package, so what C# leaves internal is public here. <paramref name="runtime"/> is the package
/// of the classes of the features: <c>runtime</c> under the root package, or <c>swim.runtime</c> of the runtime package.
/// With <paramref name="feature"/> it writes the file of a feature of C#, the class of the package <c>swim.runtime</c>,
/// which the other features share.
/// </summary>
internal sealed class JavaEmitter(string package, string runtime, bool feature = false) : Emitter
{
	private const string TargetKey = "java";

	protected override string TargetName => TargetKey;

	/// <summary>
	/// The file imports the classes the bindings it calls import, the class of each feature of the runtime it uses, and
	/// each type it names of another unit, which is another package. Each is imported once. A feature's file is in the
	/// package of the other features.
	/// </summary>
	protected override void Header(Module module)
	{
		Line("// Written by InauguralSwim from C#. Do not edit.");
		Line(feature ? $"package {JavaTarget.RuntimePackageName};" : $"package {package}.{module.Unit};");
		var references = References.Of([module]);
		string[] imports =
		[
			.. references.BindingImports(TargetName).Order(StringComparer.Ordinal),
			.. feature ? [] : Features(references).Order(StringComparer.Ordinal).Select(FeatureImport),
			.. references.Types.Where(type => type.Unit != module.Unit).Select(type => $"{package}.{type.Unit}.{type.Name}"),
		];
		imports = [.. imports.Distinct(StringComparer.Ordinal)];
		if (imports.Length > 0)
			Line();
		foreach (var import in imports)
			Line($"import {import};");
	}

	/// <summary>The class of a feature, which a file imports from the runtime's package. Every import of the runtime is formed here.</summary>
	private string FeatureImport(string used) => $"{runtime}.{JavaTarget.FeatureClass(used)}";

	/// <summary>The features of the runtime that a tree uses, as this emitter writes them. A stack allocation is a new array.</summary>
	internal static IEnumerable<string> Features(References references) => references.Features(TargetKey, FeatureOf, null);

	/// <summary>The feature an intrinsic is written with, or null when Java's own API writes it.</summary>
	private static string? FeatureOf(Intrinsic intrinsic) => intrinsic.Function == IntrinsicKind.EmptyArray ? Feature.ArrayEmpty : null;

	protected override string TypeName(IrType type) => type.Kind switch
	{
		Kind.Void => "void",
		Kind.Bool => "boolean",
		Kind.Int => "int",
		Kind.Double => "double",
		Kind.Char => "char",
		Kind.String => "String",
		Kind.Packed => "long",
		Kind.Array => ElementName(type) + "[]",
		Kind.Parameter => type.Reference!.Name,
		Kind.Function => Function(type.Reference!).Interface + TypeArguments(type.Reference!.Arguments),
		_ => ReferenceText(type.Reference!),
	};

	/// <summary>Java has no type argument of a primitive type, so an int is an Integer there.</summary>
	protected override string TypeArgumentName(IrType type) => type.Kind switch
	{
		Kind.Int => "Integer",
		Kind.Double => "Double",
		Kind.Char => "Character",
		Kind.Bool => "Boolean",
		_ => TypeName(type),
	};

	/// <summary>
	/// The interface of Java's own that a delegate of .NET is, and its method. Its type arguments are those of the
	/// delegate, in their order.
	/// </summary>
	private static (string Interface, string Method) Function(TypeReference function) => (function.Name, function.Arguments.Count) switch
	{
		("Func", 1) => ("java.util.function.Supplier", "get"),
		("Func", 2) => ("java.util.function.Function", "apply"),
		("Func", _) => ("java.util.function.BiFunction", "apply"),
		("Action", 0) => ("Runnable", "run"),
		("Action", 1) => ("java.util.function.Consumer", "accept"),
		("Action", _) => ("java.util.function.BiConsumer", "accept"),
		("Predicate", _) => ("java.util.function.Predicate", "test"),
		_ => ("java.util.Comparator", "compare"),
	};

	private static string ElementName(IrType array) => array.Element == Kind.Object ? array.Reference!.Name : ElementName(array.Element);

	private static string ElementName(Kind element) => element switch
	{
		Kind.Char => "char",
		Kind.Int => "int",
		Kind.Double => "double",
		_ => "boolean",
	};

	protected override void Delegate(DelegateDecl declaration)
	{
		Line("@FunctionalInterface");
		Open($"public interface {declaration.Identifier}{TypeParameters(declaration.TypeParameters)}");
		Line($"{TypeName(declaration.ReturnType)} invoke({Parameters(declaration.Parameters)});");
		Close();
	}

	protected override void Class(ClassDecl declaration)
	{
		var implemented = string.Join(", ", declaration.Interfaces.Select(ReferenceText));
		if (declaration.Kind == ClassKind.Interface)
		{
			Interface(declaration, implemented);
			return;
		}

		var modifier = declaration.Kind switch
		{
			ClassKind.Open => "",
			ClassKind.Abstract => "abstract ",
			_ => "final ",
		};
		var extends = declaration.Base is { } extended ? " extends " + ReferenceText(extended) : "";
		Open($"public {modifier}class {declaration.Identifier}{TypeParameters(declaration.TypeParameters)}{extends}{(implemented.Length > 0 ? " implements " + implemented : "")}");
		foreach (var field in declaration.Fields)
		{
			var modifiers = (field.IsPrivate ? "private " : "public ") + (field.IsStatic ? "static " : "") + (field.IsStatic && field.IsReadOnly ? "final " : "");
			var value = field.Initializer is null ? "" : " = " + Expression(field.Initializer);
			Line($"{modifiers}{TypeName(field.Type)} {field.Identifier}{value};");
		}

		if (declaration.IsStatic)
		{
			Line();
			Open($"private {declaration.Identifier}()");
			Close();
		}
		else
		{
			foreach (var constructor in declaration.Constructors)
			{
				Line();
				Open($"public {declaration.Identifier}({Parameters(constructor.Parameters)})");
				Statements(constructor.Body);
				Close();
			}
		}

		foreach (var method in declaration.Methods)
		{
			var modifiers = (method.IsPrivate ? "private " : "public ") + (method.IsStatic ? "static " : "") + (method.IsAbstract ? "abstract " : "")
				+ (method.TypeParameters.Count > 0 ? TypeParameters(method.TypeParameters) + " " : "");
			Line();
			if (method.IsOverride)
				Line("@Override");
			if (method.IsAbstract)
			{
				Line($"{modifiers}{TypeName(method.ReturnType)} {method.Identifier}({Parameters(method.Parameters)});");
				continue;
			}

			Open($"{modifiers}{TypeName(method.ReturnType)} {method.Identifier}({Parameters(method.Parameters)})");
			Statements(method.Body);
			Close();
		}

		Close();
	}

	/// <summary>An interface, whose getters and setters are methods, as a class's are in Java.</summary>
	private void Interface(ClassDecl declaration, string extended)
	{
		Open($"public interface {declaration.Identifier}{TypeParameters(declaration.TypeParameters)}{(extended.Length > 0 ? " extends " + extended : "")}");
		foreach (var method in declaration.Methods)
		{
			var typeParameters = method.TypeParameters.Count > 0 ? TypeParameters(method.TypeParameters) + " " : "";
			Line($"{typeParameters}{TypeName(method.ReturnType)} {method.Identifier}({Parameters(method.Parameters)});");
		}

		Close();
	}

	private string Parameters(IReadOnlyList<Parameter> parameters) =>
		ParameterList(parameters, parameter => $"{TypeName(parameter.Type)} {parameter.Identifier}");

	protected override string Declaration(Declare declaration) => declaration.Value is null
		? $"{TypeName(declaration.Type)} {declaration.Identifier}"
		: $"{TypeName(declaration.Type)} {declaration.Identifier} = {Expression(declaration.Value)}";

	protected override void Stack(StackAllocate allocation)
	{
		var name = allocation.Identifier;
		Line($"int {name}_n = {Expression(allocation.Count)};");
		Line($"{ElementName(allocation.Element)}[] {name}_a = new {ElementName(allocation.Element)}[{name}_n];");
		Line($"int {name}_o = 0;");
		Statements(allocation.Body);
	}

	protected override string ThrowText(string message) => $"throw new IllegalStateException({Quote(message)})";

	// A cast and not a literal, because Java reads \u escapes before it reads the literal.
	protected override string CharText(char value) => $"(char) {(int)value}";

	protected override string CallText(Call call)
	{
		var target = call.Target is null ? call.Owner.Name : Operand(call.Target);
		return $"{target}.{TypeArguments(call.TypeArguments)}{call.Method}({List(call.Arguments)})";
	}

	protected override string InvokeText(Invoke invoke)
	{
		var method = invoke.Delegate.Type.Kind == Kind.Function ? Function(invoke.Delegate.Type.Reference!).Method : "invoke";
		return $"{Operand(invoke.Delegate)}.{method}({List(invoke.Arguments)})";
	}

	// The box is cast to its value, so two of them compare as numbers and not as references.
	protected override string UnboxText(Unbox unbox) => $"({TypeName(unbox.Type)}) {Operand(unbox.Operand)}";

	protected override string UnboxOperand(Unbox unbox) => $"({UnboxText(unbox)})";

	protected override string MethodReferenceText(MethodReference reference) =>
		$"{(reference.Target is null ? reference.Owner.Name : Operand(reference.Target))}::{reference.Method}";

	protected override string NonNullText(NonNull nonNull) => Expression(nonNull.Operand);

	protected override string ThisCallText(ThisCall call) => $"this({List(call.Arguments)})";

	protected override string TypeTestText(TypeTest test) => $"{Operand(test.Operand)} instanceof {ReferenceName(test.Tested)}";

	protected override string TypeAsText(TypeAs test) =>
		$"{Operand(test.Operand)} instanceof {ReferenceName(test.Tested)} ? ({ReferenceName(test.Tested)}) {Operand(test.Operand)} : null";

	protected override string CastText(Cast cast) => $"({TypeName(cast.Type)}) {Operand(cast.Operand)}";

	// The parameters of a lambda of a generic delegate are boxes, so Java infers their types.
	protected override string LambdaText(Lambda lambda)
	{
		var isGeneric = lambda.Type.Kind == Kind.Function || lambda.Type.Reference is { Arguments.Count: > 0 };
		var parameters = isGeneric ? string.Join(", ", lambda.Parameters.Select(parameter => parameter.Identifier)) : Parameters(lambda.Parameters);
		return $"({parameters}) -> {LambdaBody(lambda, out _)}";
	}

	protected override string NonFiniteText(double value) =>
		double.IsNaN(value) ? "Double.NaN" : value > 0 ? "Double.POSITIVE_INFINITY" : "Double.NEGATIVE_INFINITY";

	protected override string ArrayLiteralText(ArrayLiteral literal) => $"new {ElementName(literal.Type)}[] {{{List(literal.Elements)}}}";

	// A string's == in C# compares its characters, and Java's compares references.
	protected override string BinaryText(Binary binary)
	{
		var isText = binary.Left.Type.Kind == Kind.String || binary.Right.Type.Kind == Kind.String;
		if (!isText || binary.Op is not (BinaryOp.Equal or BinaryOp.NotEqual) || binary.Left is NullLiteral || binary.Right is NullLiteral)
			return base.BinaryText(binary);
		var equals = $"java.util.Objects.equals({Expression(binary.Left)}, {Expression(binary.Right)})";
		return binary.Op == BinaryOp.Equal ? equals : "!" + equals;
	}

	protected override string LengthText(Length length) =>
		Operand(length.Operand) + (length.Operand.Type.Kind == Kind.String ? ".length()" : ".length");

	protected override string CharAtText(CharAt at) => $"{Operand(at.Text)}.charAt({Expression(at.Index)})";

	protected override string NewArrayText(NewArray creation) => $"new {ElementName(creation.Type)}[{Expression(creation.Count)}]";

	protected override string ConvertText(Convert conversion) => conversion.Conversion switch
	{
		Conversion.IntToDouble => "(double) " + Operand(conversion.Operand),
		Conversion.DoubleToInt => "(int) " + Operand(conversion.Operand),
		_ => "(char) " + Operand(conversion.Operand),
	};

	protected override string IntrinsicText(Intrinsic intrinsic)
	{
		var arguments = List(intrinsic.Arguments);
		return intrinsic.Function switch
		{
			IntrinsicKind.Fill when IsWhole(intrinsic.Arguments[0], intrinsic.Arguments[1], intrinsic.Arguments[2]) =>
				$"java.util.Arrays.fill({Expression(intrinsic.Arguments[0])}, {Expression(intrinsic.Arguments[3])})",
			IntrinsicKind.Fill =>
				$"java.util.Arrays.fill({Expression(intrinsic.Arguments[0])}, {Expression(intrinsic.Arguments[1])}, {End(intrinsic.Arguments[1], intrinsic.Arguments[2])}, {Expression(intrinsic.Arguments[3])})",
			IntrinsicKind.Copy => $"System.arraycopy({arguments})",
			IntrinsicKind.Chars => Operand(intrinsic.Arguments[0]) + ".toCharArray()",
			IntrinsicKind.EmptyArray => $"{JavaTarget.FeatureClass(Feature.ArrayEmpty)}.EMPTY_{Suffix(intrinsic.Type.Element)}",
			IntrinsicKind.Pack => $"(long) {Operand(intrinsic.Arguments[0])} * {PackFactor}L + {Operand(intrinsic.Arguments[1])}",
			IntrinsicKind.PackedOffset => $"(int) ({Operand(intrinsic.Arguments[0])} / {PackFactor}L)",
			_ => $"(int) ({Operand(intrinsic.Arguments[0])} % {PackFactor}L)",
		};
	}
}
