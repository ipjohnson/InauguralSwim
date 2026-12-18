namespace InauguralSwim;

/// <summary>
/// Names each overload of a method, for a target without overloads, and each <see cref="Call"/> and
/// <see cref="MethodReference"/> of one. The name is the method's and the <see cref="MethodDecl.Signature"/>, so
/// <c>Scale(int)</c> and <c>Scale(double)</c> are <c>scaleInt</c> and <c>scaleDouble</c>, and an overload without
/// parameters keeps its name. A method is overloaded when the types its class extends and implements, and the types
/// that extend or implement them, declare methods of its name with other parameters, so an override has the name of the
/// method it overrides. An override of a member of <c>object</c>, as <c>Equals(object)</c>, keeps its name, which the
/// target's maps and sets call, and so does each call of it. A name that another member of the type has in the output, a
/// method's or a field's, an auto-property's included, is refused.
/// </summary>
internal sealed class NameMethods : Pass
{
	public override string Name => "name-methods";

	public override bool Selects(Profile profile) => !profile.Overloads;

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var overloaded = new HashSet<(string Unit, string Type, string Method)>();
		var classes = units.SelectMany(unit => unit.Classes.Select(declaration => (unit.Unit, Declaration: declaration))).ToList();
		var family = Families(classes);
		var families = classes.SelectMany(pair => pair.Declaration.Methods.Where(method => !method.IsGetter && !method.IsSetter)
				.Select(method => (Family: family((pair.Unit, pair.Declaration.Identifier)), method.Identifier, Signature: string.Join(",", method.Signature ?? []))))
			.GroupBy(method => (method.Family, method.Identifier))
			.Where(group => group.Select(method => method.Signature).Distinct(StringComparer.Ordinal).Count() > 1)
			.Select(group => group.Key)
			.ToHashSet();
		var objectMembers = classes.SelectMany(pair => pair.Declaration.Methods.Where(method => method.Overrides != ObjectMember.None)
				.Select(method => (Family: family((pair.Unit, pair.Declaration.Identifier)), method.Identifier, Signature: string.Join(",", method.Signature ?? []))))
			.ToHashSet();
		bool IsObjectMember((string Unit, string Type) owner, string method, IReadOnlyList<string>? signature) =>
			objectMembers.Contains((family(owner), method, string.Join(",", signature ?? [])));
		foreach (var (unit, declaration) in classes)
		{
			var methods = declaration.Methods.Where(method => !method.IsGetter && !method.IsSetter).ToList();
			var several = methods.Select(method => method.Identifier).Where(name => families.Contains((family((unit, declaration.Identifier)), name))).ToHashSet(StringComparer.Ordinal);
			var kept = declaration.Methods.Where(method => !several.Contains(method.Identifier) || method.Overrides != ObjectMember.None).Select(method => Key(method.Identifier))
				.Concat(declaration.Fields.Select(field => field.Identifier)).ToHashSet(StringComparer.Ordinal);
			var named = new HashSet<string>(StringComparer.Ordinal);
			foreach (var method in methods.Where(method => several.Contains(method.Identifier) && method.Overrides == ObjectMember.None))
			{
				var name = Of(method.Identifier, method.Signature);
				if ((kept.Contains(Key(name)) || !named.Add(Key(name))) && method.Place is { } place)
					problems.Add(Refuse(place, "overload", $"The overload {name} of {declaration.Identifier} has the name of another member in the output."));
			}

			overloaded.UnionWith(several.Select(method => (unit, declaration.Identifier, method)));
		}

		var namer = new Namer(overloaded, IsObjectMember);
		return [.. units.Select(namer.Rewrite)];
	}

	private static string Of(string method, IReadOnlyList<string>? signature) => method + string.Concat(signature ?? []);

	/// <summary>
	/// The family of each class: the classes and interfaces joined by extending and implementing, by the unit and the name
	/// of one of them.
	/// </summary>
	private static Func<(string Unit, string Name), (string Unit, string Name)> Families(IReadOnlyList<(string Unit, ClassDecl Declaration)> classes)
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

	// The output writes a method in camel case, so two names that differ only in their first letter are one.
	private static string Key(string name) => name.Length == 0 ? name : char.ToLowerInvariant(name[0]) + name[1..];

	private sealed class Namer(HashSet<(string Unit, string Type, string Method)> overloaded, Func<(string Unit, string Type), string, IReadOnlyList<string>?, bool> isObjectMember) : Rewriter
	{
		private string _unit = "";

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
						&& overloaded.Contains((_unit, declaration.Identifier, method.Identifier))
						? method with { Identifier = Of(method.Identifier, method.Signature) }
						: method),
				],
			};
		}

		public override Expr Rewrite(Call node) =>
			base.Rewrite(!node.IsGetter && Renamed(node.Owner, node.Method, node.Signature) ? node with { Method = Of(node.Method, node.Signature) } : node);

		public override Expr Rewrite(MethodReference node) =>
			base.Rewrite(Renamed(node.Owner, node.Method, node.Signature) ? node with { Method = Of(node.Method, node.Signature) } : node);

		private bool Renamed(TypeReference owner, string method, IReadOnlyList<string>? signature) =>
			overloaded.Contains((owner.Unit, owner.Name, method)) && !isObjectMember((owner.Unit, owner.Name), method, signature);
	}
}
