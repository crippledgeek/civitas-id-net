namespace Civitas.Id.Sweden.AspNetCore.Tests.Integration;

// Verify.TUnit auto-initializes via [ModuleInitializer]; no [UsesVerify] needed.
// Each test uses its own IntegrationTestFixture instance (per-test pattern, see
// ErrorPathTests.cs). Snapshots pin the ProblemDetails wire format emitted by
// InvalidIdNumberExceptionHandler.
//
// REASON TAXONOMY NOTE (#15 investigation):
// The Parse(string) entry points on PersonalId / OrganisationId today always
// throw InvalidIdNumberException with Reason = InvalidFormat regardless of
// whether the underlying failure was a malformed input, an invalid date, a
// checksum mismatch, or an unknown organisation form. The format-shape gate
// fires first; downstream Reason discrimination is currently lost on this
// boundary. The snapshots below intentionally lock the empirical "reason":
// "InvalidFormat" wire output. The class/test names enumerate the failure
// MODES that produced the response; the response itself does not distinguish
// them. See task #15 follow-up for surfacing finer-grained reasons through
// the Parse pipeline.
public sealed partial class ProblemDetailsSnapshotTests
{
    // traceId is W3C trace-context-formatted and non-deterministic per request:
    // "00-<32 hex>-<16 hex>-<2 hex>". Replace with a stable placeholder.
    [System.Text.RegularExpressions.GeneratedRegex("\"traceId\":\"[^\"]*\"")]
    private static partial System.Text.RegularExpressions.Regex TraceIdRegex();

    private static string ScrubTraceId(string body) =>
        TraceIdRegex().Replace(body, "\"traceId\":\"<scrubbed>\"");

    // The masking is checked before Verify, which prints the whole body when a snapshot differs.
    private static async Task VerifyRejection(string route, string rejected, string snapshot)
    {
        await using var fx = await IntegrationTestFixture.CreateAsync();
        var resp = await fx.Client.GetAsync(new Uri($"/{route}/{rejected}", UriKind.Relative));
        var body = ScrubTraceId(await resp.Content.ReadAsStringAsync());
        var masked = body.Contains($"\"input\":\"{new string('*', rejected.Length)}\"", StringComparison.Ordinal)
            && !body.Contains(rejected, StringComparison.Ordinal);
        await Assert.That(masked).IsTrue();
        await Verify(body, "json").UseFileName($"{snapshot}_ProblemDetails");
    }

    [Test]
    public Task PersonalId_Malformed() =>
        VerifyRejection("customers-strict", "19811218bad9", nameof(PersonalId_Malformed));

    [Test]
    public Task PersonalId_InvalidChecksum() =>
        VerifyRejection("customers-strict", OfficialNumbers.Modern.WithWrongCheckDigit, nameof(PersonalId_InvalidChecksum));

    [Test]
    public Task PersonalId_InvalidDate() =>
        VerifyRejection("customers-strict", "199002309876", nameof(PersonalId_InvalidDate));

    [Test]
    public Task PersonalId_TooShort() =>
        VerifyRejection("customers-strict", "123", nameof(PersonalId_TooShort));

    [Test]
    public Task PersonalId_TooLong() =>
        VerifyRejection("customers-strict", OfficialNumbers.Modern.Long + "XXX", nameof(PersonalId_TooLong));

    [Test]
    public Task OrganisationId_UnknownForm() =>
        VerifyRejection("orgs-strict", "0000001234", nameof(OrganisationId_UnknownForm));
}
