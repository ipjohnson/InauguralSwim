using System.Text.Json;

namespace InauguralSwim.Features;

/// <summary>
/// <c>System.Text.Json.JsonDocumentOptions</c> as .NET has it: how a document treats comments, which it skips or refuses,
/// whether it takes trailing commas, and its maximum depth, where 0 is .NET's default of 64. Each setter throws where
/// .NET's throws, so comments that a document would keep throw.
/// </summary>
internal struct JsonDocumentOptions
{
	private JsonCommentHandling _commentHandling;
	private int _maxDepth;

	public JsonCommentHandling CommentHandling
	{
		get => _commentHandling;
		set
		{
			if ((int)value > (int)JsonCommentHandling.Skip)
				throw new ArgumentOutOfRangeException(nameof(value), "Comments cannot be stored in a JsonDocument, only the Skip and Disallow comment handling modes are supported.");
			_commentHandling = value;
		}
	}

	public int MaxDepth
	{
		get => _maxDepth;
		set
		{
			if (value < 0)
				throw new ArgumentOutOfRangeException(nameof(value), "Max depth must be positive.");
			_maxDepth = value;
		}
	}

	public bool AllowTrailingCommas { get; set; }
}
