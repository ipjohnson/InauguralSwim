namespace InauguralSwim;

/// <summary>
/// Makes each call of a member whose binding for one target calls a member of a feature of C# a <see cref="Call"/> of
/// that member, before the target's passes, so the passes and <see cref="OutputNames"/> name it as they name the feature's
/// class. The binding chooses this per target, as a template is chosen per target, so it is not a pass of a profile.
/// </summary>
internal sealed class FeatureCalls(string target) : Rewriter
{
	public static IReadOnlyList<LoweredUnit> Run(string target, IReadOnlyList<LoweredUnit> units)
	{
		var rewriter = new FeatureCalls(target);
		return [.. units.Select(rewriter.Rewrite)];
	}

	/// <summary>The receiver of an instance member is the first argument of the feature's static method.</summary>
	public override Expr Rewrite(BoundCall node) => node.Bindings.GetValueOrDefault(target)?.Call is { } call
		? Rewrite(new Call(null, call.Owner, call.Method, node.Target is null ? node.Arguments : [node.Target, .. node.Arguments], false, node.Type, call.Signature)
		{
			TypeArguments = call.IsGeneric ? node.TypeArguments : [],
		})
		: base.Rewrite(node);
}
