namespace Civitas.Id.Sweden.Internal;

/// <summary>
///     Where the parts of a written number sit: CCYYMMDD-NNNC, with the century and the separator optional. Every ID
///     type has this layout; for an organisationsnummer the "date" is only digits.
/// </summary>
internal static class NumberLayout
{
    /// <summary>The digits of a century written before a number, CC.</summary>
    public const int CenturyLength = 2;

    /// <summary>The digits of each of the year, the month and the day, YY, MM and DD.</summary>
    public const int FieldLength = 2;

    /// <summary>The digits of the year, the month and the day together, YYMMDD.</summary>
    public const int DateLength = 3 * FieldLength;

    /// <summary>Where the month starts in a number without its century.</summary>
    public const int MonthOffset = FieldLength;

    /// <summary>Where the day starts in a number without its century.</summary>
    public const int DayOffset = MonthOffset + FieldLength;

    /// <summary>The digits after the date: the serial and the check digit, NNNC.</summary>
    public const int SuffixLength = 4;

    /// <summary>The serial, the suffix without its check digit, NNN.</summary>
    public const int SerialLength = SuffixLength - 1;

    /// <summary>The digits of a number without its century, YYMMDDNNNC.</summary>
    public const int ShortLength = DateLength + SuffixLength;

    /// <summary>The digits of a number with its century, CCYYMMDDNNNC.</summary>
    public const int LongLength = CenturyLength + ShortLength;

    /// <summary>The longest written form, a number with its century and a separator, CCYYMMDD-NNNC.</summary>
    public const int LongestLength = LongLength + 1;

    /// <summary>The digits the check digit is computed from, the short form without its check digit.</summary>
    public const int CheckedLength = ShortLength - 1;

    /// <summary>
    ///     Where the gender digit, the last of the serial, sits in a number with its century: odd for a man, even for a
    ///     woman.
    /// </summary>
    public const int GenderDigitIndex = CenturyLength + DateLength + SerialLength - 1;
}
