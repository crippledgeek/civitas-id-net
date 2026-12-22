using Civitas.Id.Sweden.Json.Converters;
using Microsoft.Extensions.Options;

namespace Civitas.Id.Sweden.Json.Options;

/// <summary>
/// Fails <see cref="CivitasIdSwedenJsonOptions"/> whose <see cref="CivitasIdSwedenJsonOptions.PersonnummerFormat"/>
/// JSON cannot write, with the message <c>"PersonnummerFormat {format}: {reason}"</c> that
/// <see cref="CivitasIdSwedenJsonConverters.RejectionMessage"/> gives. Plumbing only: which formats are rejected, and
/// why, is the converters'. A class of its own because <c>OptionsBuilder.Validate</c> takes a fixed failure message
/// and registers its rule again on every call.
/// </summary>
internal sealed class PersonnummerFormatRule : IValidateOptions<CivitasIdSwedenJsonOptions>
{
    /// <summary>Validates <paramref name="options"/>, whatever their <paramref name="name"/>.</summary>
    public ValidateOptionsResult Validate(string? name, CivitasIdSwedenJsonOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        return CivitasIdSwedenJsonConverters.RejectionMessage(
                nameof(CivitasIdSwedenJsonOptions.PersonnummerFormat), options.PersonnummerFormat) is { } message
            ? ValidateOptionsResult.Fail(message)
            : ValidateOptionsResult.Success;
    }
}
