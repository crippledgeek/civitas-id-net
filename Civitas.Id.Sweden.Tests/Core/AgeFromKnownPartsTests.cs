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
    private static readonly DateOnly EighteenthBirthday = Birth.AddYears(AdultAge);

    /// <summary>A person of each kind, born on <see cref="Birth" />.</summary>
    private static readonly IReadOnlyList<PhysicalPersonId> People =
        [GeneratedNumbers.Person(Birth), GeneratedNumbers.CoordinationPerson(Birth)];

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

    /// <summary>The date is the Swedish one, two hours ahead of UTC in July.</summary>
    [Test]
    [Arguments(21, false)]
    [Arguments(22, true)]
    public async Task Clock_IsReadInSwedishTime(int utcHourTheDayBefore, bool expected)
    {
        var clock = new FakeTimeProvider(new DateTimeOffset(
            EighteenthBirthday.AddDays(-1), new TimeOnly(utcHourTheDayBefore, 0), TimeSpan.Zero));
        var id = GeneratedNumbers.Person(Birth);

        await Assert.That(id.TryIsAdult(clock, out var adult)).IsTrue();
        await Assert.That(adult).IsEqualTo(expected);
        await Assert.That(id.TryGetAge(clock, out var age)).IsTrue();
        await Assert.That(age).IsEqualTo(expected ? AdultAge : AdultAge - 1);
    }

    [Test]
    public async Task NoArgument_UsesTodayInSweden()
    {
        // Half a year from a birthday, so that midnight during the test changes nothing.
        var id = GeneratedNumbers.Person(SwedenClock.Today().AddYears(-AdultAge).AddMonths(-6));

        await Assert.That(id.TryGetAge(out var age)).IsTrue();
        await Assert.That(age).IsEqualTo(AdultAge);
        await Assert.That(id.TryIsAdult(out var adult)).IsTrue();
        await Assert.That(adult).IsTrue();
    }
}
