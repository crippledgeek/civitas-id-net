using Civitas.Id.Sweden.Json.Converters;
using Microsoft.Extensions.Options;

namespace Civitas.Id.Sweden.Json.Options;

/// <summary>
/// Fails <see cref="CivitasIdSwedenJsonOptions"/> whose <see cref="CivitasIdSwedenJsonOptions.PersonnummerFormat"/>
/// JSON cannot write, with the message <c>"PersonnummerFormat {format}: {reason}"</c>, the reason being
/// <see cref="CivitasIdSwedenJsonConverters.RejectionReason"/>. Plumbing only: which formats are rejected, and why,
/// is the Json package's. A class of its own because <c>OptionsBuilder.Validate</c> and
/// <c>ValidateOptions&lt;T&gt;</c> take a fixed failure message.
/// </summary>
/// <param name="optionsName">The name of the options instance the rule applies to.</param>
internal sealed class PersonnummerFormatRule(string optionsName) : IValidateOptions<CivitasIdSwedenJsonOptions>
{
    /// <summary>Validates <paramref name="options"/> when <paramref name="name"/> is the rule's; skips any other.</summary>
    public ValidateOptionsResult Validate(string? name, CivitasIdSwedenJsonOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (!string.Equals(optionsName, name, StringComparison.Ordinal))
            return ValidateOptionsResult.Skip;

        var format = options.PersonnummerFormat;
        return CivitasIdSwedenJsonConverters.RejectionReason(format) is { } reason
            ? ValidateOptionsResult.Fail($"{nameof(CivitasIdSwedenJsonOptions.PersonnummerFormat)} {format}: {reason}")
            : ValidateOptionsResult.Success;
    }
}
