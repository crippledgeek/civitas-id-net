using System.Text.Json;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Converters;

namespace Civitas.Id.Sweden.Json.Tests.Converters;

/// <summary>
///     A sole trader's <see cref="OrganisationId" /> through the converter for <see cref="SwedishOfficialId" /> (#95),
///     in every format it accepts. The string is the bearer's number, which reads back as that person's ID: no string
///     can say it was an organisation number as well.
/// </summary>
public class SwedishOfficialIdSoleTraderJsonTests
{
    private static readonly JsonSerializerOptions TypedOptions = ConverterTesting.OptionsFor(new OrganisationIdJsonConverter());

    /// <summary>Every accepted format paired with every kind of sole trader.</summary>
    public static IEnumerable<(PnrFormat Format, SoleTrader Item)> FormatsAndSoleTraders() =>
        JsonFormats.AcceptedFormatsWith(SoleTraders.All);

    private static JsonSerializerOptions Options(PnrFormat format) =>
        ConverterTesting.OptionsFor(new SwedishOfficialIdJsonConverter(format, ConverterTesting.WrittenClock));

    private static string Write(PnrFormat format, SoleTrader kind)
    {
        SwedishOfficialId id = OrganisationId.Parse(SoleTraders.Number(kind).Long);
        return JsonSerializer.Serialize(id, Options(format));
    }

    [Test]
    [MethodDataSource(nameof(FormatsAndSoleTraders))]
    public async Task WritesTheBearersTwelveDigitNumber(PnrFormat format, SoleTrader kind)
    {
        var json = Write(format, kind);
        await UnprintedAssert.AreEqual(json, $"\"{SoleTraders.Number(kind).Long}\"").ConfigureAwait(false);
    }

    [Test]
    [MethodDataSource(nameof(FormatsAndSoleTraders))]
    public async Task WritesWhatTheOrganisationIdConverterWrites(PnrFormat format, SoleTrader kind)
    {
        var typed = JsonSerializer.Serialize(OrganisationId.Parse(SoleTraders.Number(kind).Long), TypedOptions);
        await UnprintedAssert.AreEqual(Write(format, kind), typed).ConfigureAwait(false);
    }

    [Test]
    [MethodDataSource(nameof(FormatsAndSoleTraders))]
    public async Task ReadsBackAsTheSamePerson(PnrFormat format, SoleTrader kind)
    {
        // Record equality also requires the PersonalId or CoordinationId that ToPhysicalPersonId returns.
        var original = OrganisationId.Parse(SoleTraders.Number(kind).Long);
        var read = JsonSerializer.Deserialize<SwedishOfficialId>(Write(format, kind), Options(format));
        await UnprintedAssert.AreEqual(read, original.ToPhysicalPersonId()).ConfigureAwait(false);
    }

    // The keys are two IDs but read as one, so the last entry read wins unless duplicates are rejected.
    [Test]
    [MethodDataSource(nameof(FormatsAndSoleTraders))]
    public async Task AsDictionaryKeyBesideTheBearer_KeepsOneEntryOrIsRejected(PnrFormat format, SoleTrader kind)
    {
        const int trader = 1;
        const int bearer = 2;
        var organisation = OrganisationId.Parse(SoleTraders.Number(kind).Long);
        var json = JsonSerializer.Serialize(
            new Dictionary<SwedishOfficialId, int> { [organisation] = trader, [organisation.ToPhysicalPersonId()!] = bearer },
            Options(format));
        var strict = new JsonSerializerOptions(Options(format)) { AllowDuplicateProperties = false };

        var read = JsonSerializer.Deserialize<Dictionary<SwedishOfficialId, int>>(json, Options(format))!;

        await Assert.That(read.Values.Single()).IsEqualTo(bearer);
        await Assert.That(() => { _ = JsonSerializer.Deserialize<Dictionary<SwedishOfficialId, int>>(json, strict); })
            .Throws<JsonException>();
    }
}
