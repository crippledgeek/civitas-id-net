using System.Text.Json;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Json.Converters;

namespace Civitas.Id.Sweden.Json.Tests.Converters;

public class OrganisationIdJsonConverterTests
{
    private static readonly JsonSerializerOptions Opts = new()
    {
        Converters = { new OrganisationIdJsonConverter() }
    };

    public class Serialize
    {
        [Test]
        public async Task WritesLongFormatString_ForLegalPerson()
        {
            var id = OrganisationId.Parse(LegalPersonNumbers.Aktiebolag.Digits);
            var json = JsonSerializer.Serialize(id, Opts);
            await Assert.That(json).IsEqualTo($"\"{LegalPersonNumbers.Aktiebolag.Digits}\"");
        }

        [Test]
        [MethodDataSource(typeof(SoleTraders), nameof(SoleTraders.All))]
        public async Task WritesTheBearersTwelveDigitNumber_ForSoleTrader(SoleTrader kind)
        {
            // The 10-digit form drops the century, so it cannot be read back (#95).
            var number = SoleTraders.Number(kind);
            var json = JsonSerializer.Serialize(OrganisationId.Parse(number.Long), Opts);
            await UnprintedAssert.AreEqual(json, $"\"{number.Long}\"").ConfigureAwait(false);
        }
    }

    public class Deserialize
    {
        [Test]
        public async Task ParsesTenDigitString()
        {
            var id = JsonSerializer.Deserialize<OrganisationId>($"\"{LegalPersonNumbers.Aktiebolag.Digits}\"", Opts);
            await Assert.That(id).IsNotNull();
            await Assert.That(id!.LongFormat()).IsEqualTo(LegalPersonNumbers.Aktiebolag.Digits);
        }

        [Test]
        public async Task ParsesEnskildFirmaPersonnummer()
        {
            var id = JsonSerializer.Deserialize<OrganisationId>($"\"{OfficialNumbers.Centenarian.Long}\"", Opts);
            await Assert.That(id).IsNotNull();
            await UnprintedAssert.AreEqual(id!.LongFormat(), OfficialNumbers.Centenarian.Short).ConfigureAwait(false);
        }

        [Test]
        public async Task ThrowsJsonException_OnNull()
        {
            await Assert.That(() => JsonSerializer.Deserialize<OrganisationId>("null", Opts))
                .Throws<JsonException>();
        }

        [Test]
        public async Task ThrowsException_OnMalformed()
        {
            await Assert.That(() => JsonSerializer.Deserialize<OrganisationId>("\"not-an-org\"", Opts))
                .ThrowsException();
        }
    }

    public class RoundTrip
    {
        public static IEnumerable<string> RoundTripsInputs()
        {
            yield return LegalPersonNumbers.Aktiebolag.Digits;
            yield return LegalPersonNumbers.Aktiebolag.WithHyphen;
        }

        [Test]
        [MethodDataSource(nameof(RoundTripsInputs))]
        public async Task RoundTrips(string input)
        {
            var original = OrganisationId.Parse(input);
            var json = JsonSerializer.Serialize(original, Opts);
            var roundTripped = JsonSerializer.Deserialize<OrganisationId>(json, Opts);
            await Assert.That(roundTripped).IsEqualTo(original);
        }

        [Test]
        [MethodDataSource(typeof(SoleTraders), nameof(SoleTraders.All))]
        public async Task RoundTrips_SoleTrader(SoleTrader kind)
        {
            var original = OrganisationId.Parse(SoleTraders.Number(kind).Long);
            var json = JsonSerializer.Serialize(original, Opts);
            var roundTripped = JsonSerializer.Deserialize<OrganisationId>(json, Opts);
            await UnprintedAssert.AreEqual(roundTripped, original).ConfigureAwait(false);
        }
    }
}
