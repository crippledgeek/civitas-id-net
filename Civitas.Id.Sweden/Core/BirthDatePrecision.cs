namespace Civitas.Id.Sweden.Core;

/// <summary>Which parts of a birth date are known.</summary>
public enum BirthDatePrecision
{
    /// <summary>No part is known.</summary>
    Unknown = 0,

    /// <summary>Only the year is known.</summary>
    Year,

    /// <summary>The year and the month are known, but not the day.</summary>
    YearMonth,

    /// <summary>The whole date is known.</summary>
    Day
}
