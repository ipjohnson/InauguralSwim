using System.Text.Json;

namespace InauguralSwim.Features;

/// <summary>
/// <c>System.Text.Json.JsonReaderOptions</c> as .NET has it: how a reader treats comments, whether it takes trailing
/// commas, and its maximum depth, where 0 is .NET's default of 64. Each setter throws where .NET's throws.
/// </summary>
internal struct JsonReaderOptions
{
	private JsonCommentHandling _commentHandling;
	private int _maxDepth;

	public JsonCommentHandling CommentHandling
	{
		get => _commentHandling;
		set
		{
			if ((int)value > (int)JsonCommentHandling.Allow)
				throw new ArgumentOutOfRangeException(nameof(value), "The JsonCommentHandling enum must be set to one of the supported values.");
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
