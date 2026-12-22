using System.Net;
using Civitas.Id.Sweden.AspNetCore.Extensions;
using Civitas.Id.Sweden.AspNetCore.Tests.Integration.TestApp;
using Civitas.Id.Sweden.Core;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;

namespace Civitas.Id.Sweden.AspNetCore.Tests.Integration;

/// <summary>A birth date with unknown parts binds from the text form that JSON uses.</summary>
public sealed class BirthDateBindingTests
{
    private const string Field = "born";
    private const string MinimalPath = "/minimal-born";
    private const string MinimalModelPath = "/minimal-born-model";
    private const string MvcModelPath = MvcPath + "-model";
    private const string MvcPath = "/" + BindingProbeController.Route + "/born";

    /// <summary>A value that does not bind must not become an unknown date, which would lose it.</summary>
    [Test]
    [MatrixDataSource]
    public async Task FormField_Binds_OrGives400(
        [Matrix(MinimalPath, MinimalModelPath, MvcPath, MvcModelPath)] string path,
        [Matrix("1984", "1984-07", "1984-07-05", "1984-7")] string text)
    {
        using var content = new FormUrlEncodedContent([new KeyValuePair<string, string>(Field, text)]);
        using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(path, UriKind.Relative));
        request.Content = content;

        await AssertBinds(request, text).ConfigureAwait(false);
    }

    [Test]
    [MatrixDataSource]
    public async Task QueryValue_Binds_OrGives400(
        [Matrix(MinimalPath, MvcPath, MvcPath + "-optional")] string path,
        [Matrix("1984", "1984-07", "1984-07-05", "1984-7")] string text)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, new Uri($"{path}?{Field}={text}", UriKind.Relative));

        await AssertBinds(request, text).ConfigureAwait(false);
    }

    private static async Task AssertBinds(HttpRequestMessage request, string text)
    {
        var builder = TestHostBuilder.Create(Environments.Production);
        builder.Services.AddCivitasIdSwedenAspNetCore();
        builder.Services.AddControllers().AddApplicationPart(typeof(BindingProbeController).Assembly);
        var app = builder.Build();
        await using var appDisposal = app.ConfigureAwait(false);
        app.MapControllers();
        app.MapGet(MinimalPath, static (PartialBirthDate born) => born);
        app.MapPost(MinimalPath, static ([FromForm] PartialBirthDate born) => born).DisableAntiforgery();
        app.MapPost(MinimalModelPath, static ([FromForm] BirthDateProbeModel model) => model.Born).DisableAntiforgery();
        await app.StartAsync().ConfigureAwait(false);

        using var client = app.GetTestClient();
        using var response = await client.SendAsync(request).ConfigureAwait(false);

        if (PartialBirthDate.TryParse(text, null, out var expected))
        {
            await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.OK);
            await Assert.That(await response.Content.ReadFromJsonAsync<PartialBirthDate>().ConfigureAwait(false)).IsEqualTo(expected);
        }
        else
        {
            await Assert.That(response.StatusCode).IsEqualTo(HttpStatusCode.BadRequest);
        }
    }
}
