using System.ComponentModel;
using System.Text.Json;
using Civitas.Id.Sweden.AspNetCore.Extensions;
using Civitas.Id.Sweden.AspNetCore.Internal;
using Civitas.Id.Sweden.AspNetCore.OpenApi;
using Civitas.Id.Sweden.Core;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Options;

namespace Civitas.Id.Sweden.AspNetCore.Tests.Extensions;

public sealed class OpenApiOptInTests
{
    private const string OwnText = "The child's birth date.";
    private const string Marked = " [app]";

    private static readonly IReadOnlyList<Type> DescribedTypes =
    [
        typeof(PersonalId), typeof(CoordinationId), typeof(PhysicalPersonId), typeof(OrganisationId),
        typeof(SwedishOfficialId), typeof(PartialBirthDate), typeof(PartialBirthDate?)
    ];

    /// <summary>Each described type in a list, an array and a dictionary, with the keyword for its element.</summary>
    public static IEnumerable<(Type Collection, string Keyword, Type Element)> Collections() =>
        DescribedTypes.SelectMany<Type, (Type, string, Type)>(static type =>
        [
            (typeof(IReadOnlyList<>).MakeGenericType(type), "items", type),
            (type.MakeArrayType(), "items", type),
            (typeof(Dictionary<,>).MakeGenericType(typeof(string), type), "additionalProperties", type)
        ]);

    [Test]
    public async Task AddCivitasIdSwedenAspNetCore_Alone_DoesNotRegisterOpenApi()
    {
        var services = new ServiceCollection();
        services.AddCivitasIdSwedenAspNetCore();

        // AddOpenApi() registers IConfigureOptions<OpenApiOptions> entries
        // that wire up the document name and schema transformers. If the
        // library has stopped calling AddOpenApi(), the consumer's service
        // collection contains NO such registrations.
        // Pre-fix: non-zero (RegisterInfrastructure called AddOpenApi).
        // Post-fix: zero (opt-in only).
        var openApiConfigurations = services
            .Where(static d => d.ServiceType == typeof(IConfigureOptions<OpenApiOptions>))
            .ToArray();

        await Assert.That(openApiConfigurations).IsEmpty();
    }

    [Test]
    public async Task AddCivitasIdSwedenSchemas_AppliesTransformerToEmittedDoc()
    {
        var doc = await DocumentOf(static e => e.MapPost("/probe", ([FromBody] PersonalId id) => Results.Ok(id))).ConfigureAwait(false);

        // The request body schema for PersonalId is a $ref into components.schemas.
        // The transformer mutates the schema referenced by that $ref.
        var requestBodySchemaRef = doc
            .GetProperty("paths").GetProperty("/probe").GetProperty("post")
            .GetProperty("requestBody").GetProperty("content")
            .GetProperty("application/json").GetProperty("schema").GetProperty("$ref")
            .GetString();

        await Assert.That(requestBodySchemaRef).IsEqualTo("#/components/schemas/PersonalId");

        var personalIdSchema = doc.GetProperty("components")
            .GetProperty("schemas").GetProperty("PersonalId");

        await Assert.That(personalIdSchema.GetProperty("format").GetString()).IsEqualTo("personnummer");
        await Assert.That(personalIdSchema.GetProperty("pattern").GetString())
            .IsEqualTo(@"^([0-9]{2})?[0-9]{6}[\-+]?[0-9]{4}$");
    }

    /// <summary>
    ///     Both properties can be null, one as an unknown date and one as no value. Neither may say "null or a schema
    ///     that allows null", which allows only one match and so refuses null.
    /// </summary>
    [Test]
    [Arguments("known")]
    [Arguments("optional")]
    public async Task AddCivitasIdSwedenSchemas_DescribesPartialBirthDateWhereItIsUsed(string property)
    {
        var doc = await DocumentOf(static e => e.MapPost("/probe",
            static ([FromBody] BirthDates dates) => new BirthDates(dates.Optional ?? default, dates.Known))).ConfigureAwait(false);

        var schemas = doc.GetProperty("components").GetProperty("schemas");
        var schema = schemas.GetProperty("BirthDates").GetProperty("properties").GetProperty(property);

        await Assert.That(schema.GetProperty("type").EnumerateArray().Select(static type => $"{type}"))
            .IsEquivalentTo(["null", "string"]);
        await Assert.That(schema.GetProperty("pattern").GetString()).IsEqualTo("^[0-9]{4}(-[0-9]{2}(-[0-9]{2})?)?$");
        await Assert.That(schema.GetProperty("example").GetString()).IsEqualTo("1984-07");
        await Assert.That(schema.GetProperty("description").GetString())
            .IsEqualTo("Birth date, as far as it is known: YYYY-MM-DD, YYYY-MM or YYYY. Null when no part of it is known.");
        await Assert.That(schema.TryGetProperty("format", out _)).IsFalse();
        await Assert.That(schemas.TryGetProperty(nameof(PartialBirthDate), out _)).IsFalse();
    }

    [Test]
    public async Task AddCivitasIdSwedenSchemas_KeepsTheAppsOwnDescription()
    {
        var doc = await DocumentOf(static e => e.MapPost("/probe",
            static ([FromBody] Described body) => new Described(body.Born))).ConfigureAwait(false);

        var schema = doc.GetProperty("components").GetProperty("schemas")
            .GetProperty(nameof(Described)).GetProperty("properties").GetProperty("born");

        await Assert.That(schema.GetProperty("description").GetString()).IsEqualTo(OwnText);
        await Assert.That(schema.GetProperty("example").GetString()).IsEqualTo("1984-07");
    }

    /// <summary>The element has the schema the type has on its own, written in place.</summary>
    [Test]
    [MethodDataSource(nameof(Collections))]
    public async Task AddCivitasIdSwedenSchemas_DescribesTheElementsOfACollection(
        Type collection, string keyword, Type element)
    {
        ArgumentNullException.ThrowIfNull(element);
        var doc = await DocumentOf(e => e.MapGet("/probe", static () => Results.Ok())
            .Produces(StatusCodes.Status200OK, collection)
            .Produces(StatusCodes.Status201Created, typeof(Tuple<>).MakeGenericType(collection))
            .Produces(StatusCodes.Status202Accepted, BoundTypes.WithoutNullable(element))).ConfigureAwait(false);

        var expected = Resolved(doc, ResponseSchema(doc, StatusCodes.Status202Accepted));
        var response = ResponseSchema(doc, StatusCodes.Status200OK);
        var property = doc.GetProperty("components").GetProperty("schemas").EnumerateObject()
            .Single(static schema => schema.Name.StartsWith("Tuple", StringComparison.Ordinal))
            .Value.GetProperty("properties").GetProperty("item1");

        await Assert.That(JsonElement.DeepEquals(response.GetProperty(keyword), expected)).IsTrue();
        await Assert.That(JsonElement.DeepEquals(property.GetProperty(keyword), expected)).IsTrue();
    }

    /// <summary>A transformer that is not idempotent, as one that adds an extension is, runs once on an element.</summary>
    [Test]
    public async Task AddCivitasIdSwedenSchemas_LetsALaterTransformerSeeAnElementOnce()
    {
        var doc = await DocumentOf(
            static e => e.MapGet("/probe", static () => Results.Ok()).Produces<IReadOnlyList<PersonalId>>(),
            static o => o.AddSchemaTransformer((schema, context, _) =>
            {
                if (context.JsonTypeInfo.Type == typeof(PersonalId)) schema.Description += Marked;
                return Task.CompletedTask;
            })).ConfigureAwait(false);

        var items = ResponseSchema(doc, StatusCodes.Status200OK).GetProperty("items");

        await Assert.That(items.GetProperty("description").GetString()).EndsWith("." + Marked);
    }

    [Test]
    public async Task AddCivitasIdSwedenSchemas_KeepsTheAppsOwnSchemaNames()
    {
        var options = new OpenApiOptions { CreateSchemaReferenceId = static type => $"Own{type.Type.Name}" };

        options.AddCivitasIdSwedenSchemas();

        await Assert.That(NameOf<PersonalId>(options)).IsEqualTo("OwnPersonalId");
        await Assert.That(NameOf<PartialBirthDate>(options)).IsNull();
        await Assert.That(NameOf<PartialBirthDate?>(options)).IsNull();
    }

    private static string? NameOf<T>(OpenApiOptions options)
    {
        return options.CreateSchemaReferenceId(JsonSerializerOptions.Web.GetTypeInfo(typeof(T)));
    }

    private static JsonElement ResponseSchema(JsonElement doc, int status)
    {
        return doc.GetProperty("paths").GetProperty("/probe").GetProperty("get").GetProperty("responses")
            .GetProperty($"{status}").GetProperty("content").GetProperty("application/json").GetProperty("schema");
    }

    /// <summary>The schema itself, or the component a reference points to.</summary>
    private static JsonElement Resolved(JsonElement doc, JsonElement schema)
    {
        return schema.TryGetProperty("$ref", out var reference)
            ? doc.GetProperty("components").GetProperty("schemas").GetProperty(reference.GetString()!.Split('/')[^1])
            : schema;
    }

    private static void Ignore(OpenApiOptions options)
    {
    }

    private static async Task<JsonElement> DocumentOf(
        Action<IEndpointRouteBuilder> map, Action<OpenApiOptions>? afterTheLibrary = null)
    {
        using var host = await new HostBuilder()
            .ConfigureWebHost(web => web
                .UseTestServer()
                .ConfigureServices(s =>
                {
                    s.AddCivitasIdSwedenAspNetCore();
                    s.AddOpenApi(opts => (afterTheLibrary ?? Ignore)(opts.AddCivitasIdSwedenSchemas()));
                    s.AddRouting();
                })
                .Configure(app =>
                {
                    app.UseRouting();
                    app.UseEndpoints(e =>
                    {
                        e.MapOpenApi();
                        map(e);
                    });
                }))
            .StartAsync().ConfigureAwait(false);

        return await host.GetTestClient().GetFromJsonAsync<JsonElement>("/openapi/v1.json").ConfigureAwait(false);
    }

    private sealed record BirthDates(PartialBirthDate Known, PartialBirthDate? Optional);

    private sealed record Described([property: Description(OwnText)] PartialBirthDate Born);
}
