using System.Text.Json;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Internal;

namespace Civitas.Id.Sweden.Json.Converters;

/// <summary>
/// How the person converters write: a supported <see cref="PnrFormat"/> and the clock that format reads.
/// The one place that validates the format and defaults the clock: <see cref="For"/> is the only way to make one.
/// </summary>
internal sealed record PersonFormat
{
    private PersonFormat(PnrFormat format, TimeProvider clock)
    {
        Format = format;
        Clock = clock;
    }

    /// <summary>A format <see cref="CivitasIdSwedenJsonConverters.IsSupported"/> accepts.</summary>
    private PnrFormat Format { get; }

    /// <summary>The clock the separator and century are read against.</summary>
    private TimeProvider Clock { get; }

    /// <summary>Validates <paramref name="format"/>; a <see langword="null"/> clock becomes the system clock.</summary>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="format"/> is not supported.</exception>
    public static PersonFormat For(PnrFormat format, TimeProvider? clock)
    {
        return CivitasIdSwedenJsonConverters.RejectionReason(format) is { } reason
            ? throw CivitasIdSwedenJsonConverters.Reject(format, reason)
            : new PersonFormat(format, clock ?? TimeProvider.System);
    }

    /// <summary>The JSON text of <paramref name="id"/> in this format.</summary>
    /// <exception cref="JsonException">
    /// The format is <see cref="PnrFormat.ShortFormatWithSeparator"/> and the text would not read back as the same person.
    /// </exception>
    public string TextOf(PhysicalPersonId id) =>
        Format == PnrFormat.ShortFormatWithSeparator ? CheckedTextOf(id) : id.Format(Format, Clock);

    /// <summary>A parser for the text of a value of <typeparamref name="T"/>, fixed to this format's clock.</summary>
    /// <param name="parse">Parses the text against a clock.</param>
    public Func<string, T> Parser<T>(Func<string, TimeProvider, T> parse)
    {
        var clock = Clock;
        return text => parse(text, clock);
    }

    /// <summary>
    /// The text of <paramref name="id"/>, once it has read back as the same person. Two digits and a separator tell
    /// apart only the 200 birth years up to the year of writing, and are not read for a birth date after the date of
    /// writing, while a number can carry any year from 1800 to 2099. The text is read back, rather than the date
    /// compared, so that core's rules are not repeated here. The date is resolved once, so that a new year cannot start
    /// between writing and reading.
    /// </summary>
    private string CheckedTextOf(PhysicalPersonId id)
    {
        var today = SwedenClock.Today(Clock);
        var text = id.Format(Format, today);
        return SwedishOfficialId.TryParseAny(text, today, out var read) && id.Equals(read)
            ? text
            : throw new JsonException(
                $"{id.GetType().Name} cannot be written as {Format}: " +
                "the text would not read back as the same person on the date of writing. Use a long format.");
    }
}
