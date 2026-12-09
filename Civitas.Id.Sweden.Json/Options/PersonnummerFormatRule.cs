using Civitas.Id.Sweden.Json.Converters;
using Microsoft.Extensions.Options;

namespace Civitas.Id.Sweden.Json.Options;

/// <summary>
/// Fails <see cref="CivitasIdSwedenJsonOptions"/> whose <see cref="CivitasIdSwedenJsonOptions.PersonnummerFormat"/>
/// <see cref="CivitasIdSwedenJsonConverters.IsSupported"/> rejects, naming the format and the reason. A rule of its
/// own rather than <c>OptionsBuilder.Validate</c>, whose failure message is fixed and so cannot name the format.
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
        return CivitasIdSwedenJsonConverters.IsSupported(format)
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(
                $"PersonnummerFormat is rejected. {CivitasIdSwedenJsonConverters.Rejection(format)}");
    }
}
