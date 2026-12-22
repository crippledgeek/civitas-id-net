using System.Diagnostics;
using System.Globalization;
using System.Text;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Internal;

/// <summary>
///     Shared parsing primitives for personnummer, samordningsnummer and organisationsnummer.
/// </summary>
/// <remarks>
///     <para>
///         <see cref="InferBirthYear" /> centralises the sliding-100-year-window century
///         inference that <see cref="Core.PersonalId" /> and <see cref="Core.CoordinationId" />
///         share textually. Inference is time-dependent: a 10-digit ID parsed near a year
///         boundary could resolve to different centuries on different days. For
///         deterministic parsing, prefer the 12-digit form with explicit century, or an overload
///         that takes a <see cref="DateOnly" />.
///     </para>
///     <para>
///         A year, a month and a day are plain integers here, because they are digits as written, which may be no
///         calendar value. <see cref="BirthDateOf" /> turns them into a <see cref="PartialBirthDate" />.
///     </para>
/// </remarks>
internal static class SwedishIdParsing
{
    /// <summary>Splits a year into its century and its last two digits.</summary>
    public const int YearsPerCentury = 100;

    /// <summary>
    ///     The first birth year accepted, for personnummer, samordningsnummer and sole traders. Library policy, not
    ///     law: Skatteverket's SKV 704 and the KU schema 12.0 give a person's number the centuries 18, 19 and 20.
    /// </summary>
    public const int MinimumBirthYear = 1800;

    /// <summary>The last birth year accepted, for the reason given at <see cref="MinimumBirthYear" />.</summary>
    public const int MaximumBirthYear = 2099;

    /// <summary>
    ///     The lowest first two digits of a legal person's number. Library policy, not law: the schema of Skatteverket's
    ///     employer declaration leaves out 00-09, and so do the organisationsnummer libraries. The schema also leaves
    ///     out 40-49, 65, 67 and 69. Those are accepted, because no other source excludes them.
    /// </summary>
    private const int MinimumLegalPersonPrefix = 10;

    /// <summary>
    ///     The lowest month digits of a legal person's number, whose third digit is at least 2, so that it is never a
    ///     person's month, 00-12.
    /// </summary>
    private const int MinimumLegalPersonMonth = 20;

    /// <summary>
    ///     What twelve-character file formats write before a legal person's ten digits, where a person's number has its
    ///     century: Skatteverket's CRS technical description 1.1, 4.1, and SCB's PeOrgNr. It is not part of the number.
    /// </summary>
    private const int FileFormatPrefix = 16;

    /// <summary>
    ///     The serial that no person's number has: SKV 704 and SKV 707 give the series 001-999. A legal person's number
    ///     can have it.
    /// </summary>
    private const string UnissuedSerial = "000";

    /// <summary>What a samordningsnummer adds to the day of birth: lag (2022:1697) 2 kap. 8 §.</summary>
    public const int CoordinationDayOffset = 60;

    /// <summary>The month digits of a samordningsnummer whose month of birth is unknown.</summary>
    public const int UnknownMonth = 0;

    /// <summary>
    ///     The century stored for a number without one whose birth year is unknown. A convention, not a claim: a fixed
    ///     one keeps equal numbers equal and needs no clock.
    /// </summary>
    public const int UnknownYearCentury = 20;

    private const int MonthsPerYear = 12;
    private const int LongestMonth = 31;

    /// <summary>The highest day digits of a samordningsnummer.</summary>
    public const int MaximumCoordinationDay = CoordinationDayOffset + LongestMonth;

    /// <summary>Whether a personnummer can have the month and the day.</summary>
    [Pure]
    public static bool IsPersonnummerDate(int month, int encodedDay)
    {
        return month is >= 1 and <= MonthsPerYear && encodedDay is >= 1 and <= LongestMonth;
    }

    /// <summary>Whether a samordningsnummer can have the month and the day as written.</summary>
    /// <remarks>
    ///     Navet, XML-struktur v6.1, 4.2.1 gives months 00-12 and days 60-91. The schema of the employer declaration also
    ///     allows days 92-99 with month 00. Those are not accepted, because no day of birth plus 60 gives them.
    /// </remarks>
    [Pure]
    public static bool IsSamordningsnummerDate(int month, int encodedDay)
    {
        return month is >= UnknownMonth and <= MonthsPerYear &&
               encodedDay is >= CoordinationDayOffset and <= MaximumCoordinationDay;
    }

    /// <summary>
    ///     Whether the birth year of a samordningsnummer is unknown. SOU 2021:57, p. 366, note 20: a number assigned
    ///     without a date of birth is registered on 000000, "eller i praktiken 000060". Only the latter is accepted,
    ///     because Navet gives no day below 60.
    /// </summary>
    /// <param name="twoDigitYear">The year as written, without its century.</param>
    /// <param name="month">The month as written.</param>
    [Pure]
    public static bool IsYearUnknown(int twoDigitYear, int month)
    {
        return twoDigitYear == 0 && month == UnknownMonth;
    }

    /// <summary>The parts of the birth date that a person's number contains.</summary>
    /// <param name="fullYear">The year with its century, which a calendar date can have.</param>
    /// <param name="month">The month as written, which <see cref="UnknownMonth" /> is only in a samordningsnummer.</param>
    /// <param name="encodedDay">The day as written.</param>
    /// <returns>The parts, or null when the month does not have the day.</returns>
    [Pure]
    public static PartialBirthDate? BirthDateOf(int fullYear, int month, int encodedDay)
    {
        if (IsYearUnknown(fullYear % YearsPerCentury, month)) return PartialBirthDate.Unknown;
        // With month 00 the day says nothing, whether or not it is 60.
        if (month == UnknownMonth) return PartialBirthDate.OfYear(fullYear);
        if (encodedDay == CoordinationDayOffset) return PartialBirthDate.OfYearMonth(fullYear, month);

        var day = encodedDay > CoordinationDayOffset ? encodedDay - CoordinationDayOffset : encodedDay;
        return PartialBirthDate.HasDay(fullYear, month, day)
            ? new PartialBirthDate(fullYear, month, day)
            : null;
    }

    /// <summary>The parts of the birth date that a valid person's number contains.</summary>
    /// <param name="century">The century of the number.</param>
    /// <param name="tenDigits">The number without its century.</param>
    [Pure]
    public static PartialBirthDate KnownBirthDate(int century, ReadOnlySpan<char> tenDigits)
    {
        return TryReadTwoDigits(tenDigits, 0, out var year)
               && TryReadMonthAndDay(tenDigits, out var month, out var encodedDay)
               && BirthDateOf(ComposeYear(century, year), month, encodedDay) is { } birthDate
            ? birthDate
            : throw new UnreachableException("A valid number has a possible birth date.");
    }

    /// <summary>Whether a valid person's number is a samordningsnummer, by the rule the parsers use.</summary>
    /// <param name="tenDigits">The number without its century.</param>
    [Pure]
    public static bool IsSamordningsnummer(ReadOnlySpan<char> tenDigits)
    {
        return TryReadMonthAndDay(tenDigits, out var month, out var encodedDay)
            ? IsSamordningsnummerDate(month, encodedDay)
            : throw new UnreachableException("A valid number has a month and a day.");
    }

    /// <summary>The month and the day as written in a number without its century.</summary>
    [Pure]
    private static bool TryReadMonthAndDay(ReadOnlySpan<char> tenDigits, out int month, out int encodedDay)
    {
        encodedDay = 0;
        return TryReadTwoDigits(tenDigits, NumberLayout.MonthOffset, out month) &&
               TryReadTwoDigits(tenDigits, NumberLayout.DayOffset, out encodedDay);
    }

    /// <summary>The year of a century and its last two digits, as written.</summary>
    [Pure]
    public static int ComposeYear(int century, int twoDigitYear)
    {
        return century * YearsPerCentury + twoDigitYear;
    }

    /// <summary>
    ///     The birth year of a person's number without a century: the latest one not after the year of
    ///     <paramref name="today" />, and a century earlier with a plus. It is the inverse of
    ///     <see cref="CentenarySeparator.For" />, exact because <see cref="CentenarySeparator.CentenaryAge" /> equals
    ///     <see cref="YearsPerCentury" />.
    /// </summary>
    /// <param name="twoDigitYear">The year as written.</param>
    /// <param name="plusSeparator">Whether the separator is a plus.</param>
    /// <param name="today">The date that inference starts from, normally the current one in Sweden.</param>
    /// <returns>
    ///     The year, unchecked. It can be zero, or negative with a reference year below 200, and a calendar type
    ///     throws on those, so it must be compared with the limits first.
    /// </returns>
    [Pure]
    public static int InferBirthYear(int twoDigitYear, bool plusSeparator, DateOnly today)
    {
        var year = today.Year - today.Year % YearsPerCentury + twoDigitYear;
        if (year > today.Year) year -= YearsPerCentury;
        return plusSeparator ? year - YearsPerCentury : year;
    }

    /// <summary>
    ///     The most characters of input that is read, and whose number an exception keeps. A number has at most 13; the
    ///     rest is room for surrounding whitespace.
    /// </summary>
    public const int MaxInputLength = 100;

    /// <summary>The most bytes that UTF-8 needs for one <see cref="char" />.</summary>
    private const int MaxUtf8BytesPerChar = 3;

    /// <summary>
    ///     The text to hand to a string overload. Input over <see cref="MaxInputLength" /> is cut, but stays over it and
    ///     so is rejected for its length, without a copy of all of it.
    /// </summary>
    /// <param name="input">The candidate input.</param>
    [Pure]
    public static string TextOf(ReadOnlySpan<char> input)
    {
        return input[..Math.Min(input.Length, MaxInputLength + 1)].ToString();
    }

    /// <inheritdoc cref="TextOf(ReadOnlySpan{char})" />
    /// <param name="utf8Input">The candidate input as UTF-8.</param>
    [Pure]
    public static string TextOf(ReadOnlySpan<byte> utf8Input)
    {
        return Encoding.UTF8.GetString(utf8Input[..Math.Min(utf8Input.Length, (MaxInputLength + 1) * MaxUtf8BytesPerChar)]);
    }

    /// <summary>
    ///     Why <see cref="TryMatchSpan" /> rejects <paramref name="input" />. The length is that of the number itself:
    ///     surrounding whitespace, separators and an upper-case <c>SE</c> right before the number do not count, so that
    ///     a misplaced separator and a prefixed number are reported as malformed.
    /// </summary>
    /// <param name="input">Input that does not match.</param>
    [Pure]
    public static InvalidIdNumberReason MismatchReason(ReadOnlySpan<char> input)
    {
        if (input.Length > MaxInputLength) return InvalidIdNumberReason.InvalidLength;

        var body = input.Trim();
        if (body.IsEmpty) return InvalidIdNumberReason.Empty;
        if (body.StartsWith(SwedishOfficialId.CountryCode, StringComparison.Ordinal))
            body = body[SwedishOfficialId.CountryCode.Length..];
        return body.Length - body.Count(CentenarySeparator.Hyphen) - body.Count(CentenarySeparator.Plus)
            is NumberLayout.ShortLength or NumberLayout.LongLength
            ? InvalidIdNumberReason.InvalidFormat
            : InvalidIdNumberReason.InvalidLength;
    }

    /// <summary>
    ///     Allocation-free hand-rolled structural parser for the Swedish ID grammar:
    ///     optional 2-digit century, 6 mandatory date digits (YYMMDD), optional '-'/'+'
    ///     delimiter, 4 mandatory unique/check digits. Co-located here so person-ID and
    ///     organisation-ID dispatchers share one entry point.
    /// </summary>
    /// <remarks>
    ///     A country prefix is rejected, as library policy: the laws that define these numbers give them none
    ///     (lag (1974:174) 4 §, folkbokföringslag (1991:481) 18 § and lag (2022:1697) 2 kap. 8 §). "SE" and 12
    ///     digits is a VAT number. "SE" and 10 digits is an EORI number, or how customs declarations write a private
    ///     person's personnummer.
    /// </remarks>
    /// <param name="input">The candidate input.</param>
    /// <param name="result">The parsed span match on success.</param>
    /// <returns><see langword="true"/> if the input matches the structural pattern.</returns>
    [Pure]
    internal static bool TryMatchSpan(ReadOnlySpan<char> input, out SwedishIdSpanMatch result)
    {
        result = default;
        if (input.Length > MaxInputLength) return false;

        var trimmed = input.Trim();

        // YYMMDDNNNN, YYMMDD?NNNN, YYYYMMDDNNNN or YYYYMMDD?NNNN, with ? a delimiter.
        if (trimmed.Length is < NumberLayout.ShortLength or > NumberLayout.LongestLength) return false;

        // A delimiter sits right before the suffix; the length guarded above leaves room for it.
        var hasDelimiter = TryReadDelimiter(trimmed, trimmed.Length - NumberLayout.SuffixLength - 1, out var delimiter);
        var effectiveLen = trimmed.Length - (hasDelimiter ? 1 : 0);

        bool hasCentury;
        switch (effectiveLen)
        {
            case NumberLayout.ShortLength: hasCentury = false; break;
            case NumberLayout.LongLength: hasCentury = true; break;
            default: return false;
        }

        var p = 0;

        // CC
        var centuryValue = 0;
        if (hasCentury)
        {
            if (!TryReadTwoDigits(trimmed, p, out centuryValue)) return false;
            p += NumberLayout.CenturyLength;
        }

        // YYMMDD
        var yearStart = p;
        if (!TryReadTwoDigits(trimmed, p, out var year)) return false;
        p += NumberLayout.FieldLength;
        if (!TryReadTwoDigits(trimmed, p, out var month)) return false;
        p += NumberLayout.FieldLength;
        if (!TryReadTwoDigits(trimmed, p, out var day)) return false;
        p += NumberLayout.FieldLength;

        if (hasDelimiter) p++;

        // NNNC
        var uniqueStart = p;
        if (!TryValidateDigits(trimmed, p, NumberLayout.SuffixLength)) return false;
        p += NumberLayout.SuffixLength;

        if (p != trimmed.Length) return false;

        result = new SwedishIdSpanMatch
        {
            Source = trimmed,
            HasCentury = hasCentury,
            CenturyValue = centuryValue,
            Year = year,
            Month = month,
            Day = day,
            Delimiter = delimiter,
            YearStart = yearStart,
            UniqueStart = uniqueStart
        };
        return true;
    }

    /// <summary>
    ///     Attempts to read exactly two ASCII digits at <paramref name="offset"/>
    ///     into <paramref name="value"/> (0..99).
    /// </summary>
    [Pure]
    private static bool TryReadTwoDigits(ReadOnlySpan<char> span, int offset, out int value)
    {
        if ((uint)(offset + 1) < (uint)span.Length
            && char.IsAsciiDigit(span[offset])
            && char.IsAsciiDigit(span[offset + 1]))
        {
            value = (span[offset] - '0') * 10 + (span[offset + 1] - '0');
            return true;
        }
        value = 0;
        return false;
    }

    /// <summary>
    ///     Attempts to read exactly <paramref name="count"/> ASCII digits at
    ///     <paramref name="offset"/>. Validates digit characters; does not decode
    ///     the numeric value (callers that need positional spans take this path).
    /// </summary>
    [Pure]
    private static bool TryValidateDigits(ReadOnlySpan<char> span, int offset, int count)
    {
        if ((uint)(offset + count) > (uint)span.Length) return false;
        for (var i = 0; i < count; i++)
        {
            if (!char.IsAsciiDigit(span[offset + i])) return false;
        }
        return true;
    }

    /// <summary>
    ///     Attempts to read a '-' or '+' delimiter at <paramref name="offset"/>.
    ///     Returns <see langword="false"/> with <paramref name="delimiter"/> = '\0'
    ///     when the position is past end or holds a non-delimiter character.
    /// </summary>
    [Pure]
    private static bool TryReadDelimiter(ReadOnlySpan<char> span, int offset, out char delimiter)
    {
        if ((uint)offset < (uint)span.Length
            && span[offset] is CentenarySeparator.Hyphen or CentenarySeparator.Plus)
        {
            delimiter = span[offset];
            return true;
        }
        delimiter = '\0';
        return false;
    }

    /// <summary>
    ///     The first rule that the serial, the date and the check digit of a person's number break. Used for persons
    ///     and for the sole traders among organisation numbers. The caller has checked the month and the day with
    ///     <see cref="IsPersonnummerDate" /> or <see cref="IsSamordningsnummerDate" />.
    /// </summary>
    /// <param name="match">The structural match, which supplies the serial, the month, the day and the ten digits.</param>
    /// <param name="fullYear">The resolved year, which may be no calendar year.</param>
    /// <param name="latestBirthDate">
    ///     The date the century was inferred on, or <see langword="null"/> for a number that is read without the current
    ///     date (#26). A birth date that must be after it is not accepted.
    /// </param>
    /// <returns>The reason to reject the number, or <see langword="null"/> when it breaks no rule.</returns>
    [Pure]
    internal static InvalidIdNumberReason? RejectPersonShapedBody(
        in SwedishIdSpanMatch match, int fullYear, DateOnly? latestBirthDate)
    {
        if (match.SerialSpan is UnissuedSerial) return InvalidIdNumberReason.InvalidFormat;
        // Before the day, because DaysInMonth throws for a year that no calendar type holds.
        if (fullYear is < MinimumBirthYear or > MaximumBirthYear) return InvalidIdNumberReason.InvalidDate;
        if (BirthDateOf(fullYear, match.Month, match.Day) is not { } birthDate || birthDate.Earliest > latestBirthDate)
            return InvalidIdNumberReason.InvalidDate;
        return RejectCheckDigit(in match);
    }

    /// <summary>The reason to reject the number for its check digit, or <see langword="null"/> when that is right.</summary>
    [Pure]
    private static InvalidIdNumberReason? RejectCheckDigit(in SwedishIdSpanMatch match)
    {
        Span<char> tenDigits = stackalloc char[NumberLayout.ShortLength];
        match.CopyTenDigitsTo(tenDigits);
        return SwedishLuhnAlgorithm.IsValid(tenDigits) ? null : InvalidIdNumberReason.InvalidChecksum;
    }

    /// <summary>
    ///     Parses an organisation number, which Lag (1974:174) §4 gives 10 digits. Two 12-digit forms are
    ///     also read: that number after the file-format prefix "16", and the personnummer or
    ///     samordningsnummer of an Enskild firma (sole proprietor).
    /// </summary>
    /// <param name="s">The candidate input, or null.</param>
    /// <returns>The parsed organisation ID, or the first rule that the input breaks.</returns>
    [Pure]
    internal static ParseOutcome<OrganisationId> ParseOrganisation(string? s)
    {
        if (s is null || !TryMatchSpan(s, out var match)) return ParseOutcome<OrganisationId>.Failure(MismatchReason(s));

        int? personCentury = match.HasCentury ? match.CenturyValue : null;
        InvalidIdNumberReason? rejection;
        switch (match.Month)
        {
            case >= MinimumLegalPersonMonth:
                // Legal person: month and day are not calendar values, and only the file-format prefix "16" may
                // stand where a person's number has its century.
                rejection = personCentury is null or FileFormatPrefix && match.Year >= MinimumLegalPersonPrefix
                    ? RejectCheckDigit(in match)
                    : InvalidIdNumberReason.InvalidFormat;
                personCentury = null;
                break;
            case var month when IsPersonnummerDate(month, match.Day) || IsSamordningsnummerDate(month, match.Day):
                // Enskild firma. The number must be written with its century.
                rejection = personCentury is { } century
                    ? RejectPersonShapedBody(in match, ComposeYear(century, match.Year), latestBirthDate: null)
                    : InvalidIdNumberReason.InvalidFormat;
                break;
            default:
                // A month or a day that no form has, e.g. month 13-19.
                rejection = InvalidIdNumberReason.InvalidDate;
                break;
        }

        if (rejection is { } reason) return ParseOutcome<OrganisationId>.Failure(reason);

        return ParseOutcome<OrganisationId>.Success(
            OrganisationId.FromValidated(CanonicalText(s, in match, century: null), personCentury));
    }

    /// <summary>
    ///     The digits of a valid number: twelve with <paramref name="century" />, ten without one. Returns
    ///     <paramref name="s" /> itself when it already is that text.
    /// </summary>
    /// <param name="s">The input that <paramref name="match" /> was read from.</param>
    /// <param name="match">The parts of the number.</param>
    /// <param name="century">The century to write, an <see cref="int" /> as in <see cref="SwedishIdSpanMatch.CenturyValue" />.</param>
    [Pure]
    internal static string CanonicalText(string s, in SwedishIdSpanMatch match, int? century)
    {
        // Source has no surrounding whitespace, so equal lengths mean that s had none either.
        if (match.Source.Length == s.Length && match.Delimiter == '\0' && match.HasCentury == century.HasValue) return s;

        Span<char> tenDigits = stackalloc char[NumberLayout.ShortLength];
        match.CopyTenDigitsTo(tenDigits);
        return century is { } known ? WithCentury(known, tenDigits) : new string(tenDigits);
    }

    /// <summary>The twelve digits of a number: <paramref name="century" /> in two digits before its ten.</summary>
    /// <param name="century">The century, from 0 to 99.</param>
    /// <param name="tenDigits">The number without its century.</param>
    [Pure]
    public static string WithCentury(int century, ReadOnlySpan<char> tenDigits)
    {
        Debug.Assert(century is >= 0 and < YearsPerCentury);
        Debug.Assert(tenDigits.Length == NumberLayout.ShortLength);
        Span<char> digits = stackalloc char[NumberLayout.LongLength];
        century.TryFormat(digits, out _, "D2", CultureInfo.InvariantCulture);
        tenDigits.CopyTo(digits[NumberLayout.CenturyLength..]);
        return new string(digits);
    }
}
