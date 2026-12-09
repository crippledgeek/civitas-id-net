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
/// A separator format reads the clock: "+" appears from the calendar year the person turns 100. A separated
/// short form is accurate only for the calendar year it was written in; read in a later year, a person who has
/// since turned 100 comes back as someone born a century later. Use a long format to avoid this. The clock is
/// the one given, or the system clock in Stockholm civil time.
/// </para>
/// </remarks>
[PublicAPI]
public static class CivitasIdSwedenJsonConverters
{
    internal const string UndefinedReason = "it is not defined";

    internal const string CenturyReason =
        "a person aged 100 or more would read back as someone born a century later";

    private static readonly FrozenSet<PnrFormat> Supported = FrozenSet.ToFrozenSet(
    [
        PnrFormat.LongFormat,
        PnrFormat.LongFormatWithSeparator,
        PnrFormat.LongFormatWithStandardSeparator,
        PnrFormat.ShortFormatWithSeparator
    ]);

    private static readonly Func<PnrFormat, bool> SupportRule = Supported.Contains;

    /// <summary>The name of the parameter that carries the format, as reported by a rejection.</summary>
    internal const string FormatParameterName = "format";

    /// <summary>Whether JSON can write <paramref name="format"/> with the century or a separator that marks it.</summary>
    /// <param name="format">The format to test.</param>
    /// <returns><see langword="true"/> for the four accepted formats only.</returns>
    public static bool IsSupported(PnrFormat format) => SupportRule(format);

    /// <summary>
    /// Adds the converters for <see cref="Core.PersonalId"/>, <see cref="Core.CoordinationId"/>,
    /// <see cref="Core.OrganisationId"/> and <see cref="Core.SwedishOfficialId"/>, in that order, with persons
    /// written in <paramref name="format"/>.
    /// </summary>
    /// <param name="converters">The list to add to.</param>
    /// <param name="format">The format persons are written in. It must be supported.</param>
    /// <param name="timeProvider">
    /// The clock the separator and the century are read against, or <see langword="null"/> for the system clock
    /// (read in Stockholm civil time). A separated short form is accurate only for the calendar year it was
    /// written in.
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
        converters.Add(new OrganisationIdJsonConverter());
        converters.Add(new SwedishOfficialIdJsonConverter(person));
    }

    /// <summary>The rejection for an unsupported <paramref name="format"/>, with the reason.</summary>
    internal static ArgumentOutOfRangeException Reject(PnrFormat format) =>
        new(FormatParameterName, format, Rejection(format));

    /// <summary>Why JSON cannot write the unsupported <paramref name="format"/>: the one wording of a rejection.</summary>
    internal static string Rejection(PnrFormat format)
    {
        var reason = Enum.IsDefined(format) ? CenturyReason : UndefinedReason;
        return $"JSON cannot write {format}: {reason}.";
    }
}
