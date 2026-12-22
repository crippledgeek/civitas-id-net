using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Data.Sqlite;

namespace Civitas.Id.Sweden.Dapper.Tests.Fixtures;

/// <summary>
///     An in-memory SQLite connection that keeps the last command Dapper created on it, so a test can inspect the
///     parameters Dapper actually sent.
/// </summary>
public sealed class RecordingConnection : DbConnection
{
    private readonly SqliteConnection _inner = new("Data Source=:memory:");

    /// <summary>The last command created on this connection, or <see langword="null" /> before the first.</summary>
    public DbCommand? LastCommand { get; private set; }

    [AllowNull]
    public override string ConnectionString
    {
        get => _inner.ConnectionString;
        set => _inner.ConnectionString = value;
    }

    public override string Database => _inner.Database;

    public override string DataSource => _inner.DataSource;

    public override string ServerVersion => _inner.ServerVersion;

    public override ConnectionState State => _inner.State;

    public override void ChangeDatabase(string databaseName) => _inner.ChangeDatabase(databaseName);

    public override void Close() => _inner.Close();

    public override void Open() => _inner.Open();

    protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) =>
        _inner.BeginTransaction(isolationLevel);

    protected override DbCommand CreateDbCommand() => LastCommand = _inner.CreateCommand();

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _inner.Dispose();
        }

        base.Dispose(disposing);
    }
}
