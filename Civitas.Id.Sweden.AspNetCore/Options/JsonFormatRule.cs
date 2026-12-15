using Civitas.Id.Sweden.Json.Converters;
using Microsoft.Extensions.Options;

namespace Civitas.Id.Sweden.AspNetCore.Options;

/// <summary>
/// Fails <see cref="CivitasIdSwedenAspNetCoreOptions"/> whose
/// <see cref="CivitasIdSwedenAspNetCoreOptions.JsonFormat"/> JSON cannot write, with the message <c>"JsonFormat
/// {format}: {reason}"</c>, the reason being <see cref="CivitasIdSwedenJsonConverters.RejectionReason"/>. Plumbing
/// only: which formats are rejected, and why, is the Json package's. A class of its own because
/// <c>OptionsBuilder.Validate</c> and <c>ValidateOptions&lt;T&gt;</c> take a fixed failure message. Its message is
/// the one a user sees for a rejected format: the bridge that copies this format into the Json package's
/// <c>PersonnummerFormat</c> reads these options first, so this failure stops it before the Json package's rule
/// runs.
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
        return CivitasIdSwedenJsonConverters.RejectionReason(format) is { } reason
            ? ValidateOptionsResult.Fail($"{nameof(CivitasIdSwedenAspNetCoreOptions.JsonFormat)} {format}: {reason}")
            : ValidateOptionsResult.Success;
    }
}
