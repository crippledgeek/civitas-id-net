using System.Runtime.CompilerServices;
using Civitas.Id.Sweden.Json.Converters;

// The converters moved to Civitas.Id.Sweden in 2.0; this is the only one of them that 1.x had.
[assembly: TypeForwardedTo(typeof(OrganisationIdJsonConverter))]
