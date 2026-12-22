using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Fakers.Internal;
using Civitas.Id.Sweden.Internal;
using Civitas.Id.Sweden.Tests.Helpers;

namespace Civitas.Id.Sweden.Tests.Fakers;

public class GenerationTests
{
    public class RandomBirthDate
    {
        [Test]
        public async Task RandomBirthDate_DeterministicSeed_ProducesIdenticalSequence()
        {
            var rngA = new Random(42);
            var rngB = new Random(42);

            var dateA = Generation.RandomBirthDate(rngA.Next);
            var dateB = Generation.RandomBirthDate(rngB.Next);

            await Assert.That(dateA).IsEqualTo(dateB);
        }

        [Test]
        public async Task RandomBirthDate_AlwaysWithinSiblingParityRange()
        {
            var rng = new Random(1);
            for (var i = 0; i < 1000; i++)
            {
                var date = Generation.RandomBirthDate(rng.Next);
                await Assert.That(date.Year).IsGreaterThanOrEqualTo(1970);
                await Assert.That(date.Year).IsLessThan(2020);
            }
        }
    }

    public class RandomGenderDigit
    {
        /// <summary>The first serial whose first two digits are not both zero.</summary>
        private const int FirstSerialWithoutTwoZeros = 10;

        /// <summary>The source is the lowest or the highest draw, so that both ends are reached.</summary>
        [Test]
        [Arguments(true, 0, 1, 9)]
        [Arguments(false, 0, 2, 8)]
        [Arguments(false, 9, 2, 8)]
        [Arguments(false, 10, 0, 8)]
        public async Task RandomGenderDigit_IsNeverTheThirdZero(bool male, int serial, int lowest, int highest)
        {
            await Assert.That(Generation.RandomGenderDigit((min, _) => min, male, serial)).IsEqualTo(lowest);
            await Assert.That(Generation.RandomGenderDigit((_, max) => max - 1, male, serial)).IsEqualTo(highest);
        }

        [Test]
        public async Task RandomGenderDigit_Male_AlwaysOdd()
        {
            var rng = new Random(1);
            for (var i = 0; i < 100; i++)
            {
                var d = Generation.RandomGenderDigit(rng.Next, true, 0);
                await Assert.That(d % 2).IsEqualTo(1);
                await Assert.That(d).IsGreaterThanOrEqualTo(0);
                await Assert.That(d).IsLessThanOrEqualTo(9);
            }
        }

        [Test]
        public async Task RandomGenderDigit_Female_AlwaysEven()
        {
            var rng = new Random(1);
            for (var i = 0; i < 100; i++)
            {
                var d = Generation.RandomGenderDigit(rng.Next, false, FirstSerialWithoutTwoZeros);
                await Assert.That(d % 2).IsEqualTo(0);
                await Assert.That(d).IsGreaterThanOrEqualTo(0);
                await Assert.That(d).IsLessThanOrEqualTo(9);
            }
        }
    }

    public class DraftPersonnummer
    {
        [Test]
        public async Task DraftPersonnummer_ProducesValidLuhn12Digit()
        {
            var birth = new DateOnly(2008, 5, 8);
            var built = Generation.DraftPersonnummer(birth, 0, 1).Render();

            await Assert.That(built.Length).IsEqualTo(NumberLayout.LongLength);
            await Assert.That(PersonalId.IsValid(built)).IsTrue();
        }
    }

    public class DraftSamordningsnummer
    {
        [Test]
        public async Task DraftSamordningsnummer_DayOffsetBy60()
        {
            var birth = new DateOnly(2008, 5, 8);
            var built = Generation.DraftSamordningsnummer(birth, 0, 1).Render();

            await Assert.That(built.Length).IsEqualTo(NumberLayout.LongLength);
            await Assert.That(built[BodyParts.DayInLongForm]).IsEqualTo("68");
            await Assert.That(CoordinationId.IsValid(built)).IsTrue();
        }
    }

    public class DraftGuards
    {
        private static readonly DateOnly Birth = new(2008, 5, 8);

        private static readonly IReadOnlyList<Func<DateOnly, int, int, IdDraft>> Drafts =
            [Generation.DraftPersonnummer, Generation.DraftSamordningsnummer];

        [Test]
        [Arguments(-1, 0)]
        [Arguments(1000, 0)]
        [Arguments(0, -1)]
        [Arguments(0, 10)]
        public async Task Draft_SerialOrGenderDigitOutOfRange_Throws(int serial, int genderDigit)
        {
            foreach (var draft in Drafts)
                await Assert.That(() => draft(Birth, serial, genderDigit)).Throws<ArgumentOutOfRangeException>();
        }
    }
}
