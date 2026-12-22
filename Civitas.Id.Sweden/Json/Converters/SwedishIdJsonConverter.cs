using System.Text.Json;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Core;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Json.Converters;

/// <summary>
/// The common base of the JSON converters of the ID types: reads a <typeparamref name="TId"/> from a JSON string and
/// writes it as one, and reads and writes a dictionary key the same way. Each converter chooses how the text is parsed
/// and which text is written. Its constructor is private protected, so code outside this library and its friend
/// assemblies cannot derive from it.
/// </summary>
/// <typeparam name="TId">The ID type converted.</typeparam>
[PublicAPI]
public abstract class SwedishIdJsonConverter<TId> : JsonConverter<TId>
    where TId : SwedishOfficialId
{
    private readonly Func<string, TId> _parse;
    private readonly Func<TId, string> _text;

    private protected SwedishIdJsonConverter(Func<string, TId> parse, Func<TId, string> text)
    {
        _parse = parse;
        _text = text;
    }

    /// <inheritdoc />
    public sealed override TId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        // The serializer handles null itself, so GetString has a string to return or throws for another token. A
        // dictionary key is a property name, which GetString returns as well.
        // https://learn.microsoft.com/en-us/dotnet/api/system.text.json.serialization.jsonconverter-1.handlenull
        return _parse(reader.GetString()!);
    }

    /// <inheritdoc />
    public sealed override void Write(Utf8JsonWriter writer, TId value, JsonSerializerOptions options)
    {
        WriteText(writer, value, static (json, text) => json.WriteStringValue(text));
    }

    /// <summary>Reads a dictionary key as <see cref="Read" /> reads a value.</summary>
    /// <inheritdoc />
    public sealed override TId ReadAsPropertyName(
        ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return Read(ref reader, typeToConvert, options);
    }

    /// <summary>Writes a dictionary key as the text <see cref="Write" /> writes for a value.</summary>
    /// <inheritdoc />
    public sealed override void WriteAsPropertyName(Utf8JsonWriter writer, TId value, JsonSerializerOptions options)
    {
        WriteText(writer, value, static (json, text) => json.WritePropertyName(text));
    }

    private void WriteText(Utf8JsonWriter writer, TId value, Action<Utf8JsonWriter, string> write)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(value);
        write(writer, _text(value));
    }
}
