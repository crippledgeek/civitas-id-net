using Civitas.Id.Sweden.Internal;

namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>Where the parts of a number lie in its ten digits after any century.</summary>
internal static class BodyParts
{
    public static readonly Range Year = ..NumberLayout.FieldLength;
    public static readonly Range Month = NumberLayout.MonthOffset..NumberLayout.DayOffset;
    public static readonly Range Day = NumberLayout.DayOffset..NumberLayout.DateLength;
    public static readonly Range Serial = NumberLayout.DateLength..(NumberLayout.DateLength + NumberLayout.SerialLength);

    /// <summary>The day in the twelve digits of a long form, after the century.</summary>
    public static readonly Range DayInLongForm =
        (NumberLayout.CenturyLength + NumberLayout.DayOffset)..(NumberLayout.CenturyLength + NumberLayout.DateLength);
}
