using Microsoft.AspNetCore.TestHost;

namespace Civitas.Id.Sweden.AspNetCore.Tests.Integration.TestApp;

/// <summary>Creates the in-memory host builder that the integration tests share.</summary>
internal static class TestHostBuilder
{
    /// <summary>Without log providers, because the host logs the request path, which can hold an ID number.</summary>
    internal static WebApplicationBuilder Create(string environment)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment });
        builder.WebHost.UseTestServer();
        builder.Logging.ClearProviders();
        return builder;
    }
}
