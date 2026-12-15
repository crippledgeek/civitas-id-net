using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Core;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Json;

/// <summary>
/// Source-generated <see cref="JsonSerializerContext"/> for AOT-friendly
/// serialization of Civitas.Id.Sweden ID types.
/// </summary>
/// <remarks>
/// Needed only to serialize an ID on its own, outside a type that a context of yours covers. It writes persons in
/// <see cref="Format.PnrFormat.LongFormat"/>. For another format, chain it with
/// <c>options.TypeInfoResolverChain.Add(CivitasIdSwedenJsonContext.Default)</c> onto options that have the converters
/// <see cref="Converters.CivitasIdSwedenJsonConverters.Add"/> adds.
/// </remarks>
[JsonSerializable(typeof(PersonalId))]
[JsonSerializable(typeof(CoordinationId))]
[JsonSerializable(typeof(PhysicalPersonId))]
[JsonSerializable(typeof(OrganisationId))]
[JsonSerializable(typeof(SwedishOfficialId))]
[PublicAPI]
public partial class CivitasIdSwedenJsonContext : JsonSerializerContext;
