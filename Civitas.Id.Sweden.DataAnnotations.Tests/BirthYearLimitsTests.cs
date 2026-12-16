using System.ComponentModel.DataAnnotations;

namespace Civitas.Id.Sweden.DataAnnotations.Tests;

/// <summary>The first and the last accepted birth year. A number is never printed.</summary>
public class BirthYearLimitsTests
{
    private static async Task AssertLimitsAsync(ValidationAttribute sut, IReadOnlyList<BirthYearCases> kinds)
    {
        var context = new ValidationContext(new object());
        var accepted = kinds.SelectMany(cases => cases.Accepted)
            .Select(text => sut.GetValidationResult(text, context));
        var rejected = kinds.SelectMany(cases => cases.Rejected.Append(cases.WithWrongCheckDigit))
            .Select(text => sut.GetValidationResult(text, context)).ToList();

        await Assert.That(accepted.IndexesWhere(result => result is not null)).IsEmpty();
        await Assert.That(rejected.IndexesWhere(result => result is null)).IsEmpty();
        await Assert.That(rejected.Select(result => result?.ErrorMessage).Distinct().Count()).IsEqualTo(1);
    }

    [Test]
    public async Task PersonalId_YearsOutsideTheLimits_AreRejectedAsAWrongCheckDigitIs()
    {
        await AssertLimitsAsync(new ValidPersonalIdAttribute(), [BirthYearCases.Personnummer]).ConfigureAwait(false);
    }

    [Test]
    public async Task CoordinationId_YearsOutsideTheLimits_AreRejectedAsAWrongCheckDigitIs()
    {
        await AssertLimitsAsync(new ValidCoordinationIdAttribute(), [BirthYearCases.Samordningsnummer]).ConfigureAwait(false);
    }

    [Test]
    public async Task OrganisationId_YearsOutsideTheLimits_AreRejectedAsAWrongCheckDigitIs()
    {
        await AssertLimitsAsync(new ValidOrganisationIdAttribute(), BirthYearCases.All).ConfigureAwait(false);
    }

    [Test]
    public async Task SwedishOfficialId_YearsOutsideTheLimits_AreRejectedAsAWrongCheckDigitIs()
    {
        await AssertLimitsAsync(new ValidSwedishOfficialIdAttribute(), BirthYearCases.All).ConfigureAwait(false);
    }
}
