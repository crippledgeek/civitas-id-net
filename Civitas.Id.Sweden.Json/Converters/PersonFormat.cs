using System.Text.Json;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;

namespace Civitas.Id.Sweden.Json.Converters;

/// <summary>
/// How the person converters write: a supported <see cref="PnrFormat"/> and the clock that format reads.
/// The one place that validates the format and defaults the clock.
/// </summary>
/// <param name="Format">A format <see cref="CivitasIdSwedenJsonConverters.IsSupported"/> accepts.</param>
/// <param name="Clock">The clock the separator and century are read against.</param>
internal readonly record struct PersonFormat(PnrFormat Format, TimeProvider Clock)
{
    /// <summary>Validates <paramref name="format"/>; a <see langword="null"/> clock becomes the system clock.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="format"/> is not supported.</exception>
    public static PersonFormat For(PnrFormat format, TimeProvider? clock)
    {
        return CivitasIdSwedenJsonConverters.IsSupported(format)
            ? new PersonFormat(format, clock ?? TimeProvider.System)
            : throw CivitasIdSwedenJsonConverters.Reject(format);
    }

    /// <summary>The JSON text of <paramref name="id"/> in this format.</summary>
    public string Write(PhysicalPersonId id) => id.Format(Format, Clock);

    /// <summary>
    /// Reads the JSON string at <paramref name="reader"/> with <paramref name="parse"/>, against this format's clock.
    /// </summary>
    /// <param name="reader">The reader, positioned on the value.</param>
    /// <param name="parse">Parses the text against the clock; held once per converter.</param>
    /// <param name="typeName">The name of the type, for the message when the value is null.</param>
    /// <exception cref="JsonException">The value is null.</exception>
    public T Read<T>(ref Utf8JsonReader reader, Func<string, TimeProvider, T> parse, string typeName)
    {
        ArgumentNullException.ThrowIfNull(parse);
        var text = reader.TokenType == JsonTokenType.Null ? null : reader.GetString();
        return parse(text ?? throw new JsonException($"{typeName} is null"), Clock);
    }
}
