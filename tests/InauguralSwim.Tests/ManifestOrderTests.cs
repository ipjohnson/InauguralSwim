using System.Text.Json;

namespace InauguralSwim.Tests;

/// <summary>
/// Holds the keys of the built-in binding file and of the runtime's manifest in ordinal order, so that two changes that
/// add keys to one of them add them at different lines.
/// </summary>
public sealed class ManifestOrderTests
{
	/// <summary>Each key of the file comes after the key above it in ordinal order.</summary>
	[VerifyTest]
	[Row("bindings.json")]
	[Row("runtime/features.json")]
	public void TheKeysOfTheFileAreInOrdinalOrder(string resource)
	{
		using var stream = typeof(Target).Assembly.GetManifestResourceStream(resource)!;
		using var reader = new StreamReader(stream);
		var key = OutOfPlace(reader.ReadToEnd());

		(key is null ? null : $"{resource}: the key {key} is out of place. Each key goes in its place in ordinal order.").Should().BeNull();
	}

	/// <summary>The first key that does not come after the key above it in ordinal order is named, and none when each does.</summary>
	[VerifyTest]
	[Row("""{ "a": 1, "b": 2, "c": 3 }""", null)]
	[Row("""{ "a": 1, "c": 2, "b": 3 }""", "b")]
	[Row("""{ "b": 1, "a": 2, "d": 3, "c": 4 }""", "a")]
	[Row("""{ "B": 1, "a": 2 }""", null)]
	[Row("""{ "a": 1, "B": 2 }""", "B")]
	[Row("""{ "a": 1, "a": 2 }""", "a")]
	public void TheFirstKeyOutOfPlaceIsNamed(string json, string? key) => OutOfPlace(json).Should().Be(key);

	/// <summary>The first key of a JSON object that does not come after the key above it in ordinal order, or null.</summary>
	private static string? OutOfPlace(string json)
	{
		using var document = JsonDocument.Parse(json);
		string? above = null;
		foreach (var property in document.RootElement.EnumerateObject())
		{
			if (above is not null && string.CompareOrdinal(above, property.Name) >= 0)
				return property.Name;
			above = property.Name;
		}

		return null;
	}
}
