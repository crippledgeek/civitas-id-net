using System.Text.Json;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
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
            await UnprintedAssert.AreEqual(json, $"\"{LegalPersonNumbers.Aktiebolag.Digits}\"").ConfigureAwait(false);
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
            await UnprintedAssert.AreEqual(id!.LongFormat(), LegalPersonNumbers.Aktiebolag.Digits).ConfigureAwait(false);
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
            await ConverterTesting.AssertNullRejected<OrganisationId>(Opts).ConfigureAwait(false);
        }

        [Test]
        public async Task ThrowsInvalidIdNumberException_OnMalformed()
        {
            await Assert.That(() => JsonSerializer.Deserialize<OrganisationId>("\"not-an-org\"", Opts))
                .Throws<InvalidIdNumberException>();
        }
    }

    public class RoundTrip
    {
        [Test]
        [Arguments(WrittenForm.Digits)]
        [Arguments(WrittenForm.Hyphenated)]
        public async Task RoundTrips(WrittenForm form)
        {
            var original = OrganisationId.Parse(ConverterTesting.Written(LegalPersonNumbers.Aktiebolag, form));
            var json = JsonSerializer.Serialize(original, Opts);
            var roundTripped = JsonSerializer.Deserialize<OrganisationId>(json, Opts);
            await UnprintedAssert.AreEqual(roundTripped, original).ConfigureAwait(false);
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
