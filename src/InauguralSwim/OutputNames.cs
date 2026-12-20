namespace InauguralSwim;

/// <summary>
/// Gives each type and member its name in one target's output, after the target's passes: the name TargetName gives it for
/// the target, else the one it gives for every target, else the name of the C#, where a method's first letter is lower
/// case. The emitters write the names as this gives them. A unit's types are renamed in every unit that names them, by
/// their unit and their name.
/// </summary>
internal sealed class OutputNames : Rewriter
{
	private readonly Dictionary<(string Unit, string Type), string> _types = [];
	private readonly Dictionary<(string Unit, string Type, string Member), string> _members = [];
	private string _unit = "";
	private string _declaring = "";

	private OutputNames(string target, IEnumerable<LoweredUnit> units)
	{
		// A name for the target is taken over a name for every target.
		foreach (var unit in units)
		{
			foreach (var name in unit.Names.Where(name => name.Target is null || name.Target == target).OrderBy(name => name.Target is null ? 0 : 1))
			{
				if (name.Member is null)
					_types[(unit.Unit, name.Type)] = name.Name;
				else
					_members[(unit.Unit, name.Type, name.Member)] = name.Name;
			}
		}
	}

	/// <summary>
	/// The units with their names in the target. Two types of one name in a unit's output, or a type named as the class of
	/// a feature of C#, are refused with the rule type, unless the front end refused their names in the C#, which
	/// <paramref name="refused"/> gives.
	/// </summary>
	public static IReadOnlyList<LoweredUnit> Run(string target, IReadOnlyList<LoweredUnit> units, List<Problem> problems, IReadOnlySet<(string Unit, string Type)>? refused = null)
	{
		var namer = new OutputNames(target, units);
		var named = units.Select(namer.Rewrite).ToList();
		Transpiler.CheckTypeNames(named, named.Where(unit => unit.IsFeature), target, problems, units, refused);
		return named;
	}

	public override LoweredUnit Rewrite(LoweredUnit unit)
	{
		_unit = unit.Unit;
		return base.Rewrite(unit);
	}

	public override ClassDecl Rewrite(ClassDecl declaration)
	{
		_declaring = declaration.Identifier;
		return base.Rewrite(declaration) with { Identifier = Type(_unit, declaration.Identifier) };
	}

	public override DelegateDecl Rewrite(DelegateDecl declaration) => base.Rewrite(declaration) with { Identifier = Type(_unit, declaration.Identifier) };

	public override NativeType Rewrite(NativeType native) => native with { Identifier = Type(_unit, native.Identifier) };

	public override TypeReference Rewrite(TypeReference reference) => base.Rewrite(reference) with { Name = Type(reference.Unit, reference.Name) };

	public override FieldDecl Rewrite(FieldDecl declaration) => base.Rewrite(declaration) with { Identifier = Field(_unit, _declaring, declaration.Identifier) };

	public override MethodDecl Rewrite(MethodDecl declaration) =>
		base.Rewrite(declaration) with { Identifier = declaration.IsField ? Field(_unit, _declaring, declaration.Identifier) : Method(_unit, _declaring, declaration.Identifier) };

	// The member is looked up by its owner's name in C#, before the owner is renamed.
	public override Expr Rewrite(FieldRef node) => base.Rewrite(node with { Field = Field(node.Owner.Unit, node.Owner.Name, node.Field) });

	public override Expr Rewrite(Call node) => base.Rewrite(node with { Method = Method(node.Owner.Unit, node.Owner.Name, node.Method) });

	public override Expr Rewrite(MethodReference node) => base.Rewrite(node with { Method = Method(node.Owner.Unit, node.Owner.Name, node.Method) });

	private string Type(string unit, string name) => _types.GetValueOrDefault((unit, name), name);

	private string Field(string unit, string owner, string name) => _members.GetValueOrDefault((unit, owner, name), name);

	private string Method(string unit, string owner, string name) => _members.TryGetValue((unit, owner, name), out var given) ? given : Emitter.Camel(name);
}
