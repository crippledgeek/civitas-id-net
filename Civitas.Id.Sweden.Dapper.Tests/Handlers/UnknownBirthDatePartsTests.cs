using Civitas.Id.Sweden.Core;
using Microsoft.Data.Sqlite;

namespace Civitas.Id.Sweden.Dapper.Tests.Handlers;

/// <summary>Numbers whose birth date lacks a part are written and read back. A number is never printed.</summary>
public class UnknownBirthDatePartsTests
{
    [Test]
    public async Task CoordinationId_ReadsBackEqual()
    {
        await RoundTripAssert.HoldsAsync(UnknownBirthDateParts.People, Through(CoordinationIdHandler.Default))
            .ConfigureAwait(false);
    }

    [Test]
    public async Task SoleTrader_ReadsBackEqual()
    {
        await RoundTripAssert.HoldsAsync(UnknownBirthDateParts.SoleTraders, Through(OrganisationIdHandler.Default))
            .ConfigureAwait(false);
    }

    private static Func<TId, object?> Through<TId>(SwedishIdTypeHandler<TId> handler)
        where TId : SwedishOfficialId => id =>
    {
        var parameter = new SqliteParameter();
        handler.SetValue(parameter, id);
        return handler.Parse(parameter.Value!);
    };
}
