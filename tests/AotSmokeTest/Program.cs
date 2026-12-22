using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Nodes;
using Civitas.Id.Sweden.AspNetCore.Endpoints;
using Civitas.Id.Sweden.AspNetCore.Extensions;
using Civitas.Id.Sweden.AspNetCore.OpenApi;
using Civitas.Id.Sweden.AspNetCore.Options;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.DataAnnotations;
using Civitas.Id.Sweden.Fakers;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json;
using Civitas.Id.Sweden.Json.Converters;
using Civitas.Id.Sweden.Json.Extensions;
using Civitas.Id.Sweden.Json.Options;
using Microsoft.Extensions.Options;

Console.WriteLine("=== Civitas.Id.Sweden AOT smoke test ===");

// ── 1. Core: parse + format ─────────────────────────────────────────────────
var pid = PersonalId.Parse(SmokeNumbers.Personnummer);
Assert.Equal(pid.LongFormat(), SmokeNumbers.Personnummer, "PersonalId.LongFormat");

var cid = CoordinationId.Parse(SmokeNumbers.Samordningsnummer);
Assert.Equal(cid.LongFormat(), SmokeNumbers.Samordningsnummer, "CoordinationId.LongFormat");

var oid = OrganisationId.Parse(SmokeNumbers.Organisationsnummer);
Assert.Equal(oid.LongFormat(), SmokeNumbers.Organisationsnummer, "OrganisationId.LongFormat (legal-person 10-digit)");

var any = SwedishOfficialId.ParseAny(SmokeNumbers.Personnummer);
Assert.Equal(any.GetType().Name, "PersonalId", "SwedishOfficialId.ParseAny dispatch");
Console.WriteLine("  ✓ Core parse + format + polymorphic dispatch");

// ── 2. TypeConverter discovery ──────────────────────────────────────────────
var parsedViaTypeConverter = TypeConverterProbe.RoundTrip(SmokeNumbers.Personnummer);
Assert.Equal(parsedViaTypeConverter.LongFormat(), SmokeNumbers.Personnummer, "TypeConverter round-trip");
Console.WriteLine("  ✓ TypeConverter discovery + round-trip");

// ── 3. STJ source-gen ───────────────────────────────────────────────────────
var stjOptions = new JsonSerializerOptions
{
    Converters = { new PersonalIdJsonConverter() },
    TypeInfoResolver = CivitasIdSwedenJsonContext.Default
};
var pidTypeInfo = (System.Text.Json.Serialization.Metadata.JsonTypeInfo<PersonalId>)stjOptions.GetTypeInfo(typeof(PersonalId));

var stjJson = JsonSerializer.Serialize(pid, pidTypeInfo);
Assert.Equal(stjJson, $"\"{SmokeNumbers.Personnummer}\"", "STJ source-gen Serialize");

var stjRound = JsonSerializer.Deserialize(stjJson, pidTypeInfo)!;
Assert.Equal(stjRound.LongFormat(), SmokeNumbers.Personnummer, "STJ source-gen Deserialize round-trip");

// No converter added: the one on the type writes the number.
PhysicalPersonId person = cid;
var bareJson = JsonSerializer.Serialize(person, CivitasIdSwedenJsonContext.Default.PhysicalPersonId);
Assert.Equal(bareJson, $"\"{SmokeNumbers.Samordningsnummer}\"", "STJ source-gen Serialize without converters");
var bareRound = JsonSerializer.Deserialize(bareJson, CivitasIdSwedenJsonContext.Default.PhysicalPersonId)!;
Assert.Equal(bareRound.LongFormat(), SmokeNumbers.Samordningsnummer, "STJ source-gen Deserialize without converters");
Console.WriteLine("  ✓ STJ source-gen Serialize + Deserialize");

// ── 4. DataAnnotations attribute ────────────────────────────────────────────
DataAnnotationsProbe.Run();
Console.WriteLine("  ✓ DataAnnotations ValidPersonalIdAttribute");

// ── 5. Minimal API host (AspNetCore) ────────────────────────────────────────
var builder = WebApplication.CreateSlimBuilder(args);
// The host logs the request path, which holds the number.
builder.Logging.ClearProviders();
// Both configuration overloads, which must bind without reflection.
builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
{
    ["AspNetCore:JsonFormat"] = nameof(PnrFormat.LongFormatWithSeparator),
    ["AspNetCore:ProblemDetailsTypeBaseUri"] = "https://example.com/errors/",
    ["Json:PersonnummerFormat"] = nameof(PnrFormat.LongFormatWithStandardSeparator)
});
builder.Services.AddCivitasIdSwedenAspNetCore(builder.Configuration.GetSection("AspNetCore"));
builder.Services.AddCivitasIdSwedenJson(builder.Configuration.GetSection("Json"));
// OpenAPI is opt-in (Phase 2): register and attach Civitas schema metadata.
builder.Services.AddOpenApi(static opts => opts.AddCivitasIdSwedenSchemas());

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.MapOpenApi();

var typed = app.MapGroup("").WithCivitasIdSwedenMetadata();
typed.MapGet("/customers/{id}", (PersonalId id) => Results.Text(id.LongFormat()));
typed.MapGet("/orgs/{id}", (OrganisationId id) => Results.Text(id.LongFormat()));

const string testBaseUrl = "http://127.0.0.1:5454";

app.Urls.Add(testBaseUrl);
await app.StartAsync().ConfigureAwait(false);

var aspNetCoreOptions = app.Services.GetRequiredService<IOptions<CivitasIdSwedenAspNetCoreOptions>>().Value;
Assert.Equal(aspNetCoreOptions.JsonFormat, PnrFormat.LongFormatWithSeparator, "JsonFormat from configuration");
Assert.Equal(aspNetCoreOptions.ProblemDetailsTypeBaseUri, "https://example.com/errors/", "Base URI from configuration");
// The bound value, before JsonFormat replaces it.
var boundJsonOptions = new CivitasIdSwedenJsonOptions();
foreach (var configure in app.Services.GetServices<IConfigureOptions<CivitasIdSwedenJsonOptions>>())
    configure.Configure(boundJsonOptions);
Assert.Equal(
    boundJsonOptions.PersonnummerFormat,
    PnrFormat.LongFormatWithStandardSeparator,
    "PersonnummerFormat from configuration");
var jsonOptions = app.Services.GetRequiredService<IOptions<CivitasIdSwedenJsonOptions>>().Value;
Assert.Equal(
    jsonOptions.PersonnummerFormat, PnrFormat.LongFormatWithSeparator, "JsonFormat replaces PersonnummerFormat");
Console.WriteLine("  ✓ Options bound from configuration");

using var http = new HttpClient();
http.BaseAddress = new Uri(testBaseUrl);

var validResp = await http.GetAsync(new Uri($"/customers/{SmokeNumbers.Personnummer}", UriKind.Relative)).ConfigureAwait(false);
if (!validResp.IsSuccessStatusCode)
    throw new InvalidOperationException($"Expected 200, got {(int)validResp.StatusCode}");
Console.WriteLine("  ✓ Valid PersonalId route → 200");

var orgResp = await http.GetAsync(new Uri($"/orgs/{SmokeNumbers.Organisationsnummer}", UriKind.Relative)).ConfigureAwait(false);
if (!orgResp.IsSuccessStatusCode)
    throw new InvalidOperationException($"Expected 200 for org, got {(int)orgResp.StatusCode}");
Console.WriteLine("  ✓ Valid OrganisationId route → 200");

var badResp = await http.GetAsync(new Uri($"/customers/{SmokeNumbers.Malformed}", UriKind.Relative)).ConfigureAwait(false);
if ((int)badResp.StatusCode != 400)
    throw new InvalidOperationException($"Expected 400, got {(int)badResp.StatusCode}");
Console.WriteLine("  ✓ Malformed PersonalId route → 400");

// OpenAPI document
var openApiResp = await http.GetAsync(new Uri("/openapi/v1.json", UriKind.Relative)).ConfigureAwait(false);
if (!openApiResp.IsSuccessStatusCode)
    throw new InvalidOperationException($"Expected 200 from OpenAPI doc, got {(int)openApiResp.StatusCode}");
var openApiRaw = await openApiResp.Content.ReadAsStringAsync().ConfigureAwait(false);
var openApiBody = JsonNode.Parse(openApiRaw);
if (openApiBody?["paths"] is null)
    throw new InvalidOperationException("OpenAPI doc missing 'paths' node");
Console.WriteLine("  ✓ OpenAPI document available");

await app.StopAsync().ConfigureAwait(false);

// ── 6. Caveat 3 probe — Mvc.JsonOptions setup registered without AddControllers ───
// AddCivitasIdSwedenAspNetCore() above registers BOTH IConfigureOptions<Http.Json.JsonOptions>
// AND IConfigureOptions<Mvc.JsonOptions>. The MVC option is a silent no-op when AddControllers
// is not invoked (Mvc.JsonOptions is never resolved by the framework without the MVC pipeline).
// This section asserts that the registration itself does not trip IL2026/IL3050 trimming
// warnings under PublishAot=true. The aot-smoke job in .github/workflows/ci.yml checks it:
// TreatWarningsAsErrors fails the native publish on such a warning.
var mvcJsonSetupRegistered = builder.Services.Any(d =>
    d.ServiceType == typeof(IConfigureOptions<Microsoft.AspNetCore.Mvc.JsonOptions>)
    && d.ImplementationType?.FullName == "Civitas.Id.Sweden.AspNetCore.Json.CivitasIdMvcJsonOptionsSetup");
if (!mvcJsonSetupRegistered)
    throw new InvalidOperationException(
        "Expected IConfigureOptions<Mvc.JsonOptions> -> CivitasIdMvcJsonOptionsSetup to be registered by AddCivitasIdSwedenAspNetCore.");
Console.WriteLine("  ✓ Mvc.JsonOptions setup registered (Caveat 3 — AOT-clean without AddControllers)");

Console.WriteLine("=== AOT smoke test PASS ===");
return 0;

// Generated numbers, so the smoke test holds none written by hand; the organisation number is a legal person's.
internal static class SmokeNumbers
{
    private const int Seed = 1;

    public static readonly string Personnummer = PersonalIdFaker.WithSeed(Seed).Generate().LongFormat();
    public static readonly string Samordningsnummer = CoordinationIdFaker.WithSeed(Seed).Generate().LongFormat();
    public static readonly string Organisationsnummer =
        OrganisationIdFaker.WithSeed(Seed).GenerateOrganisationNumber().LongFormat();

    /// <summary>A personnummer with one digit too many, so text that no reader takes for a number.</summary>
    public static readonly string Malformed = PersonalIdFaker.WithSeed(Seed).Generate(IdDefect.TooLong).Text;
}

internal static class DataAnnotationsProbe
{
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2026:RequiresUnreferencedCode",
        Justification = "AOT smoke test uses ValidationContext without a display name; reflection target (DisplayNameAttribute) is not required for this probe.")]
    public static void Run()
    {
        var attr = new ValidPersonalIdAttribute();
        var ctx = new ValidationContext(new object());

        var ok = attr.GetValidationResult(SmokeNumbers.Personnummer, ctx);
        if (ok != ValidationResult.Success)
            throw new InvalidOperationException($"Expected success, got: {ok?.ErrorMessage}");

        var bad = attr.GetValidationResult("not-a-pnr", ctx);
        if (bad == ValidationResult.Success)
            throw new InvalidOperationException("Expected failure on malformed input");
    }
}

internal static class TypeConverterProbe
{
    // PersonalIdTypeConverter is declared in the same assembly as PersonalId via
    // [TypeConverter] attribute. The discovery path goes through reflection but the
    // converter type is preserved by the [TypeConverter(typeof(...))] attribute,
    // so this is AOT-safe in practice. We suppress the analyzer warning to acknowledge
    // we've verified the reachability.
    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2026:RequiresUnreferencedCode",
        Justification = "PersonalIdTypeConverter is referenced via [TypeConverter] on PersonalId; preserved by trimming.")]
    public static PersonalId RoundTrip(string input)
    {
        var conv = TypeDescriptor.GetConverter(typeof(PersonalId));
        if (conv.GetType().Name != "PersonalIdTypeConverter")
            throw new InvalidOperationException($"Expected PersonalIdTypeConverter, got {conv.GetType().Name}");
        return (PersonalId)conv.ConvertFromString(input)!;
    }
}

internal static class Assert
{
    public static void Equal<T>(T actual, T expected, string label)
    {
        if (!EqualityComparer<T>.Default.Equals(actual, expected))
            throw new InvalidOperationException($"AOT smoke test FAIL @ {label}");
    }
}
