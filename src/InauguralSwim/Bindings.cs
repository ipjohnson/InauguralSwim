using System.Text;
using Microsoft.CodeAnalysis;

namespace InauguralSwim;

/// <summary>
/// The bindings of a run: for a member and a target, what a call of the member is written as, and for a type of .NET and
/// a target, the target's type. The front end fills it from the attribute Bind of the sources and from the binding
/// files. A member with a binding is not lowered, and a member or a type with a binding has one for each target listed,
/// which <see cref="Check"/> holds.
/// </summary>
internal sealed class Bindings
{
	private readonly Dictionary<ISymbol, Member> _members = new(SymbolEqualityComparer.Default);
	private readonly Dictionary<ISymbol, BoundType> _types = new(SymbolEqualityComparer.Default);

	/// <summary>Marks a member as bound under the name its problems give, so it is not lowered, before its bindings are added.</summary>
	public void Declare(ISymbol member, string name, Place place) =>
		_members.TryAdd(member.OriginalDefinition, new Member(name, place, new Dictionary<string, Binding>(StringComparer.Ordinal)));

	public void Add(ISymbol member, string target, Binding binding) => _members[member.OriginalDefinition].Targets.Add(target, binding);

	/// <summary>The member's binding for each target, or null when the member has none.</summary>
	public IReadOnlyDictionary<string, Binding>? Of(ISymbol member) => _members.GetValueOrDefault(member.OriginalDefinition)?.Targets;

	/// <summary>Marks a type of .NET as bound, so the tree names it by <see cref="TypeOf"/>, before its bindings are added.</summary>
	public void DeclareType(INamedTypeSymbol type, string name, Place place)
	{
		var targets = new Dictionary<string, TypeBinding>(StringComparer.Ordinal);
		_types.TryAdd(type.OriginalDefinition, new BoundType(name, place, targets, new TypeReference(type.Name, "", false, Bound: targets)));
	}

	public void AddType(INamedTypeSymbol type, string target, TypeBinding binding) => _types[type.OriginalDefinition].Targets.Add(target, binding);

	/// <summary>The reference the tree names a bound type by, whose <see cref="TypeReference.Bound"/> gives each target's type, or null when the type has no binding.</summary>
	public TypeReference? TypeOf(ITypeSymbol? type) => type is null ? null : _types.GetValueOrDefault(type.OriginalDefinition)?.Reference;

	/// <summary>Refuses each member and type that has a binding for some targets and none for a listed one, with the rule <c>binding</c>.</summary>
	public void Check(IReadOnlyList<string> targets, List<Problem> problems)
	{
		var bound = _members.Values.Select(member => (member.Name, member.Place, Targets: (IReadOnlyCollection<string>)member.Targets.Keys))
			.Concat(_types.Values.Select(type => (type.Name, type.Place, Targets: (IReadOnlyCollection<string>)type.Targets.Keys)));
		foreach (var (name, place, given) in bound)
		{
			foreach (var target in targets.Where(target => !given.Contains(target)))
			{
				var listed = given.Count == 0 ? "no target" : string.Join(" and ", given.Order(StringComparer.Ordinal));
				problems.Add(new Problem(place.File, place.Line, "binding", $"{name} has a binding for {listed} and none for {target}, which swim.json lists."));
			}
		}
	}

	private sealed record Member(string Name, Place Place, Dictionary<string, Binding> Targets);

	private sealed record BoundType(string Name, Place Place, Dictionary<string, TypeBinding> Targets, TypeReference Reference);
}

/// <summary>
/// What a bound type of .NET is in one target: the type the target writes, what a file that writes it imports, and the
/// feature of the runtime it needs, if any.
/// </summary>
internal sealed record TypeBinding(string Type, string? Import, string? Feature = null);

/// <summary>
/// What a call of a member with a binding is written as in one target: its template, cut into text and the places of the
/// receiver and the arguments, what a file that calls it imports, and the feature of the runtime it needs, if any.
/// <see cref="IsTerm"/> is whether the template is one term, which another expression takes without brackets. A binding
/// that calls a member of a feature of C# has <see cref="Call"/> and no template.
/// </summary>
internal sealed record Binding(IReadOnlyList<Segment> Segments, string? Import, bool IsTerm, string? Feature = null, FeatureCall? Call = null)
{
	/// <summary>The slot of the receiver. An argument's slot is its index.</summary>
	public const int This = -1;

	/// <summary>The slots the template writes, in its order.</summary>
	public IEnumerable<int> Slots => Segments.Where(segment => segment.Slot is not null).Select(segment => segment.Slot!.Value);

	/// <summary>
	/// Whether the template writes the receiver, when the call has one, and each argument once, in C#'s order. A call of a
	/// member of a feature of C# does, as any call does. A slot that <paramref name="leftOut"/> gives may be left out.
	/// </summary>
	public bool WritesInOrder(bool hasThis, int arguments, Func<int, bool>? leftOut = null) =>
		Call is not null
		|| Slots.SequenceEqual((hasThis ? Enumerable.Range(This, arguments + 1) : Enumerable.Range(0, arguments)).Where(slot => leftOut is null || !leftOut(slot) || Slots.Contains(slot)));

	/// <summary>
	/// Reads a template: <c>{this}</c> is the receiver, <c>{0}</c>, <c>{1}</c> are the arguments, and <c>{{</c> and
	/// <c>}}</c> write a brace. Gives null and the problem's text when the template has another placeholder, an index past
	/// the parameters, or <c>{this}</c> of a member without a receiver.
	/// </summary>
	public static Binding? Read(string template, string? import, bool hasThis, int parameters, out string? problem)
	{
		problem = null;
		if (template.Trim().Length == 0)
		{
			problem = "The template is empty.";
			return null;
		}

		var segments = new List<Segment>();
		var text = new StringBuilder();
		for (var at = 0; at < template.Length; at++)
		{
			var c = template[at];
			if (c is '{' or '}' && at + 1 < template.Length && template[at + 1] == c)
			{
				text.Append(c);
				at++;
				continue;
			}

			if (c == '}')
			{
				problem = $"The template {template} has a }} without its {{. Write }}}} for a brace.";
				return null;
			}

			if (c != '{')
			{
				text.Append(c);
				continue;
			}

			var end = template.IndexOf('}', at);
			if (end < 0)
			{
				problem = $"The template {template} has a {{ without its }}. Write {{{{ for a brace.";
				return null;
			}

			var name = template[(at + 1)..end];
			int slot;
			if (name == "this")
			{
				if (!hasThis)
				{
					problem = "{this} is the receiver, and a static member has none.";
					return null;
				}

				slot = This;
			}
			else if (name.Length > 0 && name.All(char.IsAsciiDigit))
			{
				if (!int.TryParse(name, out slot) || slot >= parameters)
				{
					problem = $"{{{name}}} is past the parameters, of which the member has {parameters}.";
					return null;
				}
			}
			else
			{
				problem = $"{{{name}}} is not a placeholder. A template writes {{this}}, {{0}}, {{1}} and so on, and {{{{ and }}}} for a brace.";
				return null;
			}

			if (text.Length > 0)
				segments.Add(new Segment(text.ToString()));
			text.Clear();
			segments.Add(new Segment("", slot));
			at = end;
		}

		if (text.Length > 0)
			segments.Add(new Segment(text.ToString()));
		var whole = segments.Select((segment, index) => segment.Slot is null ? segment : segment with { IsWhole = IsWhole(segments, index) }).ToList();
		return new Binding(whole, import, IsOneTerm(whole));
	}

	/// <summary>Whether a placeholder is a whole argument of a call or a whole element of a list or an index, as <c>f({0}, x)</c>.</summary>
	private static bool IsWhole(List<Segment> segments, int index)
	{
		var before = index > 0 && segments[index - 1].Slot is null ? segments[index - 1].Text.TrimEnd() : "";
		var after = index + 1 < segments.Count && segments[index + 1].Slot is null ? segments[index + 1].Text.TrimStart() : "";
		return before.Length > 0 && before[^1] is '(' or ',' or '[' && after.Length > 0 && after[0] is ')' or ',' or ']';
	}

	/// <summary>
	/// Whether the template is one term: outside its brackets it has names, dots, and values that are written as terms.
	/// A template of one value, or with a quote, is not, so another expression takes it in brackets.
	/// </summary>
	private static bool IsOneTerm(List<Segment> segments)
	{
		if (segments is [{ Slot: not null }])
			return false;
		var depth = 0;
		foreach (var segment in segments.Where(segment => segment.Slot is null))
		{
			foreach (var c in segment.Text)
			{
				switch (c)
				{
					case '(' or '[':
						depth++;
						break;
					case ')' or ']':
						depth--;
						break;
					case '"' or '\'' or '`':
						return false;
					default:
						if (depth == 0 && !char.IsAsciiLetterOrDigit(c) && c is not ('_' or '$' or '.'))
							return false;
						break;
				}
			}
		}

		return depth == 0;
	}
}

/// <summary>
/// A run of a template: text, or the receiver or an argument by its <see cref="Binding"/> slot. <see cref="IsWhole"/> is
/// a value that fills an argument of a call, an element of a list or an index, which needs no brackets.
/// </summary>
internal sealed record Segment(string Text, int? Slot = null, bool IsWhole = false);
