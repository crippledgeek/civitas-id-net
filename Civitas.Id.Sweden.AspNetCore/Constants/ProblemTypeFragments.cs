namespace Civitas.Id.Sweden.AspNetCore.Constants;

/// <summary>
/// String fragments appended to <c>CivitasIdSwedenAspNetCoreOptions.ProblemDetailsTypeBaseUri</c>
/// to form RFC 9457 ProblemDetails <c>type</c> URIs. Shared by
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
}
