using System.ComponentModel.DataAnnotations;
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
    /// Registration fails at startup for a format JSON cannot write, with a message naming the format and the reason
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
    /// ProblemDetails responses. Must be a non-empty absolute URI ending
    /// with a forward slash. Default: <c>https://civitas-id.dev/errors/</c>.
    /// </summary>
    /// <remarks>
    /// Typed as <see cref="string"/> rather than <see cref="Uri"/> so the
    /// value binds cleanly from <c>appsettings.json</c> without a custom
    /// converter; validated at startup via the options validation chain.
    /// </remarks>
    [Required(AllowEmptyStrings = false)]
    [System.Diagnostics.CodeAnalysis.SuppressMessage("Design", "CA1056:URI-like properties should not be strings",
        Justification = "Bound from IConfiguration; Uri does not round-trip through JSON config without a converter.")]
    public string ProblemDetailsTypeBaseUri { get; set; } = "https://civitas-id.dev/errors/";

    /// <summary>
    /// Optional delegate to further redact the ID-number input before it
    /// appears in ProblemDetails responses or log output. When set, the
    /// delegate receives the exception's built-in PII-safe redacted form
    /// and may produce a stricter redaction.
    /// </summary>
    /// <remarks>
    /// <para>Not bindable from appsettings.json (delegate). Set via the
    /// <see cref="Action{T}"/> overload of <c>AddCivitasIdSwedenAspNetCore</c>.</para>
    /// <para><b>Contract:</b> the delegate MUST return a string containing equal or
    /// fewer identifying characters than the input it receives. Returning a string
    /// longer than the input, or one that reveals additional digits of the original
    /// ID, re-introduces PII risk that the library cannot guard against.</para>
    /// </remarks>
    /// <example>
    /// Bridging to Microsoft.Extensions.Compliance.Redaction:
    /// <code>
    /// var provider = sp.GetRequiredService&lt;IRedactorProvider&gt;();
    /// opts.RedactInput = s => provider.GetRedactor(DataClassifications.PrivateData)
    ///     .Redact(s, destination: stackalloc char[s.Length]);
    /// </code>
    /// </example>
    public Func<string, string>? RedactInput { get; set; }
}
