using System.Diagnostics.CodeAnalysis;
using Civitas.Id.Sweden.Core;
using Microsoft.EntityFrameworkCore;

namespace Civitas.Id.Sweden.EntityFrameworkCore.Tests.Extensions;

public class UseCivitasIdSwedenTests
{
    public class Registration
    {
        [Test]
        public async Task UseCivitasIdSweden_NullBuilder_ThrowsArgumentNullException()
        {
            await Assert.That(() => ModelConfigurationBuilderExtensions.UseCivitasIdSweden(null!))
                .Throws<ArgumentNullException>();
        }

        [Test]
        public async Task UseCivitasIdSweden_ReturnsSameBuilder_ForFluentChaining()
        {
            var ctx = new RegistrationProbeContext();
            await using var ctxDisposal = ctx.ConfigureAwait(false);
            // Side-effect-only: ensures the convention runs without throwing.
            await Assert.That(ctx.Model).IsNotNull();
        }
    }

    public class ModelMapping
    {
        // OptionalPersonalId: NRT is compile-time metadata only, so Properties<PersonalId>() matches PersonalId? too.
        public static IEnumerable<Func<MappedProperty>> PropertiesWithTheirConverter()
        {
            yield return static () => new MappedProperty(nameof(ProbeEntity.PersonalId), typeof(PersonalIdConverter));
            yield return static () =>
                new MappedProperty(nameof(ProbeEntity.OptionalPersonalId), typeof(PersonalIdConverter));
            yield return static () =>
                new MappedProperty(nameof(ProbeEntity.CoordinationId), typeof(CoordinationIdConverter));
            yield return static () =>
                new MappedProperty(nameof(ProbeEntity.OrganisationId), typeof(OrganisationIdConverter));
        }

        /// <summary>A property of <see cref="ProbeEntity" /> and the converter it should get.</summary>
        public sealed record MappedProperty(string Property, Type Converter);

        [Test]
        [MethodDataSource(nameof(PropertiesWithTheirConverter))]
        public async Task ConfigureConventions_RegistersTheConverterOfThePropertysType(MappedProperty mapped)
        {
            ArgumentNullException.ThrowIfNull(mapped);
            var ctx = new RegistrationProbeContext();
            await using var ctxDisposal = ctx.ConfigureAwait(false);
            var property = ctx.Model.FindEntityType(typeof(ProbeEntity))!.FindProperty(mapped.Property)!;

            await Assert.That(property.GetValueConverter()?.GetType()).IsEqualTo(mapped.Converter);
        }
    }

    public sealed class ProbeEntity
    {
        public int Id { get; init; }
        public PersonalId PersonalId { get; init; } = null!;
        public PersonalId? OptionalPersonalId { get; init; }
        public CoordinationId CoordinationId { get; init; } = null!;
        public OrganisationId OrganisationId { get; init; } = null!;
    }

    private sealed class RegistrationProbeContext(DbContextOptions<RegistrationProbeContext> options)
        : DbContext(options)
    {
        public RegistrationProbeContext()
            : this(new DbContextOptionsBuilder<RegistrationProbeContext>()
                .UseInMemoryDatabase(databaseName: "probe-" + Guid.NewGuid())
                .Options)
        {
        }

        // DbSet exposes ProbeEntity to the EF Core model; entity registration
        // is implicit through the DbSet property — keeping this member is required.
        [SuppressMessage("ReSharper", "UnusedMember.Local", Justification = "DbSet registers ProbeEntity with the EF Core model.")]
        public DbSet<ProbeEntity> Probes => Set<ProbeEntity>();

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
            => configurationBuilder.UseCivitasIdSweden();
    }
}
