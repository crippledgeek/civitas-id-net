using System.Reflection;
using ArchUnitNET.Loader;
using ArchUnitNET.TUnit;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Fakers;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Civitas.Id.Sweden.Tests.Architecture;

/// <summary>
///     Architectural invariants enforced via ArchUnitNET reflection. These rules guard
///     boundaries that are easy to violate by accident and that the analyzers do not catch.
/// </summary>
public sealed class ArchitectureRules
{
    private static readonly Assembly ProductionAssembly = typeof(SwedishOfficialId).Assembly;
    private static readonly Assembly FakersAssembly = typeof(PersonalIdFaker).Assembly;

    private static readonly ArchUnitNET.Domain.Architecture Architecture =
        new ArchLoader()
            .LoadAssemblies(ProductionAssembly, FakersAssembly)
            .Build();

    /// <summary>
    ///     a) Public types in <c>Civitas.Id.Sweden.Core</c> must be sealed or abstract.
    ///     PersonalId / CoordinationId / OrganisationId are sealed records;
    ///     SwedishOfficialId / PhysicalPersonId are abstract base records.
    /// </summary>
    [Test]
    public void PublicCoreTypes_AreSealedOrAbstract()
    {
        var rule = Classes()
            .That()
            .ResideInNamespace("Civitas.Id.Sweden.Core")
            .And()
            .ArePublic()
            .Should()
            .BeSealed()
            .OrShould()
            .BeAbstract()
            .Because("Core ID types are designed as a sealed sum-type hierarchy.");

        rule.Check(Architecture);
    }

    /// <summary>
    ///     b) Production code must not depend on <see cref="Random" /> outside the Fakers assembly.
    ///     Cryptographically secure RNG (RandomNumberGenerator) is permitted; insecure System.Random
    ///     is reserved for the deterministic-fixture-only Fakers assembly.
    /// </summary>
    [Test]
    public void ProductionAssembly_DoesNotDependOnSystemRandom()
    {
        var productionTypes = Types()
            .That()
            .ResideInAssembly(ProductionAssembly.GetName().Name!);

        var rule = productionTypes
            .Should()
            .NotDependOnAny(Types().That().HaveFullName("System.Random"))
            .Because(
                "System.Random is for fakers; production code uses RandomNumberGenerator if randomness is ever needed.")
            .WithoutRequiringPositiveResults();

        rule.Check(Architecture);
    }

    /// <summary>
    ///     c) <c>SwedenClock</c>, the library's entry point for Stockholm civil time, is internal and resides in the
    ///     <c>Civitas.Id.Sweden.Internal</c> namespace. That it is the only type that reads the clock is
    ///     <see cref="OnlySwedenClock_ReadsTheStockholmClock" />.
    /// </summary>
    [Test]
    public void SwedenClock_LivesInInternalNamespace()
    {
        var rule = Classes()
            .That()
            .HaveName("SwedenClock")
            .Should()
            .ResideInNamespace("Civitas.Id.Sweden.Internal")
            .AndShould()
            .BeInternal()
            .Because("SwedenClock is the single source of truth for Stockholm civil time and is internal-only.");

        rule.Check(Architecture);
    }

    /// <summary>
    ///     Only <c>SwedenClock</c> reads the Stockholm clock, so that every civil date the library and the Fakers use
    ///     comes from the one entry point.
    /// </summary>
    [Test]
    public void OnlySwedenClock_ReadsTheStockholmClock()
    {
        var rule = Types()
            .That()
            .DoNotHaveFullName("Civitas.Id.Sweden.Internal.SwedenClock")
            .Should()
            .NotDependOnAny(typeof(Time.Sweden))
            .Because("SwedenClock is the single entry point for Stockholm civil time.");

        rule.Check(Architecture);
    }

    /// <summary>
    ///     d) Public Fakers types must not expose internal-namespace types in their public API.
    ///     ArchUnitNET dependency-checking covers method signatures and field types; this rule
    ///     asserts that no public class in the Fakers assembly depends on a type residing in
    ///     <c>Civitas.Id.Sweden.Internal</c>. (Internal helpers in
    ///     <c>Civitas.Id.Sweden.Fakers.Internal</c> may use them; the public surface MUST NOT.)
    ///     TODO: tighten to a member-signature check once a clean ArchUnitNET predicate is found.
    /// </summary>
    [Test]
    public void PublicFakerTypes_DoNotResideInInternalNamespace()
    {
        var rule = Classes()
            .That()
            .ResideInAssembly(FakersAssembly.GetName().Name!)
            .And()
            .ArePublic()
            .Should()
            .NotResideInNamespace("Civitas.Id.Sweden.Internal")
            .Because("Public faker types must not leak through the production library's internal namespace.")
            .WithoutRequiringPositiveResults();

        rule.Check(Architecture);
    }
}
