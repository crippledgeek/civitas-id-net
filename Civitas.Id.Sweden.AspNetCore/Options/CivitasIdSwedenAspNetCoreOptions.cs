using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Converters;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.AspNetCore.Options;

/// <summary>Options for the Civitas.Id.Sweden ASP.NET Core integration.</summary>
[PublicAPI]
public sealed class CivitasIdSwedenAspNetCoreOptions
{
    /// <summary>
    /// The format used when serializing Swedish ID numbers to JSON.
    /// Defaults to <see cref="PnrFormat.LongFormat"/>.
    /// The app fails to start with a format JSON cannot write, with a message naming the format and the reason
    /// <see cref="CivitasIdSwedenJsonConverters.RejectionReason"/> gives.
    /// </summary>
    /// <remarks>
    /// <para>
    /// A <see cref="TimeProvider"/> registered in DI decides two things: the year the inferred separator of
    /// <see cref="PnrFormat.LongFormatWithSeparator"/> and <see cref="PnrFormat.ShortFormatWithSeparator"/> is
    /// written against, and the century of a 10-digit value read from JSON, whatever the format. Without one, the
    /// system clock in Stockholm civil time decides both. Route and query values do not pass through JSON: the century
    /// of a 10-digit one is always read against the system clock.
    /// </para>
    /// <para>
    /// With <see cref="PnrFormat.ShortFormatWithSeparator"/>, writing a person whose birth year is not among the 200
    /// up to and including the year of writing throws <see cref="System.Text.Json.JsonException"/>, because the text
    /// would not read back as the same person. The long formats write every person. Reading still accepts such a
    /// number, so an app that stores one then fails every time it writes JSON that contains it: reject birth years
    /// outside the 200 on input, or use a long format.
    /// </para>
    /// </remarks>
    public PnrFormat JsonFormat { get; set; } = PnrFormat.LongFormat;

    /// <summary>
    /// Base URI prepended to per-reason error-type fragments in RFC 9457
    /// ProblemDetails responses. Must be an absolute https or http URI that
    /// ends with a forward slash and has no user info, query or fragment.
    /// Whitespace and every other character a URI does not allow must be
    /// percent-encoded, and an international host name written in its
    /// <c>xn--</c> form; otherwise the app does not start. Default: <c>https://civitas-id.dev/errors/</c>.
    /// </summary>
    /// <remarks>
    /// A <see cref="string"/> rather than a <see cref="Uri"/> because the fragments are appended to the text exactly
    /// as configured, and changing the type would break callers of 1.0.
    /// </remarks>
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1056:URI-like properties should not be strings",
        Justification = "The fragments are appended to the text exactly as configured, and changing the type would break callers of 1.0.")]
    public string ProblemDetailsTypeBaseUri { get; set; } = "https://civitas-id.dev/errors/";

    /// <summary>
    /// Optional delegate that replaces the <c>input</c> value in ProblemDetails responses, for example with a fixed
    /// text that hides the length too. It receives <see cref="InvalidIdNumberException.RedactedInput"/>, which has
    /// every character masked: <c>[empty]</c> for empty input, and <c>[null]</c> when the exception has none.
    /// </summary>
    /// <remarks>
    /// Not bindable from appsettings.json (delegate). Set via the
    /// <see cref="Action{T}"/> overload of <c>AddCivitasIdSwedenAspNetCore</c>.
    /// </remarks>
    public Func<string, string>? RedactInput { get; set; }
}
