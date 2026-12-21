using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Fakers.Internal;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Internal;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Fakers;

/// <summary>
///     Algorithmic faker for Swedish organisationsnummer.
/// </summary>
/// <remarks>
///     <inheritdoc cref="IIdFaker{T}" />
/// </remarks>
[PublicAPI]
public sealed class OrganisationIdFaker : IOrganisationIdFaker
{
    /// <summary>How many values the six digits between the first three and the check digit have.</summary>
    private const int RemainderCount = 1_000_000;

    /// <summary>
    ///     The first three digits that the schema of Skatteverket's employer declaration (its type IDENTITET) allows
    ///     an organisation number. The parser accepts more, see <see cref="SwedishIdParsing" />.
    /// </summary>
    private static readonly int[] Prefixes =
    [
        .. Enumerable.Range(100, 900).Where(prefix =>
            prefix / 10 is >= 10 and <= 39 or >= 50 and <= 64 or 66 or 68 or >= 70 && prefix % 10 >= 2)
    ];

    private static readonly FrozenDictionary<OrganisationNumberSeries, int[]> PrefixesOfSeries = Prefixes
        .GroupBy(prefix => OrganisationId.SeriesOf(prefix.ToString(CultureInfo.InvariantCulture)))
        .Where(series => series.Key != OrganisationNumberSeries.Unknown)
        .ToFrozenDictionary(series => series.Key, series => series.ToArray());

    private readonly CoordinationIdFaker _coordinationIdFaker;
    private readonly Func<int, int, int> _next;
    private readonly PersonalIdFaker _personalIdFaker;

    /// <summary>
    ///     Constructs a faker backed by
    ///     <see cref="RandomNumberGenerator.GetInt32(int, int)" />
    ///     (cryptographically secure; thread-safe; non-deterministic).
    /// </summary>
    public OrganisationIdFaker()
    {
        _personalIdFaker = new PersonalIdFaker();
        _coordinationIdFaker = new CoordinationIdFaker();
        _next = RandomNumberGenerator.GetInt32;
    }

    /// <summary>Constructs a deterministic faker with the given <paramref name="seed" />.</summary>
    /// <param name="seed">The seed for the underlying <see cref="Random" />.</param>
    /// <remarks>The underlying <see cref="Random" /> instance is single-threaded — NOT safe for concurrent calls.</remarks>
    [SuppressMessage("Security", "CA5394:Do not use insecure randomness",
        Justification =
            "Seeded ctor is intentionally deterministic for test fixture reproducibility; not used for security-sensitive values.")]
    public OrganisationIdFaker(int seed) : this(new Random(seed))
    {
    }

    /// <summary>Constructs a faker backed by a caller-supplied <paramref name="random" />.</summary>
    /// <param name="random">The random source.</param>
    /// <exception cref="ArgumentNullException"><paramref name="random" /> is <see langword="null" />.</exception>
    [SuppressMessage("Security", "CA5394:Do not use insecure randomness",
        Justification = "Caller-injected Random is by design for deterministic test fixtures; not security-sensitive.")]
    public OrganisationIdFaker(Random random)
    {
        ArgumentNullException.ThrowIfNull(random);
        _next = random.Next;
        _personalIdFaker = new PersonalIdFaker(random);
        _coordinationIdFaker = new CoordinationIdFaker(random);
    }

    /// <summary>The default thread-safe non-deterministic faker (uses <see cref="RandomNumberGenerator" />).</summary>
    public static OrganisationIdFaker Default { get; } = new();

    /// <summary>The defects a legal person's number can have, in a stable order.</summary>
    internal IReadOnlyList<IdDefect> SupportedDefects { get; } = DefectCatalog.LegalPerson.Supported;

    /// <inheritdoc />
    public string CountryCode => "SE";

    /// <summary>Generates an organisation number or, equally often, a sole trader's person number.</summary>
    /// <returns>The number.</returns>
    public OrganisationId Generate()
    {
        return _next(0, 2) == 0 ? GenerateOrganisationNumber() : GeneratePersonNumber();
    }

    /// <summary>
    ///     Generates the number of a sole trader born on <paramref name="birthDate" />. Other organisation numbers have
    ///     no date.
    /// </summary>
    /// <inheritdoc />
    // Above the overloads that take an enum: a bare new(year, month, day) means a birth date.
    [OverloadResolutionPriority(1)]
    public OrganisationId Generate(DateOnly birthDate)
    {
        Generation.RequireAcceptedBirthYear(birthDate.Year, nameof(birthDate));
        return GeneratePersonNumber(faker => faker.Generate(birthDate));
    }

    /// <summary>Generates the number of a sole trader born on the given date.</summary>
    /// <inheritdoc />
    public OrganisationId Generate(int year, int month, int day)
    {
        return Generate(Generation.ParseBirthDateOrThrow(year, month, day));
    }

    /// <inheritdoc />
    public OrganisationId Generate(OrganisationNumberSeries series)
    {
        return PrefixesOfSeries.TryGetValue(series, out var prefixes)
            ? OrganisationId.FromValidated(DrawOrganisationNumber(prefixes).Render())
            : throw new ArgumentOutOfRangeException(nameof(series), series, "No digits belong to this series.");
    }

    /// <inheritdoc />
    public OrganisationId GenerateOrganisationNumber()
    {
        return OrganisationId.FromValidated(DrawOrganisationNumber(Prefixes).Render());
    }

    /// <inheritdoc />
    public OrganisationId GeneratePersonNumber()
    {
        return GeneratePersonNumber(faker => faker.Generate());
    }

    /// <summary>Constructs a deterministic faker with the given seed.</summary>
    /// <param name="seed">The seed for the underlying <see cref="Random" />.</param>
    /// <returns>A deterministic faker.</returns>
    public static OrganisationIdFaker WithSeed(int seed)
    {
        return new OrganisationIdFaker(seed);
    }

    /// <summary>Generates a legal person's number, valid or with a random defect.</summary>
    /// <param name="validity">Whether the number is valid.</param>
    /// <returns>The number in the form with 10 digits, or an invalid number made from that form.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="validity" /> is not defined.</exception>
    public GeneratedId Generate(IdValidity validity)
    {
        return validity.Match(
            () => new ValidGeneratedId(DrawOrganisationNumber(Prefixes)),
            () => Generate(DefectCatalog.LegalPerson.Pick(null, _next)));
    }

    /// <summary>Generates a legal person's number with one defect.</summary>
    /// <param name="defect">The rule to break.</param>
    /// <returns>The invalid number, made from the form with 10 digits.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="defect" /> is not defined, or only a person's number can have it; <see cref="IdDefect" />
    ///     says which.
    /// </exception>
    public InvalidGeneratedId Generate(IdDefect defect)
    {
        return DefectCatalog.LegalPerson.Corrupt(defect, DrawOrganisationNumber(Prefixes), _next);
    }

    /// <summary>The number of a person with a personnummer or a samordningsnummer, equally often.</summary>
    private OrganisationId GeneratePersonNumber(Func<IPersonIdFaker<PhysicalPersonId>, PhysicalPersonId> generate)
    {
        var twelve = generate(_next(0, 2) == 0 ? _personalIdFaker : _coordinationIdFaker).LongFormat();
        return OrganisationId.FromPhysicalPersonId(
            twelve[2..], int.Parse(twelve.AsSpan(0, 2), CultureInfo.InvariantCulture));
    }

    /// <summary>The digits stand where a person's number has year, month, day and serial.</summary>
    private IdDraft DrawOrganisationNumber(int[] prefixes)
    {
        var prefix = prefixes[_next(0, prefixes.Length)];
        var remainder = _next(0, RemainderCount);
        return new IdDraft
        {
            Century = null,
            Year = prefix / 10,
            Month = prefix % 10 * 10 + remainder / 100_000,
            Day = remainder / 1000 % 100,
            Serial = remainder % 1000
        };
    }
}
