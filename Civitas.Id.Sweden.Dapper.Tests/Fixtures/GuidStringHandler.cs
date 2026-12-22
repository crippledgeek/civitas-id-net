using System.Data;
using Dapper;

namespace Civitas.Id.Sweden.Dapper.Tests.Fixtures;

/// <summary>
///     Stores a <see cref="Guid" /> as text: SQLite has no Guid type, and Dapper has no Guid-to-string conversion of its
///     own, so the tests' Guid keys need this to round-trip.
/// </summary>
public sealed class GuidStringHandler : SqlMapper.TypeHandler<Guid>
{
    public override Guid Parse(object value) => Guid.Parse((string)value);

    public override void SetValue(IDbDataParameter parameter, Guid value)
    {
        ArgumentNullException.ThrowIfNull(parameter);
        parameter.DbType = DbType.String;
        parameter.Value = value.ToString();
    }
}
