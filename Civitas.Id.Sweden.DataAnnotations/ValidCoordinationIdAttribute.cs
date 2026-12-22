using Civitas.Id.Sweden.Core;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.DataAnnotations;

/// <summary>
///     Validates that a value is a Swedish <see cref="CoordinationId" /> (samordningsnummer).
///     Accepts both <see cref="string" /> and <see cref="CoordinationId" /> values;
///     <see langword="null" /> passes.
/// </summary>
[PublicAPI]
public sealed class ValidCoordinationIdAttribute() : SwedishIdValidationAttribute<CoordinationId>(
    "The {0} field is not a valid Swedish samordningsnummer.",
    CoordinationId.IsValid);
