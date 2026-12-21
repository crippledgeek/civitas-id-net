using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Fakers;
using Civitas.Id.Sweden.Tests.Helpers;

namespace Civitas.Id.Sweden.Tests.Fakers;

/// <summary>Which birth dates the fakers accept.</summary>
public class FakerBirthYearTests
{
    private const int Seed = 5;
    private const int Seeds = 300;
    private const int YoungestCentenarian = 100;
    private const int OldestCentenarian = 110;

    private static readonly DateOnly FirstAccepted = new(BirthYearCases.FirstAcceptedYear, 1, 1);
    private static readonly DateOnly LastAccepted = new(BirthYearCases.LastAcceptedYear, 12, 31);

    private static readonly IReadOnlyList<DateOnly> Accepted = [FirstAccepted, LastAccepted];

    private static readonly IReadOnlyList<DateOnly> Rejected =
        [DateOnly.MinValue, FirstAccepted.AddDays(-1), LastAccepted.AddDays(1), DateOnly.MaxValue];

    private static readonly IReadOnlyList<Func<int, IPersonIdFaker<PhysicalPersonId>>> PersonFakers =
        [seed => new PersonalIdFaker(seed), seed => new CoordinationIdFaker(seed)];

    private static readonly IReadOnlyList<Method> Methods =
    [
        new("birthDate", (faker, date) => faker.Generate(date)),
        new("year", (faker, date) => faker.Generate(date.Year, date.Month, date.Day)),
        new("birthDate", (faker, date) => faker.GenerateMale(date)),
        new("year", (faker, date) => faker.GenerateMale(date.Year, date.Month, date.Day)),
        new("birthDate", (faker, date) => faker.GenerateFemale(date)),
        new("year", (faker, date) => faker.GenerateFemale(date.Year, date.Month, date.Day))
    ];

    private static readonly IReadOnlyList<SoleTraderMethod> SoleTraderMethods =
    [
        new("birthDate", (faker, date) => faker.Generate(date)),
        new("year", (faker, date) => faker.Generate(date.Year, date.Month, date.Day))
    ];

    /// <summary>Every faker with every method and every one of the dates.</summary>
    private static IEnumerable<(Func<int, IPersonIdFaker<PhysicalPersonId>> Create, Method Method, DateOnly Date)> Calls(
        IReadOnlyList<DateOnly> dates)
    {
        return PersonFakers.SelectMany(_ => Methods, (create, method) => (create, method))
            .SelectMany(_ => dates, (pair, date) => (pair.create, pair.method, date));
    }

    private static IEnumerable<(SoleTraderMethod Method, DateOnly Date)> SoleTraderCalls(IReadOnlyList<DateOnly> dates)
    {
        return SoleTraderMethods.SelectMany(_ => dates, (method, date) => (method, date));
    }

    public class ForADate
    {
        [Test]
        public async Task OutsideTheAcceptedYears_ThrowsWithoutADraw()
        {
            foreach (var (create, method, date) in Calls(Rejected))
            {
                var faker = create(Seed);

                var thrown = await Assert.That(() => { _ = method.Generate(faker, date); })
                    .ThrowsExactly<ArgumentOutOfRangeException>();
                await Assert.That(thrown!.ParamName).IsEqualTo(method.DateParameter);
                await UnprintedAssert.AreEqual(faker.Generate(), create(Seed).Generate()).ConfigureAwait(false);
            }
        }

        /// <summary>No date at all comes before a date that is not accepted.</summary>
        [Test]
        public async Task ImpossibleComponents_ThrowTheirOwnException()
        {
            foreach (var create in PersonFakers)
            {
                await Assert.That(() => { _ = create(Seed).Generate(0, 1, 1); }).ThrowsExactly<InvalidIdNumberException>();
                await Assert.That(() => { _ = create(Seed).GenerateMale(1700, 2, 29); })
                    .ThrowsExactly<InvalidIdNumberException>();
                await Assert.That(() => { _ = create(Seed).GenerateFemale(1799, 13, 1); })
                    .ThrowsExactly<InvalidIdNumberException>();
            }
        }

        [Test]
        public async Task InTheAcceptedYears_GeneratesANumberThatParses()
        {
            foreach (var (create, method, date) in Calls(Accepted))
            {
                var id = method.Generate(create(Seed), date);

                await Assert.That(id.WholeBirthDate()).IsEqualTo(date);
                await UnprintedAssert.AreEqual(SwedishOfficialId.ParseAny(id.LongFormat()), id).ConfigureAwait(false);
            }
        }

        /// <summary>With a personnummer and with a samordningsnummer.</summary>
        [Test]
        public async Task SoleTrader_InTheAcceptedYears_IsBornOnTheDate()
        {
            foreach (var (method, date) in SoleTraderCalls(Accepted))
            {
                var bearers = Enumerable.Range(0, Seeds)
                    .Select(seed => method.Generate(new OrganisationIdFaker(seed), date).ToPhysicalPersonId()).ToList();

                await Assert.That(bearers.IndexesWhere(bearer => bearer?.WholeBirthDate() != date)).IsEmpty();
                await Assert.That(bearers.Select(bearer => bearer?.GetType()).Distinct().Count()).IsEqualTo(2);
            }
        }

        [Test]
        public async Task SoleTrader_OutsideTheAcceptedYears_ThrowsWithoutADraw()
        {
            foreach (var (method, date) in SoleTraderCalls(Rejected))
            {
                var faker = new OrganisationIdFaker(Seed);

                var thrown = await Assert.That(() => { _ = method.Generate(faker, date); })
                    .ThrowsExactly<ArgumentOutOfRangeException>();
                await Assert.That(thrown!.ParamName).IsEqualTo(method.DateParameter);
                await UnprintedAssert.AreEqual(faker.Generate(), new OrganisationIdFaker(Seed).Generate())
                    .ConfigureAwait(false);
            }
        }

        /// <summary>Whichever kind the seed would draw.</summary>
        [Test]
        public async Task AnyType_DependsOnTheDateAlone()
        {
            foreach (var date in Accepted)
            {
                var generated = Enumerable.Range(0, Seeds)
                    .Select(seed => new SwedishOfficialIdFaker(seed).Generate(date)).ToList();
                await Assert.That(generated.Select(id => id.GetType()).Distinct().Count()).IsEqualTo(3);
                await Assert.That(generated.IndexesWhere(id =>
                    (id as PhysicalPersonId ?? (id as OrganisationId)?.ToPhysicalPersonId())?.WholeBirthDate() != date)).IsEmpty();
            }

            foreach (var (seed, date) in Enumerable.Range(0, Seeds).SelectMany(_ => Rejected, (seed, date) => (seed, date)))
            {
                var thrown = await Assert.That(() => { _ = new SwedishOfficialIdFaker(seed).Generate(date); })
                    .ThrowsExactly<ArgumentOutOfRangeException>();
                await Assert.That(thrown!.ParamName).IsEqualTo("date");
            }
        }
    }

    public class Centenarian
    {
        [Test]
        [Arguments(1)]
        [Arguments(99)]
        [Arguments(1899)]
        [Arguments(2210)]
        [Arguments(9999)]
        public async Task ClockWithoutAnyAcceptedCentenarian_Throws(int year)
        {
            foreach (var faker in PersonFakers.SelectMany(create => Enumerable.Range(0, Seeds).Select(create)))
            {
                var thrown = await Assert.That(() => { _ = faker.GenerateCentenarian(MidYear.ClockIn(year)); })
                    .ThrowsExactly<ArgumentOutOfRangeException>();
                await Assert.That(thrown!.ParamName).IsEqualTo("timeProvider");
            }
        }

        /// <summary>
        ///     The ages of the ordinary clock are the ages drawn. Only those that would be born outside the accepted years
        ///     are changed.
        /// </summary>
        [Test]
        [Arguments(1900)]
        [Arguments(1905)]
        [Arguments(1909)]
        [Arguments(1910)]
        [Arguments(2199)]
        [Arguments(2200)]
        [Arguments(2209)]
        public async Task Clock_ChangesOnlyAnAgeThatReachesOutsideTheAcceptedYears(int year)
        {
            const int ordinaryYear = 2026;
            var youngest = Math.Max(YoungestCentenarian, year - BirthYearCases.LastAcceptedYear);
            var oldest = Math.Min(OldestCentenarian, year - BirthYearCases.FirstAcceptedYear);
            foreach (var create in PersonFakers)
            {
                var ages = Enumerable.Range(0, Seeds)
                    .Select(seed => year - create(seed).GenerateCentenarian(MidYear.ClockIn(year)).WholeBirthDate().Year).ToList();
                var drawn = Enumerable.Range(0, Seeds)
                    .Select(seed => ordinaryYear -
                                    create(seed).GenerateCentenarian(MidYear.ClockIn(ordinaryYear)).WholeBirthDate().Year);

                await Assert.That(ages.Min()).IsEqualTo(youngest);
                await Assert.That(ages.Max()).IsEqualTo(oldest);
                await Assert.That(ages.SequenceEqual(drawn.Select(age => Math.Clamp(age, youngest, oldest)))).IsTrue();
            }
        }
    }

    /// <summary>A method that takes a birth date, and the name of the parameter that a rejected one is blamed on.</summary>
    private sealed record Method(
        string DateParameter, Func<IPersonIdFaker<PhysicalPersonId>, DateOnly, PhysicalPersonId> Generate);

    /// <inheritdoc cref="Method" />
    private sealed record SoleTraderMethod(
        string DateParameter, Func<OrganisationIdFaker, DateOnly, OrganisationId> Generate);
}
