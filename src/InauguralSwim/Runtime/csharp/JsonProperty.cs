namespace InauguralSwim.Features;

/// <summary>
/// <c>System.Text.Json.JsonProperty</c> as .NET has it: a property of an object of a document, the row of its name in the
/// document of the feature json_document, whose value is the next row.
/// </summary>
internal readonly struct JsonProperty
{
	private readonly JsonDocument? _document;
	private readonly int _row;

	internal JsonProperty(JsonDocument document, int row)
	{
		_document = document;
		_row = row;
	}

	public string Name => Document().TextAt(_row);

	public JsonElement Value => new(Document(), _row + 1);

	private JsonDocument Document() =>
		_document ?? throw new InvalidOperationException("Operation is not valid due to the current state of the object.");
}
