using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Internal;
using Civitas.Id.Sweden.Json.Converters;
using Civitas.Id.Sweden.TypeConverters;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Core;

/// <summary>
///     A Swedish personal identification number (personnummer).
/// </summary>
/// <remarks>
///     A birth year before 1800 or after 2099 is not accepted, whether the century is written out or inferred. This
///     is library policy, not law: Skatteverket's SKV 704 and the KU schema 12.0 give a person's number the
///     centuries 18, 19 and 20. The serial 000 is not accepted either: SKV 704 gives the series 001-999.
///     Without its century, a number whose birth date would be after the date it is read on is not accepted either.
///     With its century it is accepted, because reading it does not involve the current date.
///     A number without its century and without a separator is read as if it had a hyphen, which is library policy.
/// </remarks>
[TypeConverter(typeof(PersonalIdTypeConverter))]
[JsonConverter(typeof(PersonalIdJsonConverter))]
public sealed record PersonalId : PhysicalPersonId,
    ISwedishPersonIdHooks<PersonalId>,
    ISpanParsable<PersonalId>,
    IUtf8SpanParsable<PersonalId>
{
    private PersonalId(string normalised) : base(normalised)
    {
    }

    // ─── Explicit-interface static-abstract implementations of ISwedishPersonIdHooks<PersonalId>.
    //     Explicit form keeps these off the public API surface; accessible only through
    //     the generic CRTP constraint on PhysicalPersonId.ParseCore<TSelf>. ───

    static bool ISwedishPersonIdHooks<PersonalId>.IsDayValid(int encodedDay)
        => encodedDay is >= 1 and <= 31;

    static PersonalId ISwedishPersonIdHooks<PersonalId>.FromValidated(string normalised12)
        => new(normalised12);

    /// <summary>The birth date, which a personnummer always has the whole of.</summary>
    public DateOnly BirthDate => DateOnly.ParseExact(_normalised.AsSpan(0, 8), "yyyyMMdd", CultureInfo.InvariantCulture);

    /// <inheritdoc />
    private protected override char GenderDigit => _normalised[10];

    /// <summary>The age in whole years on a date.</summary>
    /// <param name="today">The date to give the age on.</param>
    /// <returns>The age in years.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="today" /> is before <see cref="BirthDate" />. <see cref="PhysicalPersonId.TryGetAge(DateOnly, out int)" />
    ///     returns false instead.
    /// </exception>
    [Pure]
    [NonNegativeValue]
    public int GetAge(DateOnly today)
    {
        return TryGetAge(today, out var age)
            ? age
            : throw new ArgumentOutOfRangeException(nameof(today), "The date is before the birth date.");
    }

    /// <summary>
    ///     The age in whole years today in Sweden (<c>Europe/Stockholm</c>), whatever the time zone of the host.
    /// </summary>
    /// <returns>The age in years.</returns>
    /// <exception cref="InvalidOperationException">
    ///     The birth date is in the future, or the host has no data for the time zone.
    ///     <see cref="PhysicalPersonId.TryGetAge(out int)" /> returns false for a future birth date.
    /// </exception>
    [NonNegativeValue]
    public int GetAge()
    {
        return AgeToday(SwedenClock.Today());
    }

    /// <summary>The age in whole years on the clock's date in Sweden (<c>Europe/Stockholm</c>).</summary>
    /// <param name="timeProvider">The clock. Its local time zone is not used.</param>
    /// <returns>The age in years.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="timeProvider" /> is null.</exception>
    /// <exception cref="InvalidOperationException">
    ///     The birth date is after the clock's date, or the host has no data for the time zone.
    ///     <see cref="PhysicalPersonId.TryGetAge(TimeProvider, out int)" /> returns false for a birth date after the
    ///     clock's date.
    /// </exception>
    [NonNegativeValue]
    public int GetAge(TimeProvider timeProvider)
    {
        return AgeToday(SwedenClock.Today(timeProvider));
    }

    /// <summary>The age on a clock's date. The caller did not pass it, so no argument is out of range before the birth date.</summary>
    private int AgeToday(DateOnly today)
    {
        return TryGetAge(today, out var age)
            ? age
            : throw new InvalidOperationException("The birth date is in the future.");
    }

    /// <summary>Whether the person is 18 or older on a date.</summary>
    /// <param name="today">The date to answer for.</param>
    /// <returns>False also before the birth date.</returns>
    [Pure]
    public bool IsAdult(DateOnly today)
    {
        return TryIsAdult(today, out var isAdult) && isAdult;
    }

    /// <summary>Whether the person is 18 or older today in Sweden (<c>Europe/Stockholm</c>).</summary>
    /// <returns>False also when the birth date is in the future.</returns>
    /// <exception cref="InvalidOperationException">The host has no data for the time zone.</exception>
    public bool IsAdult()
    {
        return IsAdult(SwedenClock.Today());
    }

    /// <summary>Whether the person is 18 or older on the clock's date in Sweden (<c>Europe/Stockholm</c>).</summary>
    /// <param name="timeProvider">The clock. Its local time zone is not used.</param>
    /// <returns>False also when the birth date is after the clock's date.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="timeProvider" /> is null.</exception>
    /// <exception cref="InvalidOperationException">The host has no data for the time zone.</exception>
    public bool IsAdult(TimeProvider timeProvider)
    {
        return IsAdult(SwedenClock.Today(timeProvider));
    }

    /// <summary>Whether the person is under 18, or not yet born, on a date.</summary>
    /// <param name="today">The date to answer for.</param>
    [Pure]
    public bool IsChild(DateOnly today)
    {
        return !IsAdult(today);
    }

    /// <summary>Whether the person is under 18, or not yet born, today in Sweden (<c>Europe/Stockholm</c>).</summary>
    /// <exception cref="InvalidOperationException">The host has no data for the time zone.</exception>
    public bool IsChild()
    {
        return !IsAdult();
    }

    /// <summary>
    ///     Whether the person is under 18, or not yet born, on the clock's date in Sweden (<c>Europe/Stockholm</c>).
    /// </summary>
    /// <param name="timeProvider">The clock. Its local time zone is not used.</param>
    /// <exception cref="ArgumentNullException"><paramref name="timeProvider" /> is null.</exception>
    /// <exception cref="InvalidOperationException">The host has no data for the time zone.</exception>
    public bool IsChild(TimeProvider timeProvider)
    {
        return !IsAdult(timeProvider);
    }

    // ── IParsable<PersonalId> contract ──
    // The provider parameter is accepted and ignored (Swedish IDs are culture-invariant).

    /// <inheritdoc cref="IParsable{TSelf}.Parse(string, IFormatProvider?)" />
    static PersonalId IParsable<PersonalId>.Parse(string s, IFormatProvider? provider)
    {
        return Parse(s);
    }

    /// <inheritdoc cref="IParsable{TSelf}.TryParse(string?, IFormatProvider?, out TSelf)" />
    static bool IParsable<PersonalId>.TryParse(
        string? s, IFormatProvider? provider,
        [MaybeNullWhen(false)] out PersonalId result)
    {
        return TryParse(s, out result);
    }

    // ── ISpanParsable<PersonalId> contract ──

    /// <summary>Parses a personnummer span. Throws on failure.</summary>
    /// <param name="s">The ID span to parse.</param>
    /// <param name="provider">Format provider — accepted and ignored (Swedish IDs are culture-invariant).</param>
    /// <returns>A valid <see cref="PersonalId" />.</returns>
    /// <exception cref="InvalidIdNumberException">When <paramref name="s" /> is not a valid personnummer.</exception>
    /// <exception cref="InvalidOperationException">
    ///     The number has no century and the host has no data for the time zone <c>Europe/Stockholm</c>.
    /// </exception>
    // Above the TimeProvider and DateOnly overloads: a bare null or default as the second argument means no argument.
    [OverloadResolutionPriority(1)]
    public static PersonalId Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
    {
        return Parse(SwedishIdParsing.TextOf(s));
    }

    /// <summary>Attempts to parse a personnummer span.</summary>
    /// <param name="s">The ID span to parse.</param>
    /// <param name="provider">Format provider — accepted and ignored.</param>
    /// <param name="result">The parsed <see cref="PersonalId" /> when successful.</param>
    /// <returns>True when parsing succeeds.</returns>
    /// <exception cref="InvalidOperationException">
    ///     The number has no century and the host has no data for the time zone <c>Europe/Stockholm</c>.
    /// </exception>
    [ContractAnnotation("=> true, result: notnull; => false, result: null")]
    [OverloadResolutionPriority(1)] // As for Parse.
    public static bool TryParse(
        ReadOnlySpan<char> s, IFormatProvider? provider,
        [MaybeNullWhen(false)] out PersonalId result)
    {
        return TryParse(SwedishIdParsing.TextOf(s), out result);
    }

    /// <summary>
    ///     Internal factory: constructs a <see cref="PersonalId" /> from an already-validated
    ///     12-digit normalised string. Skips re-parsing — caller MUST guarantee validity
    ///     (correct length, valid Luhn, valid calendar date, accepted birth year).
    /// </summary>
    /// <param name="normalised12">A canonical 12-digit normalised personnummer (YYYYMMDDXXXX).</param>
    /// <returns>A <see cref="PersonalId" /> wrapping the provided digits.</returns>
    internal static PersonalId FromValidated(string normalised12)
    {
        Debug.Assert(normalised12.Length == 12);
        return new PersonalId(normalised12);
    }

    /// <summary>
    ///     Returns this personnummer viewed as a sole-proprietor organisation number.
    /// </summary>
    /// <returns>An <see cref="OrganisationId" /> whose <see cref="OrganisationId.IsPersonNumber" /> is true.</returns>
    [Pure]
    public OrganisationId ToOrganisationId()
    {
        return OrganisationId.FromPhysicalPersonId(
            ShortFormat(),
            int.Parse(_normalised.AsSpan(0, 2), CultureInfo.InvariantCulture));
    }

    /// <summary>Parses a personnummer string. Throws <see cref="InvalidIdNumberException" /> on failure.</summary>
    /// <param name="s">The input string to parse.</param>
    /// <returns>A <see cref="PersonalId" /> instance.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="s" /> is null.</exception>
    /// <exception cref="InvalidIdNumberException">When <paramref name="s" /> is not a valid personnummer.</exception>
    /// <exception cref="InvalidOperationException">
    ///     The number has no century and the host has no data for the time zone <c>Europe/Stockholm</c>.
    /// </exception>
    public static PersonalId Parse(string s)
    {
        ArgumentNullException.ThrowIfNull(s);
        return ParseCore<PersonalId>(s, ReferenceDate.Now).OrThrow(s);
    }

    /// <summary>Attempts to parse a personnummer string.</summary>
    /// <param name="s">The input string to parse, or null.</param>
    /// <param name="result">On success, the parsed <see cref="PersonalId" />; otherwise null.</param>
    /// <returns><c>true</c> when parsing succeeded; otherwise <c>false</c>.</returns>
    /// <exception cref="InvalidOperationException">
    ///     The number has no century and the host has no data for the time zone <c>Europe/Stockholm</c>.
    /// </exception>
    [ContractAnnotation("=> true, result: notnull; => false, result: null")]
    public static bool TryParse(
        string? s,
        [MaybeNullWhen(false)] out PersonalId result)
    {
        return ParseCore<PersonalId>(s, ReferenceDate.Now).TryGet(out result);
    }

    /// <summary>
    ///     Parses a personnummer using <paramref name="timeProvider" /> for the date
    ///     that a number without its century is read on.
    /// </summary>
    /// <param name="s">The personnummer string to parse.</param>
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
    /// <returns>A <see cref="PersonalId" /> instance.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="s" /> or <paramref name="timeProvider" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidIdNumberException">
    ///     Thrown when <paramref name="s" /> is not a valid personnummer.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    ///     The number has no century and the host has no data for the time zone <c>Europe/Stockholm</c>.
    /// </exception>
    public static PersonalId Parse(string s, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(s);
        return ParseCore<PersonalId>(s, ReferenceDate.From(timeProvider)).OrThrow(s);
    }

    /// <summary>
    ///     Tries to parse a personnummer using <paramref name="timeProvider" /> for
    ///     the date that a number without its century is read on.
    /// </summary>
    /// <param name="s">The personnummer string to parse, or null.</param>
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
    /// <param name="result">The parsed personnummer on success, otherwise null.</param>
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
        [MaybeNullWhen(false)] out PersonalId result)
    {
        return ParseCore<PersonalId>(s, ReferenceDate.From(timeProvider)).TryGet(out result);
    }

    /// <summary>
    ///     Parses a personnummer using <paramref name="today" /> as the date that
    ///     a number without its century is read on. Fully deterministic —
    ///     does not read any clock.
    /// </summary>
    /// <param name="s">The personnummer string to parse.</param>
    /// <param name="today">
    ///     The date a number without its century is read on. The whole date matters, not only the year: it decides the
    ///     century, and a later birth date is not accepted. Use this overload when you
    ///     have an explicit "as-of" date (data migrations, batch processing,
    ///     deterministic test fixtures). For live applications that read the
    ///     wall clock, prefer <see cref="Parse(string, TimeProvider)" />.
    /// </param>
    /// <returns>A <see cref="PersonalId" /> instance.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="s" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidIdNumberException">
    ///     Thrown when <paramref name="s" /> is not a valid personnummer.
    /// </exception>
    [Pure]
    public static PersonalId Parse(string s, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(s);
        return ParseCore<PersonalId>(s, ReferenceDate.At(today)).OrThrow(s);
    }

    /// <summary>
    ///     Tries to parse a personnummer using <paramref name="today" /> as the date
    ///     that a number without its century is read on. Fully
    ///     deterministic — does not read any clock.
    /// </summary>
    /// <param name="s">The personnummer string to parse, or null.</param>
    /// <param name="today">
    ///     The date a number without its century is read on. The whole date matters, not only the year: it decides the
    ///     century, and a later birth date is not accepted.
    /// </param>
    /// <param name="result">The parsed personnummer on success, otherwise null.</param>
    /// <returns><see langword="true" /> if parsing succeeded; otherwise <see langword="false" />.</returns>
    [Pure]
    [ContractAnnotation("=> true, result: notnull; => false, result: null")]
    public static bool TryParse(
        string? s,
        DateOnly today,
        [MaybeNullWhen(false)] out PersonalId result)
    {
        return ParseCore<PersonalId>(s, ReferenceDate.At(today)).TryGet(out result);
    }

    /// <summary>Span variant of <see cref="Parse(string, DateOnly)"/>.</summary>
    /// <param name="s">The personnummer span to parse.</param>
    /// <param name="today">
    ///     The date a number without its century is read on. The whole date matters, not only the year: it decides the
    ///     century, and a later birth date is not accepted.
    /// </param>
    /// <returns>A <see cref="PersonalId"/> instance.</returns>
    /// <exception cref="InvalidIdNumberException">
    ///     Thrown when <paramref name="s"/> is not a valid personnummer.
    /// </exception>
    [Pure]
    public static PersonalId Parse(ReadOnlySpan<char> s, DateOnly today)
    {
        return Parse(SwedishIdParsing.TextOf(s), today);
    }

    /// <summary>Span variant of <see cref="TryParse(string?, DateOnly, out PersonalId)"/>.</summary>
    /// <param name="s">The personnummer span to parse.</param>
    /// <param name="today">
    ///     The date a number without its century is read on. The whole date matters, not only the year: it decides the
    ///     century, and a later birth date is not accepted.
    /// </param>
    /// <param name="result">The parsed personnummer on success, otherwise null.</param>
    /// <returns><see langword="true"/> if parsing succeeded; otherwise <see langword="false"/>.</returns>
    [Pure]
    [ContractAnnotation("=> true, result: notnull; => false, result: null")]
    public static bool TryParse(
        ReadOnlySpan<char> s,
        DateOnly today,
        [MaybeNullWhen(false)] out PersonalId result)
        => TryParse(SwedishIdParsing.TextOf(s), today, out result);

    /// <summary>Returns true when <paramref name="s" /> is a valid personnummer.</summary>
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

    // ── IUtf8SpanParsable<PersonalId> ──

    /// <summary>Parses a personnummer from a UTF-8 byte span. Throws on failure.</summary>
    /// <param name="s">The UTF-8 source span.</param>
    /// <param name="provider">Format provider — accepted and ignored.</param>
    /// <returns>A valid <see cref="PersonalId"/>.</returns>
    /// <exception cref="InvalidIdNumberException">When parsing fails.</exception>
    /// <exception cref="InvalidOperationException">
    ///     The number has no century and the host has no data for the time zone <c>Europe/Stockholm</c>.
    /// </exception>
    public static PersonalId Parse(ReadOnlySpan<byte> s, IFormatProvider? provider)
    {
        return Parse(SwedishIdParsing.TextOf(s));
    }

    /// <summary>Attempts to parse a personnummer from a UTF-8 byte span.</summary>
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
        [MaybeNullWhen(false)] out PersonalId result)
    {
        return TryParse(SwedishIdParsing.TextOf(s), out result);
    }
}
