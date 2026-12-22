using System.Collections.Frozen;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Format;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Json.Converters;

/// <summary>
/// The rule for which <see cref="PnrFormat"/> values JSON can write, and the one place that adds the
/// format-aware converters to a converter list.
/// </summary>
/// <remarks>
/// <para>
/// JSON writes only the four formats that carry the century or a separator that marks it:
/// <see cref="PnrFormat.LongFormat"/>, <see cref="PnrFormat.LongFormatWithSeparator"/>,
/// <see cref="PnrFormat.LongFormatWithStandardSeparator"/> and <see cref="PnrFormat.ShortFormatWithSeparator"/>.
/// <see cref="PnrFormat.ShortFormat"/> and <see cref="PnrFormat.ShortFormatWithStandardSeparator"/> carry no
/// century marker, so a person aged 100 or more would read back as someone born a century later. An undefined
/// value is rejected too.
/// </para>
/// <para>
/// <see cref="PnrFormat.LongFormatWithSeparator"/> and <see cref="PnrFormat.ShortFormatWithSeparator"/> infer their
/// separator from the clock: "+" appears from the calendar year the person turns 100.
/// <see cref="PnrFormat.LongFormatWithStandardSeparator"/> always writes a hyphen and reads no clock. A separated
/// short form is accurate only for the calendar year it was written in; read in a later year, a person who has
/// since turned 100 comes back as someone born a century later. Use a long format to avoid this. The clock is
/// the one given, or the system clock in Stockholm civil time.
/// </para>
/// <para>
/// Writing an inferred separator, and reading a person's number without its century, throw
/// <see cref="InvalidOperationException"/> on a host without data for the time zone <c>Europe/Stockholm</c>.
/// </para>
/// <para>
/// <see cref="PnrFormat.ShortFormatWithSeparator"/> can express only the 200 birth years up to and including the
/// year of writing: in 2026, 1827 to 2026. Writing a person born outside them or after the date of writing throws
/// <see cref="System.Text.Json.JsonException"/>, because the text would not read back as the same person.
/// So does writing a samordningsnummer with an unknown birth year that was read with century 18 or 19.
/// The message names the type and the reason, never the number. The long formats carry the century and write every
/// person.
/// </para>
/// <para>
/// Reading still accepts such a number when it is sent with its century. An app that stores one then fails every
/// time it writes JSON that contains it, lists with other people included. With this format, reject such birth
/// dates on input, or use a long format. A number with an unknown birth year is one of them when its
/// <see cref="Core.PhysicalPersonId.KnownBirthDate"/> has no year and its long format does not start with 20.
/// </para>
/// </remarks>
[PublicAPI]
public static class CivitasIdSwedenJsonConverters
{
    private const string UndefinedReason = "it is not defined";

    private const string CenturyReason =
        "a person aged 100 or more would read back as someone born a century later";

    private static readonly FrozenSet<PnrFormat> Supported = FrozenSet.ToFrozenSet(
    [
        PnrFormat.LongFormat,
        PnrFormat.LongFormatWithSeparator,
        PnrFormat.LongFormatWithStandardSeparator,
        PnrFormat.ShortFormatWithSeparator
    ]);

    /// <summary>The name of the parameter that carries the format, as reported by a rejection.</summary>
    internal const string FormatParameterName = "format";

    /// <summary>Whether JSON can write <paramref name="format"/> with the century or a separator that marks it.</summary>
    /// <param name="format">The format to test.</param>
    /// <returns><see langword="true"/> for the four accepted formats only.</returns>
    [Pure]
    public static bool IsSupported(PnrFormat format) => RejectionReason(format) is null;

    /// <summary>
    /// Why JSON cannot write <paramref name="format"/>, or <see langword="null"/> when it can. The one source of
    /// which formats JSON writes and why the others are rejected: <see cref="IsSupported"/>, the converters'
    /// constructors, <see cref="Add"/> and registration all report it.
    /// </summary>
    /// <param name="format">The format to test.</param>
    /// <returns>
    /// <see langword="null"/> for the four accepted formats; for <see cref="PnrFormat.ShortFormat"/> and
    /// <see cref="PnrFormat.ShortFormatWithStandardSeparator"/>, that the century is lost; for an undefined value,
    /// that it is not defined.
    /// </returns>
    [Pure]
    public static string? RejectionReason(PnrFormat format) =>
        Supported.Contains(format) ? null
        : Enum.IsDefined(format) ? CenturyReason
        : UndefinedReason;

    /// <summary>
    /// The failure an options rule reports when the option named <paramref name="optionName"/> holds
    /// <paramref name="format"/>: <c>"{optionName} {format}: {reason}"</c>, the reason being
    /// <see cref="RejectionReason"/>; or <see langword="null"/> when JSON can write <paramref name="format"/>.
    /// </summary>
    /// <param name="optionName">The name of the option that holds the format.</param>
    /// <param name="format">The format to test.</param>
    /// <returns><see langword="null"/> for the four accepted formats; the failure otherwise.</returns>
    /// <exception cref="ArgumentException">
    /// <paramref name="optionName"/> is <see langword="null"/>, empty or white space.
    /// </exception>
    [Pure]
    public static string? RejectionMessage(string optionName, PnrFormat format)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(optionName);
        return RejectionReason(format) is { } reason ? $"{optionName} {format}: {reason}" : null;
    }

    /// <summary>
    /// Adds the converters for <see cref="Core.PersonalId"/>, <see cref="Core.CoordinationId"/>,
    /// <see cref="Core.PhysicalPersonId"/>, <see cref="Core.OrganisationId"/> and
    /// <see cref="Core.SwedishOfficialId"/>, in that order, with persons written in <paramref name="format"/>. Without
    /// them, each type is written by its own converter, with persons in <see cref="PnrFormat.LongFormat"/>.
    /// </summary>
    /// <param name="converters">The list to add to.</param>
    /// <param name="format">The format persons are written in. It must be supported.</param>
    /// <param name="timeProvider">
    /// The clock that decides the date of writing and reading, or <see langword="null"/> for the system clock
    /// (read in Stockholm civil time). The inferred separator, and the century and the latest birth date accepted of a
    /// number without its century, depend on that date. A separated short form is accurate only for the calendar year it
    /// was written in, and cannot be written for every person: see the remarks on
    /// <see cref="CivitasIdSwedenJsonConverters"/>.
    /// </param>
    /// <exception cref="ArgumentNullException"><paramref name="converters"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="format"/> is not supported. Nothing is added.
    /// </exception>
    public static void Add(IList<JsonConverter> converters, PnrFormat format, TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(converters);
        var person = PersonFormat.For(format, timeProvider);
        converters.Add(new PersonalIdJsonConverter(person));
        converters.Add(new CoordinationIdJsonConverter(person));
        converters.Add(new PhysicalPersonIdJsonConverter(person));
        converters.Add(new OrganisationIdJsonConverter());
        converters.Add(new SwedishOfficialIdJsonConverter(person));
    }

    /// <summary>The rejection for <paramref name="format"/>, which JSON cannot write for <paramref name="reason"/>.</summary>
    internal static ArgumentOutOfRangeException Reject(PnrFormat format, string reason) =>
        new(FormatParameterName, format, $"JSON cannot write {format}: {reason}.");
}
