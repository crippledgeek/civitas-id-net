using System.ComponentModel;
using Civitas.Id.Sweden.Core;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.TypeConverters;

/// <summary>
///     Converts <see cref="OrganisationId" /> values to and from their canonical
///     string form for use with <see cref="TypeDescriptor" />-driven scenarios
///     (IConfiguration, designer host, third-party serializers).
/// </summary>
/// <remarks>
///     Writes <see cref="OrganisationId.ToRoundTripString" />: the 10-digit number for a legal person and
///     the bearer's 12-digit number for a sole trader (Enskild firma), whose 10-digit form drops the century
///     and cannot be read back.
/// </remarks>
[PublicAPI]
public sealed class OrganisationIdTypeConverter() : SwedishIdTypeConverter<OrganisationId>(OrganisationId.Parse);
