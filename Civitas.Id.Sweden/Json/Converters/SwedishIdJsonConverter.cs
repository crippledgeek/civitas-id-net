using System.Text.Json;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Core;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Json.Converters;

/// <summary>
/// The common base of the JSON converters of the ID types: reads a <typeparamref name="TId"/> from a JSON string and
/// writes it as one. Each converter chooses how the text is parsed and which text is written. Its constructor is
/// private protected, so code outside this library and its friend assemblies cannot derive from it.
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
        // The serializer handles null itself, so GetString has a string to return or throws for another token.
        // https://learn.microsoft.com/en-us/dotnet/api/system.text.json.serialization.jsonconverter-1.handlenull
        return _parse(reader.GetString()!);
    }

    /// <inheritdoc />
    public sealed override void Write(Utf8JsonWriter writer, TId value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(value);
        writer.WriteStringValue(_text(value));
    }
}
