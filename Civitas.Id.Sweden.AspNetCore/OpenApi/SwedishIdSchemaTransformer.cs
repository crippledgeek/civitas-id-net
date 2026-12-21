using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using Civitas.Id.Sweden.Core;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace Civitas.Id.Sweden.AspNetCore.OpenApi;

/// <summary>
/// Augments OpenAPI schemas for Civitas.Id.Sweden types with type, string format,
/// regex pattern, example value, and human-readable description for
/// <see cref="PersonalId"/>, <see cref="CoordinationId"/>,
/// <see cref="OrganisationId"/>, the polymorphic
/// <see cref="PhysicalPersonId"/> and <see cref="SwedishOfficialId"/> base types,
/// and <see cref="PartialBirthDate"/>.
/// </summary>
internal sealed class SwedishIdSchemaTransformer : IOpenApiSchemaTransformer
{
    // The structure the parser accepts, the same for every type (SwedishIdParsing.TryMatchSpan). Dates, check digits and
    // which centuries a type allows or requires are left to the parser. So is surrounding whitespace, which the parser
    // trims but a client should not send. [0-9], because \d also matches other scripts' digits in some regex engines,
    // and \-, because JavaScript's v flag, which the HTML pattern attribute uses, refuses a bare hyphen there.
    private const string IdPattern = @"^([0-9]{2})?[0-9]{6}[\-+]?[0-9]{4}$";

    // The three forms PartialBirthDateJsonConverter reads. It decides which years, months and days exist.
    private const string PartialBirthDatePattern = "^[0-9]{4}(-[0-9]{2}(-[0-9]{2})?)?$";

    // Person numbers from Skatteverket's published test sets.
    private const string PersonalIdExample = "189001019802";
    private const string CoordinationIdExample = "191401682396";

    // An aktiebolag's number, as in the organisationsnummer/meta test data.
    private const string OrganisationIdExample = "5560160680";

    private static readonly Dictionary<Type, TypeDescription> Descriptions = new()
    {
        [typeof(PersonalId)] = new TypeDescription(
            "personnummer", PersonalIdExample, "Swedish personal ID (personnummer)."),
        [typeof(CoordinationId)] = new TypeDescription(
            "samordningsnummer", CoordinationIdExample, "Swedish coordination number (samordningsnummer)."),
        [typeof(PhysicalPersonId)] = new TypeDescription(
            "swedish-person-id", PersonalIdExample,
            "Swedish person number, either a personnummer or a samordningsnummer."),
        [typeof(OrganisationId)] = new TypeDescription(
            "organisationsnummer", OrganisationIdExample, "Swedish organisation number (organisationsnummer)."),
        [typeof(SwedishOfficialId)] = new TypeDescription(
            "swedish-official-id", PersonalIdExample,
            "Swedish official ID — any of personnummer, samordningsnummer, or organisationsnummer."),
        [typeof(PartialBirthDate)] = new TypeDescription(
            null, "1984-07",
            "Birth date, as far as it is known: YYYY-MM-DD, YYYY-MM or YYYY. Null when no part of it is known.")
        {
            Type = JsonSchemaType.String | JsonSchemaType.Null,
            Pattern = PartialBirthDatePattern
        }
    };

    /// <summary>
    /// Inspects the JSON type bound to the schema and, if it matches one of
    /// the described Civitas.Id.Sweden types, sets the schema's type, string
    /// format and pattern, and its example and description if it has none.
    /// For a collection of one of them, adds the schema of the element.
    /// </summary>
    public Task TransformAsync(
        OpenApiSchema schema,
        OpenApiSchemaTransformerContext context,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(schema);
        ArgumentNullException.ThrowIfNull(context);

        ApplyMetadata(schema, context.JsonTypeInfo.Type);

        AddElement(schema, context.JsonTypeInfo);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Gives a collection of a described type an empty schema for its element, which ASP.NET Core then passes to this
    /// and the later transformers, once each. The serializer leaves the element out when the element has its own
    /// converter, as these have. Not <see cref="OpenApiSchemaTransformerContext.GetOrCreateSchemaAsync"/>: that runs
    /// every transformer on the element, and ASP.NET Core then runs the later ones on it again.
    /// </summary>
    internal static void AddElement(OpenApiSchema schema, JsonTypeInfo type)
    {
        // A nullable value has an element type too, but it is not a collection.
        if (type is not { Kind: JsonTypeInfoKind.Enumerable or JsonTypeInfoKind.Dictionary, ElementType: { } element }
            || !Descriptions.ContainsKey(WithoutNullable(element)))
        {
            return;
        }

        if (type.Kind is JsonTypeInfoKind.Dictionary) schema.AdditionalProperties ??= new OpenApiSchema();
        else schema.Items ??= new OpenApiSchema();
    }

    /// <summary>
    /// Applies the metadata to a schema. Exposed internally to support unit
    /// tests that exercise the per-type metadata without needing to construct
    /// an <see cref="OpenApiSchemaTransformerContext"/> (which has no public
    /// constructor in Microsoft.AspNetCore.OpenApi).
    /// </summary>
    internal static void ApplyMetadata(OpenApiSchema schema, Type type)
    {
        if (!Descriptions.TryGetValue(WithoutNullable(type), out var description)) return;

        schema.Type = description.Type;
        schema.Format = description.Format;
        schema.Pattern = description.Pattern;

        // For a property whose schema is written in place, these are already the app's own, if it has any.
        schema.Example ??= JsonValue.Create(description.Example);
        schema.Description ??= description.Text;
    }

    /// <summary>The type itself, or the value type that a nullable one wraps.</summary>
    internal static Type WithoutNullable(Type type)
    {
        return Nullable.GetUnderlyingType(type) ?? type;
    }

    private sealed record TypeDescription(string? Format, string Example, string Text)
    {
        public JsonSchemaType Type { get; init; } = JsonSchemaType.String;

        public string Pattern { get; init; } = IdPattern;
    }
}
