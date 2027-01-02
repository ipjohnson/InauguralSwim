using System.Globalization;
using System.Text;

namespace InauguralSwim;

/// <summary>What the three emitters share: statements, and the expressions every target writes the same way.</summary>
internal abstract class Emitter
{
	/// <summary>A packed span is its offset times this plus its length. Both stay under 2^53, which a double holds.</summary>
	protected const string PackFactor = "67108864";

	// Names a file brings in from the runtimes and dart:math when it uses them. A Dart library brings them into all its parts.
	// RuntimeFunctionsTests holds the list to the files of the runtime.
	internal static readonly HashSet<string> RuntimeFunctions =
	[
		"arrayCopy", "arrayCopyBytes", "charOf", "chars", "charsOf", "clockTimestamp", "copyChars", "copyValue", "copyValues", "dictionaryAdd", "dictionaryGet",
		"dictionaryGetOrNull", "dictionaryGetValueOrDefault", "dictionaryPairs", "dictionaryRemove", "dictionaryTryAdd", "dictionaryTryGetValue", "dictionaryValueCell",
		"doubleParse", "doubleParseSpan", "doubleParsedCell", "doubleToInt64Bits", "doubleTryParse", "doubleTryParseSpan", "emptyF64", "emptyI32", "emptyI64",
		"emptyList", "emptyU16", "emptyU8", "floatRound", "hashSetAdd", "identityHash", "int64BitsToDouble", "listAddRange", "listReverse", "math",
		"orderedDictionaryGetAt", "orderedDictionaryIndexOf", "stack", "stackArena", "stringFromChars", "textOf", "utf8ByteCount", "utf8ByteCountOf",
		"utf8ByteCountOfChars", "utf8Decode", "utf8Encode", "utf8EncodeCharsInto", "utf8EncodeInto",
	];

	// The words Java or Dart reserves, which neither takes as a member's name.
	private static readonly HashSet<string> MemberKeywords =
	[
		"abstract", "assert", "bool", "boolean", "break", "byte", "case", "catch", "char", "class", "const", "continue", "default", "do", "double", "else", "enum",
		"extends", "false", "final", "finally", "float", "for", "goto", "if", "implements", "import", "in", "instanceof", "int", "interface", "is", "long",
		"native", "new", "null", "num", "package", "private", "protected", "public", "rethrow", "return", "short", "static", "strictfp", "super", "switch",
		"synchronized", "this", "throw", "throws", "transient", "true", "try", "var", "void", "volatile", "while", "with",
	];

	private readonly StringBuilder _text = new();
	private int _depth;
	private Module? _module;

	public string Emit(Module module)
	{
		_module = module;
		Header(module);
		foreach (var declaration in module.Delegates)
		{
			Line();
			Delegate(declaration);
		}

		foreach (var declaration in module.Classes)
		{
			Line();
			Class(declaration);
		}

		return Finish(_text.ToString());
	}

	/// <summary>The value of a return statement.</summary>
	protected virtual string ReturnText(Expr value) => Expression(value);

	/// <summary>The file's text as the target writes it, once every declaration is written.</summary>
	protected virtual string Finish(string text) => text;

	/// <summary>The target's name, which picks a call's <see cref="Binding"/> of a member with bindings.</summary>
	protected abstract string TargetName { get; }

	/// <summary>The lines above the declaration: what the file is, and its imports from <see cref="References"/> of the file.</summary>
	protected abstract void Header(Module module);

	protected abstract void Delegate(DelegateDecl declaration);

	protected abstract void Class(ClassDecl declaration);

	protected abstract string TypeName(IrType type);

	/// <summary>The name of a type the tree names: a type of the sources by its own, and a bound type of .NET by its binding for the target.</summary>
	protected string ReferenceName(TypeReference reference) => reference.Bound is { } bound ? bound[TargetName].Type : Named(reference);

	/// <summary>
	/// The name of a type of the sources as the file writes it: qualified by its unit, as <see cref="QualifiedName"/>
	/// gives it, when it is a type of another unit that <see cref="Module.IsQualified"/> names, and its name otherwise.
	/// </summary>
	protected string Named(TypeReference reference) => _module?.IsQualified(reference) == true ? QualifiedName(reference) : reference.Name;

	/// <summary>A type of another unit qualified by its unit, which the file imports so.</summary>
	protected abstract string QualifiedName(TypeReference reference);

	/// <summary>A type the tree names with its type arguments, as <c>Box&lt;T&gt;</c>.</summary>
	protected string ReferenceText(TypeReference reference) => ReferenceName(reference) + TypeArguments(reference.Arguments);

	/// <summary>Type arguments in angle brackets, or nothing when there are none.</summary>
	protected string TypeArguments(IReadOnlyList<IrType> arguments) =>
		arguments.Count == 0 ? "" : "<" + string.Join(", ", arguments.Select(TypeArgumentName)) + ">";

	/// <summary>A type as a type argument, which Java writes boxed.</summary>
	protected virtual string TypeArgumentName(IrType type) => TypeName(type);

	/// <summary>A class's name with its type parameters as its type arguments, as its own members name it.</summary>
	protected static string SelfType(ClassDecl declaration) => declaration.TypeParameters.Count == 0
		? declaration.Identifier
		: $"{declaration.Identifier}<{string.Join(", ", declaration.TypeParameters.Select(parameter => parameter.Name))}>";

	/// <summary>The type parameters of a declaration in angle brackets, each with the interface or the class it extends, or nothing.</summary>
	protected string TypeParameters(IReadOnlyList<TypeParameter> parameters) => parameters.Count == 0
		? ""
		: "<" + string.Join(", ", parameters.Select(parameter => parameter.Constraint is { } constraint ? $"{parameter.Name} extends {TypeName(constraint)}" : parameter.Name)) + ">";

	/// <summary>
	/// The parameters and the return type of <c>Func</c>, <c>Action</c>, <c>Predicate</c> or <c>Comparison</c>, from its
	/// type arguments.
	/// </summary>
	protected static (IReadOnlyList<IrType> Parameters, IrType Return) FunctionSignature(TypeReference function) => function.Name switch
	{
		"Func" => ([.. function.Arguments.Take(function.Arguments.Count - 1)], function.Arguments[^1]),
		"Action" => (function.Arguments, IrType.Void),
		"Predicate" => (function.Arguments, IrType.Bool),
		_ => ([function.Arguments[0], function.Arguments[0]], IrType.Int),
	};

	protected abstract string Declaration(Declare declaration);

	protected abstract void Stack(StackAllocate allocation);

	/// <summary>
	/// <c>throw</c> of an exception of .NET: of <paramref name="error"/>, a bound exception, or the target's error of throw
	/// when it is null.
	/// </summary>
	protected abstract string ThrowText(string message, TypeReference? error);

	/// <summary><c>throw;</c>, which throws the exception that the catch clause around it caught as <see cref="Rethrow.Identifier"/>.</summary>
	protected virtual string RethrowText(Rethrow rethrow) => $"throw {rethrow.Identifier}";

	/// <summary>
	/// The test of a catch clause of a type in a target that writes the clauses as one catch and an if chain, whose
	/// exception is <paramref name="caught"/>.
	/// </summary>
	protected virtual string CatchTest(IrType type, string caught) => throw new InvalidOperationException($"{GetType().Name} writes each catch clause.");

	/// <summary>The catch of a target that writes the clauses as one, which catches every exception as <paramref name="caught"/>.</summary>
	protected virtual string CatchAll(string caught) => $"catch ({caught})";

	/// <summary><c>: base(message)</c> of a class that extends .NET's <c>Exception</c>, as the first statement of its constructor.</summary>
	protected virtual string ExceptionCallText(ExceptionCall call) => $"super({Expression(call.Message)})";

	/// <summary>A local function, declared as a statement of its block.</summary>
	protected virtual void LocalFunctionStatement(LocalFunction function) =>
		throw new InvalidOperationException($"{GetType().Name} writes no local function, because a pass makes each a method.");

	protected abstract string CharText(char value);

	protected abstract string NewArrayText(NewArray creation);

	protected abstract string ConvertText(Convert conversion);

	protected abstract string IntrinsicText(Intrinsic intrinsic);

	/// <summary>Infinity, negative infinity or NaN, which no target writes as a number.</summary>
	protected abstract string NonFiniteText(double value);

	protected abstract string LambdaText(Lambda lambda);

	protected abstract string ArrayLiteralText(ArrayLiteral literal);

	/// <summary>Strings joined. <see cref="Pieces"/> gives the runs of constant text and the values between them.</summary>
	protected abstract string ConcatText(Concat concat);

	/// <summary>Whether <see cref="ConcatText"/> is one term, as a template literal or an interpolated string is.</summary>
	protected virtual bool ConcatIsTerm => true;

	/// <summary>
	/// <c>: this(...)</c> as the first statement of a constructor. A target without constructor calls never sees one,
	/// because <see cref="SplitConstructorCalls"/> takes it out.
	/// </summary>
	protected virtual string ThisCallText(ThisCall call) => throw new InvalidOperationException($"{GetType().Name} writes no constructor call.");

	/// <summary><c>: base(...)</c> as the first statement of a constructor.</summary>
	protected virtual string BaseCallText(BaseCall call) => $"super({List(call.Arguments)})";

	/// <summary>The statements of <c>: base(...)</c>, which a target that names the base's constructor writes otherwise.</summary>
	protected virtual void BaseCallStatement(BaseCall call) => Line(BaseCallText(call) + ";");

	/// <summary><c>x is T</c>, which is false for null.</summary>
	protected abstract string TypeTestText(TypeTest test);

	/// <summary><c>x as T</c>, the operand when it is a <c>T</c> and null otherwise.</summary>
	protected abstract string TypeAsText(TypeAs test);

	/// <summary><c>(T)x</c> to a type that derives from the operand's.</summary>
	protected abstract string CastText(Cast cast);

	/// <summary>A <c>return</c> without a value, which a constructor of TypeScript's writes as <c>return this</c>.</summary>
	protected virtual string EmptyReturn => "return;";

	protected void Line(string text = "")
	{
		if (text.Length > 0)
			_text.Append('\t', _depth).Append(text);
		_text.Append('\n');
	}

	protected void Open(string header)
	{
		Line(header.Length == 0 ? "{" : header + " {");
		_depth++;
	}

	protected void Close(string trailer = "")
	{
		_depth--;
		Line("}" + trailer);
	}

	/// <summary>A line that closes a block and opens the next, as <c>} else {</c>, one level out from the block's statements.</summary>
	protected void Reopen(string text)
	{
		_depth--;
		Line(text);
		_depth++;
	}

	/// <summary>
	/// A member's name as every target writes it: <c>Count</c> is <c>count</c>, and a word a target reserves takes a
	/// <c>_</c>, and so does a name the runtime brings into a Dart library, which a member of that name would hide in its class.
	/// </summary>
	internal static string Camel(string name)
	{
		var camel = char.ToLowerInvariant(name[0]) + name[1..];
		return MemberKeywords.Contains(camel) || RuntimeFunctions.Contains(camel) ? camel + "_" : camel;
	}

	/// <summary>
	/// The function of the feature double_parse that TypeScript and Dart call for a <see cref="IntrinsicKind.DoubleParse"/>
	/// or a <see cref="IntrinsicKind.DoubleTryParse"/>, of a string or of a span.
	/// </summary>
	protected static string DoubleParseFunction(Intrinsic intrinsic) =>
		(intrinsic.Function == IntrinsicKind.DoubleParse ? "doubleParse" : "doubleTryParse") + (intrinsic.Arguments[0].Type.Kind == Kind.String ? "" : "Span");

	/// <summary>
	/// The function of the feature encoding_utf8 that TypeScript and Dart call for an intrinsic of UTF-8, of a string or of
	/// an array of chars, and of a whole string where <see cref="IntrinsicKind.Utf8ByteCount"/> takes one argument. Null for
	/// another intrinsic.
	/// </summary>
	protected static string? Utf8Function(Intrinsic intrinsic) => intrinsic.Function switch
	{
		IntrinsicKind.Utf8Decode => "utf8Decode",
		IntrinsicKind.Utf8Encode => "utf8Encode",
		IntrinsicKind.Utf8EncodeInto => intrinsic.Arguments[0].Type.Kind == Kind.String ? "utf8EncodeInto" : "utf8EncodeCharsInto",
		IntrinsicKind.Utf8ByteCount when intrinsic.Arguments.Count == 1 => "utf8ByteCount",
		IntrinsicKind.Utf8ByteCount => intrinsic.Arguments[0].Type.Kind == Kind.String ? "utf8ByteCountOf" : "utf8ByteCountOfChars",
		_ => null,
	};

	protected static string Suffix(Kind element) => element switch
	{
		Kind.Char => "U16",
		Kind.Double => "F64",
		Kind.Long => "I64",
		Kind.Byte => "U8",
		_ => "I32",
	};

	protected virtual void Statements(IReadOnlyList<Stmt> statements)
	{
		foreach (var statement in statements)
			Statement(statement);
	}

	protected void Statement(Stmt statement)
	{
		switch (statement)
		{
			case Declare declaration:
				DeclareStatement(declaration);
				break;
			case Evaluate evaluate:
				EvaluateStatement(evaluate);
				break;
			case IfElse branch:
				Open($"if ({Expression(branch.Test)})");
				Body(branch.Then);
				var rest = branch.Else;
				while (rest is IfElse next)
				{
					_depth--;
					Line($"}} else if ({Expression(next.Test)}) {{");
					_depth++;
					Body(next.Then);
					rest = next.Else;
				}

				if (rest is not null)
				{
					_depth--;
					Line("} else {");
					_depth++;
					Body(rest);
				}

				Close();
				break;
			case WhileLoop loop:
				Open($"while ({Expression(loop.Test)})");
				Body(loop.Body);
				Close();
				break;
			case DoLoop loop:
				Open("do");
				Body(loop.Body);
				Close($" while ({Expression(loop.Test)});");
				break;
			case ForLoop loop:
				var first = loop.Declarations.Count > 0 ? ForDeclarations(loop.Declarations) : string.Join(", ", loop.Initializers.Select(Expression));
				var test = loop.Test is null ? "" : Expression(loop.Test);
				Open($"for ({first}; {test}; {string.Join(", ", loop.Incrementors.Select(Expression))})");
				Body(loop.Body);
				Close();
				break;
			case ForEachLoop loop:
				Open(ForEachHeader(loop));
				foreach (var line in ForEachLocals(loop))
					Line(line);
				Body(loop.Body);
				Close();
				break;
			case ReturnValue { Value: null }:
				Line(EmptyReturn);
				break;
			case ReturnValue { Value: { } value }:
				Line($"return {ReturnText(value)};");
				break;
			case BreakLoop:
				Line("break;");
				break;
			case ContinueLoop:
				Line("continue;");
				break;
			case Block block:
				Open("");
				Statements(block.Statements);
				Close();
				break;
			case Throw thrown:
				Line(ThrowText(thrown.Message, thrown.Error) + ";");
				break;
			case ThrowValue thrown:
				Line($"throw {Expression(thrown.Value)};");
				break;
			case Rethrow rethrow:
				Line(RethrowText(rethrow) + ";");
				break;
			case TryStatement attempt:
				Try(attempt);
				break;
			case LockStatement locked:
				Lock(locked);
				break;
			case ExceptionCall call:
				Line(ExceptionCallText(call) + ";");
				break;
			case LocalFunction function:
				LocalFunctionStatement(function);
				break;
			case StackAllocate allocation:
				Stack(allocation);
				break;
			case ThisCall call:
				Line(ThisCallText(call) + ";");
				break;
			case BaseCall call:
				BaseCallStatement(call);
				break;
		}
	}

	protected virtual void DeclareStatement(Declare declaration) => Line(Declaration(declaration) + ";");

	protected virtual void EvaluateStatement(Evaluate evaluate) => Line(Expression(evaluate.Expression) + ";");

	protected virtual string AssignText(Assign assign) => $"{Expression(assign.Target)} = {Expression(assign.Value)}";

	/// <summary>The header of a loop over a set or a dictionary, as <c>for (const k of m.keys())</c>.</summary>
	protected abstract string ForEachHeader(ForEachLoop loop);

	/// <summary>The statements that declare a loop's key and value from each pair, in a target whose header declares the pair.</summary>
	protected virtual IEnumerable<string> ForEachLocals(ForEachLoop loop) => [];

	/// <summary>
	/// <c>try</c> with one catch, which tests the exception against each clause's type in C#'s order and throws it again
	/// when none matches, and its <c>finally</c>. A clause with a name declares it as the exception of its type.
	/// </summary>
	protected virtual void Try(TryStatement attempt)
	{
		Open("try");
		Statements(attempt.Body);
		if (attempt.Catches.Count > 0)
		{
			Reopen($"}} {CatchAll(attempt.Caught)} {{");
			var opened = false;
			var caughtAll = false;
			foreach (var clause in attempt.Catches)
			{
				if (clause.Type is not { } type)
				{
					if (opened)
						Else();
					WriteClause(clause, null);
					caughtAll = true;
					break;
				}

				if (opened)
				{
					Reopen($"}} else if ({CatchTest(type, attempt.Caught)}) {{");
				}
				else
				{
					Open($"if ({CatchTest(type, attempt.Caught)})");
				}

				opened = true;
				WriteClause(clause, attempt.Caught);
			}

			if (opened && !caughtAll)
			{
				Else();
				Line(RethrowText(new Rethrow(attempt.Caught)) + ";");
			}

			if (opened)
				Close();
		}

		if (attempt.Finally is { } final)
		{
			Reopen("} finally {");
			Statements(final);
		}

		Close();

		void Else() => Reopen("} else {");

		void WriteClause(CatchClause clause, string? caught)
		{
			if (caught is not null && clause.Identifier != caught)
				DeclareStatement(new Declare(clause.Identifier, clause.Type!.Value, new Name(caught, clause.Type!.Value)));
			Statements(clause.Body);
		}
	}

	/// <summary>The locals a for statement declares, which C# gives one type.</summary>
	protected virtual string ForDeclarations(IReadOnlyList<Declare> declarations) =>
		TypeName(declarations[0].Type) + " " + string.Join(", ", declarations.Select(declaration => $"{declaration.Identifier} = {Expression(declaration.Value!)}"));

	protected string Expression(Expr expression) => expression switch
	{
		Literal literal => LiteralText(literal),
		NullLiteral => "null",
		NonNull nonNull => NonNullText(nonNull),
		Name name => name.Identifier,
		ThisRef => "this",
		BaseRef => "super",
		TypeTest test => TypeTestText(test),
		TypeAs test => TypeAsText(test),
		Cast cast => CastText(cast),
		FieldRef { Target: null } field => $"{Named(field.Owner)}.{field.Field}",
		FieldRef { Target: { } target } field => $"{Operand(target)}.{field.Field}",
		Binary binary => BinaryText(binary),
		Unary unary => UnaryText(unary),
		Step { Prefix: true } step => (step.Increment ? "++" : "--") + Expression(step.Target),
		Step step => Expression(step.Target) + (step.Increment ? "++" : "--"),
		Assign assign => AssignText(assign),
		CompoundAssign assign => $"{Expression(assign.Target)} {Symbol(assign.Op)}= {Expression(assign.Value)}",
		Conditional conditional => ConditionalText(conditional),
		Concat concat => ConcatText(concat),
		Call call => CallText(call),
		Unbox unbox => UnboxText(unbox),
		BoundCall call => BoundText(call),
		Invoke invoke => InvokeText(invoke),
		MethodReference reference => MethodReferenceText(reference),
		Lambda lambda => LambdaText(lambda),
		New creation => NewText(creation),
		NewArray creation => NewArrayText(creation),
		ArrayLiteral literal => ArrayLiteralText(literal),
		Element element => ElementText(element),
		Length length => LengthText(length),
		CharAt at => CharAtText(at),
		Convert conversion => ConvertText(conversion),
		Intrinsic intrinsic => IntrinsicText(intrinsic),
		TupleNew tuple => TupleNewText(tuple),
		TupleItem item => TupleItemText(item),
		Coalesce coalesce => CoalesceText(coalesce),
		ValueEquals equals => ValueEqualsText(equals),
		LocalCall call => $"{call.Function}({List(call.Arguments)})",
		MessageOf message => MessageText(message),
		ThrowExpr thrown => ThrowExprText(thrown),
		Atomic atomic => AtomicText(atomic),
		Sequence sequence => SequenceText(sequence),
		_ => throw new InvalidOperationException(expression.GetType().Name),
	};

	/// <summary>A comma expression. A target without <see cref="Profile.OutCells"/> never sees one, because only <see cref="OutsAsCells"/> makes it.</summary>
	protected virtual string SequenceText(Sequence sequence) => throw new InvalidOperationException($"{GetType().Name} writes no sequence.");

	/// <summary><c>Volatile</c> or <c>Interlocked</c> of a location. A target without threads never sees one, because <see cref="AtomicsAsPlain"/> writes it plainly.</summary>
	protected virtual string AtomicText(Atomic atomic) => throw new InvalidOperationException($"{GetType().Name} writes no atomic.");

	/// <summary><c>lock</c>. A target without threads never sees one, because <see cref="AtomicsAsPlain"/> writes its body.</summary>
	protected virtual void Lock(LockStatement locked) => throw new InvalidOperationException($"{GetType().Name} writes no lock.");

	protected virtual string ConditionalText(Conditional conditional) =>
		$"{Operand(conditional.Test)} ? {Operand(conditional.WhenTrue)} : {Operand(conditional.WhenFalse)}";

	/// <summary>A tuple a method returns. A target without tuples never sees one, because <see cref="TuplesAsClasses"/> makes it an object.</summary>
	protected virtual string TupleNewText(TupleNew tuple) => throw new InvalidOperationException($"{GetType().Name} writes no tuple.");

	protected virtual string TupleItemText(TupleItem item) => throw new InvalidOperationException($"{GetType().Name} writes no tuple.");

	/// <summary>
	/// <c>??</c>. A target without it sees only the one <see cref="CoalesceAsConditional"/> leaves, whose left is written once.
	/// </summary>
	protected virtual string CoalesceText(Coalesce coalesce) => $"{Operand(coalesce.Left)} ?? {Operand(coalesce.Right)}";

	/// <summary>The equality of two values of a value type, which calls the method <c>equals</c> that the target writes for it.</summary>
	protected virtual string ValueEqualsText(ValueEquals equals) => $"{Operand(equals.Left)}.equals({Expression(equals.Right)})";

	/// <summary>The <c>Message</c> of an exception of a class of the sources.</summary>
	protected virtual string MessageText(MessageOf message) => Operand(message.Exception) + ".message";

	/// <summary>A throw expression, which Dart writes as its own <c>throw</c> and a target without one as a call that throws.</summary>
	protected virtual string ThrowExprText(ThrowExpr thrown) => ThrownText(thrown.Thrown);

	/// <summary>The throw of a <see cref="ThrowExpr"/>, without its semicolon.</summary>
	protected string ThrownText(Stmt thrown) => thrown switch
	{
		Throw error => ThrowText(error.Message, error.Error),
		ThrowValue value => $"throw {Expression(value.Value)}",
		_ => throw new InvalidOperationException(thrown.GetType().Name),
	};

	/// <summary>An expression inside another, in brackets unless it is one term.</summary>
	protected string Operand(Expr expression)
	{
		if (expression is Unbox unbox)
			return UnboxOperand(unbox);
		var text = Expression(expression);
		var isTerm = expression is Name or ThisRef or BaseRef or FieldRef or Call or Invoke or Element or Length or CharAt or NullLiteral or NonNull
			|| (expression is Literal && !text.StartsWith('-'))
			|| (expression is MethodReference && !text.Contains(' '))
			|| (expression is BoundCall call && call.Bindings[TargetName].IsTerm)
			|| expression is Intrinsic { Function: IntrinsicKind.Chars or IntrinsicKind.Clone or IntrinsicKind.CopyOfRange or IntrinsicKind.Substring or IntrinsicKind.DictionaryValueCell or IntrinsicKind.DoubleParsedCell }
			|| (expression is Intrinsic { Function: IntrinsicKind.EmptyArray } && !text.Contains(' '))
			|| (expression is Intrinsic { Function: IntrinsicKind.ArrayAsList or IntrinsicKind.ListAsBaseList } view && ListViewIsTerm(view))
			|| (expression is Concat && ConcatIsTerm)
			|| expression is TupleNew or TupleItem or LocalCall or MessageOf or Sequence;
		return isTerm ? text : $"({text})";
	}

	/// <summary>Whether a target writes an array as a list, or a list as a list of a base type, as a term: its operand or a call.</summary>
	protected virtual bool ListViewIsTerm(Intrinsic view) => true;

	protected string List(IReadOnlyList<Expr> arguments) => string.Join(", ", arguments.Select(Expression));

	/// <summary>
	/// The start and the end of the run of <see cref="IntrinsicKind.CopyOfRange"/> or <see cref="IntrinsicKind.Substring"/>,
	/// from its offset and its length.
	/// </summary>
	protected string RangeOf(Intrinsic copy) => $"{Expression(copy.Arguments[1])}, {End(copy.Arguments[1], copy.Arguments[2])}";

	protected virtual string LiteralText(Literal literal) => literal.Value switch
	{
		int value => value.ToString(CultureInfo.InvariantCulture),
		long value => LongText(value),
		uint value => UIntText(value),
		ulong value => ULongText(value),
		double value => double.IsFinite(value) ? DoubleText(value) : NonFiniteText(value),
		bool value => value ? "true" : "false",
		char value => CharText(value),
		string value => Quote(value),
		_ => throw new InvalidOperationException(literal.Value.GetType().Name),
	};

	/// <summary>
	/// The parts of strings joined, with each run of constants as its text, which is .NET's text of each: a bool is
	/// <c>True</c> or <c>False</c>, and null is empty. A run whose text is empty is left out.
	/// </summary>
	protected static List<(string? Text, Expr? Value)> Pieces(Concat concat)
	{
		var pieces = new List<(string? Text, Expr? Value)>();
		var text = new StringBuilder();
		foreach (var part in concat.Parts)
		{
			var constant = part switch
			{
				Literal { Value: string value } => value,
				Literal { Value: char value } => value.ToString(),
				Literal { Value: int value } => value.ToString(CultureInfo.InvariantCulture),
				Literal { Value: bool value } => value ? "True" : "False",
				NullLiteral => "",
				_ => null,
			};
			if (constant is not null)
			{
				text.Append(constant);
				continue;
			}

			if (text.Length > 0)
				pieces.Add((text.ToString(), null));
			text.Clear();
			pieces.Add((null, part));
		}

		if (text.Length > 0)
			pieces.Add((text.ToString(), null));
		return pieces;
	}

	protected virtual string LongText(long value) => value.ToString(CultureInfo.InvariantCulture);

	protected virtual string UIntText(uint value) => value.ToString(CultureInfo.InvariantCulture);

	/// <summary>A ulong, which Dart and Java hold as a long of the same bits.</summary>
	protected virtual string ULongText(ulong value) => LongText(unchecked((long)value));

	/// <summary>A shift's count as C# takes it, the low bits under the width of the shifted value, for a target that does not mask it itself.</summary>
	protected string Masked(Expr count, int mask) =>
		count is Literal { Value: int value } ? (value & mask).ToString(CultureInfo.InvariantCulture) : $"{Operand(count)} & {mask}";

	/// <summary>The instance fields of a value type, which its equality compares and its copy copies.</summary>
	protected static List<FieldDecl> ValueFields(ClassDecl declaration) => [.. declaration.Fields.Where(field => !field.IsStatic)];

	/// <summary>Whether a field holds a struct that is not readonly, which a copy of the object around it copies too.</summary>
	protected static bool HoldsStruct(FieldDecl field) => !field.IsStatic && field.Type is { Kind: Kind.Object, Reference.IsStruct: true };

	protected static string DoubleText(double value)
	{
		var text = value.ToString("R", CultureInfo.InvariantCulture);
		return text.Contains('.') || text.Contains('E') ? text : text + ".0";
	}

	/// <summary>A string literal with the escapes all three targets read alike.</summary>
	protected virtual string Quote(string value)
	{
		var text = new StringBuilder("\"");
		foreach (var c in value)
		{
			switch (c)
			{
				case '"':
					text.Append("\\\"");
					break;
				case '\\':
					text.Append("\\\\");
					break;
				case '\n':
					text.Append("\\n");
					break;
				case '\r':
					text.Append("\\r");
					break;
				case '\t':
					text.Append("\\t");
					break;
				case '$':
					text.Append(DollarText);
					break;
				default:
					if (c is < ' ' or > '~')
						text.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
					else
						text.Append(c);
					break;
			}
		}

		return text.Append('"').ToString();
	}

	protected virtual string DollarText => "$";

	protected virtual string BinaryText(Binary binary) => Infix(Operand(binary.Left), binary.Op, Operand(binary.Right));

	/// <summary>A binary operator between operands already written, so an override writes each operand once.</summary>
	protected string Infix(string left, BinaryOp op, string right) => $"{left} {Symbol(op)} {right}";

	protected virtual string UnaryText(Unary unary) => unary.Op switch
	{
		UnaryOp.Negate => "-" + Operand(unary.Operand),
		UnaryOp.Not => "!" + Operand(unary.Operand),
		_ => "~" + Operand(unary.Operand),
	};

	protected virtual string CallText(Call call)
	{
		var target = call.Target is null ? Named(call.Owner) : Operand(call.Target);
		return call.IsGetter ? $"{target}.{call.Method}" : $"{target}.{call.Method}{TypeArguments(call.TypeArguments)}({List(call.Arguments)})";
	}

	/// <summary>A value that C# holds where a type parameter is, which only Java holds boxed.</summary>
	protected virtual string UnboxText(Unbox unbox) => Expression(unbox.Operand);

	/// <summary>Such a value inside another expression.</summary>
	protected virtual string UnboxOperand(Unbox unbox) => Operand(unbox.Operand);

	/// <summary>A call of a member with a binding: the target's template, with each value in brackets unless it is a term or fills an argument.</summary>
	private string BoundText(BoundCall call)
	{
		var text = new StringBuilder();
		foreach (var segment in call.Bindings[TargetName].Segments)
		{
			if (segment.Slot is not { } slot)
			{
				text.Append(segment.Text);
				continue;
			}

			var value = slot == Binding.This ? call.Target! : call.Arguments[slot];
			text.Append(segment.IsWhole ? Expression(value) : Operand(value));
		}

		return text.ToString();
	}

	protected virtual string InvokeText(Invoke invoke) => $"{Operand(invoke.Delegate)}({List(invoke.Arguments)})";

	protected virtual string MethodReferenceText(MethodReference reference) =>
		$"{(reference.Target is null ? Named(reference.Owner) : Operand(reference.Target))}.{reference.Method}";

	protected virtual string NonNullText(NonNull nonNull) => Operand(nonNull.Operand) + "!";

	protected virtual string NewText(New creation) => $"new {ReferenceText(creation.Owner)}({List(creation.Arguments)})";

	protected virtual string LengthText(Length length) => Operand(length.Operand) + ".length";

	/// <summary>An element of an array or of a list.</summary>
	protected virtual string ElementText(Element element) => $"{Operand(element.Array)}[{Expression(element.Index)}]";

	protected virtual string CharAtText(CharAt at) => $"{Operand(at.Text)}.charCodeAt({Expression(at.Index)})";

	protected static string Symbol(BinaryOp op) => op switch
	{
		BinaryOp.Add => "+",
		BinaryOp.Subtract => "-",
		BinaryOp.Multiply => "*",
		BinaryOp.Divide => "/",
		BinaryOp.Remainder => "%",
		BinaryOp.ShiftLeft => "<<",
		BinaryOp.ShiftRight => ">>",
		BinaryOp.BitAnd => "&",
		BinaryOp.BitOr => "|",
		BinaryOp.BitXor => "^",
		BinaryOp.And => "&&",
		BinaryOp.Or => "||",
		BinaryOp.Equal => "==",
		BinaryOp.NotEqual => "!=",
		BinaryOp.Less => "<",
		BinaryOp.LessOrEqual => "<=",
		BinaryOp.Greater => ">",
		_ => ">=",
	};

	protected string ParameterList(IReadOnlyList<Parameter> parameters, Func<Parameter, string> one) => string.Join(", ", parameters.Select(one));

	/// <summary>The end of a run of an array, its offset plus its length. Both have no side effect, as the front end holds.</summary>
	/// <summary>The end of a run, its offset plus its count. A count of <c>end - offset</c>, as a range's, gives <c>end</c>.</summary>
	protected string End(Expr offset, Expr count) => count switch
	{
		_ when offset is Literal { Value: 0 } => Expression(count),
		Binary { Op: BinaryOp.Subtract, Left: var end, Right: var start } when start == offset => Expression(end),
		_ => Expression(new Binary(BinaryOp.Add, offset, count, false, IrType.Int)),
	};

	/// <summary>Whether a run is its whole array, as in <c>Array.Fill(a, v)</c>.</summary>
	protected static bool IsWhole(Expr array, Expr offset, Expr count) => offset is Literal { Value: 0 } && count is Length { Operand: var of } && of == array;

	/// <summary>
	/// The body of a lambda: its expression when it is one statement that returns or evaluates one, and otherwise its
	/// statements in braces, indented one level under the line that holds the lambda. With <paramref name="evaluates"/>
	/// false, an expression that the lambda evaluates and does not return is a statement in braces too.
	/// </summary>
	protected string LambdaBody(Lambda lambda, out bool isExpression, bool evaluates = true)
	{
		isExpression = lambda.Body is [ReturnValue { Value: not null }] || (evaluates && lambda.Body is [Evaluate]);
		if (lambda.Body is [ReturnValue { Value: { } value }])
			return ReturnText(value);
		if (evaluates && lambda.Body is [Evaluate evaluate])
			return Expression(evaluate.Expression);
		var start = _text.Length;
		_depth++;
		Statements(lambda.Body);
		_depth--;
		var inner = _text.ToString(start, _text.Length - start);
		_text.Length = start;
		return "{\n" + inner + new string('\t', _depth) + "}";
	}

	private void Body(Stmt statement)
	{
		if (statement is Block block)
			Statements(block.Statements);
		else
			Statement(statement);
	}
}
