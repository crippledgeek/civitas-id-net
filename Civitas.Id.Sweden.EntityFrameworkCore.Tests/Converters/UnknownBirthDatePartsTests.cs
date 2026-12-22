using Civitas.Id.Sweden.Core;

namespace Civitas.Id.Sweden.EntityFrameworkCore.Tests.Converters;

/// <summary>Numbers whose birth date lacks a part are written and read back. A number is never printed.</summary>
public class UnknownBirthDatePartsTests
{
    [Test]
    public async Task CoordinationId_ReadsBackEqual()
    {
        await RoundTripAssert.HoldsAsync(UnknownBirthDateParts.People, Through(new CoordinationIdConverter()))
            .ConfigureAwait(false);
    }

    [Test]
    public async Task SoleTrader_ReadsBackEqual()
    {
        await RoundTripAssert.HoldsAsync(UnknownBirthDateParts.SoleTraders, Through(new OrganisationIdConverter()))
            .ConfigureAwait(false);
    }

    private static Func<TId, object?> Through<TId>(SwedishIdValueConverter<TId> converter)
        where TId : SwedishOfficialId => id => converter.ConvertFromProvider(converter.ConvertToProvider(id));
}
