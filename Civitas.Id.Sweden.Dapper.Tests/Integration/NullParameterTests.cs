using System.Data;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Dapper.Tests.Fixtures;
using Dapper;

namespace Civitas.Id.Sweden.Dapper.Tests.Integration;

/// <summary>
///     A null ID property, sent by a real Dapper command: Dapper turns it into <see cref="DBNull" /> before calling the
///     handler, and the parameter must still go out as an AnsiString of size 12.
/// </summary>
public class NullParameterTests
{
    [Before(Class)]
    public static void RegisterHandlers() => CivitasIdSwedenDapperSetup.Register();

    public static IEnumerable<Func<NullId>> ParametersWithANullId()
    {
        yield return static () => new NullId(nameof(PersonalId), new { Id = (PersonalId?)null });
        yield return static () => new NullId(nameof(CoordinationId), new { Id = (CoordinationId?)null });
        yield return static () => new NullId(nameof(OrganisationId), new { Id = (OrganisationId?)null });
    }

    /// <summary>Command parameters whose <c>Id</c> is a null ID of the named type.</summary>
    public sealed record NullId(string Type, object Parameters)
    {
        /// <inheritdoc />
        public override string ToString() => Type;
    }

    [Test]
    [MethodDataSource(nameof(ParametersWithANullId))]
    public async Task Execute_ANullId_SendsATypedNull(NullId given)
    {
        ArgumentNullException.ThrowIfNull(given);
        var connection = new RecordingConnection();
        await using var connectionDisposal = connection.ConfigureAwait(false);
        await connection.ExecuteAsync("SELECT @Id;", given.Parameters).ConfigureAwait(false);

        var sent = connection.LastCommand!.Parameters[0];

        await Assert.That(sent.Value).IsEqualTo(DBNull.Value);
        await Assert.That(sent.DbType).IsEqualTo(DbType.AnsiString);
        await Assert.That(sent.Size).IsEqualTo(12);
    }
}
