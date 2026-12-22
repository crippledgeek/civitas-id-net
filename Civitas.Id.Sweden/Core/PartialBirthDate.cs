using System.Globalization;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Json.Converters;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Core;

/// <summary>A birth date whose day, month or year may be unknown. The default value is <see cref="Unknown" />.</summary>
/// <remarks>
///     Skatteverket can assign a samordningsnummer to a person whose birth date is not fully known. An unknown part is
///     <see langword="null" />, never a value that stands in for it. The parts are <see cref="int" /> as in
///     <see cref="DateOnly" />, and have its limits. <see cref="ToString" /> writes the known parts, which are
///     personal data. <see cref="Parse(string, IFormatProvider?)" /> reads the text form,
///     which <see cref="PartialBirthDateJsonConverter" /> writes.
/// </remarks>
[JsonConverter(typeof(PartialBirthDateJsonConverter))]
[PublicAPI]
public readonly record struct PartialBirthDate : ISpanParsable<PartialBirthDate>
{
    private const string DayFormat = "yyyy-MM-dd";
    private const string MonthFormat = "yyyy-MM";
    private const string YearFormat = "yyyy";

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
        // Day 1 is in every month, so without a day only the year and month are checked.
        if (!HasDay(year ?? 1, month ?? 1, day ?? 1))
            throw new ArgumentOutOfRangeException(nameof(day), "The month does not have this day.");

        Year = year;
        Month = month;
        Day = day;
    }

    /// <summary>Whether the month of the year has the day.</summary>
    /// <exception cref="ArgumentOutOfRangeException">No calendar date has the year or the month.</exception>
    internal static bool HasDay(int year, int month, int day)
    {
        // The length first, so that a wrong year is named before a wrong day.
        var length = DateTime.DaysInMonth(year, month);
        return day >= 1 && day <= length;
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

    /// <summary>
    ///     The text that <see cref="Parse(string, IFormatProvider?)" /> reads back, or null when no part is known.
    /// </summary>
    internal string? Text => Earliest?.ToString(Precision switch
    {
        BirthDatePrecision.Day => DayFormat,
        BirthDatePrecision.YearMonth => MonthFormat,
        _ => YearFormat
    }, CultureInfo.InvariantCulture);

    /// <summary>Reads <c>1984-07-05</c>, <c>1984-07</c> or <c>1984</c>.</summary>
    /// <remarks><see cref="Unknown" /> has no text: use a <c>PartialBirthDate?</c> for a value that can be missing.</remarks>
    /// <param name="s">The text.</param>
    /// <param name="provider">Accepted and ignored, because the text is the same in every culture.</param>
    /// <exception cref="ArgumentNullException"><paramref name="s" /> is null.</exception>
    /// <exception cref="FormatException">
    ///     The text is not a birth date in one of these forms. The message does not contain it.
    /// </exception>
    [Pure]
    public static PartialBirthDate Parse(string s, IFormatProvider? provider)
    {
        ArgumentNullException.ThrowIfNull(s);
        return Parse(s.AsSpan(), provider);
    }

    /// <summary>Span variant of <see cref="Parse(string, IFormatProvider?)" />.</summary>
    /// <param name="s">The text.</param>
    /// <param name="provider">Accepted and ignored, because the text is the same in every culture.</param>
    /// <exception cref="FormatException">
    ///     The text is not a birth date in one of the three forms. The message does not contain it.
    /// </exception>
    [Pure]
    public static PartialBirthDate Parse(ReadOnlySpan<char> s, IFormatProvider? provider)
    {
        return TryParse(s, provider, out var result)
            ? result
            : throw new FormatException("The text is not a birth date in the form YYYY-MM-DD, YYYY-MM or YYYY.");
    }

    /// <summary>Tries to read <c>1984-07-05</c>, <c>1984-07</c> or <c>1984</c>.</summary>
    /// <param name="s">The text, or null.</param>
    /// <param name="provider">Accepted and ignored, because the text is the same in every culture.</param>
    /// <param name="result">The birth date, or <see cref="Unknown" /> when the text is not one.</param>
    /// <returns>Whether the text is a birth date in one of these forms.</returns>
    [Pure]
    public static bool TryParse(string? s, IFormatProvider? provider, out PartialBirthDate result)
    {
        return TryParse(s.AsSpan(), provider, out result);
    }

    /// <inheritdoc cref="TryParse(string?, IFormatProvider?, out PartialBirthDate)" />
    [Pure]
    public static bool TryParse(ReadOnlySpan<char> s, IFormatProvider? provider, out PartialBirthDate result)
    {
        if (IsWritten(s, DayFormat, out var date)) result = Of(date);
        else if (IsWritten(s, MonthFormat, out date)) result = OfYearMonth(date.Year, date.Month);
        else if (IsWritten(s, YearFormat, out date)) result = OfYear(date.Year);
        else result = Unknown;
        return result != Unknown;
    }

    private static bool IsWritten(ReadOnlySpan<char> text, string format, out DateOnly date)
    {
        return DateOnly.TryParseExact(text, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out date);
    }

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
