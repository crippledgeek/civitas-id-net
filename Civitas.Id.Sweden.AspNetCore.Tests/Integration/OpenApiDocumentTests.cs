using System.Net;
using System.Text.Json.Nodes;

namespace Civitas.Id.Sweden.AspNetCore.Tests.Integration;

public class OpenApiDocumentTests
{
    [Test]
    public async Task DocumentIsAvailable()
    {
        var fx = await IntegrationTestFixture.CreateAsync().ConfigureAwait(false);
        await using var fxDisposal = fx.ConfigureAwait(false);
        var res = await fx.Client.GetAsync(new Uri("/openapi/v1.json", UriKind.Relative)).ConfigureAwait(false);
        await Assert.That(res.StatusCode).IsEqualTo(HttpStatusCode.OK);
    }

    [Test]
    public async Task DocumentIsValidJson_WithOpenApiVersionField()
    {
        var fx = await IntegrationTestFixture.CreateAsync().ConfigureAwait(false);
        await using var fxDisposal = fx.ConfigureAwait(false);
        var doc = await fx.Client.GetFromJsonAsync<JsonNode>(new Uri("/openapi/v1.json", UriKind.Relative)).ConfigureAwait(false);

        await Assert.That(doc).IsNotNull();
        await Assert.That(doc!["openapi"]).IsNotNull();
    }

    [Test]
    public async Task DocumentEnumerates_MappedTypedRoutes()
    {
        var fx = await IntegrationTestFixture.CreateAsync().ConfigureAwait(false);
        await using var fxDisposal = fx.ConfigureAwait(false);
        var doc = await fx.Client.GetFromJsonAsync<JsonNode>(new Uri("/openapi/v1.json", UriKind.Relative)).ConfigureAwait(false);

        var paths = doc?["paths"];
        await Assert.That(paths).IsNotNull();
        await Assert.That(paths!["/customers/{id}"]).IsNotNull();
        await Assert.That(paths["/lookup"]).IsNotNull();
        await Assert.That(paths["/orgs/{id}"]).IsNotNull();
    }
}
