using System.Diagnostics;
using System.Globalization;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Internal;
using Civitas.Id.Sweden.Json.Converters;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Core;

/// <summary>
///     Common base for Swedish official ID numbers that encode a person's date of birth —
///     <see cref="PersonalId" /> (personnummer) and <see cref="CoordinationId" />
///     (samordningsnummer).
/// </summary>
/// <remarks>
///     A samordningsnummer can lack parts of the birth date, so what this type says about the date and the age can be
///     that there is no answer. A personnummer always has the whole date, and <see cref="PersonalId" /> has the members
///     that rely on it.
/// </remarks>
[JsonConverter(typeof(PhysicalPersonIdJsonConverter))]
public abstract record PhysicalPersonId : SwedishOfficialId, ISpanFormattable, IUtf8SpanFormattable
{
    /// <summary>Canonical 12-digit normalised form (YYYYMMDDXXXX).</summary>
    /// <remarks>
    ///     Non-positional <see langword="private protected"/> field. By design it
    ///     does NOT appear in synthesised <see cref="object.ToString()"/> output
    ///     (records' <c>PrintMembers</c> emits public members only). The overridden
    ///     <see cref="ToString()"/> returns this value directly per the
    ///     Vogen/StronglyTypedId industry pattern for value-object records.
    /// </remarks>
    // ReSharper disable once InconsistentNaming -- project convention: _camelCase for backing fields
    // including private protected (matches the pre-lift field names on PersonalId/CoordinationId/OrganisationId).
    private protected readonly string _normalised;

    /// <summary>Initialises the canonical normalised form.</summary>
    /// <param name="normalised12">A valid 12-digit YYYYMMDDXXXX body.</param>
    private protected PhysicalPersonId(string normalised12)
    {
        Debug.Assert(normalised12 is not null);
        Debug.Assert(normalised12.Length == 12);
        _normalised = normalised12;
    }

    /// <summary>The century of the number, which says nothing about the birth year when that is unknown.</summary>
    private protected int Century =>
        int.Parse(_normalised.AsSpan(0, 2), NumberStyles.None, CultureInfo.InvariantCulture);

    /// <summary>The parts of the birth date that the number contains.</summary>
    public PartialBirthDate KnownBirthDate => SwedishIdParsing.KnownBirthDate(Century, _normalised.AsSpan(2));

    /// <summary>The gender-encoding digit from the normalised ID (digit 11 of the 12-digit form).</summary>
    /// <remarks>
    ///     In Swedish personnummer / samordningsnummer, the 11th digit is odd for male, even for female,
    ///     per Skatteverket's specification. This abstract hook is the per-variant accessor; concrete
    ///     subtypes provide the digit by reading their normalised representation. No type outside this assembly can
    ///     implement it, so none can be concrete.
    /// </remarks>
    private protected abstract char GenderDigit { get; }

    /// <summary>True if the gender digit (position 11 of the 12-digit form) is odd — male.</summary>
    public bool IsMale => (GenderDigit - '0') % 2 == 1;

    /// <summary>True if the gender digit is even — female.</summary>
    public bool IsFemale => !IsMale;

    /// <summary>Gives the age in whole years on a date, when the number has the whole birth date.</summary>
    /// <param name="today">The date to give the age on.</param>
    /// <param name="age">The age in years, or 0 when there is none.</param>
    /// <returns>False when a part of the birth date is unknown, or <paramref name="today" /> is before it.</returns>
    [Pure]
    public bool TryGetAge(DateOnly today, out int age)
    {
        return AgeRule.TryGetAnswer(AgeRule.AgeOn(KnownBirthDate, today), out age);
    }

    /// <summary>Gives the age in whole years today in Sweden, when the number has the whole birth date.</summary>
    /// <param name="age">The age in years, or 0 when there is none.</param>
    /// <returns>False when a part of the birth date is unknown, or the birth date is in the future.</returns>
    /// <exception cref="InvalidOperationException">The host has no data for the time zone <c>Europe/Stockholm</c>.</exception>
    public bool TryGetAge(out int age)
    {
        return TryGetAge(SwedenClock.Today(), out age);
    }

    /// <summary>
    ///     Gives the age in whole years on the clock's date in Sweden, when the number has the whole birth date.
    /// </summary>
    /// <param name="timeProvider">The clock. Its local time zone is not used.</param>
    /// <param name="age">The age in years, or 0 when there is none.</param>
    /// <returns>False when a part of the birth date is unknown, or the birth date is in the future.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="timeProvider" /> is null.</exception>
    /// <exception cref="InvalidOperationException">The host has no data for the time zone <c>Europe/Stockholm</c>.</exception>
    public bool TryGetAge(TimeProvider timeProvider, out int age)
    {
        return TryGetAge(SwedenClock.Today(timeProvider), out age);
    }

    /// <summary>Föräldrabalken 9 kap. 1 §: a person under 18 is a minor.</summary>
    private const int AdultAge = 18;

    /// <summary>Tells whether the person is 18 or older on a date, when the number's date parts determine it.</summary>
    /// <param name="today">The date to answer for.</param>
    /// <param name="isAdult">The answer. False when there is none, which does not mean that the person is a minor.</param>
    /// <returns>
    ///     Whether there is an answer. There is none when the birth year is unknown, or when the unknown parts decide.
    ///     With only the year known, that is from 1 January to 30 December of the year the person turns 18.
    /// </returns>
    /// <remarks>Before the birth date, the answer is that the person is not an adult.</remarks>
    [Pure]
    public bool TryIsAdult(DateOnly today, out bool isAdult)
    {
        return AgeRule.TryGetAnswer(AgeRule.IsAtLeast(KnownBirthDate, AdultAge, today), out isAdult);
    }

    /// <summary>Tells whether the person is 18 or older today in Sweden, when the number's date parts determine it.</summary>
    /// <param name="isAdult">The answer. False when there is none, which does not mean that the person is a minor.</param>
    /// <returns>Whether there is an answer; see <see cref="TryIsAdult(DateOnly, out bool)" />.</returns>
    /// <exception cref="InvalidOperationException">The host has no data for the time zone <c>Europe/Stockholm</c>.</exception>
    public bool TryIsAdult(out bool isAdult)
    {
        return TryIsAdult(SwedenClock.Today(), out isAdult);
    }

    /// <summary>
    ///     Tells whether the person is 18 or older on the clock's date in Sweden, when the number's date parts determine
    ///     it.
    /// </summary>
    /// <param name="timeProvider">The clock. Its local time zone is not used.</param>
    /// <param name="isAdult">The answer. False when there is none, which does not mean that the person is a minor.</param>
    /// <returns>Whether there is an answer; see <see cref="TryIsAdult(DateOnly, out bool)" />.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="timeProvider" /> is null.</exception>
    /// <exception cref="InvalidOperationException">The host has no data for the time zone <c>Europe/Stockholm</c>.</exception>
    public bool TryIsAdult(TimeProvider timeProvider, out bool isAdult)
    {
        return TryIsAdult(SwedenClock.Today(timeProvider), out isAdult);
    }

    /// <summary>
    ///     Shared parse dispatcher for <see cref="PersonalId"/> and
    ///     <see cref="CoordinationId"/>. Hooks dispatched via
    ///     <see cref="ISwedishPersonIdHooks{TSelf}"/> static abstract members.
    /// </summary>
    /// <param name="s">The candidate input, or null.</param>
    /// <param name="reference">
    ///     The date that decides the century and the latest birth date, resolved only when the input has a birth year and
    ///     no century.
    /// </param>
    /// <returns>The parsed ID, or the first rule that the input breaks.</returns>
    internal static ParseOutcome<TSelf> ParseCore<TSelf>(string? s, ReferenceDate reference)
        where TSelf : PhysicalPersonId, ISwedishPersonIdHooks<TSelf>
    {
        if (s is null || !SwedishIdParsing.TryMatchSpan(s, out var match))
            return ParseOutcome<TSelf>.Failure(SwedishIdParsing.MismatchReason(s));
        if (!TSelf.HasDateDigits(match.Month, match.Day))
            return ParseOutcome<TSelf>.Failure(InvalidIdNumberReason.InvalidDate);

        var plus = match.Delimiter == '+';
        var hasNeitherYearNorCentury = !match.HasCentury && SwedishIdParsing.IsYearUnknown(match.Year, match.Month);
        // A plus tells the century of a birth year, and here there is none.
        if (hasNeitherYearNorCentury && plus) return ParseOutcome<TSelf>.Failure(InvalidIdNumberReason.InvalidFormat);

        // Resolved once: the century and the latest birth date must come from the same date.
        DateOnly? inferredOn = match.HasCentury || hasNeitherYearNorCentury ? null : reference.Resolve();
        var fullYear = inferredOn is { } today
            ? SwedishIdParsing.InferBirthYear(match.Year, plus, today)
            : SwedishIdParsing.ComposeYear(
                hasNeitherYearNorCentury ? SwedishIdParsing.UnknownYearCentury : match.CenturyValue, match.Year);

        if (SwedishIdParsing.RejectPersonShapedBody(in match, fullYear, inferredOn) is { } reason)
            return ParseOutcome<TSelf>.Failure(reason);

        var normalised = SwedishIdParsing.CanonicalText(s, in match, fullYear / SwedishIdParsing.YearsPerCentury);
        return ParseOutcome<TSelf>.Success(TSelf.FromValidated(normalised));
    }

    /// <inheritdoc />
    [Pure]
    public override string LongFormat() => _normalised;

    /// <inheritdoc />
    [Pure]
    public override string ShortFormat() => _normalised[2..];

    /// <inheritdoc />
    public override string Format(PnrFormat format) => PnrFormatter.Write(RequestFor(format, ReferenceDate.Now));

    /// <summary>
    ///     Formats using <paramref name="timeProvider"/> for inferring the separator,
    ///     "+" from the calendar year the person turns 100.
    /// </summary>
    /// <param name="format">The desired output format.</param>
    /// <param name="timeProvider">Time provider for "as of" determination.</param>
    /// <returns>The formatted ID string.</returns>
    /// <exception cref="ArgumentNullException">
    ///     Thrown when <paramref name="timeProvider"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    ///     The format infers the separator of a person's number, and the host has no data for the time zone
    ///     <c>Europe/Stockholm</c>.
    /// </exception>
    public string Format(PnrFormat format, TimeProvider timeProvider)
        => PnrFormatter.Write(RequestFor(format, ReferenceDate.From(timeProvider)));

    /// <summary>
    ///     Formats using <paramref name="today"/> as the reference date for
    ///     inferring the separator, "+" from the calendar year the person turns 100. Fully deterministic — no clock read.
    /// </summary>
    /// <param name="format">The desired output format.</param>
    /// <param name="today">Reference date for separator inference.</param>
    /// <returns>The formatted ID string.</returns>
    [Pure]
    public string Format(PnrFormat format, DateOnly today) => PnrFormatter.Write(RequestFor(format, ReferenceDate.At(today)));

    private protected override FormatRequest RequestFor(PnrFormat format, ReferenceDate writtenOn)
    {
        return new FormatRequest
        {
            Digits = _normalised,
            BirthYear = PnrFormatter.InfersSeparator(format) ? KnownBirthDate.Year : null,
            Format = format,
            WrittenOn = writtenOn
        };
    }

    /// <summary>
    ///     Returns the canonical 12-digit normalised form. Round-trippable through
    ///     <see cref="PersonalId.Parse(string)"/> or
    ///     <see cref="CoordinationId.Parse(string)"/>.
    /// </summary>
    /// <returns>The canonical 12-digit YYYYMMDDXXXX string.</returns>
    public override string ToString() => _normalised;

    /// <summary>
    ///     Returns a culture-invariant <see cref="string"/> representation using
    ///     the given format specifier. See <see cref="TryFormat(Span{char}, out int, ReadOnlySpan{char}, IFormatProvider?)"/> for the
    ///     supported format strings.
    /// </summary>
    /// <param name="format">
    ///     The format string. Recognised values: <c>null</c> / <c>""</c> / <c>"L"</c>
    ///     = LongFormat; <c>"S"</c> = ShortFormat; <c>"LD"</c>/<c>"SD"</c>
    ///     = long/short with '-' separator; <c>"LI"</c>/<c>"SI"</c> = long/short
    ///     with the separator inferred: '+' from the calendar year the person turns 100, otherwise '-'.
    /// </param>
    /// <param name="formatProvider">Accepted and ignored — Swedish IDs are culture-invariant.</param>
    /// <returns>The formatted ID string.</returns>
    /// <exception cref="FormatException">When <paramref name="format"/> is not recognised.</exception>
    /// <exception cref="InvalidOperationException">
    ///     The format infers the separator of a person's number, and the host has no data for the time zone
    ///     <c>Europe/Stockholm</c>.
    /// </exception>
    public string ToString(string? format, IFormatProvider? formatProvider)
    {
        return Format(PnrFormatter.FormatOf(format));
    }

    /// <summary>
    ///     Tries to format the ID into <paramref name="destination"/> as a span
    ///     of characters. Zero allocation when <paramref name="destination"/> is
    ///     large enough.
    /// </summary>
    /// <param name="destination">The destination buffer to write to.</param>
    /// <param name="charsWritten">The number of characters written on success.</param>
    /// <param name="format">
    ///     The format specifier. See <see cref="ToString(string?, IFormatProvider?)"/>
    ///     for the supported values.
    /// </param>
    /// <param name="provider">Accepted and ignored — Swedish IDs are culture-invariant.</param>
    /// <returns>
    ///     <see langword="true"/> if the formatted value fit in
    ///     <paramref name="destination"/>; otherwise <see langword="false"/>.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    ///     The format infers the separator of a person's number, and the host has no data for the time zone
    ///     <c>Europe/Stockholm</c>.
    /// </exception>
    public bool TryFormat(
        Span<char> destination,
        out int charsWritten,
        ReadOnlySpan<char> format,
        IFormatProvider? provider)
    {
        return PnrFormatter.TryWrite(destination, RequestFor(PnrFormatter.FormatOf(format), ReferenceDate.Now), out charsWritten);
    }

    /// <summary>
    ///     Writes the formatted ID into <paramref name="destination"/> using
    ///     <paramref name="today"/> as the reference date for inferring the separator, '+' from
    ///     the calendar year the person turns 100. Deterministic — does not read any clock.
    /// </summary>
    /// <param name="destination">The destination buffer to write to.</param>
    /// <param name="format">The desired output format.</param>
    /// <param name="today">The reference date whose year decides the '+' separator.</param>
    /// <param name="charsWritten">The number of characters written on success.</param>
    /// <returns>
    ///     <see langword="true"/> if the formatted value fit in
    ///     <paramref name="destination"/>; otherwise <see langword="false"/>.
    /// </returns>
    public bool TryFormat(
        Span<char> destination,
        PnrFormat format,
        DateOnly today,
        out int charsWritten)
    {
        return PnrFormatter.TryWrite(destination, RequestFor(format, ReferenceDate.At(today)), out charsWritten);
    }

    /// <summary>
    ///     Tries to format the ID into <paramref name="utf8Destination"/> as a
    ///     span of UTF-8 bytes. Swedish IDs are pure ASCII so the UTF-8 encoding
    ///     is one byte per character; zero allocation when the destination is
    ///     large enough.
    /// </summary>
    /// <param name="utf8Destination">The destination byte buffer.</param>
    /// <param name="bytesWritten">The number of bytes written on success.</param>
    /// <param name="format">The format specifier. See <see cref="ToString(string?, IFormatProvider?)"/>.</param>
    /// <param name="provider">Accepted and ignored — Swedish IDs are culture-invariant.</param>
    /// <returns>
    ///     <see langword="true"/> if the formatted value fit; otherwise
    ///     <see langword="false"/> with <paramref name="bytesWritten"/> = 0.
    /// </returns>
    /// <exception cref="InvalidOperationException">
    ///     The format infers the separator of a person's number, and the host has no data for the time zone
    ///     <c>Europe/Stockholm</c>.
    /// </exception>
    public bool TryFormat(
        Span<byte> utf8Destination,
        out int bytesWritten,
        ReadOnlySpan<char> format,
        IFormatProvider? provider)
    {
        return PnrFormatter.TryWrite(utf8Destination, RequestFor(PnrFormatter.FormatOf(format), ReferenceDate.Now), out bytesWritten);
    }

    /// <summary>
    ///     Writes the formatted ID into <paramref name="utf8Destination"/> as UTF-8
    ///     bytes using <paramref name="today"/> as the reference date for inferring the separator,
    ///     '+' from the calendar year the person turns 100. Deterministic — does not read any clock.
    /// </summary>
    /// <param name="utf8Destination">The destination byte buffer.</param>
    /// <param name="format">The desired output format.</param>
    /// <param name="today">The reference date whose year decides the '+' separator.</param>
    /// <param name="bytesWritten">The number of bytes written on success.</param>
    /// <returns>
    ///     <see langword="true"/> if the formatted value fit; otherwise
    ///     <see langword="false"/>.
    /// </returns>
    public bool TryFormat(
        Span<byte> utf8Destination,
        PnrFormat format,
        DateOnly today,
        out int bytesWritten)
    {
        return PnrFormatter.TryWrite(utf8Destination, RequestFor(format, ReferenceDate.At(today)), out bytesWritten);
    }
}
