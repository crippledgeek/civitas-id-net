using System.Diagnostics.CodeAnalysis;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Civitas.Id.Sweden.AspNetCore.Extensions;
using Civitas.Id.Sweden.AspNetCore.Tests.Integration.TestApp;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Format;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Options;

namespace Civitas.Id.Sweden.AspNetCore.Tests.Integration;

/// <summary>
/// Verifies that the Mvc.JsonOptions bridge wires Civitas converters
/// into the MVC SystemTextJsonInputFormatter / SystemTextJsonOutputFormatter
/// pipeline used by <c>[FromBody]</c> on controllers.
/// </summary>
public sealed class MvcJsonOptionsBridgeTests
{
    internal const string MvcPath = "/mvc-bridge-test";
    private const string MinimalPath = "/minimal-bridge-test";

    private static StringContent JsonContent(string body)
    {
        var c = new StringContent(body, Encoding.UTF8);
        c.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        return c;
    }

    [Test]
    public async Task RegisteringMvcJsonOptions_WithoutAddControllers_DoesNotThrow()
    {
        using var host = await new HostBuilder()
            .ConfigureWebHost(web => web
                .UseTestServer()
                .ConfigureServices(s => s.AddCivitasIdSwedenAspNetCore())
                .Configure(_ => { }))
            .StartAsync().ConfigureAwait(false);
        // Reaching here without exception confirms the silent no-op.
        await Assert.That(host).IsNotNull();

        // Probe Mvc.JsonOptions resolution behaviour when AddControllers() is
        // never called. The IConfigureOptions registration via TryAddEnumerable
        // is harmless: it executes only if Mvc.JsonOptions is actively resolved.
        // The relevant invariant is that resolving the options object does not
        // throw and yields a JsonSerializerOptions instance.
        var mvcOpts = host.Services.GetService<IOptions<JsonOptions>>();
        if (mvcOpts is not null)
        {
            await Assert.That(mvcOpts.Value.JsonSerializerOptions).IsNotNull();
        }
    }

    [Test]
    public async Task ConfiguredFormat_AppliesAcrossBothSurfaces()
    {
        using var host = await StartAsync(
            static s => s.AddCivitasIdSwedenAspNetCore(o => o.JsonFormat = PnrFormat.LongFormatWithSeparator)).ConfigureAwait(false);
        var client = host.GetTestClient();

        // MVC body deserializes 12-digit input and re-emits the configured format, hyphenated.
        var requestBody = $$"""{"id":"{{OfficialNumbers.Modern.Long}}"}""";
        using var content = JsonContent(requestBody);
        var mvcResp = await client.PostAsync(new Uri(MvcPath, UriKind.Relative), content).ConfigureAwait(false);
        mvcResp.EnsureSuccessStatusCode();
        var mvcBody = await mvcResp.Content.ReadAsStringAsync().ConfigureAwait(false);
        await UnprintedAssert.AreEqual(mvcBody, $$"""{"id":"{{OfficialNumbers.Modern.LongWithHyphen}}"}""").ConfigureAwait(false);

        // Minimal API emits the same format — proves the SAME PnrFormat option drives both surfaces.
        using var minimalContent = JsonContent(requestBody);
        var minimalResp = await client.PostAsync(new Uri(MinimalPath, UriKind.Relative), minimalContent).ConfigureAwait(false);
        var minimalBody = await minimalResp.Content.ReadAsStringAsync().ConfigureAwait(false);
        await UnprintedAssert.AreEqual(minimalBody, mvcBody).ConfigureAwait(false);
    }

    /// <summary>A null for a property that is not nullable: MVC rejects it, a minimal API only when told to.</summary>
    [Test]
    [Arguments(MvcPath, false, HttpStatusCode.BadRequest)]
    [Arguments(MinimalPath, false, HttpStatusCode.OK)]
    [Arguments(MinimalPath, true, HttpStatusCode.BadRequest)]
    public async Task NullId_IsRejectedAsTheReadmeSays(string path, bool respectNullable, HttpStatusCode expected)
    {
        using var host = await StartAsync(s => s
            .AddCivitasIdSwedenAspNetCore()
            .ConfigureHttpJsonOptions(o => o.SerializerOptions.RespectNullableAnnotations = respectNullable)).ConfigureAwait(false);
        using var content = JsonContent("""{"id":null}""");

        using var response = await host.GetTestClient().PostAsync(new Uri(path, UriKind.Relative), content).ConfigureAwait(false);

        await Assert.That(response.StatusCode).IsEqualTo(expected);
    }

    /// <summary>
    /// An invalid ID in a minimal API body escapes as the converter's exception, which a server answers with 500, unless
    /// the app has both the package and the exception handler middleware.
    /// </summary>
    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task InvalidId_WithoutTheExceptionHandler_Escapes(bool withPackage)
    {
        await Assert.That(async () => _ = await PostInvalidIdAsync(s =>
        {
            if (withPackage) s.AddCivitasIdSwedenAspNetCore();
        }).ConfigureAwait(false)).Throws<InvalidIdNumberException>();
    }

    [Test]
    public async Task InvalidId_WithTheExceptionHandler_Gives400()
    {
        var status = await PostInvalidIdAsync(
            static s => s.AddCivitasIdSwedenAspNetCore(), static app => app.UseExceptionHandler()).ConfigureAwait(false);

        await Assert.That(status).IsEqualTo(HttpStatusCode.BadRequest);
    }

    private static async Task<HttpStatusCode> PostInvalidIdAsync(
        Action<IServiceCollection> configure, Action<IApplicationBuilder>? use = null)
    {
        using var host = await StartAsync(configure, use).ConfigureAwait(false);
        using var content = JsonContent($$"""{"id":"{{ProblemTestConstants.NotAnId}}"}""");
        using var response = await host.GetTestClient().PostAsync(new Uri(MinimalPath, UriKind.Relative), content).ConfigureAwait(false);
        return response.StatusCode;
    }

    /// <summary>Starts a host with one MVC action and one minimal API endpoint that each echo a <see cref="TestDto"/>.</summary>
    private static Task<IHost> StartAsync(
        Action<IServiceCollection> configure, Action<IApplicationBuilder>? use = null) =>
        new HostBuilder()
            .ConfigureWebHost(web => web
                .UseTestServer()
                .ConfigureServices(s =>
                {
                    configure(s);
                    s.AddControllers().AddApplicationPart(typeof(MvcJsonOptionsBridgeTests).Assembly);
                })
                .Configure(app =>
                {
                    use?.Invoke(app);
                    app.UseRouting().UseEndpoints(e =>
                    {
                        e.MapControllers();
                        e.MapPost(MinimalPath, ([FromBody] TestDto dto) => dto);
                    });
                }))
            .StartAsync();

    /// <summary>DTO used by <see cref="MvcBridgeTestController"/> to exercise the [FromBody] formatter path.</summary>
    [SuppressMessage("Performance", "CA1812:Avoid uninstantiated internal classes", Justification = "Materialized by System.Text.Json.")]
    public sealed record TestDto([property: SuppressMessage("ReSharper", "NotAccessedPositionalProperty.Global", Justification = "Accessed via JSON serializer.")] PersonalId Id);
}

/// <summary>
/// Top-level controller for the MVC bridge test. ASP.NET Core's default
/// <c>ControllerFeatureProvider</c> excludes nested types — keep this at
/// namespace scope so <c>AddControllers().AddApplicationPart(...)</c>
/// discovers it.
/// </summary>
[Route(MvcJsonOptionsBridgeTests.MvcPath)]
[ApiController]
public sealed class MvcBridgeTestController : ControllerBase
{
    /// <summary>Echoes the posted DTO so the round-trip can be asserted.</summary>
    [HttpPost]
    public ActionResult<MvcJsonOptionsBridgeTests.TestDto> Echo([FromBody] MvcJsonOptionsBridgeTests.TestDto dto) => Ok(dto);
}
