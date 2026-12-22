using Civitas.Id.Sweden.Core;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Dapper;

/// <summary>
///     Dapper type handler for <see cref="CoordinationId" />: writes its 12-digit long format
///     (<c>YYYYMM(DD+60)NNNN</c> per Skatteverket's samordningsnummer rules) and reads it with
///     <see cref="CoordinationId.Parse(string)" />.
/// </summary>
/// <remarks>The parameter shape is explained on <see cref="SwedishIdTypeHandler{TId}" />.</remarks>
[PublicAPI]
public sealed class CoordinationIdHandler : SwedishIdTypeHandler<CoordinationId>
{
    /// <summary>Shared singleton instance; allocated once per process.</summary>
    public static readonly CoordinationIdHandler Default = new();

    private CoordinationIdHandler()
        : base(CoordinationId.Parse)
    {
    }
}
