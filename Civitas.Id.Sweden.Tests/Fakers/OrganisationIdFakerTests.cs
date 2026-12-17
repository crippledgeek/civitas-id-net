using System.Globalization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Fakers;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Tests.Core;
using Civitas.Id.Sweden.Tests.Helpers;

namespace Civitas.Id.Sweden.Tests.Fakers;

public class OrganisationIdFakerTests
{
    public class Construction
    {
        [Test]
        public async Task DefaultConstructor_NotNull()
        {
            var faker = new OrganisationIdFaker();
            await Assert.That(faker).IsNotNull();
            await Assert.That(faker.CountryCode).IsEqualTo("SE");
        }

        [Test]
        public async Task SeededConstructor_DeterministicSequence()
        {
            var a = new OrganisationIdFaker(42);
            var b = new OrganisationIdFaker(42);
            for (var i = 0; i < 50; i++)
                await UnprintedAssert.AreEqual(a.GenerateOrganisationNumber().LongFormat(), b.GenerateOrganisationNumber().LongFormat())
                    .ConfigureAwait(false);
        }
    }

    public class GenerateOrganisationNumber
    {
        [Test]
        public async Task GenerateOrganisationNumber_ProducesValidId()
        {
            var faker = new OrganisationIdFaker(1);
            for (var i = 0; i < 50; i++)
            {
                var id = faker.GenerateOrganisationNumber();
                await Assert.That(OrganisationId.IsValid(id.LongFormat())).IsTrue();
                await Assert.That(id.IsPersonNumber).IsFalse();
            }
        }
    }

    public class GeneratePersonNumber
    {
        [Test]
        public async Task GeneratePersonNumber_ProducesEnskildFirma()
        {
            var faker = new OrganisationIdFaker(2);
            for (var i = 0; i < 50; i++)
            {
                var id = faker.GeneratePersonNumber();
                await Assert.That(id.IsPersonNumber).IsTrue();
            }
        }
    }

    public class FirstDigits
    {
        private const int Draws = 100_000;
        private const int SeriesDraws = 1000;

        /// <summary>The schema of Skatteverket's employer declaration leaves out 00-09, 40-49, 65, 67 and 69 (#44).</summary>
        private static IEnumerable<int> AllowedFirstTwo =>
            Enumerable.Range(10, 90).Except(Enumerable.Range(40, 10)).Except([65, 67, 69]);

        [Test]
        public async Task GenerateOrganisationNumber_DrawsEveryAllowedPrefixAndNoOther()
        {
            var faker = new OrganisationIdFaker(12);
            var ids = Enumerable.Range(0, Draws).Select(_ => faker.GenerateOrganisationNumber()).ToList();

            await Assert.That(ids.IndexesWhere(id =>
                !OrganisationId.TryParse(id.LongFormat(), out var parsed) || parsed.IsPersonNumber)).IsEmpty();
            await Assert.That(ids.Select(Prefix).Distinct())
                .IsEquivalentTo(AllowedFirstTwo.SelectMany(_ => Enumerable.Range(2, 8), (two, third) => two * 10 + third));
        }

        [Test]
        [Arguments(OrganisationNumberSeries.LimitedCompany)]
        [Arguments(OrganisationNumberSeries.Partnership)]
        [Arguments(OrganisationNumberSeries.CooperativeOrHousing)]
        [Arguments(OrganisationNumberSeries.PublicBody)]
        public async Task Generate_Series_DrawsEveryPrefixOfItAndNoOther(OrganisationNumberSeries series)
        {
            var faker = new OrganisationIdFaker(13);
            var ids = Enumerable.Range(0, SeriesDraws).Select(_ => faker.Generate(series)).ToList();

            await Assert.That(ids.IndexesWhere(id => !OrganisationId.IsValid(id.LongFormat()))).IsEmpty();
            await Assert.That(ids.Select(Prefix).Distinct())
                .IsEquivalentTo(OrganisationNumberSeriesTests.Known.Where(p => p.Value == series).Select(p => p.Key));
        }

        [Test]
        [Arguments(OrganisationNumberSeries.Unknown)]
        [Arguments((OrganisationNumberSeries)(-1))]
        public async Task Generate_SeriesWithoutDigits_Throws(OrganisationNumberSeries series)
        {
            var thrown = await Assert.That(() => { _ = new OrganisationIdFaker(14).Generate(series); })
                .ThrowsExactly<ArgumentOutOfRangeException>();
            await Assert.That(thrown!.ParamName).IsEqualTo("series");
        }

        private static int Prefix(OrganisationId id)
        {
            return int.Parse(id.LongFormat().AsSpan(0, 3), CultureInfo.InvariantCulture);
        }
    }

    public class EdgeCaseDataGeneration
    {
        [Test]
        public async Task GenerateOrganisationNumber_DeterministicSeed_ProducesValidLegalPerson()
        {
            var faker = new OrganisationIdFaker(seed: 300);
            var id = faker.GenerateOrganisationNumber();

            await Assert.That(OrganisationId.IsValid(id.LongFormat())).IsTrue();
            await Assert.That(id.IsPersonNumber).IsFalse();
        }

        [Test]
        public async Task GeneratePersonNumber_DeterministicSeed_ProducesEnskildFirma()
        {
            var faker = new OrganisationIdFaker(seed: 301);
            var id = faker.GeneratePersonNumber();

            await Assert.That(id.IsPersonNumber).IsTrue();
        }

        [Test]
        public async Task GeneratePersonNumber_BearerBirthDateIsValid()
        {
            // Enskild firma's underlying bearer (personnummer or samordningsnummer)
            // must round-trip through ToPhysicalPersonId() to recover the 12-digit form
            // with century — the 10-digit canonical form lacks century.
            var faker = new OrganisationIdFaker(seed: 304);
            var id = faker.GeneratePersonNumber();

            var bearer = id.ToPhysicalPersonId();
            await Assert.That(bearer).IsNotNull();
            await Assert.That(SwedishOfficialId.IsValid(bearer!.LongFormat())).IsTrue();
        }
    }

    public class GenerateRandom
    {
        [Test]
        public async Task Generate_ProducesValidId()
        {
            var faker = new OrganisationIdFaker(7);
            for (var i = 0; i < 50; i++)
            {
                var id = faker.Generate();
                await Assert.That(OrganisationId.IsValid(id.ToRoundTripString())).IsTrue();
            }
        }

        [Test]
        public async Task Generate_InvalidDate_ThrowsInvalidIdNumberException()
        {
            var faker = new OrganisationIdFaker(9);
            await Assert.That(() => faker.Generate(2025, 13, 1))
                .Throws<InvalidIdNumberException>();
        }
    }

    public class RoundTrip
    {
        [Test]
        public async Task ParseRoundTrip_LegalPerson_AllSeededSamplesEqual()
        {
            var faker = new OrganisationIdFaker(10);
            for (var i = 0; i < 50; i++)
            {
                var generated = faker.GenerateOrganisationNumber();
                var parsed = OrganisationId.Parse(generated.LongFormat());
                await UnprintedAssert.AreEqual(parsed, generated).ConfigureAwait(false);
            }
        }

        [Test]
        public async Task ParseRoundTrip_PhysicalPerson_AllSeededSamplesEqual()
        {
            // Enskild firma's 10-digit canonical form lacks the century needed
            // for re-parsing (the regex requires explicit century when month is
            // a real calendar value 1–12). Round-trip via the 12-digit form
            // composed by prefixing the bearer's century.
            var faker = new OrganisationIdFaker(11);
            for (var i = 0; i < 50; i++)
            {
                var generated = faker.GeneratePersonNumber();
                var twelve = generated.ToPhysicalPersonId()!.LongFormat();
                var parsed = OrganisationId.Parse(twelve);
                await UnprintedAssert.AreEqual(parsed, generated).ConfigureAwait(false);
            }
        }
    }
}
