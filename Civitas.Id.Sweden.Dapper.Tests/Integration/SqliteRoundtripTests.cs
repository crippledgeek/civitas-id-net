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
            var c = SqliteSchema.OpenInMemory();
            await using var cDisposal = c.ConfigureAwait(false);
            await c.ExecuteAsync(SqliteSchema.CreateCustomer).ConfigureAwait(false);

            var expected = new Customer
            {
                Id = Guid.NewGuid(),
                TaxpayerId = PersonalId.Parse(OfficialNumbers.Centenarian.Long)
            };
            await c.ExecuteAsync(
                SqliteSchema.InsertCustomer,
                expected).ConfigureAwait(false);

            var loaded = await c.QueryFirstAsync<Customer>(SqliteSchema.SelectCustomerById, new { expected.Id }).ConfigureAwait(false);

            await Assert.That(loaded.TaxpayerId == expected.TaxpayerId).IsTrue();
            await Assert.That(loaded.OptionalSecondaryId).IsNull();
        }

        [Test]
        public async Task SaveAndQuery_NullablePersonalId_PreservesNull()
        {
            var c = SqliteSchema.OpenInMemory();
            await using var cDisposal = c.ConfigureAwait(false);
            await c.ExecuteAsync(SqliteSchema.CreateCustomer).ConfigureAwait(false);

            var expected = new Customer
            {
                Id = Guid.NewGuid(),
                TaxpayerId = PersonalId.Parse(OfficialNumbers.Centenarian.Long),
                OptionalSecondaryId = null
            };
            await c.ExecuteAsync(
                SqliteSchema.InsertCustomer,
                expected).ConfigureAwait(false);

            var loaded = await c.QueryFirstAsync<Customer>(SqliteSchema.SelectCustomerById, new { expected.Id }).ConfigureAwait(false);

            await Assert.That(loaded.OptionalSecondaryId).IsNull();
        }

        [Test]
        public async Task SaveAndQuery_NonNullSecondaryPersonalId_RoundTrips()
        {
            var c = SqliteSchema.OpenInMemory();
            await using var cDisposal = c.ConfigureAwait(false);
            await c.ExecuteAsync(SqliteSchema.CreateCustomer).ConfigureAwait(false);

            var expected = new Customer
            {
                Id = Guid.NewGuid(),
                TaxpayerId = PersonalId.Parse(OfficialNumbers.Centenarian.Long),
                OptionalSecondaryId = PersonalId.Parse(OfficialNumbers.CentenarianMale.Long)
            };
            await c.ExecuteAsync(
                SqliteSchema.InsertCustomer,
                expected).ConfigureAwait(false);

            var loaded = await c.QueryFirstAsync<Customer>(SqliteSchema.SelectCustomerById, new { expected.Id }).ConfigureAwait(false);

            await Assert.That(loaded.OptionalSecondaryId == expected.OptionalSecondaryId).IsTrue();
        }
    }

    public class CoordinationRoundtrip
    {
        [Test]
        public async Task SaveAndQuery_CoordinationId_RoundTrips()
        {
            var c = SqliteSchema.OpenInMemory();
            await using var cDisposal = c.ConfigureAwait(false);
            await c.ExecuteAsync(SqliteSchema.CreateCoordinationHolder).ConfigureAwait(false);

            var expected = new CoordinationHolder
            {
                Id = Guid.NewGuid(),
                CoordId = CoordinationId.Parse(OfficialNumbers.CentenarianSamordningsnummer.Long)
            };
            await c.ExecuteAsync(
                SqliteSchema.InsertCoordinationHolder,
                expected).ConfigureAwait(false);

            var loaded = await c.QueryFirstAsync<CoordinationHolder>(SqliteSchema.SelectCoordinationHolderById, new { expected.Id }).ConfigureAwait(false);

            await Assert.That(loaded.CoordId == expected.CoordId).IsTrue();
        }

        [Test]
        public async Task SaveAndQuery_NullableCoordinationId_PreservesNull()
        {
            var c = SqliteSchema.OpenInMemory();
            await using var cDisposal = c.ConfigureAwait(false);
            await c.ExecuteAsync(SqliteSchema.CreateCoordinationHolder).ConfigureAwait(false);

            var expected = new CoordinationHolder
            {
                Id = Guid.NewGuid(),
                CoordId = CoordinationId.Parse(OfficialNumbers.CentenarianSamordningsnummer.Long),
                OptionalCoord = null
            };
            await c.ExecuteAsync(
                SqliteSchema.InsertCoordinationHolder,
                expected).ConfigureAwait(false);

            var loaded = await c.QueryFirstAsync<CoordinationHolder>(SqliteSchema.SelectCoordinationHolderById, new { expected.Id }).ConfigureAwait(false);

            await Assert.That(loaded.OptionalCoord).IsNull();
        }
    }

    public class OrganisationRoundtrip
    {
        [Test]
        public async Task SaveAndQuery_LegalPersonOrganisationId_RoundTrips()
        {
            var c = SqliteSchema.OpenInMemory();
            await using var cDisposal = c.ConfigureAwait(false);
            await c.ExecuteAsync(SqliteSchema.CreateCompany).ConfigureAwait(false);

            var expected = new Company
            {
                Id = Guid.NewGuid(),
                OrgId = OrganisationId.Parse(LegalPersonNumbers.Aktiebolag.Digits)
            };
            await c.ExecuteAsync(
                SqliteSchema.InsertCompany,
                expected).ConfigureAwait(false);

            var loaded = await c.QueryFirstAsync<Company>(SqliteSchema.SelectCompanyById, new { expected.Id }).ConfigureAwait(false);

            await Assert.That(loaded.OrgId == expected.OrgId).IsTrue();
        }

        // CRITICAL regression guard: Enskild firma round-trip MUST be lossless.
        // Writing LongFormat() would drop the century to 10 digits and
        // OrganisationId.Parse would fail on re-read, so the handler writes
        // ToRoundTripString() (SwedishIdTypeHandler<TId>.SetValue). See spec D2.
        [Test]
        public async Task SaveAndQuery_EnskildFirmaOrganisationId_RoundTripsLosslessly()
        {
            var c = SqliteSchema.OpenInMemory();
            await using var cDisposal = c.ConfigureAwait(false);
            await c.ExecuteAsync(SqliteSchema.CreateCompany).ConfigureAwait(false);

            var expected = new Company
            {
                Id = Guid.NewGuid(),
                OrgId = OrganisationId.Parse(OfficialNumbers.Modern.Long)
            };
            await c.ExecuteAsync(
                SqliteSchema.InsertCompany,
                expected).ConfigureAwait(false);

            var loaded = await c.QueryFirstAsync<Company>(SqliteSchema.SelectCompanyById, new { expected.Id }).ConfigureAwait(false);

            await Assert.That(loaded.OrgId == expected.OrgId).IsTrue();
        }

        [Test]
        public async Task SaveAndQuery_NullableOrganisationId_PreservesNull()
        {
            var c = SqliteSchema.OpenInMemory();
            await using var cDisposal = c.ConfigureAwait(false);
            await c.ExecuteAsync(SqliteSchema.CreateCompany).ConfigureAwait(false);

            var expected = new Company
            {
                Id = Guid.NewGuid(),
                OrgId = OrganisationId.Parse(LegalPersonNumbers.Aktiebolag.Digits),
                OptionalSubsidiaryOrgId = null
            };
            await c.ExecuteAsync(
                SqliteSchema.InsertCompany,
                expected).ConfigureAwait(false);

            var loaded = await c.QueryFirstAsync<Company>(SqliteSchema.SelectCompanyById, new { expected.Id }).ConfigureAwait(false);

            await Assert.That(loaded.OptionalSubsidiaryOrgId).IsNull();
        }

        [Test]
        public async Task SaveAndQuery_EqualityPredicate_LegalPerson_ReturnsRow()
        {
            var c = SqliteSchema.OpenInMemory();
            await using var cDisposal = c.ConfigureAwait(false);
            await c.ExecuteAsync(SqliteSchema.CreateCompany).ConfigureAwait(false);

            var company = new Company { Id = Guid.NewGuid(), OrgId = OrganisationId.Parse(LegalPersonNumbers.Aktiebolag.Digits) };
            await c.ExecuteAsync(
                SqliteSchema.InsertCompany,
                company).ConfigureAwait(false);

            var found = await c.QueryFirstOrDefaultAsync<Company>(
                "SELECT * FROM Company WHERE OrgId = @OrgId;",
                new { company.OrgId }).ConfigureAwait(false);

            await Assert.That(found).IsNotNull();
            await Assert.That(found!.Id).IsEqualTo(company.Id);
        }
    }
}
