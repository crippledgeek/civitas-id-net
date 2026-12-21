using Civitas.Id.Sweden.Core;
using JetBrains.Annotations;
using Microsoft.AspNetCore.OpenApi;

namespace Civitas.Id.Sweden.AspNetCore.OpenApi;

/// <summary>
/// OpenAPI configuration extensions for Civitas.Id.Sweden schema metadata.
/// </summary>
[PublicAPI]
public static class CivitasIdSwedenOpenApiOptionsExtensions
{
    /// <summary>
    /// Adds the <see cref="SwedishIdSchemaTransformer"/> to this OpenAPI
    /// document, enriching the schemas for <c>PersonalId</c>, <c>CoordinationId</c>,
    /// <c>PhysicalPersonId</c>, <c>OrganisationId</c>, and <c>SwedishOfficialId</c> with
    /// format, pattern, example, and description metadata, and the one for
    /// <c>PartialBirthDate</c> with the same except a format.
    /// </summary>
    /// <remarks>
    /// ASP.NET Core can document a route, query, header or form value as a plain string without this metadata, depending
    /// on the type and on how the value is bound.
    /// The schema of <c>PartialBirthDate</c> is written in place, as ASP.NET Core
    /// writes that of <c>DateOnly</c>, not in <c>components</c>. This wraps
    /// <see cref="OpenApiOptions.CreateSchemaReferenceId"/>: set your own before the call.
    /// For a <c>PartialBirthDate?</c> that is the whole request body or response, ASP.NET Core still writes
    /// "null or this schema", so a strict validator refuses null there, as it does for <c>int?</c>.
    /// The element of a list, an array or a dictionary of these types is written in place. Schema transformers that you
    /// add after this call see it; those added before it do not.
    /// </remarks>
    /// <param name="options">The OpenAPI options to extend.</param>
    /// <returns>The same <paramref name="options"/> for chaining.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="options"/> is <see langword="null"/>.
    /// </exception>
    public static OpenApiOptions AddCivitasIdSwedenSchemas(this OpenApiOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.AddSchemaTransformer<SwedishIdSchemaTransformer>();

        // For a nullable property, ASP.NET Core writes "null or the shared schema", of which only one may match. The
        // shared schema of PartialBirthDate would match null too, so it gets none and is written where it is used.
        var createReferenceId = options.CreateSchemaReferenceId;
        options.CreateSchemaReferenceId = type =>
            SwedishIdSchemaTransformer.WithoutNullable(type.Type) == typeof(PartialBirthDate)
                ? null
                : createReferenceId(type);
        return options;
    }
}
