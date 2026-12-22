using System.Net;
using System.Text.Json.Nodes;
using Civitas.Id.Sweden.AspNetCore.Extensions;
using Civitas.Id.Sweden.AspNetCore.Tests.Integration.TestApp;
using Civitas.Id.Sweden.Core;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using static Civitas.Id.Sweden.AspNetCore.Tests.Integration.TestApp.ProblemTestConstants;

namespace Civitas.Id.Sweden.AspNetCore.Tests.Integration;

/// <summary>A value MVC cannot bind to an ID or a birth date is not repeated in the 400 response.</summary>
public sealed class MvcBindingMessageTests
{
    private const string Probe = "/" + BindingProbeController.Route + "/";
    private const string WithoutName = "The supplied value is invalid.";
    private const string WithName = "The supplied value is invalid for Id.";

    [Test]
    [Arguments("personal/" + NotAnId, WithoutName)]
    [Arguments("coordination/" + NotAnId, WithoutName)]
    [Arguments("organisation/" + NotAnId, WithoutName)]
    [Arguments("query?id=" + NotAnId, WithoutName)]
    [Arguments("list?id=" + NotAnId, WithoutName)]
    [Arguments("model?id=" + NotAnId, WithName)]
    [Arguments("born?born=" + NotAnId, WithoutName)]
    [Arguments("born-optional?born=" + NotAnId, WithoutName)]
    public async Task RejectedId_IsNotRepeated(string path, string message)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(Probe + path, UriKind.Relative));

        await AssertMessage(request, message).ConfigureAwait(false);
    }

    [Test]
    public async Task RejectedId_InAForm_IsNotRepeated()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(Probe + "form", UriKind.Relative));
        request.Content = new FormUrlEncodedContent([new KeyValuePair<string, string>("id", NotAnId)]);

        await AssertMessage(request, WithoutName).ConfigureAwait(false);
    }

    [Test]
    public async Task RejectedId_InAHeader_IsNotRepeated()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(Probe + "header", UriKind.Relative));
        request.Headers.Add("id", NotAnId);

        await AssertMessage(request, WithoutName).ConfigureAwait(false);
    }

    [Test]
    public async Task RejectedId_InAJsonBody_IsNotRepeated()
    {
        var fixture = await IntegrationTestFixture.CreateAsync().ConfigureAwait(false);
        await using var fixtureDisposal = fixture.ConfigureAwait(false);
        using var response = await fixture.Client.PostAsJsonAsync(
            new Uri("/customer-create", UriKind.Relative), new { id = NotAnId }).ConfigureAwait(false);

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.BadRequest);
        await Assert.That(await response.Content.ReadAsStringAsync().ConfigureAwait(false)).DoesNotContain(NotAnId);
    }

    /// <summary>MVC binds the abstract types only if the app registers a converter for them.</summary>
    [Test]
    [Arguments(typeof(SwedishOfficialId))]
    [Arguments(typeof(PhysicalPersonId))]
    public async Task AbstractIdTypes_HaveMessagesWithoutTheValue(Type type)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddCivitasIdSwedenAspNetCore();
        services.AddControllers();
        var provider = services.BuildServiceProvider();
        await using var providerDisposal = provider.ConfigureAwait(false);

        var messages = provider.GetRequiredService<IModelMetadataProvider>()
            .GetMetadataForType(type).ModelBindingMessageProvider;

        await Assert.That(messages.NonPropertyAttemptedValueIsInvalidAccessor(NotAnId)).IsEqualTo(WithoutName);
        await Assert.That(messages.AttemptedValueIsInvalidAccessor(NotAnId, "Id")).IsEqualTo(WithName);
    }

    [Test]
    public async Task OtherTypes_KeepTheFrameworkMessage()
    {
        var response = await ProblemProbeHost.SendAsync(
            new ProblemProbeHost.ProbeRequest(
                ProblemProbeHost.MvcPath + ProblemProbeController.ValidatedAction + "?number=" + NotAnId),
            static services => services.AddCivitasIdSwedenAspNetCore()).ConfigureAwait(false);

        await Assert.That(OnlyMessage(response.Body)).IsEqualTo($"The value '{NotAnId}' is not valid.");
    }

    [Test]
    public async Task AppsOwnMessageWithoutTheValue_IsUsed()
    {
        const string translated = "Ogiltigt värde.";

        var response = await ProblemProbeHost.SendAsync(
            new ProblemProbeHost.ProbeRequest(Probe + "query?id=" + NotAnId),
            static services => services
                .AddCivitasIdSwedenAspNetCore()
                .Configure<MvcOptions>(static o =>
                    o.ModelBindingMessageProvider.SetNonPropertyUnknownValueIsInvalidAccessor(static () => translated))).ConfigureAwait(false);

        await Assert.That(OnlyMessage(response.Body)).IsEqualTo(translated);
    }

    private static async Task AssertMessage(HttpRequestMessage request, string message)
    {
        var fixture = await IntegrationTestFixture.CreateAsync().ConfigureAwait(false);
        await using var fixtureDisposal = fixture.ConfigureAwait(false);
        using var response = await fixture.Client.SendAsync(request).ConfigureAwait(false);
        var body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

        await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.BadRequest);
        await Assert.That(body).DoesNotContain(NotAnId);
        await Assert.That(OnlyMessage(body)).IsEqualTo(message);
    }

    /// <summary>The one message under <c>errors</c>.</summary>
    private static string OnlyMessage(string body) =>
        JsonNode.Parse(body)!["errors"]!.AsObject().Single().Value!.AsArray().Single()!.GetValue<string>();
}
