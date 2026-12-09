using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Json.Converters;

/// <summary>
/// Serializes and deserializes <see cref="SwedishOfficialId"/> values, dispatching on read to the concrete subtype.
/// A person is written as a string in a chosen <see cref="PnrFormat"/>, <see cref="PnrFormat.LongFormat"/> by
/// default; an <see cref="OrganisationId"/> is written as <see cref="SwedishOfficialId.ToRoundTripString"/>
/// whatever the format. Reading accepts every form.
/// </summary>
/// <remarks>
/// <para>
/// Only the four formats that keep the person are accepted: see <see cref="CivitasIdSwedenJsonConverters"/>.
/// </para>
/// <para>
/// A separator format reads the clock: "+" appears from the calendar year the person turns 100. A separated
/// short form is accurate only for the calendar year it was written in; read in a later year, a person who has
/// since turned 100 comes back as someone born a century later. Use a long format to avoid this. The clock is
/// the one given, or the system clock in Stockholm civil time.
/// </para>
/// </remarks>
[PublicAPI]
public sealed class SwedishOfficialIdJsonConverter : JsonConverter<SwedishOfficialId>
{
    private readonly PersonFormat _format;

    /// <summary>Creates a converter that writes <see cref="PnrFormat.LongFormat"/>, read against the system clock.</summary>
    public SwedishOfficialIdJsonConverter()
        : this(PnrFormat.LongFormat)
    {
    }

    /// <summary>Creates a converter that writes <paramref name="format"/>.</summary>
    /// <param name="format">The format to write. It must be supported by <see cref="CivitasIdSwedenJsonConverters.IsSupported"/>.</param>
    /// <param name="timeProvider">The clock to read, or <see langword="null"/> for the system clock.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="format"/> is not supported.</exception>
    public SwedishOfficialIdJsonConverter(PnrFormat format, TimeProvider? timeProvider = null)
        : this(PersonFormat.For(format, timeProvider))
    {
    }

    internal SwedishOfficialIdJsonConverter(PersonFormat format)
    {
        _format = format;
    }

    /// <inheritdoc />
    public override bool HandleNull => true;

    /// <inheritdoc />
    public override SwedishOfficialId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType == JsonTokenType.Null
            ? throw new JsonException("SwedishOfficialId is null")
            : SwedishOfficialId.ParseAny(reader.GetString() ?? throw new JsonException("SwedishOfficialId is null"), _format.Clock);
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, SwedishOfficialId value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(value);
        writer.WriteStringValue(value switch
        {
            PhysicalPersonId person => _format.Write(person),
            OrganisationId organisation => organisation.ToRoundTripString(),
            _ => throw new UnreachableException($"Unsupported {nameof(SwedishOfficialId)} subtype: {value.GetType()}.")
        });
    }
}
