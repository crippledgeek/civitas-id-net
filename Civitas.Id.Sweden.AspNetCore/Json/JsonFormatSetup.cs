using Civitas.Id.Sweden.AspNetCore.Options;
using Civitas.Id.Sweden.Json.Converters;
using Civitas.Id.Sweden.Json.Options;
using Microsoft.Extensions.Options;

namespace Civitas.Id.Sweden.AspNetCore.Json;

/// <summary>
/// Sets the Json package's <see cref="CivitasIdSwedenJsonOptions.PersonnummerFormat"/> to
/// <see cref="CivitasIdSwedenAspNetCoreOptions.JsonFormat"/> when the app has set that. After every configuration of
/// the Json options, so that the result does not depend on the order of the registrations.
/// </summary>
internal sealed class JsonFormatSetup(IOptions<CivitasIdSwedenAspNetCoreOptions> aspNetCoreOptions)
    : IPostConfigureOptions<CivitasIdSwedenJsonOptions>
{
    /// <inheritdoc />
    public void PostConfigure(string? name, CivitasIdSwedenJsonOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        // A named instance is the app's own: only the default one is written to JSON by this package.
        if (name != Microsoft.Extensions.Options.Options.DefaultName)
            return;

        // Read even when unset: it validates these options, whose failure is then the one a user sees. A rejected
        // PersonnummerFormat is kept, so that the Json package's rule stops the app as its documentation says.
        if (aspNetCoreOptions.Value.JsonFormat is { } format
            && CivitasIdSwedenJsonConverters.RejectionReason(options.PersonnummerFormat) is null)
            options.PersonnummerFormat = format;
    }
}
