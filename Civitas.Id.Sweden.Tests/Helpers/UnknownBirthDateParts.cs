using Civitas.Id.Sweden.Core;

namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>
///     Samordningsnummer whose birth date lacks its day, its month and day, or all of it. A number is never printed.
/// </summary>
internal static class UnknownBirthDateParts
{
    private const int February = 2;

    /// <summary>One person of each kind. Those with a birth year have that of <see cref="GeneratedNumbers.Centenary" />.</summary>
    public static readonly IReadOnlyList<CoordinationId> People =
    [
        GeneratedNumbers.CoordinationPerson(PartialBirthDate.OfYearMonth(GeneratedNumbers.Centenary.Year, February)),
        GeneratedNumbers.CoordinationPerson(PartialBirthDate.OfYear(GeneratedNumbers.Centenary.Year)),
        GeneratedNumbers.CoordinationPerson(PartialBirthDate.Unknown)
    ];

    /// <summary>The same people as sole traders.</summary>
    public static readonly IReadOnlyList<OrganisationId> SoleTraders = [.. People.Select(person => person.ToOrganisationId())];
}
