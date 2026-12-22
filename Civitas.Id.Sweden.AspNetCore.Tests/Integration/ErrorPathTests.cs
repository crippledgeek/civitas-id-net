using System.Net;
using System.Text.Json.Nodes;

namespace Civitas.Id.Sweden.AspNetCore.Tests.Integration;

public class ErrorPathTests
{
    public class MalformedRouteParameter
    {
        [Test]
        public async Task Returns400_ForUnparseableTypedRouteValue()
        {
            var fx = await IntegrationTestFixture.CreateAsync().ConfigureAwait(false);
            await using var fxDisposal = fx.ConfigureAwait(false);
            var res = await fx.Client.GetAsync(new Uri($"/customers/{OfficialNumbers.Modern.WithLettersInSerial}", UriKind.Relative)).ConfigureAwait(false);
            await Assert.That(res.StatusCode).IsEqualTo(HttpStatusCode.BadRequest);
        }

        [Test]
        public async Task Returns400_ForInvalidChecksum()
        {
            var fx = await IntegrationTestFixture.CreateAsync().ConfigureAwait(false);
            await using var fxDisposal = fx.ConfigureAwait(false);
            var res = await fx.Client.GetAsync(new Uri($"/customers/{OfficialNumbers.Modern.WithWrongCheckDigit}", UriKind.Relative)).ConfigureAwait(false);
            await Assert.That(res.StatusCode).IsEqualTo(HttpStatusCode.BadRequest);
        }
    }

    public class ExplicitParseFailure
    {
        [Test]
        public async Task ExceptionHandler_Returns_ProblemDetailsContentType()
        {
            var fx = await IntegrationTestFixture.CreateAsync().ConfigureAwait(false);
            await using var fxDisposal = fx.ConfigureAwait(false);
            var res = await fx.Client.GetAsync(new Uri($"/customers-strict/{OfficialNumbers.Modern.WithLettersInSerial}", UriKind.Relative)).ConfigureAwait(false);

            await Assert.That(res.StatusCode).IsEqualTo(HttpStatusCode.BadRequest);
            await Assert.That(res.Content.Headers.ContentType?.MediaType)
                .IsEqualTo("application/problem+json");
        }

        [Test]
        public async Task ExceptionHandler_BodyContainsReasonAndRedactedInput()
        {
            var fx = await IntegrationTestFixture.CreateAsync().ConfigureAwait(false);
            await using var fxDisposal = fx.ConfigureAwait(false);
            var res = await fx.Client.GetAsync(new Uri($"/customers-strict/{OfficialNumbers.Modern.WithLettersInSerial}", UriKind.Relative)).ConfigureAwait(false);

            await Assert.That(res.StatusCode).IsEqualTo(HttpStatusCode.BadRequest);

            var body = await res.Content.ReadFromJsonAsync<JsonNode>().ConfigureAwait(false);
            await Assert.That(body).IsNotNull();
            await Assert.That(body!["title"]?.ToString()).IsEqualTo("Invalid Swedish ID number");
            await Assert.That(body["status"]?.GetValue<int>()).IsEqualTo(400);
            await Assert.That(body["reason"]).IsNotNull();
            await Assert.That(body["input"]?.ToString()).IsEqualTo("************");
        }
    }

    public class InvalidJsonBody
    {
        [Test]
        public async Task MalformedPersonalIdBody_Returns400()
        {
            var fx = await IntegrationTestFixture.CreateAsync().ConfigureAwait(false);
            await using var fxDisposal = fx.ConfigureAwait(false);
            using var content = new StringContent(
                $"\"{OfficialNumbers.Modern.WithLettersInSerial}\"",
                System.Text.Encoding.UTF8,
                "application/json");
            var res = await fx.Client.PostAsync(new Uri("/customers", UriKind.Relative), content).ConfigureAwait(false);

            await Assert.That(res.StatusCode).IsEqualTo(HttpStatusCode.BadRequest);
        }
    }
}
