namespace InauguralSwim;

/// <summary>
/// Names the overloads of methods that <paramref name="renames"/> gives, by their owner, name and
/// <see cref="MethodDecl.Signature"/>, in their declarations and in each <see cref="Call"/> and
/// <see cref="MethodReference"/> of one. The name is the method's and its signature's words, such as <c>ScaleInt</c>.
/// </summary>
internal sealed class MethodNamer(Func<(string Unit, string Type), string, IReadOnlyList<string>?, bool> renames) : Rewriter
{
	private string _unit = "";

	public static string Of(string method, IReadOnlyList<string>? signature) => method + string.Concat(signature ?? []);

	// The output writes a method in camel case, so two names that differ only in their first letter are one.
	public static string Key(string name) => name.Length == 0 ? name : char.ToLowerInvariant(name[0]) + name[1..];

	/// <summary>
	/// The family of each class: the classes and interfaces joined by extending and implementing, by the unit and the name
	/// of one of them.
	/// </summary>
	public static Func<(string Unit, string Name), (string Unit, string Name)> Families(IReadOnlyList<(string Unit, ClassDecl Declaration)> classes)
	{
		var parent = new Dictionary<(string Unit, string Name), (string Unit, string Name)>();
		(string Unit, string Name) Find((string Unit, string Name) type)
		{
			while (parent.TryGetValue(type, out var up) && up != type)
				type = up;
			return type;
		}

		foreach (var (unit, declaration) in classes)
		{
			foreach (var related in declaration.Interfaces.Append(declaration.Base).OfType<TypeReference>())
			{
				var (one, other) = (Find((unit, declaration.Identifier)), Find((related.Unit, related.Name)));
				if (one != other)
					parent[one] = other;
			}
		}

		return Find;
	}

	public override LoweredUnit Rewrite(LoweredUnit unit)
	{
		_unit = unit.Unit;
		return base.Rewrite(unit);
	}

	public override ClassDecl Rewrite(ClassDecl declaration)
	{
		var rewritten = base.Rewrite(declaration);
		return rewritten with
		{
			Methods =
			[
				.. rewritten.Methods.Select(method => !method.IsGetter && !method.IsSetter && method.Overrides == ObjectMember.None
					&& renames((_unit, declaration.Identifier), method.Identifier, method.Signature)
					? method with { Identifier = Of(method.Identifier, method.Signature) }
					: method),
			],
		};
	}

	public override Expr Rewrite(Call node) =>
		base.Rewrite(!node.IsGetter && renames((node.Owner.Unit, node.Owner.Name), node.Method, node.Signature) ? node with { Method = Of(node.Method, node.Signature) } : node);

	public override Expr Rewrite(MethodReference node) =>
		base.Rewrite(renames((node.Owner.Unit, node.Owner.Name), node.Method, node.Signature) ? node with { Method = Of(node.Method, node.Signature) } : node);
}
