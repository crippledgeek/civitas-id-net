using System.Text.Json;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Json.Converters;

/// <summary>
/// Serializes and deserializes <see cref="PersonalId"/> values as strings in a chosen <see cref="PnrFormat"/>:
/// <see cref="PnrFormat.LongFormat"/> by default. Reading accepts every form.
/// </summary>
/// <inheritdoc cref="CivitasIdSwedenJsonConverters" path="/remarks"/>
[PublicAPI]
public sealed class PersonalIdJsonConverter : JsonConverter<PersonalId>
{
    private static readonly Func<string, TimeProvider, PersonalId> ParseAgainst = PersonalId.Parse;

    private readonly Func<string, PersonalId> _parse;
    private readonly Func<PersonalId, string> _text;

    /// <summary>Creates a converter that writes <see cref="PnrFormat.LongFormat"/>, read against the system clock.</summary>
    public PersonalIdJsonConverter()
        : this(PnrFormat.LongFormat)
    {
    }

    /// <summary>Creates a converter that writes <paramref name="format"/>.</summary>
    /// <param name="format">The format to write. It must be supported by <see cref="CivitasIdSwedenJsonConverters.IsSupported"/>.</param>
    /// <param name="timeProvider">The clock to read, or <see langword="null"/> for the system clock.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="format"/> is not supported.</exception>
    public PersonalIdJsonConverter(PnrFormat format, TimeProvider? timeProvider = null)
        : this(PersonFormat.For(format, timeProvider))
    {
    }

    internal PersonalIdJsonConverter(PersonFormat format)
    {
        _parse = format.Parser(ParseAgainst);
        _text = format.TextOf;
    }

    /// <inheritdoc />
    public override bool HandleNull => true;

    /// <inheritdoc />
    public override PersonalId Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        return JsonStrings.Read(ref reader, _parse);
    }

    /// <inheritdoc />
    public override void Write(Utf8JsonWriter writer, PersonalId value, JsonSerializerOptions options)
    {
        JsonStrings.Write(writer, value, _text);
    }
}
