using System.Net;
using Microsoft.AspNetCore.Mvc;

namespace Civitas.Id.Sweden.AspNetCore.Tests.Integration;

/// <summary>
/// Locks the cross-surface ProblemDetails <c>type</c> URI normalization.
/// Verifies that <c>CustomizeProblemDetails</c> fires for both minimal API
/// <see cref="ProblemDetails"/> and MVC <see cref="ValidationProblemDetails"/>,
/// per <c>DefaultProblemDetailsFactory.ApplyProblemDetailsDefaults</c>
/// (aspnetcore release/10.0 source).
/// </summary>
public sealed class CustomizeProblemDetailsTests
{
    [Test]
    public async Task MinimalApi_400_HasNormalizedType()
    {
        var fx = await IntegrationTestFixture.CreateAsync().ConfigureAwait(false);
        await using var fxDisposal = fx.ConfigureAwait(false);
        // Use a route-bind failure path (IParsable<T> route binding) that doesn't
        // go through IExceptionHandler — the framework's own 400 path produces an
        // empty ProblemDetails that CustomizeProblemDetails must enrich.
        var resp = await fx.Client.GetAsync(new Uri($"/customers/{OfficialNumbers.Modern.WithLettersInSerial}", UriKind.Relative)).ConfigureAwait(false);
        await Assert.That(resp.StatusCode).IsEqualTo(HttpStatusCode.BadRequest);
        var pd = await resp.Content.ReadFromJsonAsync<ProblemDetails>().ConfigureAwait(false);
        await Assert.That(pd).IsNotNull();
        await Assert.That(pd!.Type).IsNotNull();
        await Assert.That(pd.Type!).StartsWith("https://civitas-id.dev/errors/");
    }

    [Test]
    public async Task MvcController_ValidationProblemDetails_HasNormalizedType()
    {
        var fx = await IntegrationTestFixture.CreateAsync().ConfigureAwait(false);
        await using var fxDisposal = fx.ConfigureAwait(false);
        var resp = await fx.Client.PostAsJsonAsync(
            new Uri("/legacy", UriKind.Relative),
            new { id = OfficialNumbers.Modern.WithLettersInSerial }).ConfigureAwait(false);
        await Assert.That(resp.StatusCode).IsEqualTo(HttpStatusCode.BadRequest);
        var vpd = await resp.Content.ReadFromJsonAsync<ValidationProblemDetails>().ConfigureAwait(false);
        await Assert.That(vpd).IsNotNull();
        await Assert.That(vpd!.Type).IsNotNull();
        await Assert.That(vpd.Type!).StartsWith("https://civitas-id.dev/errors/");
        await Assert.That(vpd.Errors).ContainsKey("Id");
        await Assert.That(vpd.Errors["Id"]).IsNotEmpty();
    }

    [Test]
    public async Task Consumer_CustomizeProblemDetails_Type_NotOverwritten()
    {
        var fx = await IntegrationTestFixture.CreateAsync().ConfigureAwait(false);
        await using var fxDisposal = fx.ConfigureAwait(false);
        var resp = await fx.Client.GetAsync(new Uri("/consumer-400-probe", UriKind.Relative)).ConfigureAwait(false);
        await Assert.That(resp.StatusCode).IsEqualTo(HttpStatusCode.BadRequest);
        var pd = await resp.Content.ReadFromJsonAsync<ProblemDetails>().ConfigureAwait(false);
        await Assert.That(pd).IsNotNull();
        // Consumer-set Type from a non-library domain MUST be preserved.
        await Assert.That(pd!.Type).IsEqualTo("https://consumer.example/errors/payment");
    }

    [Test]
    public async Task Consumer_422_TypeNotOverwritten()
    {
        var fx = await IntegrationTestFixture.CreateAsync().ConfigureAwait(false);
        await using var fxDisposal = fx.ConfigureAwait(false);
        var resp = await fx.Client.GetAsync(new Uri("/consumer-422-probe", UriKind.Relative)).ConfigureAwait(false);
        await Assert.That(resp.StatusCode).IsEqualTo(HttpStatusCode.UnprocessableEntity);
        var pd = await resp.Content.ReadFromJsonAsync<ProblemDetails>().ConfigureAwait(false);
        await Assert.That(pd).IsNotNull();
        // 422 falls outside the library's normalization scope; consumer Type preserved.
        await Assert.That(pd!.Type).IsEqualTo("https://consumer.example/errors/unprocessable");
    }

    [Test]
    public async Task Non400_ProblemDetails_TypeNotOverwritten()
    {
        var fx = await IntegrationTestFixture.CreateAsync().ConfigureAwait(false);
        await using var fxDisposal = fx.ConfigureAwait(false);
        var resp = await fx.Client.GetAsync(new Uri("/internal-error-probe", UriKind.Relative)).ConfigureAwait(false);
        await Assert.That(resp.StatusCode).IsEqualTo(HttpStatusCode.InternalServerError);
        var pd = await resp.Content.ReadFromJsonAsync<ProblemDetails>().ConfigureAwait(false);
        await Assert.That(pd).IsNotNull();
        if (pd!.Type is not null)
        {
            await Assert.That(pd.Type.StartsWith("https://civitas-id.dev/errors/", StringComparison.Ordinal)).IsFalse();
        }
    }
}
