using System.Text.Json;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Core;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Json.Converters;

/// <summary>
///     Serializes and deserializes <see cref="PartialBirthDate" /> as its known parts: <c>"1984-07-05"</c>,
///     <c>"1984-07"</c> or <c>"1984"</c>, and <c>null</c> when no part is known.
/// </summary>
/// <remarks>
///     These are the forms of the type <c>date</c> in HL7 FHIR R5. Any other JSON gives a <see cref="JsonException" />,
///     which does not contain the value. A <c>PartialBirthDate?</c> reads <c>null</c> as no value, not as
///     <see cref="PartialBirthDate.Unknown" />.
/// </remarks>
[PublicAPI]
public sealed class PartialBirthDateJsonConverter : JsonConverter<PartialBirthDate>
{
    /// <summary>True, because <c>null</c> is <see cref="PartialBirthDate.Unknown" />.</summary>
    public override bool HandleNull => true;

    /// <inheritdoc />
    public override PartialBirthDate Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        // For a token that is not a string, GetString throws what the serializer turns into a JsonException.
        var text = reader.GetString();
        if (text is null) return PartialBirthDate.Unknown;
        return PartialBirthDate.TryParse(text, null, out var date) ? date : throw new JsonException();
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, PartialBirthDate value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);

        writer.WriteStringValue(value.Text); // A null text is written as null.
    }
}
