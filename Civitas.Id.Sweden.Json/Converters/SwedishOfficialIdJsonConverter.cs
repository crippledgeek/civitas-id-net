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
/// <inheritdoc cref="CivitasIdSwedenJsonConverters" path="/remarks"/>
/// </remarks>
[PublicAPI]
public sealed class SwedishOfficialIdJsonConverter : JsonConverter<SwedishOfficialId>
{
    private static readonly Func<string, TimeProvider, SwedishOfficialId> ParseText = SwedishOfficialId.ParseAny;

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
        return _format.Read(ref reader, ParseText, nameof(SwedishOfficialId));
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
