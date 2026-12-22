using System.Globalization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Fakers;
using Civitas.Id.Sweden.Tests.Helpers;

namespace Civitas.Id.Sweden.Tests.Fakers;

[InheritsTests]
public sealed class CoordinationIdFakerTests : PersonIdFakerTests<CoordinationId>
{
    private protected override PersonFakerType<CoordinationId> Type { get; } = new()
    {
        Unseeded = () => new CoordinationIdFaker(),
        Seeded = seed => new CoordinationIdFaker(seed),
        FromRandom = random => new CoordinationIdFaker(random),
        Default = CoordinationIdFaker.Default,
        WithSeed = CoordinationIdFaker.WithSeed,
        Parse = CoordinationId.Parse
    };

    /// <summary>Where the day sits in the twelve-digit form: YYYYMMDD.</summary>
    private const int DayDigitsStart = 6;
    private const int DayDigitsLength = 2;

    /// <summary>A coordination number writes its day plus 60, so a known day is 61 to 91.</summary>
    private const int FirstCoordinationDay = 61;
    private const int LastCoordinationDay = 91;

    private static int DayDigitsOf(CoordinationId id) =>
        int.Parse(id.LongFormat().AsSpan(DayDigitsStart, DayDigitsLength), CultureInfo.InvariantCulture);

    public class DayDigits
    {
        private const int Seed = 207;
        private const int Samples = 50;
        private const int LeapDayWritten = 89;

        [Test]
        public async Task Generate_LeapDay2000_DayDigitsEncodeAs89()
        {
            var faker = new CoordinationIdFaker(Seed);

            var id = faker.Generate(PersonFakerSamples.LeapDay);

            await Assert.That(DayDigitsOf(id)).IsEqualTo(LeapDayWritten);
        }

        [Test]
        public async Task Generate_DayComponent_InRange61To91()
        {
            var faker = new CoordinationIdFaker(Seed);
            var days = Enumerable.Range(0, Samples).Select(_ => DayDigitsOf(faker.Generate())).ToList();

            await Assert.That(days.IndexesWhere(day => day is < FirstCoordinationDay or > LastCoordinationDay))
                .IsEmpty();
        }
    }

    public class PartialBirthDates
    {
        private const int Samples = 2000;
        private const string BirthDateParameter = "birthDate";

        /// <summary>The day digits of an unknown day.</summary>
        private const int UnknownDay = 60;

        [Test]
        [Arguments(1984, 7)]
        [Arguments(1984, null)]
        [Arguments(null, null)]
        public async Task Generate_KeepsTheKnownPartsAndTheGender(int? year, int? month)
        {
            var faker = CoordinationIdFaker.WithSeed(1);
            var birthDate = new PartialBirthDate(year, month, null);

            foreach (var gender in Enum.GetValues<IdGender>())
            {
                var samples = Enumerable.Range(0, Samples).Select(_ => faker.Generate(birthDate, gender)).ToList();

                await Assert.That(samples.IndexesWhere(id =>
                        !CoordinationId.TryParse(id.LongFormat(), out var read) || read.KnownBirthDate != birthDate))
                    .IsEmpty();
                await Assert.That(samples.IndexesWhere(id => id.IsMale != (gender == IdGender.Male))).IsEmpty();
            }
        }

        /// <summary>The day digits that go with an unknown month are all of 60 to 91.</summary>
        [Test]
        public async Task Generate_UnknownMonth_WritesEveryDay()
        {
            var faker = CoordinationIdFaker.WithSeed(1);
            var days = Enumerable.Range(0, Samples)
                .Select(_ => DayDigitsOf(faker.Generate(PartialBirthDate.OfYear(1984))))
                .Distinct().Order();

            await Assert.That(days).IsEquivalentTo(Enumerable.Range(UnknownDay, LastCoordinationDay - UnknownDay + 1));
        }

        /// <summary>1900 and 2000 with month 00 are how an unknown year is written.</summary>
        [Test]
        [Arguments(1899, true)]
        [Arguments(1900, false)]
        [Arguments(1901, true)]
        [Arguments(2000, false)]
        public async Task Generate_YearThatReadsAsUnknown_Throws(int year, bool accepted)
        {
            var faker = CoordinationIdFaker.WithSeed(1);
            var birthDate = PartialBirthDate.OfYear(year);

            if (accepted)
                await Assert.That(faker.Generate(birthDate).KnownBirthDate).IsEqualTo(birthDate);
            else
                await Assert.That(() => faker.Generate(birthDate)).ThrowsExactly<ArgumentException>()
                    .WithParameterName(BirthDateParameter);
        }

        [Test]
        [Arguments(1799, false)]
        [Arguments(1800, true)]
        [Arguments(2099, true)]
        [Arguments(2100, false)]
        public async Task Generate_YearOutsideTheAcceptedOnes_Throws(int year, bool accepted)
        {
            var faker = CoordinationIdFaker.WithSeed(1);
            var birthDate = PartialBirthDate.OfYearMonth(year, 7);

            if (accepted)
                await Assert.That(faker.Generate(birthDate).KnownBirthDate).IsEqualTo(birthDate);
            else
                await Assert.That(() => faker.Generate(birthDate)).ThrowsExactly<ArgumentOutOfRangeException>()
                    .WithParameterName(BirthDateParameter);
        }
    }
}
