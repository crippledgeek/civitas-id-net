using Civitas.Id.Sweden.Core;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.DataAnnotations;

/// <summary>
///     Validates that a value is a Swedish <see cref="PersonalId" /> (personnummer).
///     Accepts both <see cref="string" /> and <see cref="PersonalId" /> values;
///     <see langword="null" /> passes.
/// </summary>
[PublicAPI]
public sealed class ValidPersonalIdAttribute() : SwedishIdValidationAttribute<PersonalId>(
    "The {0} field is not a valid Swedish personnummer.",
    PersonalId.IsValid);
