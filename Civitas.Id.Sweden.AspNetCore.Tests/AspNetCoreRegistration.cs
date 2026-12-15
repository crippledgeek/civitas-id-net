using System.Diagnostics;
using Civitas.Id.Sweden.AspNetCore.Extensions;
using Civitas.Id.Sweden.AspNetCore.Options;
using Civitas.Id.Sweden.Format;

namespace Civitas.Id.Sweden.AspNetCore.Tests;

/// <summary>Registering the ASP.NET Core integration through either overload that takes options.</summary>
internal static class AspNetCoreRegistration
{
    /// <summary>
    ///     Registers through <paramref name="overload" /> the format and base URI of <paramref name="wanted" />.
    ///     Configuration binds the format's string form: its name, or its number when it has none.
    /// </summary>
    public static void Register(
        IServiceCollection services, RegistrationOverload overload, CivitasIdSwedenAspNetCoreOptions wanted)
    {
        _ = overload switch
        {
            RegistrationOverload.Action => services.AddCivitasIdSwedenAspNetCore(o =>
            {
                o.JsonFormat = wanted.JsonFormat;
                o.ProblemDetailsTypeBaseUri = wanted.ProblemDetailsTypeBaseUri;
            }),
            RegistrationOverload.Configuration => services.AddCivitasIdSwedenAspNetCore(
                new ConfigurationBuilder()
                    .AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        [nameof(CivitasIdSwedenAspNetCoreOptions.JsonFormat)] = wanted.JsonFormat.ToString(),
                        [nameof(CivitasIdSwedenAspNetCoreOptions.ProblemDetailsTypeBaseUri)] =
                            wanted.ProblemDetailsTypeBaseUri
                    })
                    .Build()),
            _ => throw new UnreachableException($"Unknown overload {overload}.")
        };
    }

    /// <summary>Registers <paramref name="format" /> through <paramref name="overload" />, with the default base URI.</summary>
    public static void Register(IServiceCollection services, RegistrationOverload overload, PnrFormat format) =>
        Register(services, overload, new CivitasIdSwedenAspNetCoreOptions { JsonFormat = format });
}
