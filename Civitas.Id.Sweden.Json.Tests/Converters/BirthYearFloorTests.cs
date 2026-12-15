using System.Text.Json;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Json.Converters;

namespace Civitas.Id.Sweden.Json.Tests.Converters;

/// <summary>The first accepted birth year. A number is never printed.</summary>
public class BirthYearFloorTests
{
    private static Func<string, object?> Reading<T>(JsonConverter<T> converter)
        where T : SwedishOfficialId
    {
        var options = new JsonSerializerOptions { Converters = { converter } };
        return text => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(text), options);
    }

    [Test]
    public async Task PersonalId_EarlyYears_AreRejectedAsAWrongCheckDigitIs()
    {
        await BirthYearFloorAssert
            .HoldsAsync(Reading(new PersonalIdJsonConverter()), [BirthYearCases.Personnummer])
            .ConfigureAwait(false);
    }

    [Test]
    public async Task CoordinationId_EarlyYears_AreRejectedAsAWrongCheckDigitIs()
    {
        await BirthYearFloorAssert
            .HoldsAsync(Reading(new CoordinationIdJsonConverter()), [BirthYearCases.Samordningsnummer])
            .ConfigureAwait(false);
    }

    [Test]
    public async Task PhysicalPersonId_EarlyYears_AreRejectedAsAWrongCheckDigitIs()
    {
        await BirthYearFloorAssert
            .HoldsAsync(Reading(new PhysicalPersonIdJsonConverter()), BirthYearCases.All)
            .ConfigureAwait(false);
    }

    [Test]
    public async Task SwedishOfficialId_EarlyYears_AreRejectedAsAWrongCheckDigitIs()
    {
        await BirthYearFloorAssert
            .HoldsAsync(Reading(new SwedishOfficialIdJsonConverter()), BirthYearCases.All)
            .ConfigureAwait(false);
    }

    [Test]
    public async Task OrganisationId_EarlyYears_AreRejectedAsAWrongCheckDigitIs()
    {
        await BirthYearFloorAssert
            .HoldsAsync(Reading(new OrganisationIdJsonConverter()), BirthYearCases.All)
            .ConfigureAwait(false);
    }
}
