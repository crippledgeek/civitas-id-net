using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;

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
    public string TextOf(PhysicalPersonId id) => id.Format(Format, Clock);

    /// <summary>A parser for the text of a value of <typeparamref name="T"/>, fixed to this format's clock.</summary>
    /// <param name="parse">Parses the text against a clock.</param>
    public Func<string, T> Parser<T>(Func<string, TimeProvider, T> parse)
    {
        var clock = Clock;
        return text => parse(text, clock);
    }
}
