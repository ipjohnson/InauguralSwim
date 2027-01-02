using System.Text.RegularExpressions;

namespace InauguralSwim;

/// <summary>
/// Writes TypeScript that Node runs with its types stripped, so it uses no enum, namespace or parameter property. An
/// int is a number: division truncates, and arithmetic inside <c>unchecked</c> wraps with <c>| 0</c> and
/// <c>Math.imul</c>. <paramref name="features"/> are the features of the run by name, the built-in ones by default.
/// <paramref name="runtime"/> is the name of the runtime package a file imports the features from, or null when it
/// imports them from the runtime's folder. With <paramref name="feature"/> it writes the file of a feature of C#, which
/// imports another feature from the file beside it.
/// </summary>
internal sealed partial class TypeScriptEmitter(IReadOnlyDictionary<string, Feature>? features = null, string? runtime = null, bool feature = false) : Emitter
{
	private const string StackName = "stackArena";

	private const string TargetKey = "ts";

	private string _emptyReturn = "return;";

	/// <summary>Whether the member being written is a named constructor, a method that the object made by <c>new</c> runs.</summary>
	private bool _inNamedConstructor;

	/// <summary>
	/// The identifiers the member being written names. TypeScript's noUnusedParameters and noUnusedLocals refuse a
	/// parameter or a local that is never read, and a span that is lowered to three values may leave one of them unread.
	/// </summary>
	private HashSet<string> _named = [];

	// The import lines of the types and the functions the file's tree names, each with the name the file writes it by.
	private readonly List<(string Import, string Name)> _typeImports = [];

	// The members that the member being written compares with a constant and reads again, by their text.
	private HashSet<string> _compared = [];

	// The return type of the method or the function being written.
	private IrType? _returns;

	// The locals that a loop or a function of the member being written assigns.
	private HashSet<string> _assigned = [];

	/// <summary>
	/// The declarations of the statements being written whose local the statements after it never read, though the member
	/// may name a local of the same name in another block.
	/// </summary>
	private HashSet<Declare> _unreadDeclarations = new(ReferenceEqualityComparer.Instance);

	/// <summary>The locals of the statements being written and the blocks around them that are not declared.</summary>
	private HashSet<string> _undeclared = [];

	/// <summary>What keeps a member out of the declarations that tsc writes with <c>stripInternal</c>.</summary>
	private const string Internal = "/** @internal */";

	private const string Written = "// Written by InauguralSwim from C#. Do not edit.";

	/// <summary>
	/// A unit's module, <c>ts/&lt;unit&gt;.ts</c>, which exports each type from its file <c>ts/&lt;unit&gt;/&lt;type&gt;.ts</c>,
	/// its native types included. A file that holds a class and the classes that extend it exports each of them.
	/// </summary>
	public static string Index(LoweredUnit unit) => string.Join('\n', [
		Written,
		.. unit.Files().Select(file => $"export {(IsTypeOnly(file) ? "type " : "")}{{ {string.Join(", ", Declared(file))} }} from './{unit.Unit}/{file.Identifier}.ts';"),
		.. unit.Natives.Select(native => $"export {{ {native.Identifier} }} from './{unit.Unit}/{native.Identifier}.ts';"),
		""]);

	/// <summary>Whether a file declares only a type, a delegate or an interface, which TypeScript erases.</summary>
	private static bool IsTypeOnly(Module file) => file.Delegates.Count > 0 || file.Classes is [{ Kind: ClassKind.Interface }];

	/// <summary>The names of the types a file declares.</summary>
	private static IEnumerable<string> Declared(Module file) =>
		file.Delegates.Select(declaration => declaration.Identifier).Concat(file.Classes.Select(declaration => declaration.Identifier));

	protected override string TargetName => TargetKey;

	/// <summary>
	/// The file imports what the bindings it calls import, the names it uses of each feature of the runtime, and each type
	/// it names from the type's file, which is its base's when its base names it.
	/// </summary>
	protected override void Header(Module module)
	{
		Line(Written);
		var references = References.Of([module]);
		foreach (var import in BindingImports(references.BindingImports(TargetKey)))
			Line(import);
		foreach (var (used, names) in RuntimeNames(references).Where(pair => !feature || pair.Key != module.Unit))
			Line(FeatureImport(used, names));
		foreach (var type in references.Types.Where(type => !module.Declares(type)))
		{
			var folder = type.Unit == module.Unit ? "." : "../" + type.Unit;
			var alias = module.IsQualified(type) ? " as " + QualifiedName(type) : "";
			var import = $"import {{ {(type.IsDelegate || type.IsInterface ? "type " : "")}{type.Name}{alias} }} from '{folder}/{module.FileOf(type)}.ts';";
			_typeImports.Add((import, module.IsQualified(type) ? QualifiedName(type) : type.Name));
			Line(import);
		}

		foreach (var (owner, method) in references.Functions.Where(function => !module.Declares(function.Owner)))
		{
			var folder = owner.Unit == module.Unit ? "." : "../" + owner.Unit;
			var (exported, name) = (StaticName(owner.Name, method), StaticName(Named(owner), method));
			var import = $"import {{ {exported}{(name == exported ? "" : " as " + name)} }} from '{folder}/{module.FileOf(owner)}.ts';";
			_typeImports.Add((import, name));
			Line(import);
		}
	}

	/// <summary>
	/// The name of a static method that the target writes as a function: its class's and its own joined by <c>$</c>, which
	/// no name of C# holds, so no local hides it and no two functions of a unit share it.
	/// </summary>
	private static string StaticName(string type, string method) => $"{type}${method}";

	protected override string CallText(Call call) =>
		call.IsFunction ? $"{StaticName(Named(call.Owner), call.Method)}{TypeArguments(call.TypeArguments)}({List(call.Arguments)})" : base.CallText(call);

	/// <summary>
	/// The file without the import of each type and function that no line of it names. The tree names a type that only another target
	/// writes, as the type of the item of a <c>foreach</c>, and TypeScript refuses an import that nothing reads.
	/// </summary>
	protected override string Finish(string text)
	{
		foreach (var (import, name) in _typeImports)
		{
			var line = import + "\n";
			var at = text.IndexOf(line, StringComparison.Ordinal);
			if (at < 0)
				continue;
			var rest = text[..at] + text[(at + line.Length)..];
			if (!Writes(rest, name))
				text = rest;
		}

		return text;
	}

	/// <summary>Whether a text holds a name as a whole word outside its import lines.</summary>
	private static bool Writes(string text, string name)
	{
		for (var at = text.IndexOf(name, StringComparison.Ordinal); at >= 0; at = text.IndexOf(name, at + 1, StringComparison.Ordinal))
		{
			var before = at == 0 ? ' ' : text[at - 1];
			var after = at + name.Length == text.Length ? ' ' : text[at + name.Length];
			var start = text.LastIndexOf('\n', at) + 1;
			if (!IsWord(before) && !IsWord(after) && !text.AsSpan(start).StartsWith("import "))
				return true;
		}

		return false;

		static bool IsWord(char c) => char.IsAsciiLetterOrDigit(c) || c is '_' or '$';
	}

	/// <summary>A type of another unit by the name it is imported as, its unit's and its own joined by <c>$</c>, which no name of C# holds.</summary>
	protected override string QualifiedName(TypeReference reference) => $"{reference.Unit}${reference.Name}";

	/// <summary>What TypeScript writes after <c>import</c>, which the <c>Import</c> of a binding for ts is.</summary>
	[GeneratedRegex(@"^(\{\s*(?<names>[A-Za-z_$][\w$]*(\s+as\s+[A-Za-z_$][\w$]*)?(\s*,\s*[A-Za-z_$][\w$]*(\s+as\s+[A-Za-z_$][\w$]*)?)*)\s*\}|\*\s+as\s+[A-Za-z_$][\w$]*|[A-Za-z_$][\w$]*)\s+from\s+(?<module>'[^'\\]+')$")]
	internal static partial Regex ImportClause();

	/// <summary>
	/// The imports of the bindings a file calls. The names that several take from one module are one import of it, so no
	/// name is imported twice.
	/// </summary>
	private static IEnumerable<string> BindingImports(IEnumerable<string> imports)
	{
		var named = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
		var whole = new SortedSet<string>(StringComparer.Ordinal);
		foreach (var import in imports)
		{
			var match = ImportClause().Match(import);
			if (!match.Groups["names"].Success)
			{
				whole.Add($"import {import};");
				continue;
			}

			var module = match.Groups["module"].Value;
			if (!named.TryGetValue(module, out var names))
				named[module] = names = new SortedSet<string>(StringComparer.Ordinal);
			names.UnionWith(match.Groups["names"].Value.Split(',').Select(name => Spaces().Replace(name.Trim(), " ")));
		}

		return named.Select(pair => $"import {{ {string.Join(", ", pair.Value)} }} from {pair.Key};").Concat(whole);
	}

	[GeneratedRegex(@"\s+")]
	private static partial Regex Spaces();

	/// <summary>
	/// The import of names of a feature, which a file of a unit writes: from the feature's file in the runtime's folder, or
	/// from the feature's subpath of the runtime package. The file of a feature imports it from the file beside it. Every
	/// import of the runtime is formed here.
	/// </summary>
	private string FeatureImport(string used, IEnumerable<string> names) =>
		$"import {{ {string.Join(", ", names)} }} from '{(feature ? $"./{used}.ts" : runtime is null ? $"../{TypeScriptTarget.RuntimeFolderName}/{used}.ts" : $"{runtime}/{used}")}';";

	/// <summary>The features of the runtime that a tree uses, as this emitter writes them.</summary>
	internal static IEnumerable<string> Features(References references) => references.Features(TargetKey, FeatureOf, Feature.StackArena);

	/// <summary>The feature an intrinsic is written with, or null when TypeScript's own API writes it.</summary>
	private static string? FeatureOf(Intrinsic intrinsic) => intrinsic.Function switch
	{
		IntrinsicKind.Copy => Feature.ArrayCopy,
		IntrinsicKind.CopyValue or IntrinsicKind.CopyValues => Feature.StructValue,
		IntrinsicKind.Chars => Feature.StringChars,
		IntrinsicKind.StringOf => Feature.StringFromChars,
		IntrinsicKind.CharOf or IntrinsicKind.CharsOf or IntrinsicKind.TextOfEither or IntrinsicKind.CopyChars => Feature.TextOrChars,
		IntrinsicKind.EmptyArray when intrinsic.Type.Element != Kind.UInt => Feature.ArrayEmpty,
		IntrinsicKind.DictionaryGet => Feature.DictionaryGet,
		IntrinsicKind.DictionaryTryGetValue or IntrinsicKind.DictionaryValueCell => Feature.DictionaryTryGetValue,
		IntrinsicKind.DictionaryGetValueOrDefault => Feature.DictionaryGetValueOrDefault,
		IntrinsicKind.DoubleParse or IntrinsicKind.DoubleTryParse or IntrinsicKind.DoubleParsedCell => Feature.DoubleParse,
		IntrinsicKind.OrderedDictionaryIndexOf or IntrinsicKind.OrderedDictionaryGetAt => Feature.OrderedDictionary,
		IntrinsicKind.IdentityHash => Feature.IdentityHash,
		IntrinsicKind.Utf8Decode or IntrinsicKind.Utf8Encode or IntrinsicKind.Utf8EncodeInto or IntrinsicKind.Utf8ByteCount => Feature.EncodingUtf8,
		_ => null,
	};

	/// <summary>The name of the runtime that an intrinsic is written with, or null when it is written without one.</summary>
	private static string? RuntimeName(Intrinsic intrinsic) => intrinsic.Function switch
	{
		IntrinsicKind.DictionaryGet => "dictionaryGet",
		IntrinsicKind.DictionaryTryGetValue => "dictionaryTryGetValue",
		IntrinsicKind.DictionaryValueCell => "dictionaryValueCell",
		IntrinsicKind.DoubleParsedCell => "doubleParsedCell",
		IntrinsicKind.DictionaryGetValueOrDefault when intrinsic.Arguments[2] is NullLiteral => "dictionaryGetOrNull",
		IntrinsicKind.DictionaryGetValueOrDefault => "dictionaryGetValueOrDefault",
		IntrinsicKind.OrderedDictionaryIndexOf => "orderedDictionaryIndexOf",
		IntrinsicKind.OrderedDictionaryGetAt => "orderedDictionaryGetAt",
		IntrinsicKind.DoubleParse or IntrinsicKind.DoubleTryParse => DoubleParseFunction(intrinsic),
		IntrinsicKind.IdentityHash => "identityHash",
		IntrinsicKind.Utf8Decode or IntrinsicKind.Utf8Encode or IntrinsicKind.Utf8EncodeInto or IntrinsicKind.Utf8ByteCount => Utf8Function(intrinsic),
		IntrinsicKind.Copy => intrinsic.Arguments is [{ Type.Element: Kind.Byte }, ..] ? "arrayCopyBytes" : "arrayCopy",
		IntrinsicKind.CopyValue => "copyValue",
		IntrinsicKind.CopyValues => "copyValues",
		IntrinsicKind.Chars => "chars",
		IntrinsicKind.StringOf => "stringFromChars",
		IntrinsicKind.CharOf => "charOf",
		IntrinsicKind.CharsOf => "charsOf",
		IntrinsicKind.TextOfEither => "textOf",
		IntrinsicKind.CopyChars => "copyChars",
		IntrinsicKind.EmptyArray => intrinsic.Type.Element is Kind.Char or Kind.Int or Kind.Byte or Kind.Double or Kind.Long ? "empty" + Suffix(intrinsic.Type.Element) : intrinsic.Type.Element == Kind.UInt ? null : "emptyList",
		_ => null,
	};

	/// <summary>
	/// The names a tree uses of each feature, in the order of the features' names: those of its intrinsics and stack
	/// allocations, the names that a feature's file exports and that the template of a binding or the type of a bound
	/// type for ts writes, and the class of a feature of C# whose member the tree calls. A name a feature exports as a type
	/// is imported as one.
	/// </summary>
	private SortedDictionary<string, SortedSet<string>> RuntimeNames(References references)
	{
		var names = new SortedDictionary<string, SortedSet<string>>(StringComparer.Ordinal);
		void Add(string name, IEnumerable<string> used)
		{
			if (!names.TryGetValue(name, out var set))
				names[name] = set = new SortedSet<string>(StringComparer.Ordinal);
			set.UnionWith(used);
		}

		foreach (var intrinsic in references.Intrinsics)
		{
			if (RuntimeName(intrinsic) is { } name)
				Add(FeatureOf(intrinsic)!, [name]);
		}

		if (references.Allocations.Count > 0)
			Add(Feature.StackArena, [StackName]);
		foreach (var type in references.FeatureTypes)
			Add(type.Feature!, [(IsTypeExport(type) ? "type " : "") + type.Name]);
		var written = references.Bound.Select(call => call.Bindings[TargetKey]).Select(binding => (binding.Feature, Text: string.Join(" ", binding.Segments.Select(segment => segment.Text))))
			.Concat(references.BoundTypes.Select(type => type.Bound![TargetKey]).Select(binding => (binding.Feature, Text: binding.Type)));
		foreach (var (named, text) in written)
		{
			if (named is null || !(features ?? Feature.BuiltIn)[named].Files.TryGetValue(TargetKey, out var file))
				continue;
			var exports = Exports(file);
			var used = Identifiers().Matches(text).Select(match => match.Value).ToHashSet(StringComparer.Ordinal);
			Add(named, exports.Where(export => used.Contains(export.Name)).Select(export => export.IsType ? "type " + export.Name : export.Name));
		}

		return names;
	}

	/// <summary>
	/// Whether a type of a feature is only a type in its file, as the interface of a feature of C#, which a file imports as a
	/// type, because TypeScript erases it.
	/// </summary>
	private bool IsTypeExport(TypeReference type) =>
		type.IsInterface && (features ?? Feature.BuiltIn).TryGetValue(type.Feature!, out var found) && (found.IsCSharp || (found.Files.TryGetValue(TargetKey, out var file)
			&& Exports(file).Any(export => export.Name == type.Name && export.IsType)));

	/// <summary>The names a feature's file exports where it declares them, each with whether it is only a type.</summary>
	private static IEnumerable<(string Name, bool IsType)> Exports(string text) =>
		Export().Matches(text).Select(match => (match.Groups["name"].Value, match.Groups["kind"].Value is "interface" or "type"));

	[GeneratedRegex(@"^export\s+(?:declare\s+)?(?<kind>(?:abstract\s+)?class|function\*?|const|let|var|enum|interface|type)\s+(?<name>[A-Za-z_$][\w$]*)", RegexOptions.Multiline)]
	private static partial Regex Export();

	/// <summary>An identifier that is not a member of what is before it.</summary>
	[GeneratedRegex(@"(?<![\w$.])[A-Za-z_$][\w$]*")]
	private static partial Regex Identifiers();

	protected override string TypeName(IrType type)
	{
		var name = type.Kind switch
		{
			Kind.Void => "void",
			Kind.Bool => "boolean",
			Kind.String => "string",
			Kind.Long or Kind.ULong or Kind.BigInteger => "bigint",
			Kind.Tuple => $"[{string.Join(", ", type.Elements!.Select(TypeName))}]",
			Kind.Any => "unknown",
			Kind.TextOrChars => "string | Uint16Array",
			Kind.Array => ArrayName(type),
			Kind.List => ListName(type.ElementType()),
			Kind.Map => $"Map<{TypeName(type.KeyType())}, {TypeName(type.ValueType())}>",
			Kind.Set => $"Set<{TypeName(type.ElementType())}>",
			Kind.Object or Kind.Delegate => ReferenceText(type.Reference!),
			Kind.Parameter => type.Reference!.Name,
			Kind.Function => FunctionName(type.Reference!),
			_ => "number",
		};
		if (!type.Nullable || type.Kind == Kind.Any)
			return name;
		return type.Kind == Kind.Function ? $"({name}) | null" : name + " | null";
	}

	/// <summary>A delegate of .NET as a function type, whose parameters are named by their places.</summary>
	private string FunctionName(TypeReference function)
	{
		var (parameters, returned) = FunctionSignature(function);
		return $"({string.Join(", ", parameters.Select((parameter, index) => $"arg{index}: {TypeName(parameter)}"))}) => {TypeName(returned)}";
	}

	private string ArrayName(IrType array) => array switch
	{
		{ IsBox: true } => $"({TypeName(array.ElementType())})[]",
		{ Element: Kind.Object, Reference.IsStruct: true } => $"{Named(array.Reference)}[]",
		{ Element: Kind.Object } => $"({Named(array.Reference!)} | null)[]",
		{ Element: Kind.Array } => $"({TypeName(array.ElementType())})[]",
		_ => ArrayName(array.Element),
	};

	/// <summary>A list is an array of its elements, whose type is in brackets when it is more than one word.</summary>
	private string ListName(IrType element)
	{
		var name = TypeName(element);
		return name.Contains(' ') ? $"({name})[]" : name + "[]";
	}

	private static string ArrayName(Kind element) => element switch
	{
		Kind.Char => "Uint16Array",
		Kind.Int => "Int32Array",
		Kind.Byte => "Uint8Array",
		Kind.UInt => "Uint32Array",
		Kind.Double => "Float64Array",
		Kind.Long => "BigInt64Array",
		Kind.String => "(string | null)[]",
		_ => "boolean[]",
	};

	protected override void Delegate(DelegateDecl declaration) =>
		Line($"export type {declaration.Identifier}{TypeParameters(declaration.TypeParameters)} = ({ParameterList(declaration.Parameters, ParameterText)}) => {TypeName(declaration.ReturnType)};");

	protected override void Class(ClassDecl declaration)
	{
		if (declaration.Kind == ClassKind.Interface)
		{
			Interface(declaration);
			return;
		}

		// An exception of the sources extends JavaScript's Error, which gives it its message.
		var extends = declaration.Base is { } extended ? " extends " + ReferenceText(extended) : declaration.IsException ? " extends Error" : "";
		var implements = declaration.Interfaces.Count > 0 ? " implements " + string.Join(", ", declaration.Interfaces.Select(ReferenceText)) : "";
		var typeParameters = TypeParameters(declaration.TypeParameters);
		Open($"export {(declaration.Kind == ClassKind.Abstract ? "abstract " : "")}class {declaration.Identifier}{typeParameters}{extends}{implements}");

		// A type with several constructors is made by one of its methods, which writes the fields that are readonly in C#.
		var isNamed = declaration.Constructors is [{ Name: not null }, ..];
		foreach (var field in declaration.Fields)
		{
			var isReadOnly = field.IsReadOnly && (field.IsStatic || !isNamed);
			var modifiers = (field.IsPrivate ? "private " : "") + (field.IsStatic ? "static " : "") + (field.IsOverride ? "override " : "") + (isReadOnly ? "readonly " : "");
			_named = field.Initializer is null ? [] : Names.Of([], field.Initializer);
			var value = field.Initializer is null ? Default(field.Type) : field.IsStatic ? StaticValue(field.Initializer) : Expression(field.Initializer);
			if (field.IsInternal)
				Line(Internal);
			Line(value is null ? $"{modifiers}{field.Identifier}!: {TypeName(field.Type)};" : $"{modifiers}{field.Identifier}: {TypeName(field.Type)} = {value};");
		}

		foreach (var constructor in declaration.Constructors)
		{
			Line();
			_named = Names.Of(constructor.Body);
			(_compared, _assigned) = Compared.Of(constructor.Body);
			if (constructor.Name is null)
			{
				Open($"constructor({Parameters(constructor.Parameters)})");
				Statements(constructor.Body);
				Close();
				continue;
			}

			var self = declaration.Identifier + (declaration.TypeParameters.Count == 0 ? "" : $"<{string.Join(", ", declaration.TypeParameters.Select(parameter => parameter.Name))}>");
			Open($"{constructor.Name}({Parameters(constructor.Parameters)}): {self}");
			_emptyReturn = "return this;";
			_inNamedConstructor = true;
			Statements(constructor.Body);
			_inNamedConstructor = false;
			_emptyReturn = "return;";
			if (constructor.Body is not [.., ReturnValue or Throw or ThrowValue])
				Line("return this;");
			Close();
		}

		foreach (var method in declaration.Methods.Where(method => !method.IsFunction))
		{
			// The Equals of a record that extends a record overrides the base's equals, which a comparison of two objects of the
			// base calls, so it tests the other's class first, as C#'s Equals(object) does before it calls it.
			var isDerivedEquals = method.Overrides == ObjectMember.EqualsOfType && declaration.ComparesClass && declaration.Base is not null;
			// Every base class has Object's toString in TypeScript, so a toString below one overrides it.
			var isToString = declaration.Base is not null && method is { Identifier: "toString", IsStatic: false, Parameters.Count: 0 };
			var modifiers = (method.IsPrivate ? "private " : "") + (method.IsStatic ? "static " : "") + (method.IsOverride || isDerivedEquals || isToString ? "override " : "") + (method.IsAbstract ? "abstract " : "")
				+ (method.IsGetter ? "get " : method.IsSetter ? "set " : "");
			Line();
			_named = method.IsAbstract ? [.. method.Parameters.Select(parameter => parameter.Identifier)] : Names.Of(method.Body);
			(_compared, _assigned) = Compared.Of(method.Body);
			_returns = method.ReturnType;
			if (isDerivedEquals)
				_named = [.. _named, method.Parameters[0].Identifier];
			var returns = method.IsSetter ? "" : ": " + TypeName(method.ReturnType);
			var name = method.Identifier + TypeParameters(method.TypeParameters);
			if (method.IsInternal)
				Line(Internal);
			if (method.IsAbstract)
			{
				Line($"{modifiers}{name}({Parameters(method.Parameters)}){returns};");
				continue;
			}

			Open($"{modifiers}{name}({Parameters(method.Parameters)}){returns}");
			if (isDerivedEquals)
			{
				var other = method.Parameters[0].Identifier;
				Open($"if ({other} !== null && !({other} instanceof {declaration.Identifier}))");
				Line("return false;");
				Close();
			}

			Statements(method.Body);
			Close();
		}

		if (declaration.IsValue || declaration.IsStruct || declaration.IsCloned)
			ValueMembers(declaration);
		Close();
		foreach (var function in declaration.Methods.Where(method => method.IsFunction))
			Function(declaration, function);
	}

	/// <summary>
	/// The value of a static field. A value that runs code is marked pure, because C# makes a static field only when its
	/// class is used. A bundler then drops a class that nothing uses, which it keeps for an unmarked value. The mark covers
	/// one call or one <c>new</c> and not its arguments, so a value that runs more is the result of one function.
	/// </summary>
	private string StaticValue(Expr value)
	{
		var text = Expression(value);
		return value switch
		{
			_ when IsConstant(value) => text,
			ArrayLiteral array when array.Elements.All(IsConstant) => text.StartsWith("new ", StringComparison.Ordinal) ? Pure(text) : text,
			NewArray array when IsConstant(array.Count) && text.StartsWith("new ", StringComparison.Ordinal) && !text.Contains(").", StringComparison.Ordinal) => Pure(text),
			New { Constructor: null } creation when creation.Arguments.All(IsConstant) => Pure(text),
			Call { Target: null, IsGetter: false } call when call.Arguments.All(IsConstant) => Pure(text),
			_ => Pure($"(() => {text})()"),
		};
	}

	/// <summary>
	/// A call or a <c>new</c> with the mark that lets a bundler drop it when nothing reads its value. It is in brackets,
	/// because tsc leaves out a comment that stands between the <c>=</c> of a field with a type and its value.
	/// </summary>
	private static string Pure(string call) => $"(/* @__PURE__ */ {call})";

	private static bool IsConstant(Expr value) => value is Literal or NullLiteral or Unary { Operand: Literal };

	/// <summary>
	/// A static method outside its class. tsc leaves it out of the declarations, because it is not public in C#.
	/// </summary>
	private void Function(ClassDecl declaration, MethodDecl method)
	{
		Line();
		_named = Names.Of(method.Body);
		(_compared, _assigned) = Compared.Of(method.Body);
		_returns = method.ReturnType;
		Line(Internal);
		Open($"export function {StaticName(declaration.Identifier, method.Identifier)}{TypeParameters(method.TypeParameters)}({Parameters(method.Parameters)}): {TypeName(method.ReturnType)}");
		Statements(method.Body);
		Close();
	}

	/// <summary>
	/// The members of a value type: <c>equals</c>, which compares the instance fields as C# compares a record's, and
	/// <c>copy</c>, which a with expression calls, and which copies the fields without running a constructor. A struct
	/// that is not readonly has <c>copy</c> only, which the output calls where C# copies it. A field that holds such a
	/// struct is copied too. Such a struct that a type parameter may hold has the getter of the mark of the feature
	/// struct_value, which tells it from another object.
	/// </summary>
	private void ValueMembers(ClassDecl declaration)
	{
		var fields = ValueFields(declaration);
		var name = declaration.Identifier;
		var extendsRecord = declaration.ComparesClass && declaration.Base is not null;
		if (declaration.IsValue && !declaration.Methods.Any(method => method.Overrides == ObjectMember.EqualsOfType))
		{
			// The first record of a hierarchy takes null, so a record's own Equals(T?) below it overrides its equals.
			var isRoot = declaration.ComparesClass && !extendsRecord;
			var tests = fields.Select(FieldEquals).ToList();
			if (extendsRecord)
				tests.Insert(0, "super.equals(other)");
			else if (isRoot)
				tests.InsertRange(0, ["other !== null", "this.constructor === other.constructor"]);
			Line();
			Open($"{(extendsRecord ? "override " : "")}equals({(tests.Count == 0 ? "_" : "")}other: {name}{(isRoot ? " | null" : "")}): boolean");
			Line($"return {(tests.Count == 0 ? "true" : string.Join(" && ", tests))};");
			Close();
		}

		var structs = fields.Where(HoldsStruct).Select(field => $"{field.Identifier}: this.{field.Identifier}.copy()").ToList();
		if (declaration.Interfaces.Any(implemented => implemented.Feature == Feature.StructValue))
		{
			Line();
			Open("get [StructValue.mark](): true");
			Line("return true;");
			Close();
		}

		Line();
		Open($"{(extendsRecord ? "override " : "")}copy(): {SelfType(declaration)}");
		Line($"return Object.assign(Object.create({name}.prototype) as {SelfType(declaration)}, this{(structs.Count == 0 ? "" : $", {{ {string.Join(", ", structs)} }}")});");
		Close();
	}

	private static string FieldEquals(FieldDecl field) => ValueEquals("this." + field.Identifier, "other." + field.Identifier, field.Type);

	/// <summary>Whether two values of a type are equal as C# compares a record's fields: a tuple, which is an array, by its elements.</summary>
	private static string ValueEquals(string mine, string other, IrType type) => type switch
	{
		{ Kind: Kind.Double } => $"({mine} === {other} || (Number.isNaN({mine}) && Number.isNaN({other})))",
		{ Kind: Kind.Object, Reference.IsValue: true, Nullable: false } => $"{mine}.equals({other})",
		{ Kind: Kind.Object, Reference.IsValue: true } => $"({mine} === null ? {other} === null : {other} !== null && {mine}.equals({other}))",
		{ Kind: Kind.Tuple, Nullable: false } => $"({string.Join(" && ", type.Elements!.Select((element, i) => ValueEquals($"{mine}[{i}]", $"{other}[{i}]", element)))})",
		{ Kind: Kind.Tuple } => $"({mine} === null ? {other} === null : {other} !== null && {ValueEquals(mine, other, type with { Nullable = false })})",
		_ => $"{mine} === {other}",
	};

	/// <summary>An interface: a getter is a property, which is readonly without a setter, and a method is its signature.</summary>
	private void Interface(ClassDecl declaration)
	{
		var extends = declaration.Interfaces.Count > 0 ? " extends " + string.Join(", ", declaration.Interfaces.Select(ReferenceText)) : "";
		Open($"export interface {declaration.Identifier}{TypeParameters(declaration.TypeParameters)}{extends}");
		foreach (var method in declaration.Methods.Where(method => !method.IsSetter))
		{
			if (method.IsGetter)
			{
				var isReadOnly = !declaration.Methods.Any(setter => setter.IsSetter && setter.Identifier == method.Identifier);
				Line($"{(isReadOnly ? "readonly " : "")}{method.Identifier}: {TypeName(method.ReturnType)};");
				continue;
			}

			_named = [.. method.Parameters.Select(parameter => parameter.Identifier)];
			Line($"{method.Identifier}{TypeParameters(method.TypeParameters)}({Parameters(method.Parameters)}): {TypeName(method.ReturnType)};");
		}

		Close();
	}

	/// <summary>The parameters of a body, where one the body never names is written with a leading _, which TypeScript allows.</summary>
	private string Parameters(IReadOnlyList<Parameter> parameters) =>
		ParameterList(parameters, parameter => (_named.Contains(parameter.Identifier) ? "" : "_") + ParameterText(parameter));

	private string ParameterText(Parameter parameter) => $"{parameter.Identifier}: {TypeName(parameter.Type)}";

	private static string? Default(IrType type) => type switch
	{
		{ Nullable: true } => "null",
		{ Kind: Kind.Long or Kind.ULong or Kind.BigInteger } => "0n",
		{ Kind: Kind.Int or Kind.UInt or Kind.Double or Kind.Char or Kind.Packed } => "0",
		{ Kind: Kind.Bool } => "false",
		_ => null,
	};

	protected override string EmptyReturn => _emptyReturn;

	/// <summary>A local is visible only to the statements after it in its list, so a block's locals are read or not by its own statements.</summary>
	protected override void Statements(IReadOnlyList<Stmt> statements)
	{
		var (unread, undeclared) = (_unreadDeclarations, _undeclared);
		(_unreadDeclarations, _undeclared) = (Names.Unread(statements, _named), [.. undeclared]);
		base.Statements(statements);
		(_unreadDeclarations, _undeclared) = (unread, undeclared);
	}

	/// <summary>
	/// A local the member never reads, or that the statements after it never read, is not declared, and a value that may do
	/// something is still evaluated.
	/// </summary>
	protected override void DeclareStatement(Declare declaration)
	{
		if (_named.Contains(declaration.Identifier) && !_unreadDeclarations.Contains(declaration))
		{
			_undeclared.Remove(declaration.Identifier);
			base.DeclareStatement(declaration);
			return;
		}

		_undeclared.Add(declaration.Identifier);
		if (declaration.Value is { } value && !Names.IsPure(value))
			Line(Expression(value) + ";");
	}

	/// <summary>
	/// An assignment statement of a local that is never read is not written, because the local is not declared, as a part
	/// of a span that an if assigns before its statement and the statement does not read. A value that may do something is
	/// still evaluated.
	/// </summary>
	protected override void EvaluateStatement(Evaluate evaluate)
	{
		if (evaluate.Expression is not Assign { Target: Name target, Value: var value } || !IsUnread(target))
			base.EvaluateStatement(evaluate);
		else if (!Names.IsPure(value))
			Line(Expression(value) + ";");
	}

	/// <summary>
	/// An assignment of a local that is never read is its value, because the local is not declared, as the value a switch
	/// expression holds when only its first arm reads it.
	/// </summary>
	protected override string AssignText(Assign assign) =>
		assign.Target is Name target && IsUnread(target) ? Expression(assign.Value)
		: assign is { Target: Element, Value: NullLiteral } ? $"{Expression(assign.Target)} = {WideNull(assign.Target.Type)}"
		: base.AssignText(assign);

	/// <summary>
	/// A null read as its local's or its element's type. TypeScript narrows a local or an element that is assigned null to
	/// null, and keeps that where a loop or a call assigns it again, so it types a later read of it as never.
	/// </summary>
	private string WideNull(IrType type) => $"null as {TypeName(type with { Nullable = true })}";

	private bool IsUnread(Name local) => !_named.Contains(local.Identifier) || _undeclared.Contains(local.Identifier);

	protected override string Declaration(Declare declaration) => declaration.Value is null
		? $"let {declaration.Identifier}: {TypeName(declaration.Type)}"
		: declaration.Value is NullLiteral && _assigned.Contains(declaration.Identifier)
			? $"let {declaration.Identifier}: {TypeName(declaration.Type)} = {WideNull(declaration.Type)}"
			: $"let {declaration.Identifier}: {TypeName(declaration.Type)} = {Expression(declaration.Value)}";

	protected override string ForDeclarations(IReadOnlyList<Declare> declarations) =>
		"let " + string.Join(", ", declarations.Select(declaration => $"{declaration.Identifier}: {TypeName(declaration.Type)} = {Expression(declaration.Value!)}"));

	protected override void Stack(StackAllocate allocation)
	{
		// The arena's array is read after the allocation, which may have replaced it with a longer one.
		var name = allocation.Identifier;
		var suffix = Suffix(allocation.Element);
		Line($"let {name}_n: number = {Expression(allocation.Count)};");
		Line($"let {name}_o: number = {StackName}.alloc{suffix}({name}_n);");
		Line($"let {name}_a: {ArrayName(allocation.Element)} = {StackName}.{suffix.ToLowerInvariant()};");
		Line($"const {name}_ma = {name}_a, {name}_mo = {name}_o;");
		Open("try");
		Statements(allocation.Body);
		Close(" finally {");
		Line($"\t{StackName}.free{suffix}({name}_ma, {name}_mo);");
		Line("}");
	}

	protected override string SequenceText(Sequence sequence) => $"({List([.. sequence.Effects, sequence.Value])})";

	/// <summary>An arrow function that throws, called at once, whose type is never.</summary>
	protected override string ThrowExprText(ThrowExpr thrown) => $"(() => {{ {ThrownText(thrown.Thrown)}; }})()";

	protected override string ThrowText(string message, TypeReference? error) => $"throw new {(error is null ? "Error" : ReferenceName(error))}({Quote(message)})";

	protected override string CatchTest(IrType type, string caught) => $"{caught} instanceof {ReferenceName(type.Reference!)}";

	/// <summary>A local function is an arrow function in a constant, which captures what a lambda does. One that nothing calls is not declared.</summary>
	protected override void LocalFunctionStatement(LocalFunction function)
	{
		if (_named.Contains(function.Identifier))
			Line($"const {function.Identifier} = {TypeParameters(function.TypeParameters)}{LambdaText(new Lambda(function.Parameters, function.ReturnType, function.Body, IrType.Void))};");
	}

	protected override string CharText(char value) => ((int)value).ToString(System.Globalization.CultureInfo.InvariantCulture);

	protected override string LongText(long value) => base.LongText(value) + "n";

	protected override string ULongText(ulong value) => value.ToString(System.Globalization.CultureInfo.InvariantCulture) + "n";

	protected override string BinaryText(Binary binary)
	{
		string? leftText = null;
		string? rightText = null;
		string Left() => leftText ??= Operand(binary.Left);
		string Right() => rightText ??= Operand(binary.Right);

		// A long is a bigint, which keeps every bit, so a result that C# wraps is wrapped to 64 bits, and a shift's count is a bigint.
		if (binary.Type.Kind == Kind.Long)
		{
			return binary.Op switch
			{
				BinaryOp.ShiftLeft => $"BigInt.asIntN(64, {Left()} << {Count(binary.Right)})",
				BinaryOp.ShiftRight => $"{Left()} >> {Count(binary.Right)}",
				BinaryOp.Add or BinaryOp.Subtract or BinaryOp.Multiply when binary.Wrap => $"BigInt.asIntN(64, {Left()} {Symbol(binary.Op)} {Right()})",
				_ => Infix(Left(), binary.Op, Right()),
			};
		}

		// A ulong is a bigint from 0 to 2^64, so a result that C# wraps is wrapped to 64 bits unsigned.
		if (binary.Type.Kind == Kind.ULong)
		{
			return binary.Op switch
			{
				BinaryOp.ShiftLeft => $"BigInt.asUintN(64, {Left()} << {Count(binary.Right)})",
				BinaryOp.ShiftRight => $"{Left()} >> {Count(binary.Right)}",
				BinaryOp.Add or BinaryOp.Subtract or BinaryOp.Multiply when binary.Wrap => $"BigInt.asUintN(64, {Left()} {Symbol(binary.Op)} {Right()})",
				_ => Infix(Left(), binary.Op, Right()),
			};
		}

		// A BigInteger is a bigint, whose division truncates as .NET's does. Its shift's count is not masked.
		if (binary.Type.Kind == Kind.BigInteger && binary.Op is BinaryOp.ShiftLeft or BinaryOp.ShiftRight)
			return $"{Left()} {Symbol(binary.Op)} {(binary.Right is Literal ? Right() + "n" : $"BigInt({Expression(binary.Right)})")}";

		// A uint is a number from 0 to 2^32, and the bitwise operators give an int, which >>> 0 reads as unsigned.
		if (binary.Type.Kind == Kind.UInt)
		{
			return binary.Op switch
			{
				BinaryOp.Multiply when binary.Wrap => $"Math.imul({Expression(binary.Left)}, {Expression(binary.Right)}) >>> 0",
				BinaryOp.Add or BinaryOp.Subtract when binary.Wrap => $"({Left()} {Symbol(binary.Op)} {Right()}) >>> 0",
				BinaryOp.ShiftLeft or BinaryOp.BitAnd or BinaryOp.BitOr or BinaryOp.BitXor => $"({Left()} {Symbol(binary.Op)} {Right()}) >>> 0",
				BinaryOp.ShiftRight => $"{Left()} >>> {Right()}",
				BinaryOp.Divide => $"Math.trunc({Left()} / {Right()})",
				_ => Infix(Left(), binary.Op, Right()),
			};
		}

		return binary.Op switch
		{
			BinaryOp.Multiply when binary.Wrap => $"Math.imul({Expression(binary.Left)}, {Expression(binary.Right)})",
			BinaryOp.Add or BinaryOp.Subtract when binary.Wrap => $"({Left()} {Symbol(binary.Op)} {Right()}) | 0",
			BinaryOp.Divide when binary.Type.Kind == Kind.Int => $"Math.trunc({Left()} / {Right()})",
			BinaryOp.Equal => $"{Widened(binary.Left, binary.Right) ?? Left()} === {Widened(binary.Right, binary.Left) ?? Right()}",
			BinaryOp.NotEqual => $"{Widened(binary.Left, binary.Right) ?? Left()} !== {Widened(binary.Right, binary.Left) ?? Right()}",
			_ => Infix(Left(), binary.Op, Right()),
		};
	}

	/// <summary>
	/// A member that is compared with a constant, read as its type, or null for another operand. TypeScript narrows a
	/// member to the constant it equals and keeps that through a call or a write that changes the member, so it refuses a
	/// later comparison of the member with another constant. A member that its method reads once only is written as it
	/// is.
	/// </summary>
	private string? Widened(Expr member, Expr other) =>
		other is Literal && Compared.Key(member) is { } key && _compared.Contains(key) ? $"({Expression(member)} as {TypeName(member.Type)})" : null;

	/// <summary>Finds the members that a body compares with a constant and reads again, and the locals that a loop or a function of it assigns.</summary>
	private sealed class Compared : Rewriter
	{
		private readonly HashSet<string> _constants = new(StringComparer.Ordinal);
		private readonly Dictionary<string, int> _reads = new(StringComparer.Ordinal);
		private readonly HashSet<string> _assigned = new(StringComparer.Ordinal);
		private int _repeats;

		public static (HashSet<string> Compared, HashSet<string> Assigned) Of(IReadOnlyList<Stmt> body)
		{
			var compared = new Compared();
			compared.Statements(body);
			return ([.. compared._constants.Where(key => compared._reads.GetValueOrDefault(key) > 1)], compared._assigned);
		}

		public override Expr Rewrite(Assign node)
		{
			if (node.Target is Name local && _repeats > 0)
				_assigned.Add(local.Identifier);
			return base.Rewrite(node);
		}

		public override Stmt Rewrite(WhileLoop node) => Repeated(() => base.Rewrite(node));

		public override Stmt Rewrite(DoLoop node) => Repeated(() => base.Rewrite(node));

		public override Stmt Rewrite(ForLoop node) => Repeated(() => base.Rewrite(node));

		public override Stmt Rewrite(ForEachLoop node) => Repeated(() => base.Rewrite(node));

		public override Stmt Rewrite(LocalFunction node) => Repeated(() => base.Rewrite(node));

		public override Expr Rewrite(Lambda node) => Repeated(() => base.Rewrite(node));

		/// <summary>Walks a loop or a function, whose assignments run after a read that the text has before them.</summary>
		private T Repeated<T>(Func<T> walk)
		{
			_repeats++;
			var walked = walk();
			_repeats--;
			return walked;
		}

		public override Expr Rewrite(FieldRef node)
		{
			Read(node);
			return base.Rewrite(node);
		}

		public override Expr Rewrite(Call node)
		{
			Read(node);
			return base.Rewrite(node);
		}

		private void Read(Expr member)
		{
			if (Key(member) is { } key)
				_reads[key] = _reads.GetValueOrDefault(key) + 1;
		}

		/// <summary>The text of a field or a getter of this, of a name or of another member, which TypeScript narrows, or null.</summary>
		public static string? Key(Expr expression) => expression switch
		{
			ThisRef => "this",
			Name name => name.Identifier,
			NonNull inner => Key(inner.Operand),
			FieldRef { Target: null } field => field.Owner.Name + "." + field.Field,
			FieldRef { Target: { } target } field => Key(target) is { } key ? key + "." + field.Field : null,
			Call { IsGetter: true, Target: null, IsFunction: false } getter => getter.Owner.Name + "." + getter.Method,
			Call { IsGetter: true, Target: { } target } getter => Key(target) is { } key ? key + "." + getter.Method : null,
			_ => null,
		};

		public override Expr Rewrite(Binary node)
		{
			if (node.Op is BinaryOp.Equal or BinaryOp.NotEqual)
			{
				Add(node.Left, node.Right);
				Add(node.Right, node.Left);
			}

			return base.Rewrite(node);
		}

		private void Add(Expr member, Expr other)
		{
			if (member is FieldRef or Call && other is Literal && Key(member) is { } key)
				_constants.Add(key);
		}
	}

	/// <summary>A shift's count of a long, a bigint of its low 6 bits.</summary>
	private string Count(Expr count) => count is Literal ? Masked(count, 63) + "n" : $"BigInt({Masked(count, 63)})";

	protected override string UnaryText(Unary unary) => unary switch
	{
		{ Op: UnaryOp.Negate, Wrap: true, Type.Kind: Kind.Long } => $"BigInt.asIntN(64, -{Operand(unary.Operand)})",
		{ Op: UnaryOp.Negate, Wrap: true } => $"(-{Operand(unary.Operand)}) | 0",
		{ Op: UnaryOp.BitNot, Type.Kind: Kind.UInt } => $"~{Operand(unary.Operand)} >>> 0",
		{ Op: UnaryOp.BitNot, Type.Kind: Kind.ULong } => $"BigInt.asUintN(64, ~{Operand(unary.Operand)})",
		_ => base.UnaryText(unary),
	};

	protected override string NewArrayText(NewArray creation) => creation.Type.Element switch
	{
		// A list's capacity, which a JavaScript array has no form of.
		_ when creation.Type.Kind == Kind.List => "[]",
		_ when creation.Type.IsBox && creation.Count is Literal { Value: 1 } => $"[{BoxZero(creation.Type.ElementType())}]",
		Kind.Array when creation.Type.ElementType() is { IsPrimitive: true } value => $"new Array<{TypeName(value)}>({Expression(creation.Count)}).fill({ZeroText(value.Kind)})",
		Kind.Array => $"new Array<{TypeName(creation.Type.ElementType())}>({Expression(creation.Count)}).fill(null)",
		Kind.Bool => $"new Array<boolean>({Expression(creation.Count)}).fill(false)",
		Kind.String => $"new Array<string | null>({Expression(creation.Count)}).fill(null)",
		Kind.Object when creation.Type.Reference!.IsStruct => $"Array.from({{ length: {Expression(creation.Count)} }}, (): {Named(creation.Type.Reference)} => new {Named(creation.Type.Reference)}())",
		Kind.Object => $"new Array<{Named(creation.Type.Reference!)} | null>({Expression(creation.Count)}).fill(null)",
		_ => $"new {ArrayName(creation.Type.Element)}({Expression(creation.Count)})",
	};

	/// <summary>What a new box of an out or ref value holds until it is written.</summary>
	private string BoxZero(IrType value) => value switch
	{
		{ Nullable: true } => "null",
		{ Kind: Kind.Object, Reference.IsStruct: true } => $"new {Named(value.Reference)}()",
		_ => ZeroText(value.Kind),
	};

	/// <summary>The zero of an int, a long, a double, a char or a bool, which a box of one holds until it is written.</summary>
	private static string ZeroText(Kind kind) => kind switch
	{
		Kind.Long or Kind.ULong or Kind.BigInteger => "0n",
		Kind.Bool => "false",
		_ => "0",
	};

	protected override string ArrayLiteralText(ArrayLiteral literal) => literal.Type.Kind switch
	{
		Kind.Map => $"new {TypeName(literal.Type with { Nullable = false })}()",
		Kind.Set => literal.Elements.Count == 0 ? $"new {TypeName(literal.Type with { Nullable = false })}()" : $"new {TypeName(literal.Type with { Nullable = false })}([{List(literal.Elements)}])",
		_ when literal.Type.Kind == Kind.List || literal.Type.Element is Kind.Bool or Kind.Object or Kind.String or Kind.Array => $"[{List(literal.Elements)}]",
		_ => $"new {ArrayName(literal.Type.Element)}([{List(literal.Elements)}])",
	};

	/// <summary>
	/// The operand of <c>slice()</c> or of a spread, which gives a list literal no type, so TypeScript widens each of its
	/// tuples to an array. A list literal of tuples is asserted its type there.
	/// </summary>
	private string Typed(Expr operand) => operand is ArrayLiteral { Type: { Kind: Kind.List } list } && list.ElementType().Kind == Kind.Tuple
		? $"({Expression(operand)} as {TypeName(list with { Nullable = false })})"
		: Operand(operand);

	// TypeScript types an empty array by its context, which the left of ?? narrowed to null does not give.
	protected override string CoalesceText(Coalesce coalesce) => coalesce.Right is ArrayLiteral { Elements.Count: 0, Type.Kind: Kind.List } empty
		? $"{Operand(coalesce.Left)} ?? ([] as {TypeName(empty.Type with { Nullable = false })})"
		: base.CoalesceText(coalesce);

	protected override string LengthText(Length length) =>
		length.Operand.Type.Kind is Kind.Map or Kind.Set ? Operand(length.Operand) + ".size" : base.LengthText(length);

	/// <summary>A loop over a map or a set, whose for-of gives each key and value of a map as an array of two.</summary>
	protected override string ForEachHeader(ForEachLoop loop) => loop.Over switch
	{
		Iterated.Keys => $"for (const {loop.Item!.Identifier} of {Operand(loop.Collection)}.keys())",
		Iterated.Values => $"for (const {loop.Item!.Identifier} of {Operand(loop.Collection)}.values())",
		Iterated.Entries => $"for (const [{loop.Item?.Identifier}{(loop.Value is null ? "" : ", " + loop.Value.Identifier)}] of {Expression(loop.Collection)})",
		_ => $"for (const {loop.Item!.Identifier} of {Expression(loop.Collection)})",
	};

	protected override string ThisCallText(ThisCall call) => $"this.{call.Constructor}({List(call.Arguments)})";

	/// <summary>
	/// A named constructor is a method, which the object runs after <c>new</c> made it and ran its base's constructor
	/// without arguments. So a base's named constructor is called as the base's method, after <c>super()</c> in a
	/// constructor, and in a named constructor a base's constructor without a name is not called again.
	/// </summary>
	protected override void BaseCallStatement(BaseCall call)
	{
		if (!_inNamedConstructor)
			Line(call.Constructor is null ? BaseCallText(call) + ";" : "super();");
		if (call.Constructor is { } name)
			Line($"super.{name}({List(call.Arguments)});");
	}

	/// <summary>A named constructor of an exception writes the message that <c>new</c> left empty.</summary>
	protected override string ExceptionCallText(ExceptionCall call) =>
		_inNamedConstructor ? $"this.message = {Expression(call.Message)}" : base.ExceptionCallText(call);

	protected override string TypeTestText(TypeTest test) =>
		test.Mark is { } mark ? MarkTest(test.Operand, mark) : $"{Operand(test.Operand)} instanceof {ReferenceName(test.Tested)}";

	/// <summary>
	/// The test of an interface, which TypeScript erases: the getter that each class that implements it has is true. A
	/// null, and an object of another class, has no such getter.
	/// </summary>
	private string MarkTest(Expr operand, string mark) => $"({Expression(operand)} as unknown as {{ readonly {mark}?: boolean }} | null)?.{mark} === true";

	// TypeScript narrows the operand to the class in the branch that the test takes, when the operand is a name or a
	// member. Another operand, as an element, is cast.
	protected override string TypeAsText(TypeAs test) => test.Mark is { } mark
		? $"{MarkTest(test.Operand, mark)} ? {Operand(test.Operand)} as unknown as {TypeName(test.Type with { Nullable = false })} : null"
		: Compared.Key(test.Operand) is null
			? $"{Operand(test.Operand)} instanceof {ReferenceName(test.Tested)} ? {Operand(test.Operand)} as {TypeName(test.Type with { Nullable = false })} : null"
			: $"{Operand(test.Operand)} instanceof {ReferenceName(test.Tested)} ? {Operand(test.Operand)} : null";

	protected override string CastText(Cast cast) => $"{Operand(cast.Operand)} as {TypeName(cast.Type)}";

	// Records of one hierarchy are compared by either's equals, whose parameter TypeScript types as its own record, so the
	// receiver is cast to the other's type, which the class it holds does not change.
	protected override string ValueEqualsText(ValueEquals equals) =>
		equals.Left.Type is { Kind: Kind.Object, Reference: { } mine } && equals.Right.Type is { Kind: Kind.Object, Reference: { } other } && mine.Name != other.Name
			? $"({Operand(equals.Left)} as {TypeName(equals.Right.Type with { Nullable = false })}).equals({Expression(equals.Right)})"
			: base.ValueEqualsText(equals);

	/// <summary>A template literal, in which a char is its unit, a bool is .NET's text and a string that is null is empty.</summary>
	protected override string ConcatText(Concat concat)
	{
		var text = new System.Text.StringBuilder("`");
		foreach (var (constant, value) in Pieces(concat))
		{
			if (constant is not null)
			{
				text.Append(Quote(constant)[1..^1].Replace("`", "\\`", StringComparison.Ordinal).Replace("$", "\\$", StringComparison.Ordinal));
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

		return text.Append('`').ToString();
	}

	protected override string NewText(New creation) => creation.Constructor is { } name
		? $"new {ReferenceText(creation.Owner)}().{name}({List(creation.Arguments)})"
		: base.NewText(creation);

	// bind and not an arrow, so the object is read once, where C# makes the delegate.
	protected override string MethodReferenceText(MethodReference reference) => reference.Target is { } target
		? $"{Operand(target)}.{reference.Method}.bind({Expression(target)})"
		: reference.IsFunction ? StaticName(Named(reference.Owner), reference.Method) : base.MethodReferenceText(reference);

	/// <summary>
	/// A dictionary whose values may be null, returned as one whose values are not, as C# returns it with <c>!</c>, is
	/// read as the method's type.
	/// </summary>
	protected override string ReturnText(Expr value) =>
		_returns is { Kind: Kind.Map } returns && value.Type.Kind == Kind.Map && value.Type.ValueType().Nullable && !returns.ValueType().Nullable
			? $"{Operand(value)} as unknown as {TypeName(returns)}"
			: base.ReturnText(value);

	protected override string LambdaText(Lambda lambda)
	{
		var emptyReturn = _emptyReturn;
		_emptyReturn = "return;";
		var returns = _returns;
		_returns = lambda.ReturnType;
		// An arrow function typed void returns no value, which an expression body would.
		var body = LambdaBody(lambda, out _, evaluates: false);
		_returns = returns;
		_emptyReturn = emptyReturn;
		// A parameter is read only in the function's own body, where another function of the member may read one of its name.
		// The body's locals and writes keep the member's names, because the member may read a local the function assigns.
		var own = Names.Of(lambda.Body, outer: _named);
		var parameters = ParameterList(lambda.Parameters, parameter => (own.Contains(parameter.Identifier) ? "" : "_") + ParameterText(parameter));
		return $"({parameters}): {TypeName(lambda.ReturnType)} => {body}";
	}

	protected override string NonFiniteText(double value) => double.IsNaN(value) ? "NaN" : value > 0 ? "Infinity" : "-Infinity";

	protected override string ConvertText(Convert conversion) => conversion.Conversion switch
	{
		Conversion.DoubleToInt or Conversion.DoubleToUInt => $"Math.trunc({Expression(conversion.Operand)})",
		Conversion.IntToChar => $"{Operand(conversion.Operand)} & 0xFFFF",
		Conversion.IntToSByte => $"{Operand(conversion.Operand)} << 24 >> 24",
		Conversion.IntToByte => $"{Operand(conversion.Operand)} & 0xFF",
		Conversion.IntToShort => $"{Operand(conversion.Operand)} << 16 >> 16",
		Conversion.IntToUShort => $"{Operand(conversion.Operand)} & 0xFFFF",
		Conversion.IntToLong or Conversion.UIntToLong => $"BigInt({Expression(conversion.Operand)})",
		Conversion.LongToInt => $"Number(BigInt.asIntN(32, {Expression(conversion.Operand)}))",
		Conversion.LongToUInt => $"Number(BigInt.asUintN(32, {Expression(conversion.Operand)}))",
		Conversion.LongToDouble => $"Number({Expression(conversion.Operand)})",
		Conversion.DoubleToLong => $"BigInt(Math.trunc({Expression(conversion.Operand)}))",
		Conversion.IntToUInt => $"{Operand(conversion.Operand)} >>> 0",
		Conversion.UIntToInt => $"{Operand(conversion.Operand)} | 0",
		Conversion.IntToULong => $"BigInt.asUintN(64, BigInt({Expression(conversion.Operand)}))",
		Conversion.LongToULong => $"BigInt.asUintN(64, {Expression(conversion.Operand)})",
		Conversion.ULongToLong => $"BigInt.asIntN(64, {Expression(conversion.Operand)})",
		Conversion.ULongToInt or Conversion.BigIntegerToInt => $"Number(BigInt.asIntN(32, {Expression(conversion.Operand)}))",
		Conversion.ULongToUInt => $"Number(BigInt.asUintN(32, {Expression(conversion.Operand)}))",
		Conversion.ULongToDouble => $"Number({Expression(conversion.Operand)})",
		Conversion.UIntToULong or Conversion.IntToBigInteger or Conversion.UIntToBigInteger => conversion.Operand is Literal { Value: int or uint } literal && !Expression(literal).StartsWith('-')
			? Expression(literal) + "n"
			: $"BigInt({Expression(conversion.Operand)})",
		_ => Expression(conversion.Operand),
	};

	protected override string TupleNewText(TupleNew tuple) => $"[{List(tuple.Elements)}]";

	protected override string TupleItemText(TupleItem item) => $"{Operand(item.Tuple)}[{item.Index}]";

	protected override string IntrinsicText(Intrinsic intrinsic)
	{
		var arguments = List(intrinsic.Arguments);
		return intrinsic.Function switch
		{
			IntrinsicKind.Fill when IsWhole(intrinsic.Arguments[0], intrinsic.Arguments[1], intrinsic.Arguments[2]) =>
				$"{Operand(intrinsic.Arguments[0])}.fill({Expression(intrinsic.Arguments[3])})",
			IntrinsicKind.Fill =>
				$"{Operand(intrinsic.Arguments[0])}.fill({Expression(intrinsic.Arguments[3])}, {Expression(intrinsic.Arguments[1])}, {End(intrinsic.Arguments[1], intrinsic.Arguments[2])})",
			IntrinsicKind.Copy or IntrinsicKind.CopyValue or IntrinsicKind.CopyValues or IntrinsicKind.Chars or IntrinsicKind.StringOf or IntrinsicKind.CharOf or IntrinsicKind.CharsOf
				or IntrinsicKind.TextOfEither or IntrinsicKind.CopyChars => $"{RuntimeName(intrinsic)}({arguments})",
			IntrinsicKind.EmptyArray when intrinsic.Type.Element == Kind.UInt => "new Uint32Array(0)",
			IntrinsicKind.EmptyArray => RuntimeName(intrinsic)!,
			IntrinsicKind.Clone => $"{Operand(intrinsic.Arguments[0])}.slice()",
			IntrinsicKind.CopyOfRange => $"{Operand(intrinsic.Arguments[0])}.slice({RangeOf(intrinsic)})",
			IntrinsicKind.Substring => $"{Operand(intrinsic.Arguments[0])}.substring({RangeOf(intrinsic)})",
			IntrinsicKind.Same => $"{Operand(intrinsic.Arguments[0])} === {Operand(intrinsic.Arguments[1])}",
			IntrinsicKind.Pack => $"{Operand(intrinsic.Arguments[0])} * {PackFactor} + {Operand(intrinsic.Arguments[1])}",
			IntrinsicKind.PackedOffset => $"Math.floor({arguments} / {PackFactor})",
			IntrinsicKind.ListToArray when intrinsic.Type.Element is Kind.Int or Kind.Byte or Kind.Double or Kind.Char => $"{ArrayName(intrinsic.Type.Element)}.from({arguments})",
			IntrinsicKind.ListToArray => $"{Typed(intrinsic.Arguments[0])}.slice()",
			IntrinsicKind.Spread => "..." + Typed(intrinsic.Arguments[0]),
			IntrinsicKind.ArrayAsList or IntrinsicKind.ListAsBaseList when ListViewIsTerm(intrinsic) => Operand(intrinsic.Arguments[0]),
			IntrinsicKind.ArrayAsList or IntrinsicKind.ListAsBaseList => $"{Operand(intrinsic.Arguments[0])} as unknown as {TypeName(intrinsic.Type)}",
			IntrinsicKind.ListSet => throw new InvalidOperationException("TypeScript writes an element of a list with []."),
			IntrinsicKind.NewGenericArray or IntrinsicKind.GenericArrayOf => throw new InvalidOperationException("TypeScript makes an array of a generic type with new."),
			IntrinsicKind.DictionaryGetValueOrDefault when intrinsic.Arguments[2] is NullLiteral => $"{RuntimeName(intrinsic)}({List(intrinsic.Arguments.Take(2).ToList())})",
			IntrinsicKind.DictionaryGet or IntrinsicKind.DictionaryTryGetValue or IntrinsicKind.DoubleParse or IntrinsicKind.DoubleTryParse or IntrinsicKind.DictionaryGetValueOrDefault
				or IntrinsicKind.IdentityHash or IntrinsicKind.Utf8Decode or IntrinsicKind.Utf8Encode or IntrinsicKind.Utf8EncodeInto or IntrinsicKind.Utf8ByteCount
				=> $"{RuntimeName(intrinsic)}({arguments})",
			IntrinsicKind.FloatRound => $"Math.fround({arguments})",
			IntrinsicKind.DictionaryValueCell => $"({RuntimeName(intrinsic)} as {TypeName(intrinsic.Type)})",
			IntrinsicKind.DoubleParsedCell => RuntimeName(intrinsic)!,
			IntrinsicKind.DictionaryCopy => $"new Map({Expression(intrinsic.Arguments[0])})",
			IntrinsicKind.DictionaryKeys => $"{Operand(intrinsic.Arguments[0])}.keys()",
			IntrinsicKind.DictionaryValues => $"{Operand(intrinsic.Arguments[0])}.values()",

			// A map spreads its entries, each an array of its key and its value, which is TypeScript's tuple.
			IntrinsicKind.DictionaryPairs => Operand(intrinsic.Arguments[0]),
			IntrinsicKind.OrderedDictionaryIndexOf or IntrinsicKind.OrderedDictionaryGetAt => $"{RuntimeName(intrinsic)}({arguments})",
			IntrinsicKind.DictionarySet => $"{Operand(intrinsic.Arguments[0])}.set({Expression(intrinsic.Arguments[1])}, {Expression(intrinsic.Arguments[2])})",
			IntrinsicKind.IsString => $"typeof {Operand(intrinsic.Arguments[0])} === \"string\"",
			IntrinsicKind.IsBool => $"typeof {Operand(intrinsic.Arguments[0])} === \"boolean\"",
			IntrinsicKind.IsDouble => $"typeof {Operand(intrinsic.Arguments[0])} === \"number\"",
			_ => $"{Operand(intrinsic.Arguments[0])} % {PackFactor}",
		};
	}

	/// <summary>
	/// An array is its list, and a list is a list of a base type of its elements. The type of an array of objects or strings,
	/// whose elements may be null, or of a typed array, is asserted to be the list's.
	/// </summary>
	protected override bool ListViewIsTerm(Intrinsic view) =>
		view.Function == IntrinsicKind.ListAsBaseList || TypeName(view.Arguments[0].Type with { Nullable = false }) == TypeName(view.Type with { Nullable = false });

	/// <summary>The identifiers a body reads, with those of its lambdas.</summary>
	private static class Names
	{
		/// <summary>
		/// The identifiers a body reads. The value of a local's declaration or of an assignment statement of a local is read
		/// only when the local is read, or when the value may do something, because the output writes no other. A local that
		/// <paramref name="outer"/> holds, which the member around a function's body reads, is read too.
		/// </summary>
		public static HashSet<string> Of(IReadOnlyList<Stmt> body, Expr? expression = null, IReadOnlySet<string>? outer = null)
		{
			var names = new Found();
			foreach (var statement in body)
				Add(statement, names);
			Add(expression, names);
			Resolve(names, local => outer?.Contains(local) == true);
			return [.. names];
		}

		/// <summary>
		/// The declarations of a list of statements whose local the statements after it never read, because no other statement
		/// can read it. A local of another list that <paramref name="outer"/> holds, which the member reads, reads the value of
		/// each assignment statement of it.
		/// </summary>
		public static HashSet<Declare> Unread(IReadOnlyList<Stmt> statements, IReadOnlySet<string> outer)
		{
			var unread = new HashSet<Declare>(ReferenceEqualityComparer.Instance);
			if (!statements.Any(statement => statement is Declare))
				return unread;
			var declared = statements.OfType<Declare>().Select(declaration => declaration.Identifier).ToHashSet(StringComparer.Ordinal);
			var names = new Found();
			for (var i = statements.Count - 1; i >= 0; i--)
			{
				if (statements[i] is Declare declaration)
				{
					Resolve(names, local => !declared.Contains(local) && outer.Contains(local));
					if (!names.Contains(declaration.Identifier))
						unread.Add(declaration);
				}

				Add(statements[i], names);
			}

			return unread;
		}

		/// <summary>Reads the pending values whose local is read, or is read outside the body, until no more are.</summary>
		private static void Resolve(Found names, Func<string, bool> readOutside)
		{
			for (var added = true; added;)
			{
				var read = names.Pending.Where(pending => names.Contains(pending.Local) || readOutside(pending.Local)).ToList();
				names.Pending.RemoveAll(read.Contains);
				added = read.Count > 0;
				foreach (var (_, value) in read)
					Add(value, names);
			}
		}

		/// <summary>The identifiers read so far, and the values of locals that are read only if their local is.</summary>
		private sealed class Found() : HashSet<string>(StringComparer.Ordinal)
		{
			public List<(string Local, Expr Value)> Pending { get; } = [];
		}

		/// <summary>A value of a local that is read only if the local is, or that is read now when it may do something.</summary>
		private static void AddValue(string local, Expr value, HashSet<string> names)
		{
			if (names is Found found && IsPure(value))
				found.Pending.Add((local, value));
			else
				Add(value, names);
		}

		/// <summary>Whether evaluating the expression in TypeScript does nothing but give its value.</summary>
		public static bool IsPure(Expr expression) => expression switch
		{
			Literal or NullLiteral or Name or ThisRef => true,
			NonNull nonNull => IsPure(nonNull.Operand),
			Unbox unbox => IsPure(unbox.Operand),
			TupleItem item => IsPure(item.Tuple),
			Binary binary => IsPure(binary.Left) && IsPure(binary.Right),
			Unary unary => IsPure(unary.Operand),
			Convert conversion => IsPure(conversion.Operand),
			Intrinsic { Function: IntrinsicKind.Pack or IntrinsicKind.PackedOffset or IntrinsicKind.PackedLength } intrinsic => intrinsic.Arguments.All(IsPure),
			_ => false,
		};

		private static void Add(Stmt? statement, HashSet<string> names)
		{
			switch (statement)
			{
				case Declare { Value: { } value } declaration:
					AddValue(declaration.Identifier, value, names);
					break;
				case Evaluate { Expression: Assign { Target: Name target, Value: var value } }:
					AddValue(target.Identifier, value, names);
					break;
				case Evaluate evaluate:
					Add(evaluate.Expression, names);
					break;
				case IfElse branch:
					Add(branch.Test, names);
					Add(branch.Then, names);
					Add(branch.Else, names);
					break;
				case WhileLoop loop:
					Add(loop.Test, names);
					Add(loop.Body, names);
					break;
				case DoLoop loop:
					Add(loop.Body, names);
					Add(loop.Test, names);
					break;
				case ForEachLoop loop:
					Add(loop.Collection, names);
					Add(loop.Body, names);
					break;
				case ForLoop loop:
					foreach (var declaration in loop.Declarations)
						Add(declaration.Value, names);
					AddAll(loop.Initializers, names);
					Add(loop.Test, names);
					AddAll(loop.Incrementors, names);
					Add(loop.Body, names);
					break;
				case ReturnValue returned:
					Add(returned.Value, names);
					break;
				case Block block:
					foreach (var inner in block.Statements)
						Add(inner, names);
					break;
				case StackAllocate allocation:
					Add(allocation.Count, names);
					foreach (var inner in allocation.Body)
						Add(inner, names);
					break;
				case ThisCall call:
					AddAll(call.Arguments, names);
					break;
				case BaseCall call:
					AddAll(call.Arguments, names);
					break;
				case ThrowValue thrown:
					Add(thrown.Value, names);
					break;
				case Rethrow rethrow:
					names.Add(rethrow.Identifier);
					break;
				case TryStatement attempt:
					foreach (var inner in attempt.Body.Concat(attempt.Catches.SelectMany(clause => clause.Body)).Concat(attempt.Finally ?? []))
						Add(inner, names);
					break;
				case ExceptionCall call:
					Add(call.Message, names);
					break;
				case LocalFunction function:
					foreach (var inner in function.Body)
						Add(inner, names);
					break;
			}
		}

		private static void AddAll(IEnumerable<Expr> expressions, HashSet<string> names)
		{
			foreach (var expression in expressions)
				Add(expression, names);
		}

		private static void Add(Expr? expression, HashSet<string> names)
		{
			switch (expression)
			{
				case Name name:
					names.Add(name.Identifier);
					break;
				case NonNull nonNull:
					Add(nonNull.Operand, names);
					break;
				case Unbox unbox:
					Add(unbox.Operand, names);
					break;
				case FieldRef field:
					Add(field.Target, names);
					break;
				case Binary binary:
					Add(binary.Left, names);
					Add(binary.Right, names);
					break;
				case Unary unary:
					Add(unary.Operand, names);
					break;
				case Step step:
					Add(step.Target, names);
					break;
				// TypeScript reads no local that is only assigned, and an assignment of a local that is never read is its value.
				case Assign { Target: Name } assign:
					Add(assign.Value, names);
					break;
				case Assign assign:
					Add(assign.Target, names);
					Add(assign.Value, names);
					break;
				case CompoundAssign assign:
					Add(assign.Target, names);
					Add(assign.Value, names);
					break;
				case Conditional conditional:
					Add(conditional.Test, names);
					Add(conditional.WhenTrue, names);
					Add(conditional.WhenFalse, names);
					break;
				case Concat concat:
					AddAll(concat.Parts, names);
					break;
				case Call call:
					Add(call.Target, names);
					AddAll(call.Arguments, names);
					break;
				case BoundCall call:
					foreach (var slot in call.Bindings[TargetKey].Slots)
						Add(slot == Binding.This ? call.Target : call.Arguments[slot], names);
					break;
				case Invoke invoke:
					Add(invoke.Delegate, names);
					AddAll(invoke.Arguments, names);
					break;
				case MethodReference reference:
					Add(reference.Target, names);
					break;
				case Lambda lambda:
					foreach (var statement in lambda.Body)
						Add(statement, names);
					break;
				case New creation:
					AddAll(creation.Arguments, names);
					break;
				// A list's capacity is not written, so a local that only it reads is not declared.
				case NewArray creation when creation.Type.Kind != Kind.List:
					Add(creation.Count, names);
					break;
				case ArrayLiteral literal:
					AddAll(literal.Elements, names);
					break;
				case Element element:
					Add(element.Array, names);
					Add(element.Index, names);
					break;
				case Length length:
					Add(length.Operand, names);
					break;
				case CharAt charAt:
					Add(charAt.Text, names);
					Add(charAt.Index, names);
					break;
				case Convert conversion:
					Add(conversion.Operand, names);
					break;
				case TypeTest test:
					Add(test.Operand, names);
					break;
				case TypeAs test:
					Add(test.Operand, names);
					break;
				case Cast cast:
					Add(cast.Operand, names);
					break;
				case Intrinsic intrinsic:
					AddAll(intrinsic.Arguments, names);
					break;
				case TupleNew tuple:
					AddAll(tuple.Elements, names);
					break;
				case TupleItem item:
					Add(item.Tuple, names);
					break;
				case Coalesce coalesce:
					Add(coalesce.Left, names);
					Add(coalesce.Right, names);
					break;
				case ValueEquals equals:
					Add(equals.Left, names);
					Add(equals.Right, names);
					break;
				case LocalCall call:
					names.Add(call.Function);
					AddAll(call.Arguments, names);
					break;
				case MessageOf message:
					Add(message.Exception, names);
					break;
				case ThrowExpr thrown:
					Add(thrown.Thrown, names);
					break;
				case Sequence sequence:
					AddAll(sequence.Effects, names);
					Add(sequence.Value, names);
					break;
			}
		}
	}
}
