using System.Text.Json;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Converters;

namespace Civitas.Id.Sweden.Json.Tests.Converters;

/// <summary>Numbers whose birth date lacks a part are written and read back. A number is never printed.</summary>
public class UnknownBirthDatePartsTests
{
    [Test]
    public async Task CoordinationId_ReadsBackEqual()
    {
        await RoundTripAssert.HoldsAsync(UnknownBirthDateParts.People, Through<CoordinationId>()).ConfigureAwait(false);
    }

    [Test]
    public async Task SoleTrader_ReadsBackEqual()
    {
        await RoundTripAssert.HoldsAsync(UnknownBirthDateParts.SoleTraders, Through<OrganisationId>()).ConfigureAwait(false);
    }

    [Test]
    public async Task SwedishOfficialId_ReadsBackEqual()
    {
        await RoundTripAssert.HoldsAsync(UnknownBirthDateParts.People, Through<SwedishOfficialId>()).ConfigureAwait(false);
    }

    private static Func<T, object?> Through<T>() where T : SwedishOfficialId
    {
        var options = new JsonSerializerOptions();
        CivitasIdSwedenJsonConverters.Add(options.Converters, PnrFormat.LongFormat);
        return id => JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(id, options), options);
    }
}
