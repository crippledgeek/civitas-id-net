using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.EntityFrameworkCore.Tests.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace Civitas.Id.Sweden.EntityFrameworkCore.Tests.Integration;

/// <summary>
///     End-to-end save/reload integration tests against an in-memory SQLite database.
///     Each test gets a fresh <see cref="TestDbContext"/> via <see cref="SqliteFixture"/>.
/// </summary>
public class SqliteRoundtripTests
{
    /// <summary>Tests for the <see cref="Customer"/> entity (PersonalId + nullable CoordinationId).</summary>
    public class CustomerEntity
    {
        /// <summary>
        ///     Saves a <see cref="Customer"/> with a <see cref="PersonalId"/> and reloads it;
        ///     asserts the value survives the SQLite TEXT roundtrip without mutation.
        /// </summary>
        [Test]
        public async Task SaveAndReload_PersonalId_Roundtrips()
        {
            var ctx = SqliteFixture.NewInMemoryContext();
            await using var ctxDisposal = ctx.ConfigureAwait(false);
            var original = PersonalId.Parse(OfficialNumbers.Centenarian.Long);
            ctx.Customers.Add(new Customer { TaxpayerId = original });
            await ctx.SaveChangesAsync().ConfigureAwait(false);
            ctx.ChangeTracker.Clear();

            var loaded = await ctx.Customers.SingleAsync().ConfigureAwait(false);

            await Assert.That(loaded.TaxpayerId).IsEqualTo(original);
        }

        /// <summary>
        ///     Saves a <see cref="Customer"/> with a null <see cref="Customer.OptionalCoordinationId"/>
        ///     and reloads it; asserts the property remains null.
        /// </summary>
        [Test]
        public async Task SaveAndReload_NullCoordinationId_StaysNull()
        {
            var ctx = SqliteFixture.NewInMemoryContext();
            await using var ctxDisposal = ctx.ConfigureAwait(false);
            ctx.Customers.Add(new Customer
            {
                TaxpayerId = PersonalId.Parse(OfficialNumbers.Centenarian.Long),
                OptionalCoordinationId = null
            });
            await ctx.SaveChangesAsync().ConfigureAwait(false);
            ctx.ChangeTracker.Clear();

            var loaded = await ctx.Customers.SingleAsync().ConfigureAwait(false);

            await Assert.That(loaded.OptionalCoordinationId).IsNull();
        }

        /// <summary>
        ///     Saves a <see cref="Customer"/> with a non-null <see cref="CoordinationId"/>
        ///     and reloads it; asserts the value survives the roundtrip.
        /// </summary>
        [Test]
        public async Task SaveAndReload_NonNullCoordinationId_Roundtrips()
        {
            var ctx = SqliteFixture.NewInMemoryContext();
            await using var ctxDisposal = ctx.ConfigureAwait(false);
            var coord = CoordinationId.Parse(OfficialNumbers.CentenarianSamordningsnummer.Long);
            ctx.Customers.Add(new Customer
            {
                TaxpayerId = PersonalId.Parse(OfficialNumbers.Centenarian.Long),
                OptionalCoordinationId = coord
            });
            await ctx.SaveChangesAsync().ConfigureAwait(false);
            ctx.ChangeTracker.Clear();

            var loaded = await ctx.Customers.SingleAsync().ConfigureAwait(false);

            await Assert.That(loaded.OptionalCoordinationId).IsEqualTo(coord);
        }
    }

    /// <summary>Tests for the <see cref="Company"/> entity (OrganisationId).</summary>
    public class CompanyEntity
    {
        /// <summary>
        ///     Saves a legal-person <see cref="OrganisationId"/> and reloads it;
        ///     asserts the 10-digit value roundtrips correctly.
        /// </summary>
        [Test]
        public async Task SaveAndReload_LegalPersonOrganisationId_Roundtrips()
        {
            var ctx = SqliteFixture.NewInMemoryContext();
            await using var ctxDisposal = ctx.ConfigureAwait(false);
            var original = OrganisationId.Parse(LegalPersonNumbers.Aktiebolag.Digits);
            ctx.Companies.Add(new Company { OrgId = original });
            await ctx.SaveChangesAsync().ConfigureAwait(false);
            ctx.ChangeTracker.Clear();

            var loaded = await ctx.Companies.SingleAsync().ConfigureAwait(false);

            await Assert.That(loaded.OrgId).IsEqualTo(original);
        }

        /// <summary>
        ///     Integration-level regression guard for Enskild firma.
        ///     Saves a 12-digit Enskild firma <see cref="OrganisationId"/> and reloads it;
        ///     asserts the value roundtrips. Fails against any converter that drops the century on store.
        /// </summary>
        [Test]
        public async Task SaveAndReload_EnskildFirmaOrganisationId_Roundtrips()
        {
            var ctx = SqliteFixture.NewInMemoryContext();
            await using var ctxDisposal = ctx.ConfigureAwait(false);
            var original = OrganisationId.Parse(OfficialNumbers.Modern.Long);
            ctx.Companies.Add(new Company { OrgId = original });
            await ctx.SaveChangesAsync().ConfigureAwait(false);
            ctx.ChangeTracker.Clear();

            var loaded = await ctx.Companies.SingleAsync().ConfigureAwait(false);

            await Assert.That(loaded.OrgId).IsEqualTo(original);
        }
    }

    /// <summary>
    ///     Tests that verify LINQ predicates over Civitas.Id types translate to SQL
    ///     (rather than being evaluated client-side or throwing a translation exception).
    /// </summary>
    public class Queries
    {
        /// <summary>
        ///     Seeds two customers with distinct <see cref="PersonalId"/> values,
        ///     queries with <c>WHERE TaxpayerId = @p</c>, and asserts exactly one hit.
        /// </summary>
        [Test]
        public async Task Where_PersonalIdEquality_TranslatesToSql()
        {
            var ctx = SqliteFixture.NewInMemoryContext();
            await using var ctxDisposal = ctx.ConfigureAwait(false);
            var target = PersonalId.Parse(OfficialNumbers.Centenarian.Long);
            var other = PersonalId.Parse(OfficialNumbers.CentenarianMale.Long);
            ctx.Customers.AddRange(
                new Customer { TaxpayerId = target },
                new Customer { TaxpayerId = other });
            await ctx.SaveChangesAsync().ConfigureAwait(false);
            ctx.ChangeTracker.Clear();

            var hit = await ctx.Customers.SingleAsync(c => c.TaxpayerId == target).ConfigureAwait(false);

            await Assert.That(hit.TaxpayerId).IsEqualTo(target);
        }

        /// <summary>
        ///     Seeds three customers, queries with <c>WHERE TaxpayerId IN (@a, @b)</c>,
        ///     and asserts exactly two rows returned.
        /// </summary>
        [Test]
        public async Task Where_PersonalIdInClause_TranslatesToSql()
        {
            var ctx = SqliteFixture.NewInMemoryContext();
            await using var ctxDisposal = ctx.ConfigureAwait(false);
            var a = PersonalId.Parse(OfficialNumbers.Centenarian.Long);
            var b = PersonalId.Parse(OfficialNumbers.CentenarianMale.Long);
            var c = PersonalId.Parse(OfficialNumbers.OtherCentenarian.Long);
            ctx.Customers.AddRange(
                new Customer { TaxpayerId = a },
                new Customer { TaxpayerId = b },
                new Customer { TaxpayerId = c });
            await ctx.SaveChangesAsync().ConfigureAwait(false);
            ctx.ChangeTracker.Clear();

            // Cast to IEnumerable<PersonalId> to pin the LINQ Contains overload
            // and avoid the C# 14 Span<T>.Contains overload-resolution ambiguity
            // (C# 14 CSharp14OverloadResolutionWithSpanBreakingChange).
            IEnumerable<PersonalId> search = [a, b];
            var hits = await ctx.Customers
                .Where(cust => search.Contains(cust.TaxpayerId))
                .ToListAsync().ConfigureAwait(false);

            await Assert.That(hits.Count).IsEqualTo(2);
        }

        /// <summary>
        ///     Seeds one company and queries with <c>WHERE OrgId = @p</c>; asserts the
        ///     legal-person <see cref="OrganisationId"/> translates correctly.
        /// </summary>
        [Test]
        public async Task Where_OrganisationIdEquality_LegalPerson_TranslatesToSql()
        {
            var ctx = SqliteFixture.NewInMemoryContext();
            await using var ctxDisposal = ctx.ConfigureAwait(false);
            var target = OrganisationId.Parse(LegalPersonNumbers.Aktiebolag.Digits);
            ctx.Companies.Add(new Company { OrgId = target });
            await ctx.SaveChangesAsync().ConfigureAwait(false);
            ctx.ChangeTracker.Clear();

            var hit = await ctx.Companies.SingleAsync(c => c.OrgId == target).ConfigureAwait(false);

            await Assert.That(hit.OrgId).IsEqualTo(target);
        }
    }
}
