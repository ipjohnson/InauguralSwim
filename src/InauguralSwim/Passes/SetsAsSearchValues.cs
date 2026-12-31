namespace InauguralSwim;

/// <summary>
/// Writes <c>IndexOfAny</c> of a span of chars and a constant set of more than <see cref="LongestCompared"/> chars as a
/// call of the feature search_values with a set made once, in place of a call of char_span that reads each char of the
/// set for each char of the span. A constant set is a literal, a collection expression of literals, a static readonly
/// string of a literal, or a static property of constant chars. The set of a field is the static field <c>&lt;name&gt;_s</c>
/// after it. The set of a literal is the private static field <c>Set_1</c> and on of the class that searches for it, or
/// <c>Set_d_1</c> in a class of d bases, because TypeScript refuses a private static field of a derived class that its
/// base class declares too. It runs before <see cref="TextBodies"/>, which drops the bodies of the features that no call
/// reaches now.
/// </summary>
internal sealed class SetsAsSearchValues : Pass
{
	/// <summary>The longest set that is compared char by char, chosen as docs/subset/spans.md gives.</summary>
	private const int LongestCompared = 3;

	private const string CharSpanFeature = "char_span";
	private const string SearchValuesFeature = "search_values";

	public override string Name => "sets-as-search-values";

	public override bool Selects(Profile profile) => profile.SetTables;

	public override IEnumerable<string> Features(IReadOnlyList<LoweredUnit> units)
	{
		var searches = new Searches(units, null);
		foreach (var unit in units.Where(unit => !unit.IsFeature))
			searches.Rewrite(unit);
		return searches.Found ? [SearchValuesFeature] : [];
	}

	public override IReadOnlyList<LoweredUnit> Run(IReadOnlyList<LoweredUnit> units, List<Problem> problems)
	{
		if (units.FirstOrDefault(unit => unit is { IsFeature: true, Unit: SearchValuesFeature }) is not { Classes: [var feature, ..] })
			return units;
		var searches = new Searches(units, feature);
		List<LoweredUnit> written = [.. units.Select(unit => unit.IsFeature ? unit : searches.Rewrite(unit))];
		return !searches.Found ? units : [.. written.Select(unit => unit.IsFeature ? unit : unit with { Classes = [.. unit.Classes.Select(declaration => searches.WithSets(unit.Unit, declaration))] })];
	}

	/// <summary>
	/// Rewrites each search for a constant set and holds the field of each set. Without <paramref name="feature"/>, the
	/// class of search_values, it only finds whether there is one.
	/// </summary>
	private sealed class Searches(IReadOnlyList<LoweredUnit> units, ClassDecl? feature) : Rewriter
	{
		private readonly Dictionary<(string Unit, string Type), ClassDecl> _classes =
			units.SelectMany(unit => unit.Classes.Select(declaration => (Key: (unit.Unit, declaration.Identifier), Declaration: declaration)))
				.DistinctBy(pair => pair.Key).ToDictionary(pair => pair.Key, pair => pair.Declaration);

		// The set of each constant field by the field, and of each literal by the class that searches for it and its chars.
		private readonly Dictionary<(string Unit, string Type, string Field), FieldDecl> _ofFields = [];
		private readonly Dictionary<(string Unit, string Type), List<(string Chars, FieldDecl Field)>> _ofLiterals = [];

		private readonly TypeReference _searchValues = new(Feature.ClassName(SearchValuesFeature), SearchValuesFeature, false, Feature: SearchValuesFeature);
		private string _unit = "";
		private ClassDecl? _class;

		public bool Found { get; private set; }

		public override LoweredUnit Rewrite(LoweredUnit unit)
		{
			_unit = unit.Unit;
			return base.Rewrite(unit);
		}

		public override ClassDecl Rewrite(ClassDecl declaration)
		{
			_class = declaration;
			return base.Rewrite(declaration);
		}

		public override Expr Rewrite(Call node)
		{
			var call = (Call)base.Rewrite(node);
			if (call is not { Owner.Unit: CharSpanFeature, Method: "IndexOfAny" or "IndexOfAnyOnTextText" or "IndexOfAnyOnTextChars" or "IndexOfAnyOnCharsText" }
				|| call.Arguments is not [var array, var offset, var count, var values, Literal { Value: 0 }, var length])
				return call;
			var set = values switch
			{
				FieldRef { Target: null } field when length is Length { Operand: var measured } && measured == field => OfField(field),
				Literal or ArrayLiteral when CharsOf(values) is { } chars && length is Literal { Value: int whole } && whole == chars.Length => OfLiteral(values, chars),
				_ => null,
			};
			return set is null || feature is null ? call : Of("IndexOfAny", array.Type.Kind == Kind.String, [array, offset, count, set], IrType.Int);
		}

		/// <summary>The class with the sets of its literals before its fields and the set of each constant field after the field.</summary>
		public ClassDecl WithSets(string unit, ClassDecl declaration)
		{
			var fields = new List<FieldDecl>(_ofLiterals.GetValueOrDefault((unit, declaration.Identifier))?.Select(set => set.Field) ?? []);
			foreach (var field in declaration.Fields)
			{
				fields.Add(field);
				if (_ofFields.TryGetValue((unit, declaration.Identifier, field.Identifier), out var set))
					fields.Add(set);
			}

			return fields.Count == declaration.Fields.Count ? declaration : declaration with { Fields = fields };
		}

		/// <summary>The set of a static field that holds constant chars, or null for another field and for a set that is compared.</summary>
		private FieldRef? OfField(FieldRef field)
		{
			var key = (field.Owner.Unit, field.Owner.Name, field.Field);
			if (!_ofFields.TryGetValue(key, out var set))
			{
				if (!_classes.TryGetValue((field.Owner.Unit, field.Owner.Name), out var owner)
					|| owner.Fields.FirstOrDefault(declared => declared.Identifier == field.Field) is not { IsStatic: true, IsReadOnly: true, Initializer: { } value } declared
					|| !(value is Literal || declared.IsData) || CharsOf(value) is null)
					return null;
				var name = field.Field + "_s";
				for (var i = 2; IsTaken(owner, name); i++)
					name = $"{field.Field}_s{i}";
				_ofFields[key] = set = Field(name, declared.IsPrivate, field, new Length(field), declared.Place);
			}

			Found = true;
			return new FieldRef(null, field.Owner.Erased(), set.Identifier, set.Type);
		}

		/// <summary>The set of a literal in the class that searches for it, one for each run of chars.</summary>
		private FieldRef OfLiteral(Expr values, string chars)
		{
			var declaration = _class!;
			var key = (_unit, declaration.Identifier);
			if (!_ofLiterals.TryGetValue(key, out var sets))
				_ofLiterals[key] = sets = [];
			var set = sets.FirstOrDefault(held => held.Chars == chars).Field;
			if (set is null)
			{
				var depth = 0;
				for (var based = declaration.Base; based is not null; based = _classes.GetValueOrDefault((based.Unit, based.Name))?.Base)
					depth++;
				var prefix = depth == 0 ? "Set_" : $"Set_{depth}_";
				var number = sets.Count + 1;
				while (IsTaken(declaration, prefix + number) || sets.Any(held => held.Field.Identifier == prefix + number))
					number++;
				set = Field(prefix + number, true, values, new Literal(chars.Length, IrType.Int), declaration.Place);
				sets.Add((chars, set));
			}

			Found = true;
			return new FieldRef(null, new TypeReference(declaration.Identifier, _unit, false, IsValue: declaration.IsValue, IsStruct: declaration.IsStruct), set.Identifier, set.Type);
		}

		private FieldDecl Field(string name, bool isPrivate, Expr values, Expr count, Place? place)
		{
			var type = new IrType(Kind.Object, Reference: _searchValues);
			return new FieldDecl(name, type, true, true, isPrivate, feature is null ? null : Of("Of", values.Type.Kind == Kind.String, [values, new Literal(0, IrType.Int), count], type), place);
		}

		/// <summary>A call of a method of search_values, or of its body for a span over a string.</summary>
		private Call Of(string method, bool onText, IReadOnlyList<Expr> arguments, IrType type) =>
			new(null, _searchValues, onText ? method + "OnText" : method, arguments, false, type, feature!.Methods.First(declared => declared.Identifier == method).Signature);

		/// <summary>
		/// Whether a class or a base of it declares a member of the name, because Dart refuses a static field of the name of
		/// an instance member that the class inherits.
		/// </summary>
		private bool IsTaken(ClassDecl declaration, string name)
		{
			var camel = Emitter.Camel(name);
			for (var declared = declaration; declared is not null; declared = BaseOf(declared))
			{
				if (declared.Fields.Any(field => Emitter.Camel(field.Identifier) == camel) || declared.Methods.Any(method => Emitter.Camel(method.Identifier) == camel))
					return true;
			}

			return false;
		}

		/// <summary>The base class of the sources, or null for a class without one.</summary>
		private ClassDecl? BaseOf(ClassDecl declaration) =>
			declaration.Base is { } based ? _classes.GetValueOrDefault((based.Unit, based.Name)) : null;

		/// <summary>The chars of a literal or of an array of literals longer than <see cref="LongestCompared"/>, or null for another value.</summary>
		private static string? CharsOf(Expr value)
		{
			var chars = value switch
			{
				Literal { Value: string text } => text,
				ArrayLiteral { Elements: var elements } when elements.All(element => element is Literal { Value: char }) => string.Concat(elements.Select(element => (char)((Literal)element).Value)),
				_ => null,
			};
			return chars?.Length > LongestCompared ? chars : null;
		}
	}
}
