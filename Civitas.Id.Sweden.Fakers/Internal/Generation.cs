using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Internal;

namespace Civitas.Id.Sweden.Fakers.Internal;

/// <summary>
///     Shared arithmetic primitives for the four Swedish ID fakers.
///     Internal — not part of the public API.
/// </summary>
internal static class Generation
{
    /// <summary>
    ///     Sibling-parity birth-date range: 1970-01-01 inclusive,
    ///     2020-01-01 exclusive (last valid year is 2019).
    /// </summary>
    private const int FakerMinYearInclusive = 1970;

    /// <summary>What the public methods call the clock that <c>today</c> was read from.</summary>
    private const string ClockParameter = "timeProvider";

    private const int YoungestCentenarian = CentenarySeparator.CentenaryAge;
    private const int OldestCentenarian = 110;

    /// <summary>Below this serial, a gender digit of zero would complete the never-issued 000.</summary>
    private const int FirstSerialWithoutTwoZeros = 10;

    private const int LowestNonzeroEvenDigit = 2;

    /// <summary>The sides of a coin.</summary>
    private const int CoinSides = 2;

    /// <summary>The exclusive upper-bound year. Last actually-generated year: 2019.</summary>
    private const int FakerMaxYearExclusive = 2020;

    /// <summary>The date of birth that the components form.</summary>
    /// <param name="year">Calendar year.</param>
    /// <param name="month">Calendar month (1–12).</param>
    /// <param name="day">Calendar day of month.</param>
    /// <returns>The constructed date.</returns>
    /// <exception cref="InvalidIdNumberException">
    ///     Thrown when the components do not form a valid calendar date.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     Thrown when the components form a date in a year that no person's number is accepted for.
    /// </exception>
    public static DateOnly ParseBirthDateOrThrow(int year, int month, int day)
    {
        DateOnly date;
        try
        {
            date = new DateOnly(year, month, day);
        }
        catch (ArgumentOutOfRangeException ex)
        {
            throw new InvalidIdNumberException(
                $"{year:D4}-{month:D2}-{day:D2}",
                InvalidIdNumberReason.InvalidDate,
                ex);
        }

        RequireAcceptedBirthYear(year, nameof(year));
        return date;
    }

    /// <summary>Throws when the library accepts no person's number with the birth year.</summary>
    /// <param name="year">The birth year.</param>
    /// <param name="parameter">What the public method calls the argument that holds the year.</param>
    /// <exception cref="ArgumentOutOfRangeException">The year is outside the accepted ones.</exception>
    public static void RequireAcceptedBirthYear(int year, string parameter)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(year, SwedishIdParsing.MinimumBirthYear, parameter);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(year, SwedishIdParsing.MaximumBirthYear, parameter);
    }

    /// <summary>
    ///     One toss of a fair coin. Seeded output depends on it drawing once and on which side is
    ///     <see langword="true" />.
    /// </summary>
    /// <param name="next">A delegate matching <c>(minInclusive, maxExclusive) =&gt; int</c>; the random source.</param>
    /// <returns><see langword="true" /> when the draw is 1.</returns>
    public static bool CoinFlip(Func<int, int, int> next)
    {
        return next(0, CoinSides) == 1;
    }

    /// <summary>
    ///     Picks a uniformly-random valid <see cref="DateOnly" /> in
    ///     [<see cref="FakerMinYearInclusive" />, <see cref="FakerMaxYearExclusive" />).
    /// </summary>
    /// <param name="next">A delegate matching <c>(minInclusive, maxExclusive) =&gt; int</c>; the random source.</param>
    /// <returns>A random birth date within the sibling-parity range.</returns>
    public static DateOnly RandomBirthDate(Func<int, int, int> next)
    {
        ArgumentNullException.ThrowIfNull(next);
        var minDay = new DateOnly(FakerMinYearInclusive, 1, 1).DayNumber;
        var maxDay = new DateOnly(FakerMaxYearExclusive, 1, 1).DayNumber;
        var day = next(minDay, maxDay);
        return DateOnly.FromDayNumber(day);
    }

    /// <summary>
    ///     Picks a uniformly-random valid <see cref="DateOnly" /> for a person
    ///     who would be 100–110 years old (inclusive) as of <paramref name="today" />.
    /// </summary>
    /// <param name="next">A delegate matching <c>(minInclusive, maxExclusive) =&gt; int</c>; the random source.</param>
    /// <param name="today">The reference "today" used to compute the age window.</param>
    /// <returns>A 1 January birth date in the centenarian range, in a year that the library accepts.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     Everyone of that age on <paramref name="today" /> was born in a year that the library does not accept.
    /// </exception>
    public static DateOnly RandomCentenarianBirthDate(Func<int, int, int> next, DateOnly today)
    {
        ArgumentNullException.ThrowIfNull(next);
        ArgumentOutOfRangeException.ThrowIfLessThan(
            today.Year, SwedishIdParsing.MinimumBirthYear + YoungestCentenarian, ClockParameter);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(
            today.Year, SwedishIdParsing.MaximumBirthYear + OldestCentenarian, ClockParameter);
        var ageYears = next(YoungestCentenarian, OldestCentenarian + 1);
        // Changing the age, rather than drawing from fewer, keeps what a seed gives on every other clock.
        var year = Math.Clamp(
            today.Year - ageYears, SwedishIdParsing.MinimumBirthYear, SwedishIdParsing.MaximumBirthYear);
        return new DateOnly(year, 1, 1);
    }

    /// <summary>
    ///     Returns a single decimal digit. Odd if <paramref name="male" />, even otherwise.
    /// </summary>
    /// <param name="next">A delegate matching <c>(minInclusive, maxExclusive) =&gt; int</c>; the random source.</param>
    /// <param name="male">When <c>true</c>, returns an odd digit; otherwise an even digit.</param>
    /// <param name="serial">The serial component (000–999) whose last digit it takes the place of.</param>
    /// <returns>
    ///     A digit in <c>[0, 9]</c> with the requested parity. Two, where zero would make the serial 000: only
    ///     numbers that version 2 rejects differ from what a seed gave in version 1.
    /// </returns>
    public static int RandomGenderDigit(Func<int, int, int> next, bool male, int serial)
    {
        ArgumentNullException.ThrowIfNull(next);
        var bucket = next(0, 5);
        if (male) return bucket * 2 + 1;
        return bucket == 0 && serial < FirstSerialWithoutTwoZeros ? LowestNonzeroEvenDigit : bucket * 2;
    }

    /// <summary>Returns a 3-digit serial component (000–998).</summary>
    /// <param name="next">A delegate matching <c>(minInclusive, maxExclusive) =&gt; int</c>; the random source.</param>
    /// <returns>An integer in <c>[0, 998]</c>.</returns>
    public static int RandomSerial(Func<int, int, int> next)
    {
        ArgumentNullException.ThrowIfNull(next);
        return next(0, 999);
    }

    /// <summary>Puts the given values into the parts of a personnummer.</summary>
    /// <param name="birth">The birth date.</param>
    /// <param name="serial">The serial component (000–999), of which the last digit is dropped.</param>
    /// <param name="genderDigit">The gender digit (0–9), which takes the place of that digit.</param>
    /// <returns>The parts.</returns>
    public static IdDraft DraftPersonnummer(DateOnly birth, int serial, int genderDigit)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(serial, 0);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(serial, 999);
        ArgumentOutOfRangeException.ThrowIfLessThan(genderDigit, 0);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(genderDigit, 9);

        return new IdDraft
        {
            Century = birth.Year / SwedishIdParsing.YearsPerCentury,
            Year = birth.Year % SwedishIdParsing.YearsPerCentury,
            Month = birth.Month,
            Day = birth.Day,
            Serial = serial - serial % 10 + genderDigit
        };
    }

    /// <summary>
    ///     Puts the given values into the parts of a samordningsnummer, as <see cref="DraftPersonnummer" /> does
    ///     but with the day as a samordningsnummer writes it.
    /// </summary>
    /// <param name="birth">The birth date, without the offset.</param>
    /// <param name="serial">The serial component (000–999).</param>
    /// <param name="genderDigit">The gender digit (0–9).</param>
    /// <returns>The parts.</returns>
    public static IdDraft DraftSamordningsnummer(DateOnly birth, int serial, int genderDigit)
    {
        return DraftPersonnummer(birth, serial, genderDigit) with
        {
            Day = birth.Day + SwedishIdParsing.CoordinationDayOffset
        };
    }

    /// <summary>Replaces the parts of a samordningsnummer that <paramref name="birthDate" /> does not have.</summary>
    /// <param name="draft">The parts, with the year of the birth date.</param>
    /// <param name="birthDate">The birth date.</param>
    /// <param name="next">The random source, for the day digits that go with an unknown month.</param>
    /// <returns>The parts.</returns>
    public static IdDraft WithoutUnknownParts(
        IdDraft draft, PartialBirthDate birthDate, Func<int, int, int> next)
    {
        return birthDate.Precision switch
        {
            BirthDatePrecision.Day => draft,
            BirthDatePrecision.YearMonth => draft with { Day = SwedishIdParsing.CoordinationDayOffset },
            _ => draft with
            {
                Month = SwedishIdParsing.UnknownMonth,
                Day = next(SwedishIdParsing.CoordinationDayOffset, SwedishIdParsing.MaximumCoordinationDay + 1)
            }
        };
    }
}
