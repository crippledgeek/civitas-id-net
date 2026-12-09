using System.Text.Json;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Core;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Json.Converters;

/// <summary>
/// Serializes and deserializes <see cref="OrganisationId"/> values as
/// <see cref="OrganisationId.ToRoundTripString"/>: the 10-digit number for a legal person,
/// the bearer's 12-digit personnummer or samordningsnummer for a sole trader (Enskild firma).
/// </summary>
[PublicAPI]
public sealed class OrganisationIdJsonConverter : JsonConverter<OrganisationId>
{
    /// <inheritdoc />
    public override bool HandleNull => true;

    /// <inheritdoc />
    public override OrganisationId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType == JsonTokenType.Null
            ? throw new JsonException("OrganisationId is null")
            : OrganisationId.Parse(reader.GetString() ?? throw new JsonException("OrganisationId is null"));
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, OrganisationId value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(value);
        writer.WriteStringValue(value.ToRoundTripString());
    }
}
