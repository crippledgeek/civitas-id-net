using Civitas.Id.Sweden.Errors;

namespace Civitas.Id.Sweden.Dapper.Tests.Handlers;

/// <summary>The first and the last accepted birth year. A number is never printed.</summary>
public class BirthYearLimitsTests
{
    [Test]
    public async Task PersonalId_YearsOutsideTheLimits_AreRejectedForTheirDate()
    {
        await BirthYearLimitsAssert
            .HoldsAsync(text => PersonalIdHandler.Default.Parse(text),
                [BirthYearCases.Personnummer], InvalidIdNumberReason.InvalidDate)
            .ConfigureAwait(false);
    }

    [Test]
    public async Task CoordinationId_YearsOutsideTheLimits_AreRejectedForTheirDate()
    {
        await BirthYearLimitsAssert
            .HoldsAsync(text => CoordinationIdHandler.Default.Parse(text),
                [BirthYearCases.Samordningsnummer], InvalidIdNumberReason.InvalidDate)
            .ConfigureAwait(false);
    }

    [Test]
    public async Task OrganisationId_YearsOutsideTheLimits_AreRejectedForTheirDate()
    {
        await BirthYearLimitsAssert
            .HoldsAsync(text => OrganisationIdHandler.Default.Parse(text),
                BirthYearCases.All, InvalidIdNumberReason.InvalidDate)
            .ConfigureAwait(false);
    }
}
