using System.Text.Json;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Json.Converters;

namespace Civitas.Id.Sweden.Json.Tests.Converters;

/// <summary>
///     A sole trader's <see cref="OrganisationId" /> through both converters for <see cref="SwedishOfficialId" /> (#95),
///     in one file so the same cases run against both. The string is the bearer's number, which reads back as that
///     person's ID: no string can say it was an organisation number as well.
/// </summary>
public class SwedishOfficialIdSoleTraderJsonTests
{
    private static readonly JsonSerializerOptions TypedOptions = new()
    {
        Converters = { new OrganisationIdJsonConverter() }
    };

    private static readonly JsonSerializerOptions LongFormatOptions = new()
    {
        Converters = { new SwedishOfficialIdLongFormatJsonConverter() }
    };

    private static readonly JsonSerializerOptions ShortFormatOptions = new()
    {
        Converters = { new SwedishOfficialIdShortFormatJsonConverter() }
    };

    private static JsonSerializerOptions Options(PolymorphicConverter converter)
    {
        return converter switch
        {
            PolymorphicConverter.LongFormat => LongFormatOptions,
            PolymorphicConverter.ShortFormat => ShortFormatOptions,
            _ => throw new ArgumentOutOfRangeException(nameof(converter), converter, null)
        };
    }

    private static string Write(PolymorphicConverter converter, SoleTrader kind)
    {
        SwedishOfficialId id = OrganisationId.Parse(SoleTraders.Number(kind).Long);
        return JsonSerializer.Serialize(id, Options(converter));
    }

    [Test]
    [MatrixDataSource]
    public async Task WritesTheBearersTwelveDigitNumber(PolymorphicConverter converter, SoleTrader kind)
    {
        var json = Write(converter, kind);
        await UnprintedAssert.AreEqual(json, $"\"{SoleTraders.Number(kind).Long}\"").ConfigureAwait(false);
    }

    [Test]
    [MatrixDataSource]
    public async Task WritesWhatTheOrganisationIdConverterWrites(PolymorphicConverter converter, SoleTrader kind)
    {
        var typed = JsonSerializer.Serialize(OrganisationId.Parse(SoleTraders.Number(kind).Long), TypedOptions);
        await UnprintedAssert.AreEqual(Write(converter, kind), typed).ConfigureAwait(false);
    }

    [Test]
    [MatrixDataSource]
    public async Task ReadsBackAsTheSamePerson(PolymorphicConverter converter, SoleTrader kind)
    {
        // Record equality also requires the PersonalId or CoordinationId that ToPhysicalPersonId returns.
        var original = OrganisationId.Parse(SoleTraders.Number(kind).Long);
        var read = JsonSerializer.Deserialize<SwedishOfficialId>(Write(converter, kind), Options(converter));
        await UnprintedAssert.AreEqual(read, original.ToPhysicalPersonId()).ConfigureAwait(false);
    }
}
