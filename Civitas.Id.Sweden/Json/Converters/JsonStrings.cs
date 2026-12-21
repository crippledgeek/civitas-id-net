using System.Text.Json;

namespace Civitas.Id.Sweden.Json.Converters;

/// <summary>The read and write steps every ID converter shares: a JSON string in, a JSON string out.</summary>
internal static class JsonStrings
{
    /// <summary>Reads the JSON string at <paramref name="reader"/> with <paramref name="parse"/>.</summary>
    /// <param name="reader">The reader, positioned on the value.</param>
    /// <param name="parse">Parses the text; held once per converter.</param>
    public static T Read<T>(ref Utf8JsonReader reader, Func<string, T> parse)
    {
        // The serializer handles null itself, so GetString has a string to return or throws for another token.
        // https://learn.microsoft.com/en-us/dotnet/api/system.text.json.serialization.jsonconverter-1.handlenull
        return parse(reader.GetString()!);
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
