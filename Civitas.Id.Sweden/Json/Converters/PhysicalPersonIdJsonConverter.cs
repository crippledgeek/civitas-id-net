using System.Text.Json;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Format;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Json.Converters;

/// <summary>
/// Serializes and deserializes <see cref="PhysicalPersonId"/> values as strings in a chosen <see cref="PnrFormat"/>:
/// <see cref="PnrFormat.LongFormat"/> by default. Reading accepts every form of a personnummer or a samordningsnummer,
/// and gives a <see cref="PersonalId"/> or a <see cref="CoordinationId"/>; a legal person's number is rejected.
/// </summary>
/// <inheritdoc cref="CivitasIdSwedenJsonConverters" path="/remarks"/>
[PublicAPI]
public sealed class PhysicalPersonIdJsonConverter : JsonConverter<PhysicalPersonId>
{
    private static readonly Func<string, TimeProvider, PhysicalPersonId> ParseAgainst = static (text, clock) =>
        SwedishOfficialId.ParseAny(text, clock) as PhysicalPersonId
        ?? throw new InvalidIdNumberException(text, InvalidIdNumberReason.UnsupportedIdType);

    private readonly Func<string, PhysicalPersonId> _parse;
    private readonly Func<PhysicalPersonId, string> _text;

    /// <summary>Creates a converter that writes <see cref="PnrFormat.LongFormat"/>, read against the system clock.</summary>
    public PhysicalPersonIdJsonConverter()
        : this(PnrFormat.LongFormat)
    {
    }

    /// <summary>Creates a converter that writes <paramref name="format"/>.</summary>
    /// <param name="format">The format to write. It must be supported by <see cref="CivitasIdSwedenJsonConverters.IsSupported"/>.</param>
    /// <param name="timeProvider">The clock to read, or <see langword="null"/> for the system clock.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="format"/> is not supported.</exception>
    public PhysicalPersonIdJsonConverter(PnrFormat format, TimeProvider? timeProvider = null)
        : this(PersonFormat.For(format, timeProvider))
    {
    }

    internal PhysicalPersonIdJsonConverter(PersonFormat format)
    {
        _parse = format.Parser(ParseAgainst);
        _text = format.TextOf;
    }

    /// <inheritdoc />
    public override PhysicalPersonId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return JsonStrings.Read(ref reader, _parse);
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, PhysicalPersonId value, JsonSerializerOptions options)
    {
        JsonStrings.Write(writer, value, _text);
    }
}
