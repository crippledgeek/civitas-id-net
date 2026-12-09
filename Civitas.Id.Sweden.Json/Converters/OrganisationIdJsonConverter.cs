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
    private static readonly Func<string, OrganisationId> Parse = OrganisationId.Parse;
    private static readonly Func<OrganisationId, string> Text = id => id.ToRoundTripString();

    /// <inheritdoc />
    public override bool HandleNull => true;

    /// <inheritdoc />
    public override OrganisationId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return JsonStrings.Read(ref reader, Parse);
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, OrganisationId value, JsonSerializerOptions options)
    {
        JsonStrings.Write(writer, value, Text);
    }
}
