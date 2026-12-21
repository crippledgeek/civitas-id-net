using System.Globalization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Internal;
using Civitas.Id.Sweden.Tests.Helpers;
using Microsoft.Extensions.Time.Testing;

namespace Civitas.Id.Sweden.Tests.Core;

/// <summary>What a person's number says about age, for either kind. A number is never printed.</summary>
public class AgeFromKnownPartsTests
{
    private const int AdultAge = 18;
    private static readonly DateOnly Birth = new(2008, 7, 5);

    /// <summary>A Sunday. Lag (1930:173) §2 moves deadlines from one, but not an age.</summary>
    private static readonly DateOnly EighteenthBirthday = Birth.AddYears(AdultAge);

    private static readonly IReadOnlyList<PhysicalPersonId> People = BornOn(Birth);

    /// <summary>A person of each kind.</summary>
    private static IReadOnlyList<PhysicalPersonId> BornOn(DateOnly birthDate)
    {
        return [GeneratedNumbers.Person(birthDate), GeneratedNumbers.CoordinationPerson(birthDate)];
    }

    [Test]
    public async Task BirthDate_OfAPersonnummer_IsTheWholeDate()
    {
        await Assert.That(GeneratedNumbers.Person(Birth).BirthDate).IsEqualTo(Birth);
    }

    [Test]
    public async Task KnownBirthDate_IsTheWholeDate()
    {
        foreach (var id in People)
            await Assert.That(id.KnownBirthDate).IsEqualTo(PartialBirthDate.Of(Birth));
    }

    [Test]
    public async Task Birthday_ChangesBothAnswers()
    {
        var dayBefore = EighteenthBirthday.AddDays(-1);
        await Assert.That(EighteenthBirthday.DayOfWeek).IsEqualTo(DayOfWeek.Sunday);

        foreach (var id in People)
        {
            await Assert.That(id.TryGetAge(dayBefore, out var ageBefore)).IsTrue();
            await Assert.That(ageBefore).IsEqualTo(AdultAge - 1);
            await Assert.That(id.TryIsAdult(dayBefore, out var adultBefore)).IsTrue();
            await Assert.That(adultBefore).IsFalse();

            await Assert.That(id.TryGetAge(EighteenthBirthday, out var age)).IsTrue();
            await Assert.That(age).IsEqualTo(AdultAge);
            await Assert.That(id.TryIsAdult(EighteenthBirthday, out var adult)).IsTrue();
            await Assert.That(adult).IsTrue();
        }
    }

    /// <summary>Nobody has an age before birth, but nobody is an adult then either.</summary>
    [Test]
    public async Task DayBeforeBirth_HasNoAge_ButIsNotAdult()
    {
        var dayBefore = Birth.AddDays(-1);

        foreach (var id in People)
        {
            await Assert.That(id.TryGetAge(dayBefore, out var noAge)).IsFalse();
            await Assert.That(noAge).IsEqualTo(0);
            await Assert.That(id.TryIsAdult(dayBefore, out var adult)).IsTrue();
            await Assert.That(adult).IsFalse();

            await Assert.That(id.TryGetAge(Birth, out var age)).IsTrue();
            await Assert.That(age).IsEqualTo(0);
        }
    }

    /// <summary>Skatteverket's practice: 28 February in a common year. 2026 is one, and 2028 is a leap year.</summary>
    [Test]
    [Arguments("2026-02-27", 17)]
    [Arguments("2026-02-28", 18)]
    [Arguments("2026-03-01", 18)]
    [Arguments("2028-02-28", 19)]
    [Arguments("2028-02-29", 20)]
    [Arguments("2028-03-01", 20)]
    public async Task BornOnALeapDay_ReachesAnAgeOnTheLastDayOfFebruary(string todayIso, int expected)
    {
        var today = DateOnly.Parse(todayIso, CultureInfo.InvariantCulture);

        foreach (var id in BornOn(new DateOnly(2008, 2, 29)))
        {
            await Assert.That(id.TryGetAge(today, out var age)).IsTrue();
            await Assert.That(age).IsEqualTo(expected);
            await Assert.That(id.TryIsAdult(today, out var adult)).IsTrue();
            await Assert.That(adult).IsEqualTo(expected >= AdultAge);
        }
    }

    /// <summary>The date is the Swedish one, two hours ahead of UTC in July.</summary>
    [Test]
    [Arguments(21, false)]
    [Arguments(22, true)]
    public async Task Clock_IsReadInSwedishTime(int utcHourTheDayBefore, bool expected)
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(
            EighteenthBirthday.AddDays(-1), new TimeOnly(utcHourTheDayBefore, 0), TimeSpan.Zero));

        foreach (var id in People)
        {
            await Assert.That(id.TryIsAdult(clock, out var adult)).IsTrue();
            await Assert.That(adult).IsEqualTo(expected);
            await Assert.That(id.TryGetAge(clock, out var age)).IsTrue();
            await Assert.That(age).IsEqualTo(expected ? AdultAge : AdultAge - 1);
        }
    }

    [Test]
    public async Task NoArgument_UsesTodayInSweden()
    {
        // Half a year from a birthday, so that midnight during the test changes nothing.
        foreach (var id in BornOn(SwedenClock.Today().AddYears(-AdultAge).AddMonths(-6)))
        {
            await Assert.That(id.TryGetAge(out var age)).IsTrue();
            await Assert.That(age).IsEqualTo(AdultAge);
            await Assert.That(id.TryIsAdult(out var adult)).IsTrue();
            await Assert.That(adult).IsTrue();
        }
    }
}
