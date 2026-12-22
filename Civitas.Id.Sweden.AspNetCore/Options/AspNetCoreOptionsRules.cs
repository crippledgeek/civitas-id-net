using Civitas.Id.Sweden.Json.Converters;
using Microsoft.Extensions.Options;

namespace Civitas.Id.Sweden.AspNetCore.Options;

/// <summary>
/// The rules for <see cref="CivitasIdSwedenAspNetCoreOptions"/>. A class because <c>OptionsBuilder.Validate</c> takes
/// a fixed failure message and registers its rule again on every call.
/// </summary>
/// <remarks>
/// <see cref="CivitasIdSwedenAspNetCoreOptions.JsonFormat"/>, when set, must be a format JSON can write. The message is
/// <c>"JsonFormat {format}: {reason}"</c> that <see cref="CivitasIdSwedenJsonConverters.RejectionMessage"/> gives:
/// which formats are rejected, and why, is the converters'. It is the message a user sees for a rejected format: the
/// setup that copies this format into the Json package's <c>PersonnummerFormat</c> reads these options first, so this
/// failure stops it before the Json package's rule runs.
/// <para>
/// <see cref="CivitasIdSwedenAspNetCoreOptions.ProblemDetailsTypeBaseUri"/> must be a base that a fragment such as
/// <c>bad-request</c> can be appended to as text.
/// </para>
/// </remarks>
internal sealed class AspNetCoreOptionsRules : IValidateOptions<CivitasIdSwedenAspNetCoreOptions>
{
    private const string ProblemDetailsTypeBaseUriMessage =
        "ProblemDetailsTypeBaseUri must be an absolute https or http URI ending with '/', must not contain user info, a query or a fragment, and must percent-encode whitespace and every other character a URI does not allow.";

    /// <summary>Validates <paramref name="options"/>, whatever their <paramref name="name"/>.</summary>
    public ValidateOptionsResult Validate(string? name, CivitasIdSwedenAspNetCoreOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var result = new ValidateOptionsResultBuilder();
        if (options.JsonFormat is { } format
            && CivitasIdSwedenJsonConverters.RejectionMessage(
                nameof(CivitasIdSwedenAspNetCoreOptions.JsonFormat), format) is { } message)
            result.AddError(message);
        if (!IsTypeBaseUri(options.ProblemDetailsTypeBaseUri))
            result.AddError(ProblemDetailsTypeBaseUriMessage);
        return result.Build();
    }

    // The fragments are appended to the text as configured, so the text itself must be a valid URI. Uri escapes and
    // trims its own copy, and IsWellFormedUriString accepts outer whitespace and non-ASCII text.
    private static bool IsTypeBaseUri(string text) =>
        Uri.TryCreate(text, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)
        && string.IsNullOrEmpty(uri.Query)
        && string.IsNullOrEmpty(uri.Fragment)
        && Uri.IsWellFormedUriString(text, UriKind.Absolute)
        && text.All(static c => c is > ' ' and <= '~')
        && text.Split('/') is [_, "", var authority, ..] && !authority.Contains('@', StringComparison.Ordinal)
        && text.EndsWith('/');
}
