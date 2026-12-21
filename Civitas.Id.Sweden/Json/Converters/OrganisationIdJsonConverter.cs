using Civitas.Id.Sweden.Core;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Json.Converters;

/// <summary>
/// Serializes and deserializes <see cref="OrganisationId"/> values as
/// <see cref="OrganisationId.ToRoundTripString"/>: the 10-digit number for a legal person,
/// the bearer's 12-digit personnummer or samordningsnummer for a sole trader (Enskild firma).
/// </summary>
[PublicAPI]
public sealed class OrganisationIdJsonConverter()
    : SwedishIdJsonConverter<OrganisationId>(OrganisationId.Parse, static id => id.ToRoundTripString());
