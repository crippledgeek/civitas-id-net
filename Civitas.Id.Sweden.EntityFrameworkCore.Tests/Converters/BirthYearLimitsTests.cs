using Civitas.Id.Sweden.Errors;

namespace Civitas.Id.Sweden.EntityFrameworkCore.Tests.Converters;

/// <summary>The first and the last accepted birth year. A number is never printed.</summary>
public class BirthYearLimitsTests
{
    [Test]
    public async Task PersonalId_YearsOutsideTheLimits_AreRejectedForTheirDate()
    {
        await BirthYearLimitsAssert
            .HoldsAsync(new PersonalIdConverter().ConvertFromProvider,
                [BirthYearCases.Personnummer], InvalidIdNumberReason.InvalidDate)
            .ConfigureAwait(false);
    }

    [Test]
    public async Task CoordinationId_YearsOutsideTheLimits_AreRejectedForTheirDate()
    {
        await BirthYearLimitsAssert
            .HoldsAsync(new CoordinationIdConverter().ConvertFromProvider,
                [BirthYearCases.Samordningsnummer], InvalidIdNumberReason.InvalidDate)
            .ConfigureAwait(false);
    }

    [Test]
    public async Task OrganisationId_YearsOutsideTheLimits_AreRejectedForTheirDate()
    {
        await BirthYearLimitsAssert
            .HoldsAsync(new OrganisationIdConverter().ConvertFromProvider,
                BirthYearCases.All, InvalidIdNumberReason.InvalidDate)
            .ConfigureAwait(false);
    }
}
