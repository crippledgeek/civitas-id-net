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
///         <see cref="ResolveBirthYear" /> centralises the sliding-100-year-window century
///         inference that <see cref="Core.PersonalId" /> and <see cref="Core.CoordinationId" />
///         share textually. Inference is time-dependent: a 10-digit ID parsed near a year
///         boundary could resolve to different centuries on different days. For
///         deterministic parsing, prefer the 12-digit form with explicit century, or an overload
///         that takes a <see cref="DateOnly" />.
///     </para>
/// </remarks>
internal static class SwedishIdParsing
{
    /// <summary>Splits a year into its century and its last two digits.</summary>
    public const int YearsPerCentury = 100;

    /// <summary>
    ///     The first birth year accepted, for personnummer, samordningsnummer and sole traders. Library policy, not
    ///     law: Skatteverket's SKV 704 and the KU schema 12.0 give a person's number the centuries 18, 19 and 20.
    ///     There is no upper bound.
    /// </summary>
    public const int MinimumBirthYear = 1800;

    /// <summary>The year of a century and its last two digits, as written.</summary>
    [Pure]
    public static int ComposeYear(int century, int twoDigitYear)
    {
        return century * YearsPerCentury + twoDigitYear;
    }

    /// <summary>
    ///     Resolves the birth year of a person's number. An explicit century is used as it is, and the reference date
    ///     is not resolved, so a twelve-digit number reads no clock (#26). Otherwise the year is the latest one not
    ///     after the reference date's, and a century earlier with a plus: the inverse of
    ///     <see cref="CentenarySeparator.For" />, exact because <see cref="CentenarySeparator.CentenaryAge" /> equals
    ///     <see cref="YearsPerCentury" />.
    /// </summary>
    /// <param name="digits">What the input says about the year.</param>
    /// <param name="reference">The date that inference starts from, normally the current one in Sweden.</param>
    /// <returns>
    ///     The year, unchecked. It can be zero, or negative with a reference year below 200, and a calendar type
    ///     throws on those, so it must be compared with <see cref="MinimumBirthYear" /> first.
    /// </returns>
    public static int ResolveBirthYear(BirthYearDigits digits, ReferenceDate reference)
    {
        if (digits.ExplicitCentury is { } century) return ComposeYear(century, digits.TwoDigitYear);

        var referenceYear = reference.Resolve().Year;
        var year = referenceYear - referenceYear % YearsPerCentury + digits.TwoDigitYear;
        if (year > referenceYear) year -= YearsPerCentury;
        return digits.PlusSeparator ? year - YearsPerCentury : year;
    }

    /// <summary>
    ///     The most UTF-8 bytes that are read, the longest text that <see cref="MismatchReason" /> looks into, and the
    ///     most characters whose number an exception keeps. A number has at most 13 characters; the rest is room for
    ///     surrounding whitespace.
    /// </summary>
    public const int MaxInputLength = 100;

    /// <summary>
    ///     Parses UTF-8 input by handing its text to the string parser, which can then reuse that string. Swedish ID
    ///     numbers are pure ASCII, so any other input is rejected, for the <see cref="MismatchReason" /> of its text.
    /// </summary>
    /// <param name="utf8Source">The candidate bytes.</param>
    /// <param name="parse">The string parser.</param>
    public static ParseOutcome<T> ParseUtf8<T>(ReadOnlySpan<byte> utf8Source, Func<string, ParseOutcome<T>> parse)
        where T : SwedishOfficialId
    {
        if (utf8Source.Length > MaxInputLength) return ParseOutcome<T>.Failure(InvalidIdNumberReason.InvalidLength);

        var text = Encoding.UTF8.GetString(utf8Source);
        return Ascii.IsValid(utf8Source) ? parse(text) : ParseOutcome<T>.Failure(MismatchReason(text));
    }

    /// <summary>
    ///     Why <see cref="TryMatchSpan" /> rejects <paramref name="input" />. The length is that of the number itself:
    ///     surrounding whitespace, separators and an upper-case <c>SE</c> right before the number do not count, so that
    ///     a misplaced separator and a prefixed number are reported as malformed. Input over <see cref="MaxInputLength" /> is not read.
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
        return body.Length - body.Count('-') - body.Count('+') is 10 or 12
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
        var trimmed = input.Trim();

        // The length must be one of:
        //   10 — YYMMDDNNNN
        //   11 — YYMMDD?NNNN (delimiter present, no century)
        //   12 — YYYYMMDDNNNN
        //   13 — YYYYMMDD?NNNN (century + delimiter)
        if (trimmed.Length is < 10 or > 13) return false;

        // ─── Delimiter (if present) sits exactly 4 chars from the end ───
        // Length ≥ 10 (guarded above) implies delimiter position ≥ 5, so no further bound check needed.
        var hasDelimiter = TryReadDelimiter(trimmed, trimmed.Length - 5, out var delimiter);
        var effectiveLen = trimmed.Length - (hasDelimiter ? 1 : 0);

        // ─── Determine grammar shape from digit-only length: 10 (no century) or 12 (with century) ───
        bool hasCentury;
        switch (effectiveLen)
        {
            case 10: hasCentury = false; break;
            case 12: hasCentury = true; break;
            default: return false;
        }

        var p = 0;

        // ─── Optional 2-digit century ───
        var centuryValue = 0;
        if (hasCentury)
        {
            if (!TryReadTwoDigits(trimmed, p, out centuryValue)) return false;
            p += 2;
        }

        // ─── YYMMDD — 6 mandatory digits ───
        var yearStart = p;
        if (!TryReadTwoDigits(trimmed, p, out var year)) return false;
        p += 2;
        if (!TryReadTwoDigits(trimmed, p, out var month)) return false;
        p += 2;
        if (!TryReadTwoDigits(trimmed, p, out var day)) return false;
        p += 2;

        // ─── Optional delimiter (already detected above; just advance past it) ───
        if (hasDelimiter) p++;

        // ─── 4-digit unique suffix ───
        var uniqueStart = p;
        if (!TryValidateDigits(trimmed, p, 4)) return false;
        p += 4;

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
            && (span[offset] == '-' || span[offset] == '+'))
        {
            delimiter = span[offset];
            return true;
        }
        delimiter = '\0';
        return false;
    }

    /// <summary>
    ///     The first rule that the date and the check digit of a person's number break. Used for persons and for the
    ///     sole traders among organisation numbers. Caller has already resolved <paramref name="fullYear"/> and
    ///     <paramref name="realDay"/>.
    /// </summary>
    /// <param name="match">The structural match, which supplies the month and the ten digits.</param>
    /// <param name="fullYear">The resolved year, which may be no calendar year.</param>
    /// <param name="realDay">
    ///     The calendar day (1..31). For samordningsnummer the caller passes
    ///     <c>encodedDay - 60</c>; for personnummer the encoded day directly.
    /// </param>
    /// <returns>The reason to reject the number, or <see langword="null"/> when it breaks no rule.</returns>
    [Pure]
    internal static InvalidIdNumberReason? RejectPersonShapedBody(
        in SwedishIdSpanMatch match, int fullYear, int realDay)
    {
        // First, because DaysInMonth throws for a year that no calendar type holds.
        if (fullYear < MinimumBirthYear) return InvalidIdNumberReason.InvalidDate;
        if (realDay < 1 || realDay > DateTime.DaysInMonth(fullYear, match.Month)) return InvalidIdNumberReason.InvalidDate;
        return RejectCheckDigit(in match);
    }

    /// <summary>The reason to reject the number for its check digit, or <see langword="null"/> when that is right.</summary>
    [Pure]
    private static InvalidIdNumberReason? RejectCheckDigit(in SwedishIdSpanMatch match)
    {
        Span<char> tenDigits = stackalloc char[10];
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
            case >= 20:
                // Legal person: month and day are not calendar values, and only the file-format prefix "16" may
                // stand where a person's number has its century.
                rejection = personCentury is null or 16 ? RejectCheckDigit(in match) : InvalidIdNumberReason.InvalidFormat;
                personCentury = null;
                break;
            case >= 1 and <= 12 when match.Day is >= 1 and <= 31 or >= 61 and <= 91:
                // Enskild firma, with the day of a personnummer or, plus 60, of a samordningsnummer. The number
                // must be written with its century.
                var realDay = match.Day > 60 ? match.Day - 60 : match.Day;
                rejection = personCentury is { } century
                    ? RejectPersonShapedBody(in match, ComposeYear(century, match.Year), realDay)
                    : InvalidIdNumberReason.InvalidFormat;
                break;
            default:
                // A month or a day that no form has, e.g. month 13-19.
                rejection = InvalidIdNumberReason.InvalidDate;
                break;
        }

        if (rejection is { } reason) return ParseOutcome<OrganisationId>.Failure(reason);

        // Fast-path: 10 characters without a century or delimiter are 10 digits, so there is no
        // whitespace and the input already is the canonical form. Reuse it instead of copying.
        string canonicalString;
        if (s.Length == 10 && !match.HasCentury && match.Delimiter == '\0')
        {
            canonicalString = s;
        }
        else
        {
            Span<char> canonical = stackalloc char[10];
            match.CopyTenDigitsTo(canonical);
            canonicalString = new string(canonical);
        }

        return ParseOutcome<OrganisationId>.Success(OrganisationId.FromValidated(canonicalString, personCentury));
    }
}
