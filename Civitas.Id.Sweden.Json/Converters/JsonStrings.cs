using System.Text.Json;

namespace Civitas.Id.Sweden.Json.Converters;

/// <summary>The read and write steps every converter shares: a JSON string in, a JSON string out.</summary>
internal static class JsonStrings
{
    /// <summary>Reads the JSON string at <paramref name="reader"/> with <paramref name="parse"/>.</summary>
    /// <param name="reader">The reader, positioned on the value.</param>
    /// <param name="parse">Parses the text; held once per converter.</param>
    /// <exception cref="JsonException">The value is null.</exception>
    public static T Read<T>(ref Utf8JsonReader reader, Func<string, T> parse)
    {
        // GetString returns null for a Null token, and throws for any token that is neither a string nor null.
        // https://learn.microsoft.com/en-us/dotnet/api/system.text.json.utf8jsonreader.getstring
        return parse(reader.GetString() ?? throw new JsonException($"{typeof(T).Name} is null"));
    }

    /// <summary>Writes <paramref name="text"/> of <paramref name="value"/> as a JSON string.</summary>
    /// <param name="writer">The writer.</param>
    /// <param name="value">The value; never null.</param>
    /// <param name="text">The JSON text of the value; held once per converter.</param>
    public static void Write<T>(Utf8JsonWriter writer, T value, Func<T, string> text)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(value);
        writer.WriteStringValue(text(value));
    }
}
