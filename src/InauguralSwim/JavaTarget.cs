namespace InauguralSwim;

/// <summary>
/// Java: a package per unit, <c>&lt;package&gt;.&lt;unit&gt;</c>, with each type in its file, and the runtime
/// <c>SwimRuntime</c> in <c>&lt;package&gt;.runtime</c>. The root package is the option <c>package</c>, and
/// <c>swim</c> without it.
/// </summary>
internal sealed class JavaTarget(string package = JavaTarget.DefaultPackage) : Target
{
	public const string DefaultPackage = "swim";

	private const string RuntimeName = "SwimRuntime.java";

	// The words Java reserves, which no part of a package name may be.
	private static readonly HashSet<string> Keywords =
	[
		"abstract", "assert", "boolean", "break", "byte", "case", "catch", "char", "class", "const", "continue", "default", "do", "double", "else", "enum",
		"extends", "final", "finally", "float", "for", "goto", "if", "implements", "import", "instanceof", "int", "interface", "long", "native", "new",
		"package", "private", "protected", "public", "return", "short", "static", "strictfp", "super", "switch", "synchronized", "this", "throw", "throws",
		"transient", "try", "void", "volatile", "while", "true", "false", "null", "_",
	];

	public override string Name => "java";

	internal override Profile Profile { get; } = new() { ConstructorOverloads = true };

	/// <summary>The root package, which holds a package per unit and the package <c>runtime</c>.</summary>
	public string Package => package;

	private string Folder => package.Replace('.', '/');

	internal override Target Configure(TargetOptions options)
	{
		var configured = options.Text("package");
		if (configured is null)
			return this;
		if (IsPackage(configured))
			return new JavaTarget(configured);
		options.Report(
			$"The package {configured} of the target java is not a root package: lower case words of letters, digits and _ joined by dots, none of them a word Java reserves, and not under java.");
		return this;
	}

	internal override IEnumerable<(string Path, string Text)> Files(LoweredUnit unit) =>
		unit.Files().Select(file => ($"{Folder}/{unit.Unit}/{file.Identifier}.java", new JavaEmitter(package).Emit(file)));

	internal override IEnumerable<(string Path, string Text)> Runtime()
	{
		yield return ($"{Folder}/runtime/{RuntimeName}",
			RuntimeFile(RuntimeName).Replace($"package {DefaultPackage}.runtime;", $"package {package}.runtime;", StringComparison.Ordinal));
	}

	private static bool IsPackage(string name)
	{
		var parts = name.Split('.');
		return parts[0] != "java" && parts.All(part =>
			part.Length > 0 && part[0] is >= 'a' and <= 'z' && part.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '_') && !Keywords.Contains(part));
	}
}
