using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Core;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Json;

/// <summary>
/// Source-generated <see cref="JsonSerializerContext"/> for AOT-friendly
/// serialization of Civitas.Id.Sweden ID types.
/// </summary>
/// <remarks>
/// Use it only on <see cref="System.Text.Json.JsonSerializerOptions"/> that also have the converters, added with
/// <see cref="Converters.CivitasIdSwedenJsonConverters.Add"/>; chain it with
/// <c>options.TypeInfoResolverChain.Add(CivitasIdSwedenJsonContext.Default)</c>. Without them, an ID is written as
/// an object that does not contain the number.
/// </remarks>
[JsonSerializable(typeof(PersonalId))]
[JsonSerializable(typeof(CoordinationId))]
[JsonSerializable(typeof(OrganisationId))]
[JsonSerializable(typeof(SwedishOfficialId))]
[PublicAPI]
public partial class CivitasIdSwedenJsonContext : JsonSerializerContext;
