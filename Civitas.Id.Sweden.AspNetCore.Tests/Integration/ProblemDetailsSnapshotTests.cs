using Civitas.Id.Sweden.Fakers;

namespace Civitas.Id.Sweden.AspNetCore.Tests.Integration;

// Verify.TUnit auto-initializes via [ModuleInitializer]; no [UsesVerify] needed.
// Each test uses its own IntegrationTestFixture instance (per-test pattern, see
// ErrorPathTests.cs). Snapshots pin the ProblemDetails wire format emitted by
// InvalidIdNumberExceptionHandler.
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
        var fx = await IntegrationTestFixture.CreateAsync().ConfigureAwait(false);
        await using var fxDisposal = fx.ConfigureAwait(false);
        var resp = await fx.Client.GetAsync(new Uri($"/{route}/{rejected}", UriKind.Relative)).ConfigureAwait(false);
        var body = ScrubTraceId(await resp.Content.ReadAsStringAsync().ConfigureAwait(false));
        var masked = body.Contains($"\"input\":\"{new string('*', rejected.Length)}\"", StringComparison.Ordinal)
            && !body.Contains(rejected, StringComparison.Ordinal);
        await Assert.That(masked).IsTrue();
        await Verify(body, "json").UseFileName($"{snapshot}_ProblemDetails");
    }

    private static string WithDefect(IdDefect defect) => PersonalIdFaker.WithSeed(1).Generate(defect).Text;

    [Test]
    public Task PersonalId_Malformed() =>
        VerifyRejection("customers-strict", OfficialNumbers.Modern.WithLettersInSerial, nameof(PersonalId_Malformed));

    [Test]
    public Task PersonalId_InvalidChecksum() =>
        VerifyRejection("customers-strict", OfficialNumbers.Modern.WithWrongCheckDigit, nameof(PersonalId_InvalidChecksum));

    [Test]
    public Task PersonalId_InvalidDate() =>
        VerifyRejection("customers-strict", WithDefect(IdDefect.NonLeapFebruary29), nameof(PersonalId_InvalidDate));

    [Test]
    public Task PersonalId_TooShort() =>
        VerifyRejection("customers-strict", "123", nameof(PersonalId_TooShort));

    [Test]
    public Task PersonalId_TooLong() =>
        VerifyRejection("customers-strict", OfficialNumbers.Modern.Long + "XXX", nameof(PersonalId_TooLong));

    [Test]
    public Task OrganisationId_ImpossibleMonth() =>
        VerifyRejection("orgs-strict", WithDefect(IdDefect.ImpossibleMonth), nameof(OrganisationId_ImpossibleMonth));
}
