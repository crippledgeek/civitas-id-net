using Civitas.Id.Sweden.Core;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Dapper;

/// <summary>
///     Dapper type handler for <see cref="OrganisationId" />. Variable width: legal-person rows store 10 ASCII
///     digits; Enskild firma rows store 12 (the full personnummer / samordningsnummer form that preserves century).
/// </summary>
/// <remarks>
///     <para>
///         Writes <see cref="OrganisationId.ToRoundTripString" />. For Enskild firma that is the
///         12-digit form, so the century is preserved and the value round-trips through
///         <see cref="OrganisationId.Parse(string)" />; the 10-digit <c>LongFormat()</c> drops
///         the century and cannot be re-parsed.
///         Decodes via <see cref="OrganisationId.Parse(string)" />, which accepts both
///         10-digit legal-person and 12-digit Enskild firma forms without branching.
///     </para>
///     <para>
///         Column width: must be at least <c>varchar(12)</c> to fit Enskild firma values.
///     </para>
///     <para>
///         The parameter shape is explained on <see cref="SwedishIdTypeHandler{TId}" />.
///     </para>
/// </remarks>
[PublicAPI]
public sealed class OrganisationIdHandler : SwedishIdTypeHandler<OrganisationId>
{
    /// <summary>Shared singleton instance; allocated once per process.</summary>
    public static readonly OrganisationIdHandler Default = new();

    private OrganisationIdHandler()
        : base(OrganisationId.Parse)
    {
    }
}
