using Civitas.Id.Sweden.Core;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.DataAnnotations;

/// <summary>
///     Validates that a value is a Swedish official ID of any kind — personnummer,
///     samordningsnummer, or organisationsnummer. Accepts both <see cref="string" />
///     and <see cref="SwedishOfficialId" /> values; <see langword="null" /> passes.
/// </summary>
[PublicAPI]
public sealed class ValidSwedishOfficialIdAttribute() : SwedishIdValidationAttribute<SwedishOfficialId>(
    "The {0} field is not a valid Swedish official ID.",
    SwedishOfficialId.IsValid);
