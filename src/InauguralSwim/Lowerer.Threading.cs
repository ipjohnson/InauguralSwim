using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace InauguralSwim;

/// <summary>
/// The front end's part for <c>Volatile</c>, <c>Interlocked</c> and <c>lock</c>, which it lowers to an <see cref="Atomic"/>
/// and a <see cref="LockStatement"/> that keep C#'s meaning. <see cref="AtomicsAsPlain"/> writes both plainly for a target
/// whose code runs on one thread, and a target with threads writes them in its own synchronization.
/// docs/subset/threading.md gives the lowering of each.
/// </summary>
internal sealed partial class Lowerer
{
	/// <summary>
	/// <c>Volatile.Read</c> and <c>Write</c>, and <c>Interlocked.Read</c>, <c>Exchange</c>, <c>CompareExchange</c>,
	/// <c>Increment</c>, <c>Decrement</c> and <c>Add</c>, of a field or an element of an array, as an <see cref="Atomic"/>,
	/// or null for a call of another type. The location is a field of <c>this</c> or a static field, so Java's getter and
	/// setter read no local, an element of an array of one dimension, or a ref parameter, which is the element of its
	/// array. Its value is an int or a long, a reference, or a bool or a double for Volatile. Anything else is refused with
	/// the rule <c>call</c>.
	/// </summary>
	private Expr? LowerAtomic(InvocationExpressionSyntax invocation, IMethodSymbol method)
	{
		if (method.ContainingType is not { Name: "Volatile" or "Interlocked", Arity: 0, ContainingType: null } type || !IsSystemThreading(type))
			return null;
		AtomicOp? op = (type.Name, method.Name) switch
		{
			("Volatile", "Read") or ("Interlocked", "Read") => AtomicOp.Read,
			("Volatile", "Write") => AtomicOp.Write,
			("Interlocked", "Exchange") => AtomicOp.Exchange,
			("Interlocked", "CompareExchange") => AtomicOp.CompareExchange,
			("Interlocked", "Increment" or "Decrement" or "Add") => AtomicOp.Add,
			_ => null,
		};
		var arguments = invocation.ArgumentList.Arguments;
		var name = $"{type.Name}.{method.Name}";
		if (op is not { } atomic || method.Parameters is not [{ RefKind: RefKind.Ref or RefKind.RefReadOnlyParameter or RefKind.In, Type: var held }, ..])
		{
			Report(invocation, "call", $"{name} has no lowering. Volatile.Read and Write and Interlocked.Read, Exchange, CompareExchange, Increment, Decrement and Add are lowered.");
			return Zero;
		}

		var isNumber = held.SpecialType is SpecialType.System_Int32 or SpecialType.System_Int64;
		var takes = isNumber || (held.IsReferenceType && atomic != AtomicOp.Add)
			|| (held.SpecialType is SpecialType.System_Boolean or SpecialType.System_Double && type.Name == "Volatile");
		if (!takes)
		{
			Report(invocation, "call", $"{name} of {held.ToDisplayString()} has no lowering. Volatile takes an int, a long, a bool, a double or a reference, and Interlocked an int, a long or a reference.");
			return Zero;
		}

		if (arguments.Count != method.Parameters.Length || arguments.Any(argument => argument.NameColon is not null))
		{
			Report(invocation, "call", $"{name} takes its arguments in order, without names.");
			return Zero;
		}

		if (AtomicLocation(arguments[0].Expression) is not { } location)
			return Zero;
		List<Expr> values = [.. arguments.Skip(1).Select((argument, index) => Widen(LowerCopy(argument.Expression), method.Parameters[index + 1].Type, argument.Expression))];
		if (method.Name is "Increment" or "Decrement")
		{
			var one = method.Name == "Increment" ? 1 : -1;
			values.Add(location.Type.Kind == Kind.Long ? new Literal((long)one, IrType.Long) : new Literal(one, IrType.Int));
		}

		return new Atomic(atomic, location, values, atomic == AtomicOp.Write ? IrType.Void : location.Type);
	}

	/// <summary>
	/// The location of Volatile or Interlocked: a field of <c>this</c>, a static field, an element of an array of one
	/// dimension, or a ref parameter of the method, which is the element of its array of one, or null after a refusal of
	/// another.
	/// </summary>
	private Expr? AtomicLocation(ExpressionSyntax syntax)
	{
		var unwrapped = Unwrap(syntax);
		var symbol = _model.GetSymbolInfo(unwrapped).Symbol;
		var isPlace = symbol switch
		{
			IFieldSymbol { IsStatic: true } => true,
			IFieldSymbol => unwrapped is IdentifierNameSyntax or MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax },
			IParameterSymbol { RefKind: RefKind.Ref } => unwrapped is IdentifierNameSyntax,
			_ => unwrapped is ElementAccessExpressionSyntax { ArgumentList.Arguments: [_] } element && _model.GetTypeInfo(element.Expression).Type is IArrayTypeSymbol { Rank: 1 },
		};
		if (!isPlace)
		{
			Report(syntax, "call", "The location of Volatile or Interlocked is a field of this, a static field, an element of an array or a ref parameter, which Java's synchronized code reads without a local.");
			return null;
		}

		var location = LowerValue(unwrapped);
		location = location is NonNull nonNull ? nonNull.Operand : location;
		if (symbol is IParameterSymbol && location is not Element)
		{
			Report(syntax, "call", "A ref parameter is the location of Volatile or Interlocked when it is the element of an array of one, as a ref parameter of a reference, an int or a long is.");
			return null;
		}

		return location;
	}

	/// <summary>
	/// <c>lock (x) { }</c> of an object, as a <see cref="LockStatement"/> of the object and the body. A value of a type
	/// parameter is refused, because the output may hold a number there.
	/// </summary>
	private void LowerLock(LockStatementSyntax locked, List<Stmt> into)
	{
		var type = _model.GetTypeInfo(locked.Expression).Type;
		if (type is null || !type.IsReferenceType || type.TypeKind == TypeKind.TypeParameter)
		{
			Report(locked.Expression, "statement", "lock takes an object of a class, such as a Lock.");
			return;
		}

		into.Add(new LockStatement(LowerValue(locked.Expression), Statements(locked.Statement)));
	}
}
