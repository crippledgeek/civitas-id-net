using System.Data;
using Civitas.Id.Sweden.Core;
using Dapper;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Dapper;

/// <summary>
///     Dapper <see cref="SqlMapper.TypeHandler{T}"/> mapping <see cref="OrganisationId"/>
///     to a canonical string form. Variable-width: legal-person rows store 10 ASCII
///     digit characters; Enskild firma rows store 12 ASCII digit characters (the full
///     personnummer / samordningsnummer form that preserves century).
/// </summary>
/// <remarks>
///     <para>
///         Writes <see cref="OrganisationId.ToRoundTripString"/>. For Enskild firma that is the
///         12-digit form, so the century is preserved and the value round-trips through
///         <see cref="OrganisationId.Parse(string)"/>; the 10-digit <c>LongFormat()</c> drops
///         the century and cannot be re-parsed.
///         Decodes via <see cref="OrganisationId.Parse(string)"/>, which accepts both
///         10-digit legal-person and 12-digit Enskild firma forms without branching.
///     </para>
///     <para>
///         Column width: must be at least <c>varchar(12)</c> to fit Enskild firma values.
///     </para>
///     <para>
///         See <see cref="PersonalIdHandler"/> for the parameter-shape rationale.
///     </para>
/// </remarks>
[PublicAPI]
public sealed class OrganisationIdHandler : SqlMapper.TypeHandler<OrganisationId>
{
    /// <summary>Shared singleton instance.</summary>
    public static readonly OrganisationIdHandler Default = new();

    private OrganisationIdHandler() { }

    /// <inheritdoc cref="PersonalIdHandler.SetValue"/>
    public override void SetValue(IDbDataParameter parameter, OrganisationId? value)
    {
        ArgumentNullException.ThrowIfNull(parameter);
        // Type the parameter unconditionally; see PersonalIdHandler.SetValue rationale.
        parameter.DbType = DbType.AnsiString;
        parameter.Size = 12;
        parameter.Value = value is null ? DBNull.Value : value.ToRoundTripString();
    }

    /// <inheritdoc cref="PersonalIdHandler.Parse"/>
    // ReSharper disable once ReturnTypeCanBeNotNullable
    public override OrganisationId? Parse(object value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (value is not string s)
        {
            throw new DataException(
                $"Cannot convert {value.GetType().FullName} to {nameof(OrganisationId)}.");
        }
        return OrganisationId.Parse(s);
    }
}
