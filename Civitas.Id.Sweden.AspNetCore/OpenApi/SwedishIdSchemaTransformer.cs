using System.Text.Json.Nodes;
using Civitas.Id.Sweden.Core;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Civitas.Id.Sweden.AspNetCore.OpenApi;

/// <summary>
/// Augments OpenAPI schemas for Civitas.Id.Sweden types with string format,
/// regex pattern, example value, and human-readable description for
/// <see cref="PersonalId"/>, <see cref="CoordinationId"/>,
/// <see cref="OrganisationId"/>, and the polymorphic
/// <see cref="PhysicalPersonId"/> and <see cref="SwedishOfficialId"/> base types.
/// </summary>
internal sealed class SwedishIdSchemaTransformer : IOpenApiSchemaTransformer
{
    // The structure the parser accepts, the same for every type (SwedishIdParsing.TryMatchSpan). Dates, check digits and
    // which centuries a type allows or requires are left to the parser. So is surrounding whitespace, which the parser
    // trims but a client should not send. [0-9], because \d also matches other scripts' digits in some regex engines,
    // and \-, because JavaScript's v flag, which the HTML pattern attribute uses, refuses a bare hyphen there.
    private const string Pattern = @"^(SE)?([0-9]{2})?[0-9]{6}[\-+]?[0-9]{4}$";

    // Person numbers from Skatteverket's published test sets.
    private const string PersonalIdExample = "189001019802";
    private const string CoordinationIdExample = "191401682396";

    // An aktiebolag's number, as in the organisationsnummer/meta test data.
    private const string OrganisationIdExample = "5560160680";

    private static readonly Dictionary<Type, IdDescription> Descriptions = new()
    {
        [typeof(PersonalId)] = new IdDescription(
            "personnummer", PersonalIdExample, "Swedish personal ID (personnummer)."),
        [typeof(CoordinationId)] = new IdDescription(
            "samordningsnummer", CoordinationIdExample, "Swedish coordination number (samordningsnummer)."),
        [typeof(PhysicalPersonId)] = new IdDescription(
            "swedish-person-id", PersonalIdExample,
            "Swedish person number, either a personnummer or a samordningsnummer."),
        [typeof(OrganisationId)] = new IdDescription(
            "organisationsnummer", OrganisationIdExample, "Swedish organisation number (organisationsnummer)."),
        [typeof(SwedishOfficialId)] = new IdDescription(
            "swedish-official-id", PersonalIdExample,
            "Swedish official ID — any of personnummer, samordningsnummer, or organisationsnummer.")
    };

    /// <summary>
    /// Inspects the JSON type bound to the schema and, if it matches one of
    /// the Civitas.Id.Sweden ID types, sets the schema's string format,
    /// pattern, example, and description.
    /// </summary>
    public Task TransformAsync(
        OpenApiSchema schema,
        OpenApiSchemaTransformerContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(schema);
        ArgumentNullException.ThrowIfNull(context);

        ApplyMetadata(schema, context.JsonTypeInfo.Type);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Applies the metadata to a schema. Exposed internally to support unit
    /// tests that exercise the per-type metadata without needing to construct
    /// an <see cref="OpenApiSchemaTransformerContext"/> (which has no public
    /// constructor in Microsoft.AspNetCore.OpenApi).
    /// </summary>
    internal static void ApplyMetadata(OpenApiSchema schema, Type type)
    {
        if (!Descriptions.TryGetValue(type, out var id)) return;

        schema.Type = JsonSchemaType.String;
        schema.Format = id.Format;
        schema.Pattern = Pattern;
        schema.Example = JsonValue.Create(id.Example);
        schema.Description = id.Description;
    }

    private sealed record IdDescription(string Format, string Example, string Description);
}
