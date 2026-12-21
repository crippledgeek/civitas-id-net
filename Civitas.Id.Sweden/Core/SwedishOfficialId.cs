using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Internal;
using Civitas.Id.Sweden.Json.Converters;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Core;

/// <summary>
///     Common base for all Swedish official identification numbers.
///     Sealed sum type — only <c>PersonalId</c>, <c>CoordinationId</c>, and
///     <c>OrganisationId</c> derive from this type.
/// </summary>
[JsonConverter(typeof(SwedishOfficialIdJsonConverter))]
[PublicAPI]
public abstract record SwedishOfficialId
{
    /// <summary>
    ///     For the types of this assembly. It does not keep other types out, because the compiler gives every record a
    ///     protected copy constructor. <see cref="RequestFor" /> keeps out every concrete one.
    /// </summary>
    internal SwedishOfficialId()
    {
    }

    /// <summary>The ISO 3166-1 alpha-2 country code (always "SE" for this library).</summary>
    public static string CountryCode => "SE";

    /// <summary>Returns the canonical 12-digit string representation.</summary>
    public abstract string LongFormat();

    /// <summary>Returns the canonical 10-digit string representation.</summary>
    public abstract string ShortFormat();

    /// <summary>
    ///     Returns the form to store or send and read back: the 12-digit number for a person, which does not
    ///     depend on the date it is written, and for an <see cref="OrganisationId" /> the form its
    ///     <see cref="OrganisationId.Parse(string)" /> reads back as an equal value.
    /// </summary>
    /// <remarks>
    ///     Through <see cref="ParseAny(string)" />, a sole trader's (Enskild firma) value reads back as the bearer's
    ///     <see cref="PersonalId" /> or <see cref="CoordinationId" />: the string cannot say it was an organisation
    ///     number as well.
    /// </remarks>
    /// <returns>The round-trip form.</returns>
    [Pure]
    public virtual string ToRoundTripString()
    {
        return LongFormat();
    }

    /// <summary>Returns the ID formatted according to <paramref name="format" />.</summary>
    /// <param name="format">The desired output format.</param>
    /// <exception cref="InvalidOperationException">
    ///     The format infers the separator of a person's number, and the host has no data for the time zone
    ///     <c>Europe/Stockholm</c>.
    /// </exception>
    public abstract string Format(PnrFormat format);

    /// <summary>
    ///     What <see cref="PnrFormatter" /> needs to write this number. No type outside this assembly can implement it,
    ///     so none can be concrete.
    /// </summary>
    private protected abstract FormatRequest RequestFor(PnrFormat format, ReferenceDate writtenOn);

    /// <summary>
    ///     Attempts to parse <paramref name="s" /> as any Swedish official ID type.
    ///     Resolution order: <see cref="PersonalId" />, <see cref="CoordinationId" />, <see cref="OrganisationId" />.
    /// </summary>
    /// <param name="s">The ID string to parse.</param>
    /// <param name="result">The parsed instance when successful.</param>
    /// <returns>True when <paramref name="s" /> matches any supported Swedish ID format.</returns>
    /// <exception cref="InvalidOperationException">
    ///     The input is a person's number without a century, and the host has no data for the time zone
    ///     <c>Europe/Stockholm</c>.
    /// </exception>
    [ContractAnnotation("=> true, result: notnull; => false, result: null")]
    public static bool TryParseAny(
        string? s,
        out SwedishOfficialId? result)
    {
        return ParseAnyCore(s, ReferenceDate.Now).TryGet(out result);
    }

    /// <summary>
    ///     Parses <paramref name="s" /> as any Swedish official ID type. Throws on failure.
    /// </summary>
    /// <param name="s">The ID string to parse.</param>
    /// <returns>A valid Swedish official ID instance.</returns>
    /// <exception cref="ArgumentNullException">When <paramref name="s" /> is null.</exception>
    /// <exception cref="InvalidIdNumberException">When <paramref name="s" /> matches no supported Swedish ID format.</exception>
    /// <exception cref="InvalidOperationException">
    ///     The input is a person's number without a century, and the host has no data for the time zone
    ///     <c>Europe/Stockholm</c>.
    /// </exception>
    public static SwedishOfficialId ParseAny(string s)
    {
        ArgumentNullException.ThrowIfNull(s);
        return ParseAnyCore(s, ReferenceDate.Now).OrThrow(s);
    }

    /// <summary>
    ///     Attempts to parse <paramref name="s" /> as any Swedish official ID type. The
    ///     library converts <paramref name="timeProvider" />'s current UTC instant to
    ///     Sweden's civil timezone (<c>Europe/Stockholm</c>) and reads a number
    ///     without its century on the resulting date. Resolution order:
    ///     <see cref="PersonalId" />, <see cref="CoordinationId" />, <see cref="OrganisationId" />.
    /// </summary>
    /// <param name="s">The ID string to parse.</param>
    /// <param name="timeProvider">
    ///     The time provider used to determine the current UTC instant. The library
    ///     converts the UTC instant to Sweden's civil timezone (<c>Europe/Stockholm</c>)
    ///     to derive the current date, which decides the century and the latest birth
    ///     date accepted in a number without its century; the provider's
    ///     <see cref="TimeProvider.LocalTimeZone" /> is intentionally ignored to
    ///     prevent host-timezone drift on cloud containers.
    /// </param>
    /// <param name="result">The parsed instance when successful.</param>
    /// <returns>True when <paramref name="s" /> matches any supported Swedish ID format.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="timeProvider" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    ///     The input is a person's number without a century, and the host has no data for the time zone
    ///     <c>Europe/Stockholm</c>.
    /// </exception>
    [ContractAnnotation("=> true, result: notnull; => false, result: null")]
    public static bool TryParseAny(
        string? s,
        TimeProvider timeProvider,
        out SwedishOfficialId? result)
    {
        return ParseAnyCore(s, ReferenceDate.From(timeProvider)).TryGet(out result);
    }

    /// <summary>
    ///     Parses <paramref name="s" /> as any Swedish official ID type. The library
    ///     converts <paramref name="timeProvider" />'s current UTC instant to Sweden's
    ///     civil timezone (<c>Europe/Stockholm</c>) and reads a number without its
    ///     century on the resulting date. Throws on failure.
    /// </summary>
    /// <param name="s">The ID string to parse.</param>
    /// <param name="timeProvider">
    ///     The time provider used to determine the current UTC instant. The library
    ///     converts the UTC instant to Sweden's civil timezone (<c>Europe/Stockholm</c>)
    ///     to derive the current date, which decides the century and the latest birth
    ///     date accepted in a number without its century; the provider's
    ///     <see cref="TimeProvider.LocalTimeZone" /> is intentionally ignored to
    ///     prevent host-timezone drift on cloud containers.
    /// </param>
    /// <returns>A valid Swedish official ID instance.</returns>
    /// <exception cref="ArgumentNullException">
    ///     When <paramref name="s" /> or <paramref name="timeProvider" /> is null.
    /// </exception>
    /// <exception cref="InvalidIdNumberException">
    ///     When <paramref name="s" /> matches no supported Swedish ID format.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    ///     The input is a person's number without a century, and the host has no data for the time zone
    ///     <c>Europe/Stockholm</c>.
    /// </exception>
    public static SwedishOfficialId ParseAny(string s, TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(s);
        return ParseAnyCore(s, ReferenceDate.From(timeProvider)).OrThrow(s);
    }

    /// <summary>
    ///     Attempts to parse <paramref name="s" /> as any Swedish official ID type
    ///     using <paramref name="today" /> as the date that a number without its
    ///     century is read on. Fully deterministic — does not read any clock.
    ///     Resolution order: <see cref="PersonalId" />, <see cref="CoordinationId" />,
    ///     <see cref="OrganisationId" />.
    /// </summary>
    /// <param name="s">The ID string to parse, or null.</param>
    /// <param name="today">
    ///     The date a number without its century is read on. The whole date matters, not only the year: it decides the
    ///     century, and a later birth date is not accepted.
    /// </param>
    /// <param name="result">The parsed instance on success, otherwise null.</param>
    /// <returns><see langword="true" /> if <paramref name="s" /> matches any supported Swedish ID format.</returns>
    [Pure]
    [ContractAnnotation("=> true, result: notnull; => false, result: null")]
    public static bool TryParseAny(
        string? s,
        DateOnly today,
        out SwedishOfficialId? result)
    {
        return ParseAnyCore(s, ReferenceDate.At(today)).TryGet(out result);
    }

    /// <inheritdoc cref="TryParseAny(string?, DateOnly, out SwedishOfficialId?)" />
    [Pure]
    [ContractAnnotation("=> true, result: notnull; => false, result: null")]
    public static bool TryParseAny(
        ReadOnlySpan<char> s,
        DateOnly today,
        out SwedishOfficialId? result)
    {
        return TryParseAny(SwedishIdParsing.TextOf(s), today, out result);
    }

    /// <summary>
    ///     Parses <paramref name="s" /> as any Swedish official ID type using
    ///     <paramref name="today" /> as the reference date. Throws on failure.
    /// </summary>
    /// <param name="s">The ID string to parse.</param>
    /// <param name="today">
    ///     The date a number without its century is read on. The whole date matters, not only the year: it decides the
    ///     century, and a later birth date is not accepted.
    /// </param>
    /// <returns>A valid Swedish official ID instance.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="s" /> is <see langword="null" />.
    /// </exception>
    /// <exception cref="InvalidIdNumberException">
    ///     Thrown when <paramref name="s" /> matches no supported Swedish ID format.
    /// </exception>
    [Pure]
    public static SwedishOfficialId ParseAny(string s, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(s);
        return ParseAnyCore(s, ReferenceDate.At(today)).OrThrow(s);
    }

    /// <summary>Span variant of <see cref="ParseAny(string, DateOnly)" />.</summary>
    /// <param name="s">The ID span to parse.</param>
    /// <param name="today">
    ///     The date a number without its century is read on. The whole date matters, not only the year: it decides the
    ///     century, and a later birth date is not accepted.
    /// </param>
    /// <returns>A valid Swedish official ID instance.</returns>
    /// <exception cref="InvalidIdNumberException">
    ///     Thrown when <paramref name="s" /> matches no supported Swedish ID format.
    /// </exception>
    [Pure]
    public static SwedishOfficialId ParseAny(ReadOnlySpan<char> s, DateOnly today)
    {
        return ParseAny(SwedishIdParsing.TextOf(s), today);
    }

    /// <summary>
    ///     Returns true when <paramref name="s" /> is a valid personnummer, samordningsnummer, or organisationsnummer.
    /// </summary>
    /// <param name="s">The ID string to test.</param>
    /// <returns>True when the input matches any supported Swedish ID format.</returns>
    /// <exception cref="InvalidOperationException">
    ///     The input is a person's number without a century, and the host has no data for the time zone
    ///     <c>Europe/Stockholm</c>.
    /// </exception>
    public static bool IsValid(string? s)
    {
        return TryParseAny(s, out _);
    }

    /// <summary>
    ///     Asks the types in their resolution order. They share the rules for empty input and for the length, so those
    ///     reasons are passed on; any other input is of no supported type.
    /// </summary>
    private static ParseOutcome<SwedishOfficialId> ParseAnyCore(string? s, ReferenceDate reference)
    {
        if (PhysicalPersonId.ParseCore<PersonalId>(s, reference).TryGet(out var person))
            return ParseOutcome<SwedishOfficialId>.Success(person);
        if (PhysicalPersonId.ParseCore<CoordinationId>(s, reference).TryGet(out var coordination))
            return ParseOutcome<SwedishOfficialId>.Success(coordination);

        var organisation = SwedishIdParsing.ParseOrganisation(s);
        return organisation.TryGet(out var id)
            ? ParseOutcome<SwedishOfficialId>.Success(id)
            : ParseOutcome<SwedishOfficialId>.Failure(
                organisation.Reason is InvalidIdNumberReason.Empty or InvalidIdNumberReason.InvalidLength
                    ? organisation.Reason
                    : InvalidIdNumberReason.UnsupportedIdType);
    }
}
