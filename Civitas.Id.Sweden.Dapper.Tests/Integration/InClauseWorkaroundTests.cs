using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Dapper.Tests.Fixtures;
using Dapper;

namespace Civitas.Id.Sweden.Dapper.Tests.Integration;

/// <summary>
///     Regression guard for Dapper issue #1649 — TypeHandlers are NOT invoked
///     for collection elements during <c>WHERE col IN @collection</c> expansion.
///     Documents the canonical workaround: pre-stringify the collection via
///     <c>.Select(id => id.ToRoundTripString()).ToList()</c> before passing to Dapper.
/// </summary>
public class InClauseWorkaroundTests
{
    private const string ByTaxpayerIds = "SELECT * FROM Customer WHERE TaxpayerId IN @ids;";

    // Class-scoped setup so this file is independent of SqliteRoundtripTests's
    // [Before(TestSession)] ordering. SqlMapper.AddTypeHandler tolerates
    // re-registration (overwrites by default), so calling Register() here is
    // safe regardless of which test class runs first in the session.
    [Before(Class)]
    public static void RegisterHandlers()
    {
        CivitasIdSwedenDapperSetup.Register();
        SqlMapper.AddTypeHandler(new GuidStringHandler());
    }

    [Test]
    public async Task InClause_WithPreStringifiedCollection_ReturnsExpectedRows()
    {
        var c = SqliteSchema.OpenInMemory();
        await using var cDisposal = c.ConfigureAwait(false);
        await c.ExecuteAsync(SqliteSchema.CreateCustomer).ConfigureAwait(false);

        var customers = new[]
        {
            new Customer { Id = Guid.NewGuid(), TaxpayerId = PersonalId.Parse(OfficialNumbers.Centenarian.Long) },
            new Customer { Id = Guid.NewGuid(), TaxpayerId = PersonalId.Parse(OfficialNumbers.CentenarianMale.Long) },
            new Customer { Id = Guid.NewGuid(), TaxpayerId = PersonalId.Parse(OfficialNumbers.OtherCentenarian.Long) }
        };
        foreach (var cust in customers)
        {
            await c.ExecuteAsync(
                SqliteSchema.InsertCustomer,
                cust).ConfigureAwait(false);
        }

        // Documented workaround: project to IEnumerable<string> of the stored forms.
        var wantedIds = customers.Take(2).Select(cust => cust.TaxpayerId.ToRoundTripString()).ToList();

        var found = (await c.QueryAsync<Customer>(
            ByTaxpayerIds,
            new { ids = wantedIds }).ConfigureAwait(false)).ToList();

        await Assert.That(found.Count).IsEqualTo(2);
    }

    // Anti-pattern: demonstrates the BROKEN behaviour to ensure consumers know
    // why the workaround exists. Dapper #1649: TypeHandler.SetValue is NOT
    // invoked for each element when an IEnumerable<T> is expanded into an
    // IN-clause. The provider (Microsoft.Data.Sqlite here) then sees raw
    // PersonalId instances as parameter values and throws
    // InvalidOperationException ("No mapping exists from object type
    // Civitas.Id.Sweden.Core.PersonalId to a known managed provider native
    // type.") when binding. If Dapper ever fixes #1649, this throw will stop
    // happening and the assertion below will fail — at which point the
    // workaround in the README can be marked optional/historical.
    [Test]
    public async Task InClause_WithRawIEnumerableOfT_DoesNotInvokeHandler()
    {
        var wantedIds = new[] { PersonalId.Parse(OfficialNumbers.Centenarian.Long) };

        await Assert.That(() => QueryByTaxpayerIds(wantedIds)).Throws<InvalidOperationException>();
    }

    // The connection lives and is disposed inside this call, so nothing that outlives it holds the connection. The
    // table stays empty: binding the IN parameters fails before any row is read, and no insert runs through the handler
    // inside the asserted call.
    private static async Task QueryByTaxpayerIds(PersonalId[] ids)
    {
        var c = SqliteSchema.OpenInMemory();
        await using var cDisposal = c.ConfigureAwait(false);
        await c.ExecuteAsync(SqliteSchema.CreateCustomer).ConfigureAwait(false);

        _ = await c.QueryAsync<Customer>(ByTaxpayerIds, new { ids }).ConfigureAwait(false);
    }
}
