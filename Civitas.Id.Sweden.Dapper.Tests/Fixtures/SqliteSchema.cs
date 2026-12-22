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

    public const string CreateCustomer =
        "CREATE TABLE Customer (Id TEXT PRIMARY KEY, TaxpayerId TEXT NOT NULL, OptionalSecondaryId TEXT NULL);";

    public const string InsertCustomer =
        "INSERT INTO Customer (Id, TaxpayerId, OptionalSecondaryId) VALUES (@Id, @TaxpayerId, @OptionalSecondaryId);";

    public const string SelectCustomerById = "SELECT * FROM Customer WHERE Id = @Id;";

    public const string CreateCoordinationHolder =
        "CREATE TABLE CoordinationHolder (Id TEXT PRIMARY KEY, CoordId TEXT NOT NULL, OptionalCoord TEXT NULL);";

    public const string InsertCoordinationHolder =
        "INSERT INTO CoordinationHolder (Id, CoordId, OptionalCoord) VALUES (@Id, @CoordId, @OptionalCoord);";

    public const string SelectCoordinationHolderById = "SELECT * FROM CoordinationHolder WHERE Id = @Id;";

    public const string CreateCompany =
        "CREATE TABLE Company (Id TEXT PRIMARY KEY, OrgId TEXT NOT NULL, OptionalSubsidiaryOrgId TEXT NULL);";

    public const string InsertCompany =
        "INSERT INTO Company (Id, OrgId, OptionalSubsidiaryOrgId) VALUES (@Id, @OrgId, @OptionalSubsidiaryOrgId);";

    public const string SelectCompanyById = "SELECT * FROM Company WHERE Id = @Id;";

    /// <summary>A new in-memory database, open: it lives until the connection is disposed.</summary>
    public static SqliteConnection OpenInMemory()
    {
        var connection = new SqliteConnection(InMemory);
        connection.Open();
        return connection;
    }
}
