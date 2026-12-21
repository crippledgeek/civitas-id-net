using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Json.Converters;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Core;

/// <summary>A birth date whose day, month or year may be unknown. The default value is <see cref="Unknown" />.</summary>
/// <remarks>
///     Skatteverket can assign a samordningsnummer to a person whose birth date is not fully known. An unknown part is
///     <see langword="null" />, never a value that stands in for it. The parts are <see cref="int" /> as in
///     <see cref="DateOnly" />, and have its limits. <see cref="ToString" /> writes the known parts, which are
///     personal data. <see cref="PartialBirthDateJsonConverter" /> has the form in JSON.
/// </remarks>
[JsonConverter(typeof(PartialBirthDateJsonConverter))]
[PublicAPI]
public readonly record struct PartialBirthDate
{
    /// <summary>Creates a birth date from its known parts.</summary>
    /// <param name="year">The year, or null when it is unknown.</param>
    /// <param name="month">The month, or null when it is unknown. It needs a year.</param>
    /// <param name="day">The day, or null when it is unknown. It needs a month.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     A part is given without the one before it, or no calendar date has these parts.
    /// </exception>
    public PartialBirthDate(int? year, int? month, int? day)
    {
        // No message contains the value, because it is personal data and messages reach logs.
        if (month is not null && year is null) throw new ArgumentOutOfRangeException(nameof(month), "A month needs a year.");
        if (day is not null && month is null) throw new ArgumentOutOfRangeException(nameof(day), "A day needs a month.");

        // DaysInMonth throws for a month outside the calendar too, but with the value. For a year it leaves that out.
        if (month < DateOnly.MinValue.Month || month > DateOnly.MaxValue.Month)
            throw new ArgumentOutOfRangeException(nameof(month), "No calendar date has this month.");
        var daysInMonth = DateTime.DaysInMonth(year ?? 1, month ?? 1);
        if (day < 1 || day > daysInMonth)
            throw new ArgumentOutOfRangeException(nameof(day), "The month does not have this day.");

        Year = year;
        Month = month;
        Day = day;
    }

    /// <summary>A birth date of which no part is known.</summary>
    public static PartialBirthDate Unknown => default;

    /// <summary>Which parts are known.</summary>
    public BirthDatePrecision Precision => this switch
    {
        { Day: not null } => BirthDatePrecision.Day,
        { Month: not null } => BirthDatePrecision.YearMonth,
        { Year: not null } => BirthDatePrecision.Year,
        _ => BirthDatePrecision.Unknown
    };

    /// <summary>The year, or null when it is unknown.</summary>
    public int? Year { get; }

    /// <summary>The month, or null when it is unknown.</summary>
    public int? Month { get; }

    /// <summary>The day, or null when it is unknown.</summary>
    public int? Day { get; }

    /// <summary>The first date that has the known parts, or null when the year is unknown.</summary>
    internal DateOnly? Earliest => Year is { } year ? new DateOnly(year, Month ?? 1, Day ?? 1) : null;

    /// <summary>A birth date of which only the year is known.</summary>
    /// <param name="year">The year.</param>
    /// <exception cref="ArgumentOutOfRangeException">No calendar date has the year.</exception>
    [Pure]
    public static PartialBirthDate OfYear(int year)
    {
        return new PartialBirthDate(year, null, null);
    }

    /// <summary>A birth date of which only the year and the month are known.</summary>
    /// <param name="year">The year.</param>
    /// <param name="month">The month.</param>
    /// <exception cref="ArgumentOutOfRangeException">No calendar date has the year or the month.</exception>
    [Pure]
    public static PartialBirthDate OfYearMonth(int year, int month)
    {
        return new PartialBirthDate(year, month, null);
    }

    /// <summary>A birth date that is fully known.</summary>
    /// <param name="date">The date.</param>
    [Pure]
    public static PartialBirthDate Of(DateOnly date)
    {
        return new PartialBirthDate(date.Year, date.Month, date.Day);
    }

    /// <summary>Gives the date when all of it is known.</summary>
    /// <param name="date">The date, or the default when a part is unknown.</param>
    /// <returns>Whether all of the date is known.</returns>
    [Pure]
    public bool TryGetDate(out DateOnly date)
    {
        if (this is { Year: { } year, Month: { } month, Day: { } day })
        {
            date = new DateOnly(year, month, day);
            return true;
        }

        date = default;
        return false;
    }
}
