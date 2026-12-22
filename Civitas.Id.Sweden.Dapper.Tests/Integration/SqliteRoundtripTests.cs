using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Dapper.Tests.Fixtures;
using Dapper;

namespace Civitas.Id.Sweden.Dapper.Tests.Integration;

public class SqliteRoundtripTests
{
    // Register once for the test session — Setup's idempotency makes
    // multiple calls harmless, but [Before(TestSession)] is the idiomatic
    // place to do it.
    [Before(TestSession)]
    public static void RegisterHandlers()
    {
        CivitasIdSwedenDapperSetup.Register();
        SqlMapper.AddTypeHandler(new GuidStringHandler());
    }

    public class CustomerRoundtrip
    {
        [Test]
        public async Task SaveAndQuery_PersonalId_RoundTrips()
        {
            var expected = new Customer
            {
                Id = Guid.NewGuid(),
                TaxpayerId = PersonalId.Parse(OfficialNumbers.Centenarian.Long)
            };
            var loaded = await SqliteSchema.Customers.RoundTripAsync(expected).ConfigureAwait(false);

            await Assert.That(loaded.TaxpayerId == expected.TaxpayerId).IsTrue();
            await Assert.That(loaded.OptionalSecondaryId).IsNull();
        }

        [Test]
        public async Task SaveAndQuery_NullablePersonalId_PreservesNull()
        {
            var expected = new Customer
            {
                Id = Guid.NewGuid(),
                TaxpayerId = PersonalId.Parse(OfficialNumbers.Centenarian.Long),
                OptionalSecondaryId = null
            };
            var loaded = await SqliteSchema.Customers.RoundTripAsync(expected).ConfigureAwait(false);

            await Assert.That(loaded.OptionalSecondaryId).IsNull();
        }

        [Test]
        public async Task SaveAndQuery_NonNullSecondaryPersonalId_RoundTrips()
        {
            var expected = new Customer
            {
                Id = Guid.NewGuid(),
                TaxpayerId = PersonalId.Parse(OfficialNumbers.Centenarian.Long),
                OptionalSecondaryId = PersonalId.Parse(OfficialNumbers.CentenarianMale.Long)
            };
            var loaded = await SqliteSchema.Customers.RoundTripAsync(expected).ConfigureAwait(false);

            await Assert.That(loaded.OptionalSecondaryId == expected.OptionalSecondaryId).IsTrue();
        }
    }

    public class CoordinationRoundtrip
    {
        [Test]
        public async Task SaveAndQuery_CoordinationId_RoundTrips()
        {
            var expected = new CoordinationHolder
            {
                Id = Guid.NewGuid(),
                CoordId = CoordinationId.Parse(OfficialNumbers.CentenarianSamordningsnummer.Long)
            };
            var loaded = await SqliteSchema.CoordinationHolders.RoundTripAsync(expected).ConfigureAwait(false);

            await Assert.That(loaded.CoordId == expected.CoordId).IsTrue();
        }

        [Test]
        public async Task SaveAndQuery_NullableCoordinationId_PreservesNull()
        {
            var expected = new CoordinationHolder
            {
                Id = Guid.NewGuid(),
                CoordId = CoordinationId.Parse(OfficialNumbers.CentenarianSamordningsnummer.Long),
                OptionalCoord = null
            };
            var loaded = await SqliteSchema.CoordinationHolders.RoundTripAsync(expected).ConfigureAwait(false);

            await Assert.That(loaded.OptionalCoord).IsNull();
        }
    }

    public class OrganisationRoundtrip
    {
        [Test]
        public async Task SaveAndQuery_LegalPersonOrganisationId_RoundTrips()
        {
            var expected = new Company
            {
                Id = Guid.NewGuid(),
                OrgId = OrganisationId.Parse(LegalPersonNumbers.Aktiebolag.Digits)
            };
            var loaded = await SqliteSchema.Companies.RoundTripAsync(expected).ConfigureAwait(false);

            await Assert.That(loaded.OrgId == expected.OrgId).IsTrue();
        }

        // CRITICAL regression guard: Enskild firma round-trip MUST be lossless.
        // Writing LongFormat() would drop the century to 10 digits and
        // OrganisationId.Parse would fail on re-read, so the handler writes
        // ToRoundTripString() (SwedishIdTypeHandler<TId>.SetValue). See spec D2.
        [Test]
        public async Task SaveAndQuery_EnskildFirmaOrganisationId_RoundTripsLosslessly()
        {
            var expected = new Company
            {
                Id = Guid.NewGuid(),
                OrgId = OrganisationId.Parse(OfficialNumbers.Modern.Long)
            };
            var loaded = await SqliteSchema.Companies.RoundTripAsync(expected).ConfigureAwait(false);

            await Assert.That(loaded.OrgId == expected.OrgId).IsTrue();
        }

        [Test]
        public async Task SaveAndQuery_NullableOrganisationId_PreservesNull()
        {
            var expected = new Company
            {
                Id = Guid.NewGuid(),
                OrgId = OrganisationId.Parse(LegalPersonNumbers.Aktiebolag.Digits),
                OptionalSubsidiaryOrgId = null
            };
            var loaded = await SqliteSchema.Companies.RoundTripAsync(expected).ConfigureAwait(false);

            await Assert.That(loaded.OptionalSubsidiaryOrgId).IsNull();
        }

        [Test]
        public async Task SaveAndQuery_EqualityPredicate_LegalPerson_ReturnsRow()
        {
            var c = await SqliteSchema.Companies.CreateAsync().ConfigureAwait(false);
            await using var cDisposal = c.ConfigureAwait(false);

            var company = new Company { Id = Guid.NewGuid(), OrgId = OrganisationId.Parse(LegalPersonNumbers.Aktiebolag.Digits) };
            await c.ExecuteAsync(
                SqliteSchema.Companies.Insert,
                company).ConfigureAwait(false);

            var found = await c.QueryFirstOrDefaultAsync<Company>(
                "SELECT * FROM Company WHERE OrgId = @OrgId;",
                new { company.OrgId }).ConfigureAwait(false);

            await Assert.That(found).IsNotNull();
            await Assert.That(found!.Id).IsEqualTo(company.Id);
        }
    }
}
