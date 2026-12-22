using System.Globalization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Internal;
using Civitas.Id.Sweden.Tests.Helpers;
using Answers = (bool HasAge, int Age, bool HasAdult, bool Adult);

namespace Civitas.Id.Sweden.Tests.Core;

/// <summary>What a person's number says about age, for either kind. A number is never printed.</summary>
public class AgeFromKnownPartsTests
{
    private const int AdultAge = 18;
    private static readonly DateOnly Birth = new(2008, 7, 5);
    private static readonly IReadOnlyList<PhysicalPersonId> People = BornOn(Birth);

    /// <summary>The answers of the overloads without a date, which read the system clock.</summary>
    private static readonly Func<PhysicalPersonId, Answers> Today =
        static id => (id.TryGetAge(out var age), age, id.TryIsAdult(out var adult), adult);

    private static DateOnly Iso(string date)
    {
        return DateOnly.Parse(date, CultureInfo.InvariantCulture);
    }

    /// <summary>A person of each kind.</summary>
    private static IReadOnlyList<PhysicalPersonId> BornOn(DateOnly birthDate)
    {
        return [GeneratedNumbers.Person(birthDate), GeneratedNumbers.CoordinationPerson(birthDate)];
    }

    /// <summary>The answers on a date.</summary>
    private static Func<PhysicalPersonId, Answers> On(DateOnly today)
    {
        return id => (id.TryGetAge(today, out var age), age, id.TryIsAdult(today, out var adult), adult);
    }

    /// <summary>The answers by a clock.</summary>
    private static Func<PhysicalPersonId, Answers> By(TimeProvider clock)
    {
        return id => (id.TryGetAge(clock, out var age), age, id.TryIsAdult(clock, out var adult), adult);
    }

    /// <summary>Each kind of person born on <paramref name="birth" /> has the age, and is an adult from 18.</summary>
    private static async Task AssertAge(DateOnly birth, int expected, Func<PhysicalPersonId, Answers> ask)
    {
        foreach (var answers in BornOn(birth).Select(ask))
        {
            await Assert.That(answers.HasAge).IsTrue();
            await Assert.That(answers.Age).IsEqualTo(expected);
            await Assert.That(answers.HasAdult).IsTrue();
            await Assert.That(answers.Adult).IsEqualTo(expected >= AdultAge);
        }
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

    /// <summary>
    ///     An age changes on the birthday whatever the day. Lag (1930:173) §2 moves a deadline that ends on a Sunday,
    ///     another public holiday, a Saturday, Midsummer Eve, Christmas Eve or New Year's Eve, but an age is no
    ///     deadline.
    /// </summary>
    [Test]
    [Arguments("2008-07-05", DayOfWeek.Sunday)]
    [Arguments("2008-07-04", DayOfWeek.Saturday)]
    [Arguments("2008-12-24", DayOfWeek.Thursday)]
    [Arguments("2008-12-31", DayOfWeek.Thursday)]
    public async Task Birthday_ChangesBothAnswers(string birthIso, DayOfWeek eighteenthBirthdayWeekday)
    {
        var birth = Iso(birthIso);
        var eighteenthBirthday = birth.AddYears(AdultAge);
        await Assert.That(eighteenthBirthday.DayOfWeek).IsEqualTo(eighteenthBirthdayWeekday);

        await AssertAge(birth, AdultAge - 1, On(eighteenthBirthday.AddDays(-1))).ConfigureAwait(false);
        await AssertAge(birth, AdultAge, On(eighteenthBirthday)).ConfigureAwait(false);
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

    /// <summary>
    ///     Skatteverket's practice: 28 February in a common year. 2026 and 2100 are common years, and 2028 is a leap
    ///     year.
    /// </summary>
    [Test]
    [Arguments("2008-02-29", 0, "2008-02-29")]
    [Arguments("2008-02-29", 0, "2009-02-27")]
    [Arguments("2008-02-29", 1, "2009-02-28")]
    [Arguments("2008-02-29", 1, "2009-03-01")]
    [Arguments("2008-02-29", 17, "2026-02-27")]
    [Arguments("2008-02-29", 18, "2026-02-28")]
    [Arguments("2008-02-29", 18, "2026-03-01")]
    [Arguments("2008-02-29", 19, "2028-02-28")]
    [Arguments("2008-02-29", 20, "2028-02-29")]
    [Arguments("2008-02-29", 20, "2028-03-01")]
    [Arguments("2080-02-29", 19, "2100-02-27")]
    [Arguments("2080-02-29", 20, "2100-02-28")]
    [Arguments("2080-02-29", 20, "2100-03-01")]
    public async Task BornOnALeapDay_ReachesAnAgeOnTheLastDayOfFebruary(string birthIso, int expected, string todayIso)
    {
        await AssertAge(Iso(birthIso), expected, On(Iso(todayIso))).ConfigureAwait(false);
    }

    /// <summary>31 January and 31 March are in every year, so a shorter month next to them changes nothing.</summary>
    [Test]
    [Arguments("2008-01-31", 17, "2026-01-30")]
    [Arguments("2008-01-31", 18, "2026-01-31")]
    [Arguments("2008-01-31", 18, "2026-02-28")]
    [Arguments("2008-01-31", 18, "2026-03-01")]
    [Arguments("2008-03-31", 17, "2026-02-28")]
    [Arguments("2008-03-31", 17, "2026-03-30")]
    [Arguments("2008-03-31", 18, "2026-03-31")]
    [Arguments("2008-03-31", 18, "2026-04-30")]
    public async Task BornOnAMonthsLastDay_ReachesAnAgeOnThatDay(string birthIso, int expected, string todayIso)
    {
        await AssertAge(Iso(birthIso), expected, On(Iso(todayIso))).ConfigureAwait(false);
    }

    /// <summary>
    ///     A clock gives the date in Sweden, one hour ahead of UTC in winter and two in summer: a birthday begins at
    ///     23:00 UTC the day before in February and at 22:00 UTC in July. In 2028, a leap year, a 29 February birth
    ///     has its birthday on 29 February. On the 2026 clock-change days, 29 March and 25 October, the clocks change
    ///     at 01:00 UTC (förordning (2001:127) om sommartid): the day begins in one offset and ends in the other, and
    ///     neither the skipped nor the repeated hour changes the date.
    /// </summary>
    [Test]
    [Arguments("2008-03-29", 17, "2026-03-28T22:59:59Z")]
    [Arguments("2008-03-29", 18, "2026-03-28T23:00:00Z")]
    [Arguments("2008-03-29", 18, "2026-03-29T00:59:59Z")]
    [Arguments("2008-03-29", 18, "2026-03-29T01:00:00Z")]
    [Arguments("2008-03-30", 17, "2026-03-29T21:59:59Z")]
    [Arguments("2008-03-30", 18, "2026-03-29T22:00:00Z")]
    [Arguments("2008-10-25", 17, "2026-10-24T21:59:59Z")]
    [Arguments("2008-10-25", 18, "2026-10-24T22:00:00Z")]
    [Arguments("2008-10-25", 18, "2026-10-25T00:30:00Z")]
    [Arguments("2008-10-25", 18, "2026-10-25T01:30:00Z")]
    [Arguments("2008-10-26", 17, "2026-10-25T22:59:59Z")]
    [Arguments("2008-10-26", 18, "2026-10-25T23:00:00Z")]
    [Arguments("2008-02-29", 17, "2026-02-27T22:59:59Z")]
    [Arguments("2008-02-29", 18, "2026-02-27T23:00:00Z")]
    [Arguments("2008-02-29", 18, "2026-02-28T11:00:00Z")]
    [Arguments("2008-02-29", 19, "2028-02-28T22:59:59Z")]
    [Arguments("2008-02-29", 20, "2028-02-28T23:00:00Z")]
    [Arguments("2008-07-05", 17, "2026-07-04T21:59:59Z")]
    [Arguments("2008-07-05", 18, "2026-07-04T22:00:00Z")]
    public async Task ByClock_AnAgeChangesAtMidnightInSweden(string birthIso, int expected, string instantIso)
    {
        var clock = Instants.ClockAt(instantIso);

        await AssertAge(Iso(birthIso), expected, By(clock)).ConfigureAwait(false);
    }

    [Test]
    public async Task NoArgument_UsesTodayInSweden()
    {
        // Half a year from a birthday, so that midnight during the test changes nothing.
        await AssertAge(SwedenClock.Today().AddYears(-AdultAge).AddMonths(-6), AdultAge, Today).ConfigureAwait(false);
    }
}
