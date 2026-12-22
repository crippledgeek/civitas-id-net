using Civitas.Id.Sweden.Core;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.DataAnnotations;

/// <summary>
///     Validates that a value is a Swedish <see cref="OrganisationId" /> (organisationsnummer).
///     Accepts both <see cref="string" /> and <see cref="OrganisationId" /> values;
///     <see langword="null" /> passes.
/// </summary>
/// <remarks>
///     <para>
///         A 12-digit personnummer or samordningsnummer string also passes: a sole trader (enskild firma) is
///         identified by the bearer's own number. Use <see cref="ValidPersonalIdAttribute" /> or
///         <see cref="ValidCoordinationIdAttribute" /> to accept only a person's number.
///     </para>
/// </remarks>
[PublicAPI]
public sealed class ValidOrganisationIdAttribute() : SwedishIdValidationAttribute<OrganisationId>(
    "The {0} field is not a valid Swedish organisationsnummer.",
    OrganisationId.IsValid);
