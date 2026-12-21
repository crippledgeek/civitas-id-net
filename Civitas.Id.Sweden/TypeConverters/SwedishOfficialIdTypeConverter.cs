using Civitas.Id.Sweden.Core;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.TypeConverters;

/// <summary>
///     Converts <see cref="SwedishOfficialId" /> values (any subtype) to and
///     from their canonical string form via
///     <see cref="SwedishOfficialId.ParseAny(string)" />.
/// </summary>
/// <remarks>
///     Writes <see cref="SwedishOfficialId.ToRoundTripString" />. A sole trader's (Enskild firma)
///     <see cref="OrganisationId" /> is written as the bearer's 12-digit number, so it reads back as that
///     person's <see cref="PersonalId" /> or <see cref="CoordinationId" />.
/// </remarks>
[PublicAPI]
public sealed class SwedishOfficialIdTypeConverter() : SwedishIdTypeConverter<SwedishOfficialId>(
    SwedishOfficialId.ParseAny);
