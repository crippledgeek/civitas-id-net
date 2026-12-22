using Microsoft.Data.Sqlite;

namespace Civitas.Id.Sweden.Dapper.Tests.Fixtures;

/// <summary>
///     An open in-memory SQLite database, and the table, insert and select by id for each entity in
///     <c>TestEntities</c>.
/// </summary>
internal static class SqliteSchema
{
    /// <summary>A private in-memory database that lives until its connection closes.</summary>
    public const string InMemory = "Data Source=:memory:";

    public static readonly SqliteTable<Customer> Customers = new(
        "CREATE TABLE Customer (Id TEXT PRIMARY KEY, TaxpayerId TEXT NOT NULL, OptionalSecondaryId TEXT NULL);",
        "INSERT INTO Customer (Id, TaxpayerId, OptionalSecondaryId) VALUES (@Id, @TaxpayerId, @OptionalSecondaryId);",
        "SELECT * FROM Customer WHERE Id = @Id;");

    public static readonly SqliteTable<CoordinationHolder> CoordinationHolders = new(
        "CREATE TABLE CoordinationHolder (Id TEXT PRIMARY KEY, CoordId TEXT NOT NULL, OptionalCoord TEXT NULL);",
        "INSERT INTO CoordinationHolder (Id, CoordId, OptionalCoord) VALUES (@Id, @CoordId, @OptionalCoord);",
        "SELECT * FROM CoordinationHolder WHERE Id = @Id;");

    public static readonly SqliteTable<Company> Companies = new(
        "CREATE TABLE Company (Id TEXT PRIMARY KEY, OrgId TEXT NOT NULL, OptionalSubsidiaryOrgId TEXT NULL);",
        "INSERT INTO Company (Id, OrgId, OptionalSubsidiaryOrgId) VALUES (@Id, @OrgId, @OptionalSubsidiaryOrgId);",
        "SELECT * FROM Company WHERE Id = @Id;");

    /// <summary>A new in-memory database, open: it lives until the connection is disposed.</summary>
    public static SqliteConnection OpenInMemory()
    {
        var connection = new SqliteConnection(InMemory);
        connection.Open();
        return connection;
    }
}
