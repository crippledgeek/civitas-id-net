using Civitas.Id.Sweden.Fakers;
using Civitas.Id.Sweden.Tests.Helpers;
using Microsoft.Extensions.Time.Testing;

namespace Civitas.Id.Sweden.Tests.Fakers;

/// <summary>
///     The dates, genders and clock of <see cref="PersonIdFakerTests{TId}" />, kept out of the generic class so that
///     its closed types share them.
/// </summary>
internal static class PersonFakerSamples
{
    public static readonly DateOnly LeapDay = new(2000, 2, 29);

    /// <summary>1900 is divisible by four and yet no leap year.</summary>
    public static readonly DateOnly CenturyWithoutLeapDay = new(1900, 2, 28);

    public static readonly DateOnly DateGivenAsParts = new(2000, 3, 14);

    public static readonly IReadOnlyList<DateOnly> Dates =
        [LeapDay, CenturyWithoutLeapDay, new(1985, 1, 1), new(1985, 12, 31)];

    public static readonly IdGender[] Genders = Enum.GetValues<IdGender>();

    /// <summary>The clock centenarians are generated and aged on.</summary>
    public static readonly FakeTimeProvider CentenarianClock = MidYear.ClockIn(2026);
}
