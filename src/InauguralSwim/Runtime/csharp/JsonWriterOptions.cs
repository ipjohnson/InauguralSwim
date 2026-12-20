namespace InauguralSwim.Features;

/// <summary>
/// <c>System.Text.Json.JsonWriterOptions</c> as .NET has it, with its members Encoder, Indented, MaxDepth and
/// SkipValidation. The subset declares no setter of a readonly struct, so each member has a method that gives a copy with
/// the member set, as <c>WithIndented</c>, which the transpiler calls for each member that an object initializer sets.
/// MaxDepth is 0 until it is set, and the writer then takes 1000, as .NET's does.
/// </summary>
internal readonly struct JsonWriterOptions
{
	private readonly JavaScriptEncoder? _encoder;
	private readonly bool _indented;
	private readonly int _maxDepth;
	private readonly bool _skipValidation;

	private JsonWriterOptions(JavaScriptEncoder? encoder, bool indented, int maxDepth, bool skipValidation)
	{
		_encoder = encoder;
		_indented = indented;
		_maxDepth = maxDepth;
		_skipValidation = skipValidation;
	}

	public JavaScriptEncoder? Encoder => _encoder;

	public bool Indented => _indented;

	public int MaxDepth => _maxDepth;

	public bool SkipValidation => _skipValidation;

	public JsonWriterOptions WithEncoder(JavaScriptEncoder? value) => new(value, _indented, _maxDepth, _skipValidation);

	public JsonWriterOptions WithIndented(bool value) => new(_encoder, value, _maxDepth, _skipValidation);

	public JsonWriterOptions WithMaxDepth(int value)
	{
		if (value < 0)
			throw new ArgumentOutOfRangeException(nameof(value), "The max depth is negative.");
		return new(_encoder, _indented, value, _skipValidation);
	}

	public JsonWriterOptions WithSkipValidation(bool value) => new(_encoder, _indented, _maxDepth, value);
}
