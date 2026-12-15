using Civitas.Id.Sweden.AspNetCore.Options;
using Civitas.Id.Sweden.Json.Options;
using Microsoft.Extensions.Options;

namespace Civitas.Id.Sweden.AspNetCore.Json;

/// <summary>
/// Sets the Json package's <see cref="CivitasIdSwedenJsonOptions.PersonnummerFormat"/> from
/// <see cref="CivitasIdSwedenAspNetCoreOptions.JsonFormat"/>. A class, so that it is registered once: a lambda added
/// again by a later call would override a format the app set in between.
/// </summary>
internal sealed class JsonFormatSetup(IOptions<CivitasIdSwedenAspNetCoreOptions> aspNetCoreOptions)
    : IConfigureOptions<CivitasIdSwedenJsonOptions>
{
    /// <inheritdoc />
    public void Configure(CivitasIdSwedenJsonOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        options.PersonnummerFormat = aspNetCoreOptions.Value.JsonFormat;
    }
}
