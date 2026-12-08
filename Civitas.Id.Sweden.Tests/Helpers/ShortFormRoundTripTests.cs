using Civitas.Id.Sweden.Internal;

namespace Civitas.Id.Sweden.Tests.Helpers;

public class ShortFormRoundTripTests
{
    /// <summary>The hundredth birthday, a day the short form is written with a plus.</summary>
    private static readonly DateOnly HundredthBirthday = GeneratedNumbers.Centenary.AddYears(CentenarySeparator.CentenaryAge);

    public class ReadsBackMethod
    {
        [Test]
        public async Task OfAPersonalId_IsTrue()
        {
            var person = GeneratedNumbers.Person(GeneratedNumbers.Centenary);

            await Assert.That(ShortFormRoundTrip.ReadsBack(person, HundredthBirthday)).IsTrue();
        }

        [Test]
        public async Task OfACoordinationId_IsTrue()
        {
            var person = GeneratedNumbers.CoordinationPerson(GeneratedNumbers.Centenary);

            await Assert.That(ShortFormRoundTrip.ReadsBack(person, HundredthBirthday)).IsTrue();
        }

        [Test]
        public async Task WhenTheParseFails_IsFalse()
        {
            var person = GeneratedNumbers.Person(GeneratedNumbers.Centenary);

            var readsBack = ShortFormRoundTrip.ReadsBack(person, HundredthBirthday,
                (_, _, out result) =>
                {
                    result = null;
                    return false;
                });

            await Assert.That(readsBack).IsFalse();
        }

        [Test]
        public async Task WhenTheParseGivesAnotherPerson_IsFalse()
        {
            var person = GeneratedNumbers.Person(GeneratedNumbers.Centenary);
            var other = GeneratedNumbers.Person(GeneratedNumbers.Centenary.AddDays(1));

            var readsBack = ShortFormRoundTrip.ReadsBack(person, HundredthBirthday,
                (_, _, out result) =>
                {
                    result = other;
                    return true;
                });

            await Assert.That(readsBack).IsFalse();
        }
    }

    public class DayOfMethod
    {
        [Test]
        public async Task DayZero_IsTheFirstOfJanuary()
        {
            await Assert.That(ShortFormRoundTrip.DayOf(2025, 0)).IsEqualTo(new DateOnly(2025, 1, 1));
        }

        [Test]
        public async Task LastIndexOfACommonYear_IsTheThirtyFirstOfDecember()
        {
            await Assert.That(ShortFormRoundTrip.DayOf(2025, 364)).IsEqualTo(new DateOnly(2025, 12, 31));
        }

        [Test]
        public async Task LastIndexOfALeapYear_IsTheThirtyFirstOfDecember()
        {
            await Assert.That(ShortFormRoundTrip.DayOf(2024, 365)).IsEqualTo(new DateOnly(2024, 12, 31));
        }

        [Test]
        public async Task PastTheEndOfACommonYear_WrapsToTheFirstOfJanuary()
        {
            await Assert.That(ShortFormRoundTrip.DayOf(2025, 365)).IsEqualTo(new DateOnly(2025, 1, 1));
        }
    }
}
