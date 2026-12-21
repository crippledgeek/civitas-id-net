using System.ComponentModel;
using Civitas.Id.Sweden.Core;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.TypeConverters;

/// <summary>
///     Converts <see cref="CoordinationId" /> values to and from their canonical
///     12-digit string form for use with <see cref="TypeDescriptor" />-driven
///     scenarios (IConfiguration, designer host, third-party serializers).
/// </summary>
[PublicAPI]
public sealed class CoordinationIdTypeConverter() : SwedishIdTypeConverter<CoordinationId>(CoordinationId.Parse);
