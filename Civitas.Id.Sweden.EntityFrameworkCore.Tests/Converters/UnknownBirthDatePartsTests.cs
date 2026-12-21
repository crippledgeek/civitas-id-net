namespace Civitas.Id.Sweden.EntityFrameworkCore.Tests.Converters;

/// <summary>Numbers whose birth date lacks a part are written and read back. A number is never printed.</summary>
public class UnknownBirthDatePartsTests
{
    [Test]
    public async Task CoordinationId_ReadsBackEqual()
    {
        await RoundTripAssert.HoldsAsync(UnknownBirthDateParts.People, id =>
        {
            var sut = new CoordinationIdConverter();
            return sut.ConvertFromProvider(sut.ConvertToProvider(id));
        }).ConfigureAwait(false);
    }

    [Test]
    public async Task SoleTrader_ReadsBackEqual()
    {
        await RoundTripAssert.HoldsAsync(UnknownBirthDateParts.SoleTraders, id =>
        {
            var sut = new OrganisationIdConverter();
            return sut.ConvertFromProvider(sut.ConvertToProvider(id));
        }).ConfigureAwait(false);
    }
}
