namespace InauguralSwim;

/// <summary>
/// Dart: a library per unit, <c>&lt;unit&gt;.dart</c>, whose parts are its types, each in
/// <c>&lt;unit&gt;/&lt;type in snake case&gt;.dart</c>, and the runtime <c>swim_runtime.dart</c> beside them.
/// </summary>
internal sealed class DartTarget : Target
{
	/// <summary>The runtime's file under the out folder, which a unit's library imports.</summary>
	public const string RuntimePath = "swim_runtime.dart";

	public override string Name => "dart";

	internal override Profile Profile { get; } = new() { ConstructorOverloads = false };

	internal override IEnumerable<(string Path, string Text)> Files(LoweredUnit unit)
	{
		yield return ($"{unit.Unit}.dart", DartEmitter.Library(unit));
		foreach (var file in unit.Files())
			yield return ($"{unit.Unit}/{DartEmitter.FileName(file.Identifier)}", new DartEmitter().Emit(file));
	}

	internal override IEnumerable<(string Path, string Text)> Runtime()
	{
		yield return (RuntimePath, RuntimeFile("swim_runtime.dart"));
	}
}
