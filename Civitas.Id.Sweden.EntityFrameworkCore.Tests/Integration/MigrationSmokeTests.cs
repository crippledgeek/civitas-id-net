using Civitas.Id.Sweden.EntityFrameworkCore.Tests.Fixtures;

namespace Civitas.Id.Sweden.EntityFrameworkCore.Tests.Integration;

/// <summary>
///     Smoke tests that verify EF Core property facets (MaxLength, Unicode, Nullable)
///     match the documented column shape after <c>EnsureCreated()</c>.
///     These tests exercise the model-snapshot path — DDL driven by
///     <see cref="Microsoft.EntityFrameworkCore.Infrastructure.ModelSnapshot"/> metadata.
/// </summary>
public class MigrationSmokeTests
{
    /// <summary>
    ///     Asserts that all three Civitas.Id property types carry <c>MaxLength(12)</c>
    ///     and <c>IsUnicode(false)</c> facets, as set by <c>UseCivitasIdSweden</c>; the converters' mapping hints
    ///     alone do not set them.
    /// </summary>
    public class PropertyFacets
    {
        public static IEnumerable<Func<StoredProperty>> IdProperties()
        {
            yield return static () => new StoredProperty(typeof(Customer), nameof(Customer.TaxpayerId));
            yield return static () => new StoredProperty(typeof(Customer), nameof(Customer.OptionalCoordinationId));
            yield return static () => new StoredProperty(typeof(Company), nameof(Company.OrgId));
        }

        /// <summary>An entity type and one of its ID properties.</summary>
        public sealed record StoredProperty(Type Entity, string Property)
        {
            /// <inheritdoc />
            public override string ToString() => $"{Entity.Name}.{Property}";
        }

        [Test]
        [MethodDataSource(nameof(IdProperties))]
        public async Task IdProperty_HasMaxLengthTwelveAscii(StoredProperty stored)
        {
            ArgumentNullException.ThrowIfNull(stored);
            var ctx = SqliteFixture.NewInMemoryContext();
            await using var ctxDisposal = ctx.ConfigureAwait(false);
            var prop = ctx.Model.FindEntityType(stored.Entity)!.FindProperty(stored.Property)!;

            await Assert.That(prop.GetMaxLength()).IsEqualTo(12);
            await Assert.That(prop.IsUnicode()).IsFalse();
        }
    }

    /// <summary>
    ///     Asserts that nullable properties registered via the Civitas.Id conventions
    ///     are reflected correctly in the EF Core model.
    /// </summary>
    public class NullableMatching
    {
        /// <summary>
        ///     Verifies that <see cref="Customer.OptionalCoordinationId"/> is both nullable
        ///     in the EF Core model and carries a value converter (i.e. the convention wired
        ///     the converter to the nullable CLR type).
        /// </summary>
        [Test]
        public async Task OptionalCoordinationId_IsRegisteredAndNullable()
        {
            var ctx = SqliteFixture.NewInMemoryContext();
            await using var ctxDisposal = ctx.ConfigureAwait(false);
            var entityType = ctx.Model.FindEntityType(typeof(Customer))!;
            var prop = entityType.FindProperty(nameof(Customer.OptionalCoordinationId))!;

            await Assert.That(prop.IsNullable).IsTrue();
            await Assert.That(prop.GetValueConverter()).IsNotNull();
        }
    }
}
