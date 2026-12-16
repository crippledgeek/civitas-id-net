using System.Text.Json;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Json.Converters;

namespace Civitas.Id.Sweden.Json.Tests.Converters;

/// <summary>The first and the last accepted birth year. A number is never printed.</summary>
public class BirthYearLimitsTests
{
    private static Func<string, object?> Reading<T>(JsonConverter<T> converter)
        where T : SwedishOfficialId
    {
        var options = new JsonSerializerOptions { Converters = { converter } };
        return text => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(text), options);
    }

    [Test]
    public async Task PersonalId_YearsOutsideTheLimits_AreRejectedForTheirDate()
    {
        await BirthYearLimitsAssert
            .HoldsAsync(Reading(new PersonalIdJsonConverter()),
                [BirthYearCases.Personnummer], InvalidIdNumberReason.InvalidDate)
            .ConfigureAwait(false);
    }

    [Test]
    public async Task CoordinationId_YearsOutsideTheLimits_AreRejectedForTheirDate()
    {
        await BirthYearLimitsAssert
            .HoldsAsync(Reading(new CoordinationIdJsonConverter()),
                [BirthYearCases.Samordningsnummer], InvalidIdNumberReason.InvalidDate)
            .ConfigureAwait(false);
    }

    [Test]
    public async Task PhysicalPersonId_YearsOutsideTheLimits_AreOfNoType()
    {
        await BirthYearLimitsAssert
            .HoldsAsync(Reading(new PhysicalPersonIdJsonConverter()),
                BirthYearCases.All, InvalidIdNumberReason.UnsupportedIdType)
            .ConfigureAwait(false);
    }

    [Test]
    public async Task SwedishOfficialId_YearsOutsideTheLimits_AreOfNoType()
    {
        await BirthYearLimitsAssert
            .HoldsAsync(Reading(new SwedishOfficialIdJsonConverter()),
                BirthYearCases.All, InvalidIdNumberReason.UnsupportedIdType)
            .ConfigureAwait(false);
    }

    [Test]
    public async Task OrganisationId_YearsOutsideTheLimits_AreRejectedForTheirDate()
    {
        await BirthYearLimitsAssert
            .HoldsAsync(Reading(new OrganisationIdJsonConverter()),
                BirthYearCases.All, InvalidIdNumberReason.InvalidDate)
            .ConfigureAwait(false);
    }
}
