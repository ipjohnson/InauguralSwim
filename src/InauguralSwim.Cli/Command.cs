namespace InauguralSwim.Cli;

/// <summary>
/// The command <c>swim</c>. <c>build</c> writes the targets of swim.json, or the one <c>--target</c> names, and
/// <c>check</c> prints the problems of the targets of swim.json and writes nothing. Both print the warnings of a run
/// without a problem. <c>--format msbuild</c> prints each problem as an MSBuild error and each warning as an MSBuild
/// warning, which InauguralSwim.Build reads. <c>runtime</c> writes a target's runtime package.
/// </summary>
internal static class Command
{
	private const string Usage = """
		usage: swim build [--config <path>] [--target <name>] [--format text|msbuild]
		       swim check [--config <path>] [--format text|msbuild]
		       swim runtime --target <name> --out <folder> [--name <name>] [--version <version>] [--config <path>]
		""";

	/// <summary>Runs the command, and gives 0 when it is done, 1 on a problem and 2 when the arguments are wrong.</summary>
	public static int Run(string[] args, TextWriter output, TextWriter error)
	{
		if (args is ["runtime", .. var runtime])
			return Runtime(runtime, output, error);
		if (args is not [("build" or "check") and var verb, .. var options])
			return Wrong(error, Usage);

		var path = Config.FileName;
		string? only = null;
		var msbuild = false;
		for (var at = 0; at < options.Length; at += 2)
		{
			var value = at + 1 < options.Length ? options[at + 1] : null;
			switch (options[at])
			{
				case "--config" when value is not null:
					path = value;
					break;
				case "--target" when value is not null && verb == "build":
					only = value;
					break;
				case "--format" when value is "text" or "msbuild":
					msbuild = value == "msbuild";
					break;
				default:
					return Wrong(error, Usage);
			}
		}

		var problems = new List<Problem>();
		var config = Config.Read(path, problems);
		if (config is null)
			return Refuse(error, problems, msbuild, path);

		var targets = config.Targets;
		if (only is not null)
		{
			if (!Target.ByName.ContainsKey(only))
				return Wrong(error, $"{only} is not a target. The targets are {string.Join(", ", Target.All.SkipLast(1).Select(target => target.Name))} and {Target.All[^1].Name}.");
			targets = [.. targets.Where(target => target.Target.Name == only)];
			if (targets.Count == 0)
				return Wrong(error, $"{path} lists no target {only}.");
		}
		else if (targets.Count == 0 && verb == "build")
		{
			return Refuse(error, [new Problem(path, 0, "config", "swim.json lists no targets.")], msbuild, path);
		}

		var result = Transpiler.Run(config.ReadUnits(), [.. targets.Select(target => target.Target)], config.ReadBindings(), config.References);
		if (result.Problems.Count > 0)
			return Refuse(error, result.Problems, msbuild, path);

		foreach (var line in result.Warnings.Select(warning => msbuild ? MSBuild(warning, path, "warning") : $"{warning.File}:{warning.Line}: warning: {warning.Rule}: {warning.Text}").Distinct())
			error.WriteLine(line);
		if (verb == "check")
			return 0;

		foreach (var target in targets)
		{
			foreach (var written in Transpiler.Write(result.Files[target.Target.Name], target.Out))
				output.WriteLine(written);
		}

		return 0;
	}

	/// <summary>
	/// <c>swim runtime</c>: writes the runtime package of the target <c>--target</c> names in the folder <c>--out</c> names,
	/// and prints the path of each file it wrote. <c>--config</c> adds the features of the binding files of that swim.json.
	/// </summary>
	private static int Runtime(string[] options, TextWriter output, TextWriter error)
	{
		var given = new Dictionary<string, string>(StringComparer.Ordinal);
		for (var at = 0; at < options.Length; at += 2)
		{
			if (options[at] is not ("--target" or "--out" or "--name" or "--version" or "--config") || at + 1 >= options.Length || !given.TryAdd(options[at], options[at + 1]))
				return Wrong(error, Usage);
		}

		if (!given.TryGetValue("--target", out var name) || !given.TryGetValue("--out", out var folder))
			return Wrong(error, Usage);
		if (!Target.ByName.TryGetValue(name, out var target))
			return Wrong(error, $"{name} is not a target. The targets are {string.Join(", ", Target.All.SkipLast(1).Select(known => known.Name))} and {Target.All[^1].Name}.");
		var package = given.GetValueOrDefault("--name") ?? target.DefaultRuntimeName;
		var version = given.GetValueOrDefault("--version") ?? Transpiler.Version;
		if (target.RuntimePackageProblem(package, version) is { } problem)
			return Wrong(error, problem);

		IReadOnlyList<BindingFile> bindings = [];
		if (given.TryGetValue("--config", out var path))
		{
			var problems = new List<Problem>();
			var config = Config.Read(path, problems);
			if (config is null)
				return Refuse(error, problems, false, path);
			bindings = config.ReadBindings();
		}

		var result = Transpiler.Runtime(target, package, version, bindings);
		if (result.Problems.Count > 0)
			return Refuse(error, result.Problems, false, path ?? Config.FileName);
		foreach (var written in Transpiler.Write(result.Files[target.Name], folder))
			output.WriteLine(written);
		return 0;
	}

	private static int Refuse(TextWriter error, IEnumerable<Problem> problems, bool msbuild, string config)
	{
		// A problem has no column, so two of one line and rule print the same, and they are printed once.
		foreach (var line in problems.Select(problem => msbuild ? MSBuild(problem, config, "error") : problem.ToString()).Distinct())
			error.WriteLine(line);
		return 1;
	}

	/// <summary>
	/// The problem as MSBuild's canonical error or warning, <c>file(line): error SWIM&lt;rule&gt;: text</c>, with the full
	/// path of the file. A problem of a unit or a type names no file, so it is at swim.json, and a line of 0 is left out.
	/// </summary>
	private static string MSBuild(Problem problem, string config, string category)
	{
		var inFile = Path.IsPathRooted(problem.File) || problem.File == config;
		var file = Path.GetFullPath(inFile ? problem.File : config);
		var line = inFile && problem.Line > 0 ? $"({problem.Line})" : "";
		return $"{file}{line}: {category} SWIM{problem.Rule}: {problem.Text}";
	}

	private static int Wrong(TextWriter error, string text)
	{
		error.WriteLine(text);
		return 2;
	}
}
