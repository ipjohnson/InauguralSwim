namespace InauguralSwim;

/// <summary>
/// Gives each type and member its name in one target's output, after the target's passes: the name TargetName gives it for
/// the target, else the one it gives for every target, else the name of the C#, where a method's first letter is lower
/// case. The emitters write the names as this gives them. A unit's types are renamed in every unit that names them.
/// </summary>
internal sealed class OutputNames : Rewriter
{
	private readonly Dictionary<string, string> _types = new(StringComparer.Ordinal);
	private readonly Dictionary<(string Type, string Member), string> _members = [];
	private string _declaring = "";

	private OutputNames(string target, IEnumerable<OutputName> names)
	{
		// A name for the target is taken over a name for every target.
		foreach (var name in names.Where(name => name.Target is null || name.Target == target).OrderBy(name => name.Target is null ? 0 : 1))
		{
			if (name.Member is null)
				_types[name.Type] = name.Name;
			else
				_members[(name.Type, name.Member)] = name.Name;
		}
	}

	/// <summary>The units with their names in the target. Two types of one name in the output are refused with the rule type.</summary>
	public static IReadOnlyList<LoweredUnit> Run(string target, IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		var namer = new OutputNames(target, units.SelectMany(unit => unit.Names));
		var named = units.Select(namer.Rewrite).ToList();
		foreach (var repeated in named.SelectMany(unit => unit.TypeNames()).GroupBy(name => name).Where(group => group.Count() > 1))
			problems.Add(new Problem(repeated.Key, 0, "type", $"The type {repeated.Key} is named {repeated.Count()} times in the target {target}. The output has no namespaces."));
		return named;
	}

	/// <summary>A method's name with its first letter lower case, and an underscore after a word a target reserves.</summary>
	public static string Camel(string name)
	{
		var camel = char.ToLowerInvariant(name[0]) + name[1..];
		return camel is "new" or "default" or "switch" or "is" or "in" or "do" or "for" or "if" ? camel + "_" : camel;
	}

	public override ClassDecl Rewrite(ClassDecl declaration)
	{
		_declaring = declaration.Identifier;
		return base.Rewrite(declaration) with { Identifier = Type(declaration.Identifier) };
	}

	public override DelegateDecl Rewrite(DelegateDecl declaration) => base.Rewrite(declaration) with { Identifier = Type(declaration.Identifier) };

	public override NativeType Rewrite(NativeType native) => native with { Identifier = Type(native.Identifier) };

	public override TypeReference Rewrite(TypeReference reference) => reference with { Name = Type(reference.Name) };

	public override FieldDecl Rewrite(FieldDecl declaration) => base.Rewrite(declaration) with { Identifier = Field(_declaring, declaration.Identifier) };

	public override MethodDecl Rewrite(MethodDecl declaration) => base.Rewrite(declaration) with { Identifier = Method(_declaring, declaration.Identifier) };

	// The member is looked up by its owner's name in C#, before the owner is renamed.
	public override Expr Rewrite(FieldRef node) => base.Rewrite(node with { Field = Field(node.Owner.Name, node.Field) });

	public override Expr Rewrite(Call node) => base.Rewrite(node with { Method = Method(node.Owner.Name, node.Method) });

	public override Expr Rewrite(MethodReference node) => base.Rewrite(node with { Method = Method(node.Owner.Name, node.Method) });

	private string Type(string name) => _types.GetValueOrDefault(name, name);

	private string Field(string owner, string name) => _members.GetValueOrDefault((owner, name), name);

	private string Method(string owner, string name) => _members.TryGetValue((owner, name), out var given) ? given : Camel(name);
}
