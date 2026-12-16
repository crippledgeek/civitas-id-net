using System.ComponentModel.DataAnnotations;

namespace Civitas.Id.Sweden.DataAnnotations.Tests;

/// <summary>The first and the last accepted birth year. A number is never printed.</summary>
public class BirthYearLimitsTests
{
    private static async Task AssertLimitsAsync(ValidationAttribute sut, IReadOnlyList<BirthYearCases> kinds)
    {
        var context = new ValidationContext(new object());
        foreach (var cases in kinds)
        {
            foreach (var text in cases.Accepted)
                await Assert.That(sut.GetValidationResult(text, context) is null).IsTrue();

            var rejection = sut.GetValidationResult(cases.WithWrongCheckDigit, context);
            await Assert.That(rejection is null).IsFalse();
            foreach (var text in cases.Rejected)
                await Assert.That(sut.GetValidationResult(text, context)?.ErrorMessage == rejection!.ErrorMessage).IsTrue();
        }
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
