using Dapper;
using Microsoft.Data.Sqlite;

namespace Civitas.Id.Sweden.Dapper.Tests.Fixtures;

/// <summary>The table of one entity in <c>TestEntities</c>: how it is created, a row inserted, and a row selected by its id.</summary>
/// <param name="Create">The statement that creates the table.</param>
/// <param name="Insert">The statement that inserts a row, with a parameter for each column.</param>
/// <param name="SelectById">The statement that selects the row whose <c>Id</c> is the parameter <c>@Id</c>.</param>
internal sealed record SqliteTable<T>(string Create, string Insert, string SelectById)
    where T : ITestEntity
{
    /// <summary>A new in-memory database that holds this table, empty and open.</summary>
    public async Task<SqliteConnection> CreateAsync()
    {
        var connection = SqliteSchema.OpenInMemory();
        try
        {
            await connection.ExecuteAsync(Create).ConfigureAwait(false);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    /// <summary>Writes <paramref name="row" /> to a new database and reads back the row with its id.</summary>
    public async Task<T> RoundTripAsync(T row)
    {
        var connection = await CreateAsync().ConfigureAwait(false);
        await using var disposal = connection.ConfigureAwait(false);
        await connection.ExecuteAsync(Insert, row).ConfigureAwait(false);
        return await connection.QueryFirstAsync<T>(SelectById, new { row.Id }).ConfigureAwait(false);
    }
}
