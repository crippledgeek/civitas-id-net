using Microsoft.Data.Sqlite;

namespace Civitas.Id.Sweden.Dapper.Tests.Handlers;

/// <summary>Numbers whose birth date lacks a part are written and read back. A number is never printed.</summary>
public class UnknownBirthDatePartsTests
{
    [Test]
    public async Task CoordinationId_ReadsBackEqual()
    {
        await RoundTripAssert.HoldsAsync(UnknownBirthDateParts.People, id =>
        {
            var parameter = new SqliteParameter();
            CoordinationIdHandler.Default.SetValue(parameter, id);
            return CoordinationIdHandler.Default.Parse(parameter.Value!);
        }).ConfigureAwait(false);
    }

    [Test]
    public async Task SoleTrader_ReadsBackEqual()
    {
        await RoundTripAssert.HoldsAsync(UnknownBirthDateParts.SoleTraders, id =>
        {
            var parameter = new SqliteParameter();
            OrganisationIdHandler.Default.SetValue(parameter, id);
            return OrganisationIdHandler.Default.Parse(parameter.Value!);
        }).ConfigureAwait(false);
    }
}
