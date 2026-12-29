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
			.. references.Types.Where(type => type.Unit != module.Unit && !module.IsQualified(type)).Select(type => $"{package}.{type.Unit}.{type.Name}"),
		];
		imports = [.. imports.Distinct(StringComparer.Ordinal)];
		if (imports.Length > 0)
			Line();
		foreach (var import in imports)
			Line($"import {import};");
	}

	/// <summary>A type of another unit by its full name, which the file does not import, because a type of its name is in its package or imported.</summary>
	protected override string QualifiedName(TypeReference reference) => $"{package}.{reference.Unit}.{reference.Name}";

	/// <summary>The class of a feature, which a file imports from the runtime's package. Every import of the runtime is formed here.</summary>
	private string FeatureImport(string used) => $"{runtime}.{JavaTarget.FeatureClass(used)}";

	/// <summary>The features of the runtime that a tree uses, as this emitter writes them. A stack allocation is a new array.</summary>
	internal static IEnumerable<string> Features(References references) =>
		references.Features(TargetKey, FeatureOf, null)
			.Concat(references.ThrowsInExpressions ? [Feature.ThrowExpression] : [])
			.Concat(references.WritesAtomics ? [Feature.Atomics] : [])
			.Concat(references.Written.Any(WritesWideFunction) ? [Feature.Functions] : [])
			.Distinct(StringComparer.Ordinal);

	/// <summary>Whether a type is or holds a Func or an Action of more than two parameters, which the feature functions declares.</summary>
	private static bool WritesWideFunction(IrType type) =>
		(type.Kind == Kind.Function && type.Reference is { } function && function.Arguments.Count > (function.Name == "Func" ? 3 : function.Name == "Action" ? 2 : int.MaxValue))
		|| (type.Elements ?? []).Any(WritesWideFunction)
		|| (type.Reference?.Arguments ?? []).Any(WritesWideFunction);

	/// <summary>The feature an intrinsic is written with, or null when Java's own API writes it.</summary>
	private static string? FeatureOf(Intrinsic intrinsic) => intrinsic.Function switch
	{
		IntrinsicKind.EmptyArray when intrinsic.Type.Element is Kind.Char or Kind.Int or Kind.Byte or Kind.Double or Kind.Long => Feature.ArrayEmpty,
		IntrinsicKind.ListToArray when intrinsic.Type.Element == Kind.Byte => Feature.ByteList,
		IntrinsicKind.NewGenericArray or IntrinsicKind.GenericArrayOf => Feature.GenericArray,
		IntrinsicKind.CopyValue or IntrinsicKind.CopyValues => Feature.StructValue,
		IntrinsicKind.CharOf or IntrinsicKind.CharsOf or IntrinsicKind.TextOfEither or IntrinsicKind.CopyChars => Feature.TextOrChars,
		IntrinsicKind.DictionaryGet => Feature.DictionaryGet,
		IntrinsicKind.DictionaryTryGetValue => Feature.DictionaryTryGetValue,
		IntrinsicKind.DoubleParse or IntrinsicKind.DoubleTryParse => Feature.DoubleParse,
		IntrinsicKind.Spread => Feature.ListSpread,
		IntrinsicKind.OrderedDictionaryIndexOf or IntrinsicKind.OrderedDictionaryGetAt => Feature.OrderedDictionary,
		IntrinsicKind.DictionaryPairs => Feature.DictionaryPairs,
		IntrinsicKind.ArrayAsList or IntrinsicKind.ListAsBaseList => Feature.ListViews,
		IntrinsicKind.Utf8Decode or IntrinsicKind.Utf8Encode or IntrinsicKind.Utf8EncodeInto or IntrinsicKind.Utf8ByteCount => Feature.EncodingUtf8,
		_ => null,
	};

	protected override string TypeName(IrType type) => type.Kind switch
	{
		_ when type.IsNullableValue => Boxed(type.Kind),
		Kind.Void => "void",
		Kind.Bool => "boolean",
		Kind.Int or Kind.UInt => "int",
		Kind.Long or Kind.ULong => "long",
		Kind.BigInteger => "java.math.BigInteger",
		Kind.Double => "double",
		Kind.Char => "char",
		Kind.String => "String",
		Kind.Packed => "long",
		Kind.Array => ElementName(type) + "[]",
		Kind.List => ListName(type),
		Kind.Map => MapName(type),
		Kind.Set => SetName(type),
		Kind.Parameter => type.Reference!.Name,
		Kind.Function => Function(type.Reference!).Interface + TypeArguments(type.Reference!.Arguments),
		Kind.Any or Kind.TextOrChars => "Object",
		_ => ReferenceText(type.Reference!),
	};

	/// <summary>Java has no type argument of a primitive type, so an int is an Integer there.</summary>
	protected override string TypeArgumentName(IrType type) => type.Kind switch
	{
		Kind.Int or Kind.UInt => "Integer",
		Kind.Long or Kind.ULong => "Long",
		Kind.Double => "Double",
		Kind.Char => "Character",
		Kind.Bool => "Boolean",
		_ => TypeName(type),
	};

	/// <summary>
	/// The interface of Java's own that a delegate of .NET is, and its method, or one of the feature functions for a Func or
	/// an Action of more than two parameters. Its type arguments are those of the delegate, in their order.
	/// </summary>
	private static (string Interface, string Method) Function(TypeReference function) => (function.Name, function.Arguments.Count) switch
	{
		("Func", 1) => ("java.util.function.Supplier", "get"),
		("Func", 2) => ("java.util.function.Function", "apply"),
		("Func", 3) => ("java.util.function.BiFunction", "apply"),
		("Func", var count) => ($"{JavaTarget.FeatureClass(Feature.Functions)}.Func{count - 1}", "invoke"),
		("Action", 0) => ("Runnable", "run"),
		("Action", 1) => ("java.util.function.Consumer", "accept"),
		("Action", 2) => ("java.util.function.BiConsumer", "accept"),
		("Action", var count) => ($"{JavaTarget.FeatureClass(Feature.Functions)}.Action{count}", "invoke"),
		("Predicate", _) => ("java.util.function.Predicate", "test"),
		_ => ("java.util.Comparator", "compare"),
	};

	/// <summary>The class Java boxes a primitive in, which holds an int, a double or a bool that may be null.</summary>
	private static string Boxed(Kind kind) => kind switch
	{
		Kind.Double => "Double",
		Kind.Bool => "Boolean",
		Kind.Char => "Character",
		_ => "Integer",
	};

	private string ElementName(IrType array) => array.Element switch
	{
		Kind.Object => Named(array.Reference!),
		Kind.Array => TypeArgumentName(array.ElementType() with { Nullable = false }),
		_ => ElementName(array.Element),
	};

	/// <summary>
	/// A list, which Java holds as a <c>java.util.List</c> of boxes: an ArrayList, or a view of an array that C# converts to
	/// a list type.
	/// </summary>
	private string ListName(IrType list) => $"java.util.List<{TypeArgumentName(list.ElementType())}>";

	/// <summary>The class of a new list, an ArrayList of boxes.</summary>
	private string NewListName(IrType list) => $"java.util.ArrayList<{TypeArgumentName(list.ElementType())}>";

	/// <summary>A dictionary, which Java holds as a LinkedHashMap of boxes, so it enumerates in the order of insertion.</summary>
	private string MapName(IrType map) => $"java.util.LinkedHashMap<{TypeArgumentName(map.KeyType())}, {TypeArgumentName(map.ValueType())}>";

	/// <summary>A set, which Java holds as a LinkedHashSet of boxes, so it enumerates in the order of insertion.</summary>
	private string SetName(IrType set) => $"java.util.LinkedHashSet<{TypeArgumentName(set.ElementType())}>";

	/// <summary>
	/// A new array of an array type's elements, of <paramref name="count"/> elements: Java writes the count of an array of
	/// arrays before the brackets of its elements' type, as <c>new int[n][]</c>.
	/// </summary>
	private string NewArrayOf(IrType array, string count)
	{
		var element = ElementName(array);
		var brackets = element.IndexOf('[', StringComparison.Ordinal);
		return brackets < 0 ? $"new {element}[{count}]" : $"new {element[..brackets]}[{count}]{element[brackets..]}";
	}

	/// <summary>The call of the feature generic_array that makes an array of the type, without its arguments.</summary>
	private string GenericArray(IrType array) => $"{JavaTarget.FeatureClass(Feature.GenericArray)}.<{ElementName(array)}>of";

	/// <summary>
	/// The class of a generic type without its type arguments, and Object for a type parameter, as Java erases them, and
	/// an array of those.
	/// </summary>
	private string Erased(IrType type) => type.Kind switch
	{
		Kind.Array when type.IsGenericArray => Erased(type.Elements![0]) + "[]",
		Kind.Array => TypeName(type),
		Kind.List => "java.util.List",
		Kind.Map => "java.util.LinkedHashMap",
		Kind.Set => "java.util.LinkedHashSet",
		Kind.Function => Function(type.Reference!).Interface,
		Kind.Parameter => "Object",
		_ => ReferenceText(type.Reference!.Erased()),
	};

	private static string ElementName(Kind element) => element switch
	{
		Kind.Char => "char",
		Kind.Int or Kind.UInt => "int",
		Kind.Byte => "byte",
		Kind.Long => "long",
		Kind.Double => "double",
		Kind.String => "String",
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
		var implemented = string.Join(", ", declaration.Interfaces.Select(ReferenceText).Concat(declaration.IsValue || declaration.IsStruct || declaration.IsCloned ? ["Cloneable"] : []));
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
		// An exception of the sources is unchecked, as every exception of C# is, and serializable, as Throwable is. Its fields
		// are transient, because a type of the sources is not serializable. A class that extends the feature read_only_map is
		// serializable too, as LinkedHashMap is.
		var serializable = declaration.IsException || declaration.Base?.Feature == "read_only_map";
		var extends = declaration.Base is { } extended ? " extends " + ReferenceText(extended) : declaration.IsException ? " extends RuntimeException" : "";
		Open($"public {modifier}class {declaration.Identifier}{TypeParameters(declaration.TypeParameters)}{extends}{(implemented.Length > 0 ? " implements " + implemented : "")}");
		if (serializable)
			Line("private static final long serialVersionUID = 1L;");
		foreach (var field in declaration.Fields)
		{
			var modifiers = (field.IsPrivate ? "private " : "public ") + (field.IsStatic ? "static " : "") + (field.IsStatic && field.IsReadOnly ? "final " : "")
				+ (serializable && !field.IsStatic ? "transient " : "");
			// A BigInteger is an object in Java, so a field that the constructor may not assign starts at its zero.
			var value = field.Initializer is not null ? " = " + Expression(field.Initializer)
				: field.Type is { Kind: Kind.BigInteger, Nullable: false } && !field.IsReadOnly ? " = java.math.BigInteger.ZERO"
				: "";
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
			if (method.IsOverride || method.Overrides is ObjectMember.Equals or ObjectMember.GetHashCode)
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

		if (declaration.IsValue || declaration.IsStruct || declaration.IsCloned)
			ValueMembers(declaration);
		Close();
	}

	/// <summary>
	/// The members of a value type: <c>equals</c> and <c>hashCode</c>, which compare and hash the instance fields as C#
	/// compares a record's, and <c>copy</c>, which a with expression calls, and which clones the object without running a
	/// constructor. A struct that is not readonly has <c>copy</c> only, which the output calls where C# copies it. A field
	/// that holds such a struct is copied too.
	/// </summary>
	private void ValueMembers(ClassDecl declaration)
	{
		var name = declaration.Identifier;
		var fields = ValueFields(declaration);
		var structs = fields.Where(HoldsStruct).ToList();
		var self = SelfType(declaration);
		Line();
		if (declaration.TypeParameters.Count > 0)
			Line("@SuppressWarnings(\"unchecked\")");
		Open($"public {self} copy()");
		Open("try");
		if (structs.Count == 0)
		{
			Line($"return ({self}) super.clone();");
		}
		else
		{
			Line($"{self} copied = ({self}) super.clone();");
			foreach (var field in structs)
				Line($"copied.{field.Identifier} = this.{field.Identifier}.copy();");
			Line("return copied;");
		}

		Close(" catch (CloneNotSupportedException e) {");
		Line("\tthrow new IllegalStateException(e);");
		Line("}");
		Close();
		if (!declaration.IsValue)
			return;
		var extendsRecord = declaration.ComparesClass && declaration.Base is not null;
		var tested = declaration.TypeParameters.Count == 0 ? name : $"{name}<{string.Join(", ", declaration.TypeParameters.Select(_ => "?"))}>";
		var test = extendsRecord ? $"super.equals(other) && other instanceof {tested} that"
			: declaration.ComparesClass ? $"other instanceof {tested} that && that.getClass() == this.getClass()"
			: $"other instanceof {tested} that";
		Line();
		Line("@Override");
		Open("public boolean equals(Object other)");
		Line(declaration.Methods.FirstOrDefault(method => method.Overrides == ObjectMember.EqualsOfType) is { } own
			? $"return other instanceof {name} that && this.{own.Identifier}(that);"
			: $"return {test}{string.Concat(fields.Select(field => " && " + FieldEquals(field)))};");
		Close();
		if (declaration.Methods.Any(method => method.Overrides == ObjectMember.GetHashCode))
			return;
		Line();
		Line("@Override");
		Open("public int hashCode()");
		Line(extendsRecord ? "int hash = super.hashCode();" : "int hash = 17;");
		foreach (var field in fields)
			Line($"hash = hash * 31 + {FieldHash(field)};");
		Line("return hash;");
		Close();
	}

	private static string FieldEquals(FieldDecl field)
	{
		var mine = "this." + field.Identifier;
		var other = "that." + field.Identifier;
		return field.Type switch
		{
			{ Kind: Kind.Double, Nullable: false } => $"({mine} == {other} || (Double.isNaN({mine}) && Double.isNaN({other})))",
			{ Kind: Kind.Double } =>
				$"({mine} == null ? {other} == null : {other} != null && ({mine}.doubleValue() == {other}.doubleValue() || ({mine}.isNaN() && {other}.isNaN())))",
			{ Kind: Kind.Int or Kind.UInt or Kind.Long or Kind.ULong or Kind.Char or Kind.Bool, Nullable: false } => $"{mine} == {other}",

			// C# compares a collection by its reference, and Java's collections compare their elements in equals.
			{ Kind: Kind.List or Kind.Map or Kind.Set } => $"{mine} == {other}",
			_ => $"java.util.Objects.equals({mine}, {other})",
		};
	}

	// -0.0 and 0.0 are equal, as C# compares them, so they hash alike.
	private static string FieldHash(FieldDecl field)
	{
		var mine = "this." + field.Identifier;
		return field.Type switch
		{
			{ Kind: Kind.Double, Nullable: false } => $"Double.hashCode({mine} == 0.0 ? 0.0 : {mine})",
			{ Kind: Kind.Double } => $"({mine} == null ? 0 : Double.hashCode({mine} == 0.0 ? 0.0 : {mine}))",
			{ Kind: Kind.Long or Kind.ULong, Nullable: false } => $"Long.hashCode({mine})",
			{ Kind: Kind.Bool, Nullable: false } => $"Boolean.hashCode({mine})",
			{ Kind: Kind.Int or Kind.UInt or Kind.Char, Nullable: false } => mine,
			{ Kind: Kind.List or Kind.Map or Kind.Set } => $"System.identityHashCode({mine})",
			_ => $"java.util.Objects.hashCode({mine})",
		};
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

	protected override string ThrowText(string message, TypeReference? error) => "throw " + ErrorText(message, error);

	private string ErrorText(string message, TypeReference? error) => $"new {(error is null ? CatchAllType : ReferenceName(error))}({Quote(message)})";

	/// <summary>
	/// Java has no throw expression, so it calls <c>ThrowExpression.raise</c> of the feature <c>throw_expression</c>,
	/// which throws the exception and is of the type the expression around it gives.
	/// </summary>
	protected override string ThrowExprText(ThrowExpr thrown)
	{
		var error = thrown.Thrown switch
		{
			Throw made => ErrorText(made.Message, made.Error),
			ThrowValue value => Expression(value.Value),
			_ => throw new InvalidOperationException(thrown.Thrown.GetType().Name),
		};
		return $"{JavaTarget.FeatureClass(Feature.ThrowExpression)}.<{TypeArgumentName(thrown.Type)}>raise({error})";
	}

	/// <summary>What a catch of every exception catches: each exception the output throws is unchecked.</summary>
	private const string CatchAllType = "RuntimeException";

	/// <summary><c>try</c> with a catch clause for each of C#'s, in its order, and its <c>finally</c>.</summary>
	protected override void Try(TryStatement attempt)
	{
		Open("try");
		Statements(attempt.Body);
		foreach (var clause in attempt.Catches)
		{
			Reopen($"}} catch ({(clause.Type is { } type ? TypeName(type) : CatchAllType)} {clause.Identifier}) {{");
			Statements(clause.Body);
		}

		if (attempt.Finally is { } final)
		{
			Reopen("} finally {");
			Statements(final);
		}

		Close();
	}

	protected override void Lock(LockStatement locked)
	{
		Open($"synchronized ({Expression(locked.Monitor)})");
		Statements(locked.Body);
		Close();
	}

	/// <summary>
	/// A call of the feature atomics: of the array and the index of an element, or of a getter and a setter of a field, each
	/// a lambda that reads only <c>this</c> or the field's class, then the values. The method's name ends in the type of a
	/// value that Java does not box, as <c>readLong</c>.
	/// </summary>
	protected override string AtomicText(Atomic atomic)
	{
		var kind = atomic.Location.Type.Kind switch
		{
			Kind.Int => "Int",
			Kind.Long => "Long",
			Kind.Bool => "Boolean",
			Kind.Double => "Double",
			_ => "",
		};
		var method = atomic.Op switch
		{
			AtomicOp.Read => "read",
			AtomicOp.Write => "write",
			AtomicOp.Exchange => "exchange",
			AtomicOp.CompareExchange => "compareExchange",
			_ => "add",
		} + kind;
		List<string> arguments = atomic.Location is Element element
			? [Expression(element.Array), Expression(element.Index)]
			: atomic.Op == AtomicOp.Write
				? [$"held$ -> {Expression(atomic.Location)} = held$"]
				: atomic.Op == AtomicOp.Read
					? [$"() -> {Expression(atomic.Location)}"]
					: [$"() -> {Expression(atomic.Location)}", $"held$ -> {Expression(atomic.Location)} = held$"];
		arguments.AddRange(atomic.Values.Select(Expression));
		return $"{JavaTarget.FeatureClass(Feature.Atomics)}.{method}({string.Join(", ", arguments)})";
	}

	protected override string MessageText(MessageOf message) => Operand(message.Exception) + ".getMessage()";

	protected override string LongText(long value) => base.LongText(value) + "L";

	// A uint is an int of the same bits.
	protected override string UIntText(uint value) => unchecked((int)value).ToString(System.Globalization.CultureInfo.InvariantCulture);

	// A cast and not a literal, because Java reads \u escapes before it reads the literal.
	protected override string CharText(char value) => $"(char) {(int)value}";

	protected override string CallText(Call call)
	{
		var target = call.Target is null ? Named(call.Owner) : Operand(call.Target);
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
		$"{(reference.Target is null ? Named(reference.Owner) : Operand(reference.Target))}::{reference.Method}";

	// A boxed value is unboxed where C# reads its Value, which throws for null in both.
	protected override string NonNullText(NonNull nonNull) => nonNull.Operand.Type.IsNullableValue
		? Operand(nonNull.Operand) + nonNull.Type.Kind switch
		{
			Kind.Double => ".doubleValue()",
			Kind.Bool => ".booleanValue()",
			Kind.Char => ".charValue()",
			_ => ".intValue()",
		}
		// A reference that is not null is its operand, which a member read of it takes as one term.
		: Operand(nonNull.Operand);

	// A conditional of a boxed type boxes its primitive branch, which Java would otherwise unbox the other branch to meet.
	protected override string ConditionalText(Conditional conditional)
	{
		if (!conditional.Type.IsNullableValue)
			return base.ConditionalText(conditional);
		string Branch(Expr branch) => branch is NullLiteral || branch.Type.IsNullableValue ? Operand(branch) : $"{Boxed(conditional.Type.Kind)}.valueOf({Expression(branch)})";
		return $"{Operand(conditional.Test)} ? {Branch(conditional.WhenTrue)} : {Branch(conditional.WhenFalse)}";
	}

	protected override string ThisCallText(ThisCall call) => $"this({List(call.Arguments)})";

	protected override string TypeTestText(TypeTest test) => $"{Operand(test.Operand)} instanceof {ReferenceName(test.Tested)}";

	protected override string TypeAsText(TypeAs test) =>
		$"{Operand(test.Operand)} instanceof {ReferenceName(test.Tested)} ? ({ReferenceName(test.Tested)}) {Operand(test.Operand)} : null";

	protected override string CastText(Cast cast) => $"({TypeName(cast.Type)}) {Operand(cast.Operand)}";

	// The discards of the file's lambdas that have taken a name.
	private int _discards;

	/// <summary>Whether a parameter's name is that of a discard: <c>_</c>, or <c>_</c> and the number of a later discard.</summary>
	private static bool IsDiscard(string name) => name.Length > 0 && name[0] == '_' && name.AsSpan(1).IndexOfAnyExceptInRange('0', '9') < 0;

	// The parameters of a lambda of a generic delegate are boxes, so Java infers their types.
	protected override string LambdaText(Lambda lambda)
	{
		var isGeneric = lambda.Type.Kind == Kind.Function || lambda.Type.Reference is { Arguments.Count: > 0 };

		// Java reserves _, and a lambda's parameter may not have the name of a local or of a parameter around it, so each
		// discard takes a name of its own in the file.
		var named = lambda.Parameters.Select(parameter => IsDiscard(parameter.Identifier) ? parameter with { Identifier = $"_ignored{++_discards}" } : parameter).ToList();
		var parameters = isGeneric ? string.Join(", ", named.Select(parameter => parameter.Identifier)) : Parameters(named);
		return $"({parameters}) -> {LambdaBody(lambda, out _)}";
	}

	protected override string NonFiniteText(double value) =>
		double.IsNaN(value) ? "Double.NaN" : value > 0 ? "Double.POSITIVE_INFINITY" : "Double.NEGATIVE_INFINITY";

	protected override string ArrayLiteralText(ArrayLiteral literal) => literal.Type.Kind switch
	{
		Kind.Map => $"new {MapName(literal.Type)}()",
		Kind.List when literal.Elements.Count == 0 => $"new {NewListName(literal.Type)}()",
		Kind.Set when literal.Elements.Count == 0 => $"new {TypeName(literal.Type with { Nullable = false })}()",
		Kind.List when literal.Elements.Any(IsSpread) => Spread(literal),
		Kind.Set when literal.Elements.Any(IsSpread) => $"new {TypeName(literal.Type with { Nullable = false })}({Spread(literal)})",
		Kind.List or Kind.Set =>
			$"new {(literal.Type.Kind == Kind.List ? NewListName(literal.Type) : TypeName(literal.Type with { Nullable = false }))}(java.util.Arrays.<{TypeArgumentName(literal.Type.ElementType())}>asList({List(literal.Elements)}))",
		_ => $"new {ElementName(literal.Type)}[] {{{List(literal.Elements)}}}",
	};

	private static bool IsSpread(Expr element) => element is Intrinsic { Function: IntrinsicKind.Spread };

	/// <summary>
	/// A list of elements and spreads, which <c>ListSpread</c> of the feature list_spread adds in their order, each where
	/// Java evaluates it.
	/// </summary>
	private string Spread(ArrayLiteral literal) =>
		$"new {JavaTarget.FeatureClass(Feature.ListSpread)}<{TypeArgumentName(literal.Type.ElementType())}>()"
		+ string.Concat(literal.Elements.Select(element => element is Intrinsic { Function: IntrinsicKind.Spread, Arguments: [var items] }
			? $".addAll({Expression(items)})"
			: $".add({Expression(element)})"))
		+ ".toList()";

	/// <summary>A loop over a map or a set. A map's pairs are its entries, from which the body's first statements read the key and the value.</summary>
	protected override string ForEachHeader(ForEachLoop loop) => loop.Over switch
	{
		Iterated.Keys => $"for ({TypeName(loop.Item!.Type)} {loop.Item.Identifier} : {Operand(loop.Collection)}.keySet())",
		Iterated.Values => $"for ({TypeName(loop.Item!.Type)} {loop.Item.Identifier} : {Operand(loop.Collection)}.values())",
		Iterated.Entries =>
			$"for (java.util.Map.Entry<{TypeArgumentName(loop.Collection.Type.KeyType())}, {TypeArgumentName(loop.Collection.Type.ValueType())}> {loop.Entry} : {Operand(loop.Collection)}.entrySet())",
		_ => $"for ({TypeName(loop.Item!.Type)} {loop.Item.Identifier} : {Expression(loop.Collection)})",
	};

	protected override IEnumerable<string> ForEachLocals(ForEachLoop loop)
	{
		if (loop.Over != Iterated.Entries)
			yield break;
		if (loop.Item is { } key)
			yield return $"{TypeName(key.Type)} {key.Identifier} = {loop.Entry}.getKey();";
		if (loop.Value is { } value)
			yield return $"{TypeName(value.Type)} {value.Identifier} = {loop.Entry}.getValue();";
	}

	/// <summary>An element of a list, which Java reads with get. <see cref="ListElementsAsCalls"/> makes each write a call of set.</summary>
	protected override string ElementText(Element element) => element.Array.Type.Kind == Kind.List
		? $"{Operand(element.Array)}.get({Expression(element.Index)})"
		: base.ElementText(element);

	// A string's == in C# compares its characters, and Java's compares references. A uint is an int and a ulong a long
	// whose division, remainder, order and right shift Java's unsigned methods and >>> give. A BigInteger has methods
	// for its operators.
	protected override string BinaryText(Binary binary)
	{
		if (binary.Left.Type.Kind == Kind.BigInteger && binary.Op is not (BinaryOp.ShiftLeft or BinaryOp.ShiftRight) && binary.Left is not NullLiteral && binary.Right is not NullLiteral)
		{
			var left = Operand(binary.Left);
			var right = Expression(binary.Right);
			return binary.Op switch
			{
				BinaryOp.Equal => $"{left}.equals({right})",
				BinaryOp.NotEqual => $"!{left}.equals({right})",
				BinaryOp.Less or BinaryOp.LessOrEqual or BinaryOp.Greater or BinaryOp.GreaterOrEqual => $"{left}.compareTo({right}) {Symbol(binary.Op)} 0",
				_ => $"{left}.{BigIntegerMethod(binary.Op)}({right})",
			};
		}

		if (binary.Type.Kind == Kind.BigInteger)
			return $"{Operand(binary.Left)}.{BigIntegerMethod(binary.Op)}({Expression(binary.Right)})";

		if (binary.Type.Kind == Kind.ULong || (binary.Left.Type.Kind == Kind.ULong && binary.Right.Type.Kind == Kind.ULong))
		{
			switch (binary.Op)
			{
				case BinaryOp.Divide:
					return $"Long.divideUnsigned({Expression(binary.Left)}, {Expression(binary.Right)})";
				case BinaryOp.Remainder:
					return $"Long.remainderUnsigned({Expression(binary.Left)}, {Expression(binary.Right)})";
				case BinaryOp.Less or BinaryOp.LessOrEqual or BinaryOp.Greater or BinaryOp.GreaterOrEqual:
					return $"Long.compareUnsigned({Expression(binary.Left)}, {Expression(binary.Right)}) {Symbol(binary.Op)} 0";
				case BinaryOp.ShiftRight:
					return $"{Operand(binary.Left)} >>> {Operand(binary.Right)}";
			}
		}

		if (binary.Type.Kind == Kind.UInt || (binary.Left.Type.Kind == Kind.UInt && binary.Right.Type.Kind == Kind.UInt))
		{
			switch (binary.Op)
			{
				case BinaryOp.Divide:
					return $"Integer.divideUnsigned({Expression(binary.Left)}, {Expression(binary.Right)})";
				case BinaryOp.Remainder:
					return $"Integer.remainderUnsigned({Expression(binary.Left)}, {Expression(binary.Right)})";
				case BinaryOp.Less or BinaryOp.LessOrEqual or BinaryOp.Greater or BinaryOp.GreaterOrEqual:
					return $"Integer.compareUnsigned({Expression(binary.Left)}, {Expression(binary.Right)}) {Symbol(binary.Op)} 0";
				case BinaryOp.ShiftRight:
					return $"{Operand(binary.Left)} >>> {Operand(binary.Right)}";
			}
		}

		var isText = binary.Left.Type.Kind == Kind.String || binary.Right.Type.Kind == Kind.String;
		if (!isText || binary.Op is not (BinaryOp.Equal or BinaryOp.NotEqual) || binary.Left is NullLiteral || binary.Right is NullLiteral)
			return base.BinaryText(binary);
		var equals = $"java.util.Objects.equals({Expression(binary.Left)}, {Expression(binary.Right)})";
		return binary.Op == BinaryOp.Equal ? equals : "!" + equals;
	}

	private static string BigIntegerMethod(BinaryOp op) => op switch
	{
		BinaryOp.Add => "add",
		BinaryOp.Subtract => "subtract",
		BinaryOp.Multiply => "multiply",
		BinaryOp.Divide => "divide",
		BinaryOp.Remainder => "remainder",
		BinaryOp.ShiftLeft => "shiftLeft",
		BinaryOp.ShiftRight => "shiftRight",
		BinaryOp.BitAnd => "and",
		BinaryOp.BitOr => "or",
		BinaryOp.BitXor => "xor",
		_ => throw new InvalidOperationException(op.ToString()),
	};

	protected override string UnaryText(Unary unary) => unary switch
	{
		{ Op: UnaryOp.Negate, Type.Kind: Kind.BigInteger } => Operand(unary.Operand) + ".negate()",
		{ Op: UnaryOp.BitNot, Type.Kind: Kind.BigInteger } => Operand(unary.Operand) + ".not()",
		_ => base.UnaryText(unary),
	};

	protected override bool ConcatIsTerm => false;

	/// <summary>
	/// A <c>??</c> that <see cref="CoalesceAsConditional"/> leaves: one whose right has no side effect and is not null, one
	/// whose right throws, and a lazy one, whose right a lambda gives when the left is null, which may be null.
	/// </summary>
	protected override string CoalesceText(Coalesce coalesce) => coalesce switch
	{
		{ Lazy: true } => $"java.util.Optional.ofNullable({Expression(coalesce.Left)}).orElseGet(() -> {Expression(coalesce.Right)})",
		{ Right: ThrowExpr thrown } => $"java.util.Objects.requireNonNullElseGet({Expression(coalesce.Left)}, () -> {ThrowExprText(thrown)})",
		_ => $"java.util.Objects.requireNonNullElse({Expression(coalesce.Left)}, {Expression(coalesce.Right)})",
	};

	/// <summary>
	/// Strings joined with +, which starts from a string, so a char is appended as its unit and not added as a number. A
	/// bool is .NET's text, and a string that is null is empty.
	/// </summary>
	protected override string ConcatText(Concat concat)
	{
		var pieces = Pieces(concat);
		var texts = pieces.Select(piece => piece.Text is { } constant ? Quote(constant) : piece.Value!.Type switch
		{
			{ Kind: Kind.Bool } => $"({Operand(piece.Value)} ? \"True\" : \"False\")",
			{ Kind: Kind.String, Nullable: true } => $"java.util.Objects.toString({Expression(piece.Value)}, \"\")",
			_ => Operand(piece.Value),
		}).ToList();
		var startsWithText = pieces is [{ Text: not null }, ..] or [{ Value.Type.Kind: Kind.String or Kind.Bool }, ..];
		if (!startsWithText)
			texts.Insert(0, "\"\"");
		return string.Join(" + ", texts);
	}

	protected override string LengthText(Length length) => Operand(length.Operand) + length.Operand.Type.Kind switch
	{
		Kind.String => ".length()",
		Kind.List or Kind.Map or Kind.Set => ".size()",
		_ => ".length",
	};

	protected override string CharAtText(CharAt at) => $"{Operand(at.Text)}.charAt({Expression(at.Index)})";

	protected override string NewArrayText(NewArray creation) => creation.Type switch
	{
		{ Kind: Kind.List } => $"new {NewListName(creation.Type)}({Expression(creation.Count)})",
		{ Reference.IsStruct: true } => $"java.util.stream.Stream.generate({ReferenceText(creation.Type.Reference)}::new).limit({Expression(creation.Count)}).toArray({ReferenceText(creation.Type.Reference)}[]::new)",
		_ => NewArrayOf(creation.Type, Expression(creation.Count)),
	};

	protected override string ConvertText(Convert conversion) => conversion.Conversion switch
	{
		Conversion.IntToDouble or Conversion.LongToDouble => "(double) " + Operand(conversion.Operand),
		Conversion.DoubleToInt or Conversion.LongToInt or Conversion.LongToUInt => "(int) " + Operand(conversion.Operand),
		Conversion.IntToChar => "(char) " + Operand(conversion.Operand),
		Conversion.IntToSByte => "(int) (byte) " + Operand(conversion.Operand),
		Conversion.IntToByte => $"{Operand(conversion.Operand)} & 0xFF",
		Conversion.IntToByteElement => "(byte) " + Operand(conversion.Operand),
		Conversion.IntToShort => "(int) (short) " + Operand(conversion.Operand),
		Conversion.IntToUShort => $"{Operand(conversion.Operand)} & 0xFFFF",
		Conversion.IntToLong or Conversion.DoubleToLong => "(long) " + Operand(conversion.Operand),
		Conversion.UIntToLong => $"Integer.toUnsignedLong({Expression(conversion.Operand)})",
		Conversion.UIntToDouble => $"(double) Integer.toUnsignedLong({Expression(conversion.Operand)})",
		Conversion.DoubleToUInt => "(int) (long) " + Operand(conversion.Operand),
		Conversion.IntToULong => "(long) " + Operand(conversion.Operand),
		Conversion.UIntToULong => $"Integer.toUnsignedLong({Expression(conversion.Operand)})",
		Conversion.ULongToInt or Conversion.ULongToUInt => "(int) " + Operand(conversion.Operand),
		Conversion.ULongToDouble => $"new java.math.BigInteger(Long.toUnsignedString({Expression(conversion.Operand)})).doubleValue()",
		Conversion.IntToBigInteger or Conversion.LongToBigInteger => $"java.math.BigInteger.valueOf({Expression(conversion.Operand)})",
		Conversion.UIntToBigInteger => $"java.math.BigInteger.valueOf(Integer.toUnsignedLong({Expression(conversion.Operand)}))",
		Conversion.ULongToBigInteger => $"new java.math.BigInteger(Long.toUnsignedString({Expression(conversion.Operand)}))",
		Conversion.BigIntegerToInt => Operand(conversion.Operand) + ".intValue()",
		Conversion.BigIntegerToLong => Operand(conversion.Operand) + ".longValue()",
		_ => Expression(conversion.Operand),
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
			IntrinsicKind.CopyValue => $"{JavaTarget.FeatureClass(Feature.StructValue)}.copyValue({arguments})",
			IntrinsicKind.CopyValues => $"{JavaTarget.FeatureClass(Feature.StructValue)}.copyValues({arguments})",
			IntrinsicKind.Chars => Operand(intrinsic.Arguments[0]) + ".toCharArray()",
			IntrinsicKind.StringOf => $"new String({arguments})",
			IntrinsicKind.EmptyArray when FeatureOf(intrinsic) is not null => $"{JavaTarget.FeatureClass(Feature.ArrayEmpty)}.EMPTY_{Suffix(intrinsic.Type.Element)}",
			IntrinsicKind.EmptyArray => $"new {ElementName(intrinsic.Type)}[0]",
			IntrinsicKind.Clone => $"{Operand(intrinsic.Arguments[0])}.clone()",
			IntrinsicKind.CopyOfRange => $"java.util.Arrays.copyOfRange({Expression(intrinsic.Arguments[0])}, {RangeOf(intrinsic)})",
			IntrinsicKind.Substring => $"{Operand(intrinsic.Arguments[0])}.substring({RangeOf(intrinsic)})",
			IntrinsicKind.Same => $"{Operand(intrinsic.Arguments[0])} == {Operand(intrinsic.Arguments[1])}",
			IntrinsicKind.Pack => $"(long) {Operand(intrinsic.Arguments[0])} * {PackFactor}L + {Operand(intrinsic.Arguments[1])}",
			IntrinsicKind.PackedOffset => $"(int) ({Operand(intrinsic.Arguments[0])} / {PackFactor}L)",
			IntrinsicKind.ListToArray => intrinsic.Type.Element switch
			{
				Kind.Int => $"{Operand(intrinsic.Arguments[0])}.stream().mapToInt(Integer::intValue).toArray()",
				Kind.Byte => $"{JavaTarget.FeatureClass(Feature.ByteList)}.toArray({arguments})",
				Kind.Double => $"{Operand(intrinsic.Arguments[0])}.stream().mapToDouble(Double::doubleValue).toArray()",
				_ when intrinsic.Arguments.Count == 2 => $"{Operand(intrinsic.Arguments[0])}.toArray({Expression(intrinsic.Arguments[1])})",
				_ => $"{Operand(intrinsic.Arguments[0])}.toArray({NewArrayOf(intrinsic.Type, "0")})",
			},
			IntrinsicKind.NewGenericArray => $"{GenericArray(intrinsic.Type)}({Erased(intrinsic.Type.Elements![0])}.class, {arguments})",
			IntrinsicKind.GenericArrayOf => $"{GenericArray(intrinsic.Type)}({Erased(intrinsic.Type.Elements![0])}.class, new Object[] {{{arguments}}})",
			IntrinsicKind.Spread => throw new InvalidOperationException("Java writes a spread in the list that holds it."),

			// An array of a primitive type has a view of its own type, and the view of any other array takes the list's element type.
			IntrinsicKind.ArrayAsList when intrinsic.Arguments[0].Type.Element is not (Kind.Object or Kind.Array or Kind.String) =>
				$"{JavaTarget.FeatureClass(Feature.ListViews)}.of({arguments})",
			IntrinsicKind.ArrayAsList => $"{JavaTarget.FeatureClass(Feature.ListViews)}.<{TypeArgumentName(intrinsic.Type.ElementType())}>of({arguments})",
			IntrinsicKind.ListAsBaseList => $"{JavaTarget.FeatureClass(Feature.ListViews)}.<{TypeArgumentName(intrinsic.Type.ElementType())}>readOnly({arguments})",
			IntrinsicKind.ListSet => $"{Operand(intrinsic.Arguments[0])}.set({Expression(intrinsic.Arguments[1])}, {Expression(intrinsic.Arguments[2])})",
			IntrinsicKind.DictionaryGet => $"{JavaTarget.FeatureClass(Feature.DictionaryGet)}.get({arguments})",
			IntrinsicKind.CharOf => $"{JavaTarget.FeatureClass(Feature.TextOrChars)}.charOf({arguments})",
			IntrinsicKind.CharsOf => $"{JavaTarget.FeatureClass(Feature.TextOrChars)}.charsOf({arguments})",
			IntrinsicKind.TextOfEither => $"{JavaTarget.FeatureClass(Feature.TextOrChars)}.textOf({arguments})",
			IntrinsicKind.CopyChars => $"{JavaTarget.FeatureClass(Feature.TextOrChars)}.copyChars({arguments})",
			IntrinsicKind.DictionaryGetValueOrDefault when intrinsic.Arguments[2] is NullLiteral => $"{Operand(intrinsic.Arguments[0])}.get({Expression(intrinsic.Arguments[1])})",
			IntrinsicKind.DictionaryGetValueOrDefault => $"{Operand(intrinsic.Arguments[0])}.getOrDefault({Expression(intrinsic.Arguments[1])}, {Expression(intrinsic.Arguments[2])})",
			IntrinsicKind.DictionaryCopy => $"new {MapName(intrinsic.Type)}({Expression(intrinsic.Arguments[0])})",
			IntrinsicKind.IdentityHash => $"System.identityHashCode({arguments})",
			IntrinsicKind.FloatRound => "(double) (float) " + Operand(intrinsic.Arguments[0]),
			IntrinsicKind.DictionaryKeys => $"{Operand(intrinsic.Arguments[0])}.keySet()",
			IntrinsicKind.DictionaryValues => $"{Operand(intrinsic.Arguments[0])}.values()",

			// Each pair is a new object of the unit's class of the tuple, which the runtime makes with its constructor.
			IntrinsicKind.DictionaryPairs =>
				$"{JavaTarget.FeatureClass(Feature.DictionaryPairs)}.pairs({arguments}, {TypeName(intrinsic.Type.ElementType() with { Nullable = false })}::new)",
			IntrinsicKind.OrderedDictionaryIndexOf => $"{JavaTarget.FeatureClass(Feature.OrderedDictionary)}.indexOf({arguments})",
			IntrinsicKind.OrderedDictionaryGetAt =>
				$"{JavaTarget.FeatureClass(Feature.OrderedDictionary)}.getAt({arguments}, {TypeName(intrinsic.Type with { Nullable = false })}::new)",
			IntrinsicKind.DictionarySet => $"{Operand(intrinsic.Arguments[0])}.put({Expression(intrinsic.Arguments[1])}, {Expression(intrinsic.Arguments[2])})",

			// Java's method has an overload for each array an out value is, so it knows each default.
			IntrinsicKind.DictionaryTryGetValue => $"{JavaTarget.FeatureClass(Feature.DictionaryTryGetValue)}.tryGetValue({List(intrinsic.Arguments.Take(intrinsic.Arguments[3] is New ? 4 : 3).ToList())})",
			IntrinsicKind.DoubleParse => $"{JavaTarget.FeatureClass(Feature.DoubleParse)}.parse({arguments})",
			IntrinsicKind.DoubleTryParse => $"{JavaTarget.FeatureClass(Feature.DoubleParse)}.tryParse({arguments})",

			// Java's methods have an overload for a string and for an array of chars.
			IntrinsicKind.Utf8Decode => $"{JavaTarget.FeatureClass(Feature.EncodingUtf8)}.decode({arguments})",
			IntrinsicKind.Utf8Encode => $"{JavaTarget.FeatureClass(Feature.EncodingUtf8)}.encode({arguments})",
			IntrinsicKind.Utf8EncodeInto => $"{JavaTarget.FeatureClass(Feature.EncodingUtf8)}.encodeInto({arguments})",
			IntrinsicKind.Utf8ByteCount => $"{JavaTarget.FeatureClass(Feature.EncodingUtf8)}.byteCount({arguments})",
			IntrinsicKind.IsString => $"{Operand(intrinsic.Arguments[0])} instanceof String",
			IntrinsicKind.IsBool => $"{Operand(intrinsic.Arguments[0])} instanceof Boolean",
			IntrinsicKind.IsDouble => $"{Operand(intrinsic.Arguments[0])} instanceof Double",
			_ => $"(int) ({Operand(intrinsic.Arguments[0])} % {PackFactor}L)",
		};
	}
}
