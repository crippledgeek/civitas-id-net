using Civitas.Id.Sweden.Json.Converters;
using Microsoft.Extensions.Options;

namespace Civitas.Id.Sweden.AspNetCore.Options;

/// <summary>
/// Fails <see cref="CivitasIdSwedenAspNetCoreOptions"/> whose <see cref="CivitasIdSwedenAspNetCoreOptions.JsonFormat"/>
/// <see cref="CivitasIdSwedenJsonConverters.IsSupported"/> rejects, naming the format. A rule of its own rather than
/// <c>OptionsBuilder.Validate</c>, whose failure message is fixed and so cannot name the format. Its message is the
/// only one a user sees for a rejected format: the bridge that copies this format into the Json package's
/// <c>PersonnummerFormat</c> reads these options first, so the failure stops it before the Json package's own rule,
/// which carries the reason, can run.
/// </summary>
/// <param name="optionsName">The name of the options instance the rule applies to.</param>
internal sealed class JsonFormatRule(string optionsName) : IValidateOptions<CivitasIdSwedenAspNetCoreOptions>
{
    /// <summary>Validates <paramref name="options"/> when <paramref name="name"/> is the rule's; skips any other.</summary>
    public ValidateOptionsResult Validate(string? name, CivitasIdSwedenAspNetCoreOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (!string.Equals(optionsName, name, StringComparison.Ordinal))
            return ValidateOptionsResult.Skip;

        var format = options.JsonFormat;
        return CivitasIdSwedenJsonConverters.IsSupported(format)
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(
                $"JsonFormat {format} is not a format JSON can write; see CivitasIdSwedenJsonConverters.IsSupported.");
    }
}
