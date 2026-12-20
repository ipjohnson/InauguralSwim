using System.Text.Json;

namespace InauguralSwim.Features;

/// <summary>
/// <c>System.Text.Json.JsonElement</c> as .NET has it: a value of a document, its row in the document of the feature
/// json_document. Its zero has no document and is of the kind Undefined. Each member throws InvalidOperationException for
/// a value of another kind, and for the zero, as .NET's does.
/// </summary>
internal readonly struct JsonElement
{
	private readonly JsonDocument? _document;
	private readonly int _row;

	internal JsonElement(JsonDocument document, int row)
	{
		_document = document;
		_row = row;
	}

	public JsonValueKind ValueKind => _document == null ? JsonValueKind.Undefined : _document.KindAt(_row);

	public string? GetString()
	{
		var kind = KindOf();
		if (kind == JsonValueKind.Null)
			return null;
		Require(JsonValueKind.String, kind);
		return _document!.TextAt(_row);
	}

	public double GetDouble()
	{
		Require(JsonValueKind.Number, KindOf());
		return _document!.NumberAt(_row);
	}

	public JsonObjectEnumerator EnumerateObject()
	{
		Require(JsonValueKind.Object, KindOf());
		return new JsonObjectEnumerator(_document!, _row);
	}

	public JsonArrayEnumerator EnumerateArray()
	{
		Require(JsonValueKind.Array, KindOf());
		return new JsonArrayEnumerator(_document!, _row);
	}

	private JsonValueKind KindOf()
	{
		if (_document == null)
			throw new InvalidOperationException("Operation is not valid due to the current state of the object.");
		return _document.KindAt(_row);
	}

	private static void Require(JsonValueKind wanted, JsonValueKind kind)
	{
		if (kind != wanted)
			throw new InvalidOperationException($"The requested operation requires an element of type '{KindName(wanted)}', but the target element has type '{KindName(kind)}'.");
	}

	private static string KindName(JsonValueKind kind)
	{
		switch (kind)
		{
			case JsonValueKind.Object:
				return "Object";
			case JsonValueKind.Array:
				return "Array";
			case JsonValueKind.String:
				return "String";
			case JsonValueKind.Number:
				return "Number";
			case JsonValueKind.True:
				return "True";
			case JsonValueKind.False:
				return "False";
			case JsonValueKind.Null:
				return "Null";
			default:
				return "Undefined";
		}
	}
}
