using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Internal;
using Civitas.Id.Sweden.Json.Converters;
using Civitas.Id.Sweden.TypeConverters;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Core;

/// <summary>
///     A Swedish coordination number (samordningsnummer).
///     Issued to individuals without a Swedish personnummer; the day field is offset by +60.
/// </summary>
/// <remarks>
///     <para>
///     Parts of the birth date can be unknown, and <see cref="PhysicalPersonId.KnownBirthDate" /> has the others. Day 60
///     is an unknown day, and month 00 an unknown month and day, whatever day from 60 to 91 is written with it. Year 00
///     with month 00 is an unknown year. It is also what a person born in 1800, 1900 or 2000 has when only the year is
///     known, and the number does not tell the two apart.
///     </para>
///     <para>
///     With an unknown year, a number without its century is given century 20. That is how the library stores it, and
///     says nothing about the birth year. Reading it needs no date and no time zone data. A century that is written
///     out, 18, 19 or 20, is kept, so the short form of a number with 18 or 19 does not read back as the same number.
///     The separator is always a hyphen, and a <c>+</c> without a century is not accepted.
///     </para>
///     <para>
///     A birth year before 1800 or after 2099 is not accepted, whether the century is written out or inferred. This
///     is library policy, not law: Skatteverket's SKV 704 and the KU schema 12.0 give a person's number the
///     centuries 18, 19 and 20. The serial 000 is not accepted either: SKV 707 gives the series 001-999.
///     Without its century, a number whose birth date would be after the date it is read on is not accepted either.
///     With its century it is accepted, because reading it does not involve the current date.
///     When the day of birth is unknown, a number without its century is accepted from the first day of the month.
///     A number without its century and without a separator is read as if it had a hyphen, which is library policy.
///     </para>
/// </remarks>
[TypeConverter(typeof(CoordinationIdTypeConverter))]
[JsonConverter(typeof(CoordinationIdJsonConverter))]
public sealed record CoordinationId : PhysicalPersonId,
    ISwedishPersonIdHooks<CoordinationId>,
    ISpanParsable<CoordinationId>,
    IUtf8SpanParsable<CoordinationId>
{
    private CoordinationId(string normalised) : base(normalised)
    {
    }

    // ─── Explicit-interface static-abstract implementations of ISwedishPersonIdHooks<CoordinationId>.
    //     Explicit form keeps these off the public API surface; accessible only through
    //     the generic CRTP constraint on PhysicalPersonId.ParseCore<TSelf>. ───

    static bool ISwedishPersonIdHooks<CoordinationId>.HasDateDigits(int month, int encodedDay)
        => SwedishIdParsing.IsSamordningsnummerDate(month, encodedDay);

    static CoordinationId ISwedishPersonIdHooks<CoordinationId>.FromValidated(string normalised12)
        => new(normalised12);

    /// <inheritdoc />
    private protected override char GenderDigit => _normalised[10];

    // ── IParsable<CoordinationId> contract ──

    /// <inheritdoc cref="IParsable{TSelf}.Parse(string, IFormatProvider?)" />
    static CoordinationId IParsable<CoordinationId>.Parse(string s, IFormatProvider? provider)
    {
        return Parse(s);
    }

    /// <inheritdoc cref="IParsable{TSelf}.TryParse(string?, IFormatProvider?, out TSelf)" />
    static bool IParsable<CoordinationId>.TryParse(
        string? s, IFormatProvider? provider,
        [MaybeNullWhen(false)] out CoordinationId result)
    {
        return TryParse(s, out result);
    }

    // ── ISpanParsable<CoordinationId> contract ──

    /// <summary>Parses a samordningsnummer span. Throws on failure.</summary>
    /// <param name="s">The ID span to parse.</param>
    /// <param name="provider">Format provider — accepted and ignored (Swedish IDs are culture-invariant).</param>
    /// <returns>A valid <see cref="CoordinationId" />.</returns>
    /// <exception cref="InvalidIdNumberException">When <paramref name="s" /> is not a valid samordningsnummer.</exception>
    /// <exception cref="InvalidOperationException">
    ///     The number has no century and the host has no data for the time zone <c>Europe/Stockholm</c>.
    /// </exception>
    // Above the TimeProvider and DateOnly overloads: a bare null or default as the second argument means no argument.
    [OverloadResolutionPriority(1)]
    public static CoordinationId Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
    {
        return Parse(SwedishIdParsing.TextOf(s));
    }

    /// <summary>Attempts to parse a samordningsnummer span.</summary>
    /// <param name="s">The ID span to parse.</param>
    /// <param name="provider">Format provider — accepted and ignored.</param>
    /// <param name="result">The parsed <see cref="CoordinationId" /> when successful.</param>
    /// <returns>True when parsing succeeds.</returns>
    /// <exception cref="InvalidOperationException">
    ///     The number has no century and the host has no data for the time zone <c>Europe/Stockholm</c>.
    /// </exception>
    [ContractAnnotation("=> true, result: notnull; => false, result: null")]
    [OverloadResolutionPriority(1)] // As for Parse.
    public static bool TryParse(
        ReadOnlySpan<char> s, IFormatProvider? provider,
        [MaybeNullWhen(false)] out CoordinationId result)
    {
        return TryParse(SwedishIdParsing.TextOf(s), out result);
    }

    /// <summary>
    ///     Internal factory: constructs a <see cref="CoordinationId" /> from an already-validated
    ///     12-digit normalised string. Skips re-parsing — caller MUST guarantee validity
    ///     (correct length, valid Luhn, date digits with a <see cref="PhysicalPersonId.KnownBirthDate" />,
    ///     which need not be a calendar date, accepted birth year).
    /// </summary>
    /// <param name="normalised12">A canonical 12-digit normalised samordningsnummer (YYYYMMDDXXXX, day still +60-offset).</param>
    /// <returns>A <see cref="CoordinationId" /> wrapping the provided digits.</returns>
    internal static CoordinationId FromValidated(string normalised12)
    {
        Debug.Assert(normalised12.Length == 12);
        return new CoordinationId(normalised12);
    }

    /// <summary>
    ///     Returns this samordningsnummer viewed as a sole-proprietor organisation number.
    /// </summary>
    /// <returns>An <see cref="OrganisationId" /> whose <see cref="OrganisationId.IsPersonNumber" /> is true.</returns>
    [Pure]
    public OrganisationId ToOrganisationId()
    {
        return OrganisationId.FromPhysicalPersonId(ShortFormat(), Century);
    }

    /// <summary>Parses a samordningsnummer string. Throws <see cref="InvalidIdNumberException" /> on failure.</summary>
    /// <param name="s">The input string to parse.</param>
    /// <returns>A <see cref="CoordinationId" /> instance.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="s" /> is null.</exception>
    /// <exception cref="InvalidIdNumberException">When <paramref name="s" /> is not a valid samordningsnummer.</exception>
    /// <exception cref="InvalidOperationException">
    ///     The number has no century and the host has no data for the time zone <c>Europe/Stockholm</c>.
    /// </exception>
    public static CoordinationId Parse(string s)
    {
        ArgumentNullException.ThrowIfNull(s);
        return ParseCore<CoordinationId>(s, ReferenceDate.Now).OrThrow(s);
    }

    /// <summary>Attempts to parse a samordningsnummer string.</summary>
    /// <param name="s">The input string to parse, or null.</param>
    /// <param name="result">On success, the parsed <see cref="CoordinationId" />; otherwise null.</param>
    /// <returns><c>true</c> when parsing succeeded; otherwise <c>false</c>.</returns>
    /// <exception cref="InvalidOperationException">
    ///     The number has no century and the host has no data for the time zone <c>Europe/Stockholm</c>.
    /// </exception>
    [ContractAnnotation("=> true, result: notnull; => false, result: null")]
    public static bool TryParse(
        string? s,
        [MaybeNullWhen(false)] out CoordinationId result)
    {
        return ParseCore<CoordinationId>(s, ReferenceDate.Now).TryGet(out result);
    }

    /// <summary>
    ///     Parses a samordningsnummer using <paramref name="timeProvider" /> for the date
    ///     that a number without its century is read on.
    /// </summary>
    /// <param name="s">The samordningsnummer string to parse.</param>
    /// <param name="timeProvider">
    ///     The time provider used to determine the current UTC instant. The library
    ///     converts the UTC instant to Sweden's civil timezone (<c>Europe/Stockholm</c>)
    ///     to derive the current date, which decides the century and the latest birth
    ///     date accepted in a number without its century; the provider's
    ///     <see cref="TimeProvider.LocalTimeZone" /> is intentionally ignored to
    ///     prevent host-timezone drift on cloud containers. Cast an object that is also
    ///     an <see cref="IFormatProvider" /> to <see cref="TimeProvider" />: without the
    ///     cast it is taken as the format provider, which is ignored.
    /// </param>
    /// <returns>A <see cref="CoordinationId" /> instance.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="s" /> or <paramref name="timeProvider" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidIdNumberException">
    ///     Thrown when <paramref name="s" /> is not a valid samordningsnummer.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    ///     The number has no century and the host has no data for the time zone <c>Europe/Stockholm</c>.
    /// </exception>
    public static CoordinationId Parse(string s, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(s);
        return ParseCore<CoordinationId>(s, ReferenceDate.From(timeProvider)).OrThrow(s);
    }

    /// <summary>
    ///     Tries to parse a samordningsnummer using <paramref name="timeProvider" /> for
    ///     the date that a number without its century is read on.
    /// </summary>
    /// <param name="s">The samordningsnummer string to parse, or null.</param>
    /// <param name="timeProvider">
    ///     The time provider used to determine the current UTC instant. The library
    ///     converts the UTC instant to Sweden's civil timezone (<c>Europe/Stockholm</c>)
    ///     to derive the current date, which decides the century and the latest birth
    ///     date accepted in a number without its century; the provider's
    ///     <see cref="TimeProvider.LocalTimeZone" /> is intentionally ignored to
    ///     prevent host-timezone drift on cloud containers. Cast an object that is also
    ///     an <see cref="IFormatProvider" /> to <see cref="TimeProvider" />: without the
    ///     cast it is taken as the format provider, which is ignored.
    /// </param>
    /// <param name="result">The parsed samordningsnummer on success, otherwise null.</param>
    /// <returns><see langword="true" /> if parsing succeeded; otherwise <see langword="false" />.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="timeProvider" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    ///     The number has no century and the host has no data for the time zone <c>Europe/Stockholm</c>.
    /// </exception>
    [ContractAnnotation("=> true, result: notnull; => false, result: null")]
    public static bool TryParse(
        string? s,
        TimeProvider timeProvider,
        [MaybeNullWhen(false)] out CoordinationId result)
    {
        return ParseCore<CoordinationId>(s, ReferenceDate.From(timeProvider)).TryGet(out result);
    }

    /// <summary>
    ///     Parses a samordningsnummer using <paramref name="today" /> as the date that
    ///     a number without its century is read on. Fully deterministic —
    ///     does not read any clock.
    /// </summary>
    /// <param name="s">The samordningsnummer string to parse.</param>
    /// <param name="today">
    ///     The date a number without its century is read on. The whole date matters, not only the year: it decides the
    ///     century, and a later birth date is not accepted. Use this overload when you
    ///     have an explicit "as-of" date (data migrations, batch processing,
    ///     deterministic test fixtures). For live applications that read the
    ///     wall clock, prefer <see cref="Parse(string, TimeProvider)" />.
    /// </param>
    /// <returns>A <see cref="CoordinationId" /> instance.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="s" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidIdNumberException">
    ///     Thrown when <paramref name="s" /> is not a valid samordningsnummer.
    /// </exception>
    [Pure]
    public static CoordinationId Parse(string s, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(s);
        return ParseCore<CoordinationId>(s, ReferenceDate.At(today)).OrThrow(s);
    }

    /// <summary>
    ///     Tries to parse a samordningsnummer using <paramref name="today" /> as the date
    ///     that a number without its century is read on. Fully
    ///     deterministic — does not read any clock.
    /// </summary>
    /// <param name="s">The samordningsnummer string to parse, or null.</param>
    /// <param name="today">
    ///     The date a number without its century is read on. The whole date matters, not only the year: it decides the
    ///     century, and a later birth date is not accepted.
    /// </param>
    /// <param name="result">The parsed samordningsnummer on success, otherwise null.</param>
    /// <returns><see langword="true" /> if parsing succeeded; otherwise <see langword="false" />.</returns>
    [Pure]
    [ContractAnnotation("=> true, result: notnull; => false, result: null")]
    public static bool TryParse(
        string? s,
        DateOnly today,
        [MaybeNullWhen(false)] out CoordinationId result)
    {
        return ParseCore<CoordinationId>(s, ReferenceDate.At(today)).TryGet(out result);
    }

    /// <summary>Span variant of <see cref="Parse(string, DateOnly)"/>.</summary>
    /// <param name="s">The samordningsnummer span to parse.</param>
    /// <param name="today">
    ///     The date a number without its century is read on. The whole date matters, not only the year: it decides the
    ///     century, and a later birth date is not accepted.
    /// </param>
    /// <returns>A <see cref="CoordinationId"/> instance.</returns>
    /// <exception cref="InvalidIdNumberException">
    ///     Thrown when <paramref name="s"/> is not a valid samordningsnummer.
    /// </exception>
    [Pure]
    public static CoordinationId Parse(ReadOnlySpan<char> s, DateOnly today)
    {
        return Parse(SwedishIdParsing.TextOf(s), today);
    }

    /// <summary>Span variant of <see cref="TryParse(string?, DateOnly, out CoordinationId)"/>.</summary>
    /// <param name="s">The samordningsnummer span to parse.</param>
    /// <param name="today">
    ///     The date a number without its century is read on. The whole date matters, not only the year: it decides the
    ///     century, and a later birth date is not accepted.
    /// </param>
    /// <param name="result">The parsed samordningsnummer on success, otherwise null.</param>
    /// <returns><see langword="true"/> if parsing succeeded; otherwise <see langword="false"/>.</returns>
    [Pure]
    [ContractAnnotation("=> true, result: notnull; => false, result: null")]
    public static bool TryParse(
        ReadOnlySpan<char> s,
        DateOnly today,
        [MaybeNullWhen(false)] out CoordinationId result)
        => TryParse(SwedishIdParsing.TextOf(s), today, out result);

    /// <summary>Returns true when <paramref name="s" /> is a valid samordningsnummer.</summary>
    /// <param name="s">The input string to validate, or null.</param>
    /// <exception cref="InvalidOperationException">
    ///     The number has no century and the host has no data for the time zone <c>Europe/Stockholm</c>.
    /// </exception>
    public new static bool IsValid(string? s)
    {
        return TryParse(s, out _);
    }

    /// <inheritdoc cref="PhysicalPersonId.ToString()" />
    public override string ToString() => LongFormat();

    // ── IUtf8SpanParsable<CoordinationId> ──

    /// <summary>Parses a samordningsnummer from a UTF-8 byte span. Throws on failure.</summary>
    /// <param name="s">The UTF-8 source span.</param>
    /// <param name="provider">Format provider — accepted and ignored.</param>
    /// <returns>A valid <see cref="CoordinationId"/>.</returns>
    /// <exception cref="InvalidIdNumberException">When parsing fails.</exception>
    /// <exception cref="InvalidOperationException">
    ///     The number has no century and the host has no data for the time zone <c>Europe/Stockholm</c>.
    /// </exception>
    public static CoordinationId Parse(ReadOnlySpan<byte> s, IFormatProvider? provider)
    {
        return Parse(SwedishIdParsing.TextOf(s));
    }

    /// <summary>Attempts to parse a samordningsnummer from a UTF-8 byte span.</summary>
    /// <param name="s">The UTF-8 source span.</param>
    /// <param name="provider">Format provider — accepted and ignored.</param>
    /// <param name="result">The parsed value on success.</param>
    /// <returns><see langword="true"/> on success.</returns>
    /// <exception cref="InvalidOperationException">
    ///     The number has no century and the host has no data for the time zone <c>Europe/Stockholm</c>.
    /// </exception>
    [ContractAnnotation("=> true, result: notnull; => false, result: null")]
    public static bool TryParse(
        ReadOnlySpan<byte> s,
        IFormatProvider? provider,
        [MaybeNullWhen(false)] out CoordinationId result)
    {
        return TryParse(SwedishIdParsing.TextOf(s), out result);
    }
}
