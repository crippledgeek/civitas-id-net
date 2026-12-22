using Civitas.Id.Sweden.AspNetCore.Options;

namespace Civitas.Id.Sweden.AspNetCore.Constants;

/// <summary>
/// String fragments appended to <see cref="CivitasIdSwedenAspNetCoreOptions.ProblemDetailsTypeBaseUri"/>
/// to form RFC 9457 ProblemDetails <c>type</c> URIs, and the one place that appends them. Shared by
/// everything that sets such a <c>type</c>, so a fragment is written out once.
/// </summary>
internal static class ProblemTypeFragments
{
    /// <summary>
    /// Fragment used for generic 400 responses that the library normalizes
    /// (framework RFC 9110 default and null/empty Type values).
    /// </summary>
    public const string BadRequest = "bad-request";

    /// <summary>
    /// Fragment used for <c>InvalidIdNumberException</c> 400 responses
    /// emitted by <c>InvalidIdNumberExceptionHandler</c>.
    /// </summary>
    public const string InvalidIdNumber = "invalid-id-number";

    /// <summary>The <c>type</c> URI for <paramref name="fragment"/> under the configured base.</summary>
    public static string TypeUri(CivitasIdSwedenAspNetCoreOptions options, string fragment) =>
        options.ProblemDetailsTypeBaseUri + fragment;
}
