using Civitas.Id.Sweden.Core;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Dapper;

/// <summary>
///     Dapper type handler for <see cref="PersonalId" />: writes its 12-digit long format, stored as
///     <c>varchar(12)</c> on SQL Server / Postgres / MySQL and <c>TEXT</c> on SQLite, and reads it with
///     <see cref="PersonalId.Parse(string)" />.
/// </summary>
/// <remarks>The parameter shape is explained on <see cref="SwedishIdTypeHandler{TId}" />.</remarks>
[PublicAPI]
public sealed class PersonalIdHandler : SwedishIdTypeHandler<PersonalId>
{
    /// <summary>Shared singleton instance; allocated once per process.</summary>
    public static readonly PersonalIdHandler Default = new();

    private PersonalIdHandler()
        : base(PersonalId.Parse)
    {
    }
}
