namespace InauguralSwim;

/// <summary>
/// TypeScript: a module per unit, <c>&lt;unit&gt;.ts</c>, that exports each type from its file
/// <c>&lt;unit&gt;/&lt;type&gt;.ts</c>, and the runtime <c>swim_runtime.ts</c> beside them.
/// </summary>
internal sealed class TypeScriptTarget : Target
{
	/// <summary>The runtime's file under the out folder, which a type's file imports as <c>../swim_runtime.ts</c>.</summary>
	public const string RuntimePath = "swim_runtime.ts";

	public override string Name => "ts";

	internal override Profile Profile { get; } = new() { ConstructorOverloads = false };

	internal override IEnumerable<(string Path, string Text)> Files(LoweredUnit unit)
	{
		yield return ($"{unit.Unit}.ts", TypeScriptEmitter.Index(unit));
		foreach (var file in unit.Files())
			yield return ($"{unit.Unit}/{file.Identifier}.ts", new TypeScriptEmitter().Emit(file));
	}

	internal override IEnumerable<(string Path, string Text)> Runtime()
	{
		yield return (RuntimePath, RuntimeFile("swim_runtime.ts"));
	}
}
