using Civitas.Id.Sweden.Core;

namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>A published test samordningsnummer, whose day part is the calendar day plus 60.</summary>
internal sealed record OfficialSamordningsnummer : OfficialNumber
{
    private const int DayOffset = 60;
    private const int LastDay = 91;
    private const int UnknownMonth = 0;
    private const int UnknownYear = 0;

    public OfficialSamordningsnummer(string digits) : base(digits)
    {
    }

    /// <inheritdoc />
    /// <remarks>
    ///     Month 00 is an unknown month and day 60 an unknown day; month 00 in a year 00 is an unknown year. Written
    ///     here, apart from the library's reading.
    /// </remarks>
    private protected override PartialBirthDate? IncompleteBirthDate => (EncodedYear, EncodedMonth, EncodedDay) switch
    {
        (UnknownYear, UnknownMonth, >= DayOffset and <= LastDay) => PartialBirthDate.Unknown,
        (_, UnknownMonth, >= DayOffset and <= LastDay) => PartialBirthDate.OfYear(Number(Long[..4])),
        (_, >= 1 and <= 12, DayOffset) => PartialBirthDate.OfYearMonth(Number(Long[..4]), EncodedMonth),
        _ => null
    };

    private protected override int CalendarDay(int encodedDay)
    {
        return encodedDay - DayOffset;
    }
}
