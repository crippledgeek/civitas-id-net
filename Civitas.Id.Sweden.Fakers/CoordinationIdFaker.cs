using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Fakers.Internal;
using Civitas.Id.Sweden.Internal;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Fakers;

/// <summary>
///     Algorithmic faker for Swedish samordningsnummer (coordination IDs).
/// </summary>
/// <remarks>
///     <inheritdoc cref="IIdFaker{T}" />
/// </remarks>
[PublicAPI]
public sealed class CoordinationIdFaker : PersonIdFaker<CoordinationId>
{
    /// <summary>A date with the year digits and the century that a number of an unknown year has.</summary>
    private static readonly DateOnly StoredForUnknownYear =
        new(SwedishIdParsing.ComposeYear(SwedishIdParsing.UnknownYearCentury, 0), 1, 1);

    private static readonly PersonIdKind<CoordinationId> Kind =
        new(Generation.DraftSamordningsnummer, DefectCatalog.Samordningsnummer, CoordinationId.FromValidated);

    /// <summary>
    ///     Constructs a faker backed by
    ///     <see cref="RandomNumberGenerator.GetInt32(int, int)" />
    ///     (cryptographically secure; thread-safe; non-deterministic).
    /// </summary>
    public CoordinationIdFaker() : this(RandomNumberGenerator.GetInt32)
    {
    }

    /// <summary>Constructs a deterministic faker with the given <paramref name="seed" />.</summary>
    /// <param name="seed">The seed for the underlying <see cref="Random" />.</param>
    /// <remarks>The underlying <see cref="Random" /> instance is single-threaded — NOT safe for concurrent calls.</remarks>
    [SuppressMessage("Security", "CA5394:Do not use insecure randomness",
        Justification =
            "Seeded ctor is intentionally deterministic for test fixture reproducibility; not used for security-sensitive values.")]
    public CoordinationIdFaker(int seed) : this(new Random(seed))
    {
    }

    /// <summary>Constructs a faker backed by a caller-supplied <paramref name="random" />.</summary>
    /// <param name="random">The random source.</param>
    /// <exception cref="ArgumentNullException"><paramref name="random" /> is <see langword="null" />.</exception>
    [SuppressMessage("Security", "CA5394:Do not use insecure randomness",
        Justification = "Caller-injected Random is by design for deterministic test fixtures; not security-sensitive.")]
    public CoordinationIdFaker(Random random)
        : this((random ?? throw new ArgumentNullException(nameof(random))).Next)
    {
    }

    private CoordinationIdFaker(Func<int, int, int> next) : base(next, Kind)
    {
    }

    /// <summary>The default thread-safe non-deterministic faker (uses <see cref="RandomNumberGenerator" />).</summary>
    public static CoordinationIdFaker Default { get; } = new();

    /// <summary>Constructs a deterministic faker with the given seed.</summary>
    /// <param name="seed">The seed for the underlying <see cref="Random" />.</param>
    /// <returns>A deterministic faker.</returns>
    public static CoordinationIdFaker WithSeed(int seed)
    {
        return new CoordinationIdFaker(seed);
    }

    /// <inheritdoc cref="PersonIdFaker{TId}.Generate(DateOnly)" />
    // Declared here so that it competes with Generate(PartialBirthDate, IdGender?): C# picks from the most derived
    // class that has a fitting overload, and would otherwise read default or new(1985, 1, 31) as a partial date.
    public new CoordinationId Generate(DateOnly birthDate)
    {
        return base.Generate(birthDate);
    }

    /// <summary>Generates a number with the known parts of a birth date. No other method leaves a part out.</summary>
    /// <param name="birthDate">The birth date.</param>
    /// <param name="gender">The gender, or <see langword="null" /> for a random one.</param>
    /// <returns>The number.</returns>
    /// <exception cref="ArgumentException">
    ///     Only the year is known and it ends in 00, which a number has for an unknown year.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="gender" /> is not defined, or the year is before 1800 or after 2099.
    /// </exception>
    public CoordinationId Generate(PartialBirthDate birthDate, IdGender? gender = null)
    {
        if (birthDate.Precision == BirthDatePrecision.Year && birthDate.Year % SwedishIdParsing.YearsPerCentury == 0)
            throw new ArgumentException("A number cannot tell this year from an unknown one.", nameof(birthDate));

        var draft = Generator.Draw(birthDate.Earliest ?? StoredForUnknownYear, gender);
        return FromDraft(Generation.WithoutUnknownParts(draft, birthDate, Next));
    }
}
