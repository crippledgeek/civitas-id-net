using System.Text.Json;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Json.Converters;

/// <summary>
/// Serializes and deserializes <see cref="CoordinationId"/> values as strings in a chosen <see cref="PnrFormat"/>:
/// <see cref="PnrFormat.LongFormat"/> by default. Reading accepts every form.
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
public sealed class CoordinationIdJsonConverter : JsonConverter<CoordinationId>
{
    private readonly PersonFormat _format;

    /// <summary>Creates a converter that writes <see cref="PnrFormat.LongFormat"/>, read against the system clock.</summary>
    public CoordinationIdJsonConverter()
        : this(PnrFormat.LongFormat)
    {
    }

    /// <summary>Creates a converter that writes <paramref name="format"/>.</summary>
    /// <param name="format">The format to write. It must be supported by <see cref="CivitasIdSwedenJsonConverters.IsSupported"/>.</param>
    /// <param name="timeProvider">The clock to read, or <see langword="null"/> for the system clock.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="format"/> is not supported.</exception>
    public CoordinationIdJsonConverter(PnrFormat format, TimeProvider? timeProvider = null)
        : this(PersonFormat.For(format, timeProvider))
    {
    }

    internal CoordinationIdJsonConverter(PersonFormat format)
    {
        _format = format;
    }

    /// <inheritdoc />
    public override bool HandleNull => true;

    /// <inheritdoc />
    public override CoordinationId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return reader.TokenType == JsonTokenType.Null
            ? throw new JsonException("CoordinationId is null")
            : CoordinationId.Parse(reader.GetString() ?? throw new JsonException("CoordinationId is null"), _format.Clock);
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, CoordinationId value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        ArgumentNullException.ThrowIfNull(value);
        writer.WriteStringValue(_format.Write(value));
    }
}
