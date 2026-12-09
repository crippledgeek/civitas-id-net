using System.Text.Json;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Converters;

namespace Civitas.Id.Sweden.Json.Tests.Converters;

public class SwedishOfficialIdJsonConverterTests
{
    private static readonly JsonSerializerOptions Opts = ConverterTesting.OptionsFor(new SwedishOfficialIdJsonConverter());

    public enum Bearer
    {
        CentenarianPersonnummer,
        CentenarianSamordningsnummer,
        ModernPersonnummer,
        ModernSamordningsnummer
    }

    private static PhysicalPersonId Person(Bearer bearer)
    {
        var digits = bearer switch
        {
            Bearer.CentenarianPersonnummer => OfficialNumbers.Centenarian.Long,
            Bearer.CentenarianSamordningsnummer => OfficialNumbers.CentenarianSamordningsnummer.Long,
            Bearer.ModernPersonnummer => OfficialNumbers.Modern.Long,
            Bearer.ModernSamordningsnummer => OfficialNumbers.ModernSamordningsnummer.Long,
            _ => throw new ArgumentOutOfRangeException(nameof(bearer), bearer, null)
        };
        return (PhysicalPersonId)SwedishOfficialId.ParseAny(digits);
    }

    private static JsonSerializerOptions OptionsFor(PnrFormat format, TimeProvider clock) =>
        ConverterTesting.OptionsFor(new SwedishOfficialIdJsonConverter(format, clock));

    public class Deserialize
    {
        public static IEnumerable<(string Input, Type ExpectedType)> MaterializesCorrectSubtypeInputs()
        {
            yield return (OfficialNumbers.Centenarian.Long, typeof(PersonalId));
            yield return (OfficialNumbers.CentenarianSamordningsnummer.Long, typeof(CoordinationId));
            yield return (LegalPersonNumbers.Aktiebolag.Digits, typeof(OrganisationId));
        }

        [Test]
        [MethodDataSource(nameof(MaterializesCorrectSubtypeInputs))]
        public async Task MaterializesCorrectSubtype(string input, Type expectedType)
        {
            var id = JsonSerializer.Deserialize<SwedishOfficialId>($"\"{input}\"", Opts);
            await Assert.That(id?.GetType()).IsEqualTo(expectedType);
        }

        [Test]
        public async Task ThrowsJsonException_OnNull()
        {
            await Assert.That(() => JsonSerializer.Deserialize<SwedishOfficialId>("null", Opts))
                .Throws<JsonException>();
        }

        [Test]
        public async Task ThrowsException_OnMalformed()
        {
            await Assert.That(() => JsonSerializer.Deserialize<SwedishOfficialId>("\"not-an-id\"", Opts))
                .ThrowsException();
        }
    }

    public class Serialize
    {
        [Test]
        public async Task WritesLongFormat_ForPersonalId()
        {
            SwedishOfficialId id = PersonalId.Parse(OfficialNumbers.Centenarian.Long);
            var json = JsonSerializer.Serialize(id, Opts);
            await Assert.That(json).IsEqualTo($"\"{OfficialNumbers.Centenarian.Long}\"");
        }

        [Test]
        public async Task WritesLongFormat_ForCoordinationId()
        {
            SwedishOfficialId id = CoordinationId.Parse(OfficialNumbers.CentenarianSamordningsnummer.Long);
            var json = JsonSerializer.Serialize(id, Opts);
            await Assert.That(json).IsEqualTo($"\"{OfficialNumbers.CentenarianSamordningsnummer.Long}\"");
        }

        [Test]
        public async Task WritesTenDigits_ForLegalPerson()
        {
            SwedishOfficialId id = OrganisationId.Parse(LegalPersonNumbers.Aktiebolag.Digits);
            var json = JsonSerializer.Serialize(id, Opts);
            await Assert.That(json).IsEqualTo($"\"{LegalPersonNumbers.Aktiebolag.Digits}\"");
        }
    }

    public class WrittenFormats
    {
        public static IEnumerable<(PnrFormat Format, Bearer Bearer)> FormatsAndBearers() =>
            ConverterTesting.AcceptedFormats().SelectMany(_ => Enum.GetValues<Bearer>(), (format, bearer) => (format, bearer));

        public static IEnumerable<(PnrFormat Format, SoleTrader Kind)> FormatsAndSoleTraders() =>
            ConverterTesting.AcceptedFormats().SelectMany(_ => SoleTraders.All, (format, kind) => (format, kind));

        [Test]
        [MethodDataSource(nameof(FormatsAndBearers))]
        public async Task WritesTheChosenFormat(PnrFormat format, Bearer bearer)
        {
            var clock = MidYear.ClockIn(ConverterTesting.WrittenYear);
            var person = Person(bearer);

            await ConverterTesting.AssertWrites<SwedishOfficialId>(person, OptionsFor(format, clock), person.Format(format, clock))
                .ConfigureAwait(false);
        }

        [Test]
        [MethodDataSource(nameof(FormatsAndBearers))]
        public async Task RoundTripsInTheYearWritten(PnrFormat format, Bearer bearer)
        {
            var options = OptionsFor(format, MidYear.ClockIn(ConverterTesting.WrittenYear));

            await ConverterTesting.AssertRoundTrips<SwedishOfficialId>(Person(bearer), options, options)
                .ConfigureAwait(false);
        }

        [Test]
        [MethodDataSource(nameof(FormatsAndSoleTraders))]
        public async Task WritesOrganisationIdAsRoundTripString_InEveryFormat(PnrFormat format, SoleTrader kind)
        {
            var id = OrganisationId.Parse(SoleTraders.Number(kind).Long);

            await ConverterTesting.AssertWrites<SwedishOfficialId>(
                id, OptionsFor(format, MidYear.ClockIn(ConverterTesting.WrittenYear)), id.ToRoundTripString())
                .ConfigureAwait(false);
        }

        [Test]
        [MethodDataSource(typeof(ConverterTesting), nameof(ConverterTesting.AcceptedFormats))]
        public async Task WritesLegalPersonAsRoundTripString_InEveryFormat(PnrFormat format)
        {
            var id = OrganisationId.Parse(LegalPersonNumbers.Aktiebolag.Digits);

            await ConverterTesting.AssertWrites<SwedishOfficialId>(
                id, OptionsFor(format, MidYear.ClockIn(ConverterTesting.WrittenYear)), id.ToRoundTripString())
                .ConfigureAwait(false);
        }
    }

    public class Rejections
    {
        [Test]
        [MethodDataSource(typeof(ConverterTesting), nameof(ConverterTesting.RejectedFormats))]
        public async Task Constructor_RejectsFormat(PnrFormat format)
        {
            await ConverterTesting.AssertRejected(() => _ = new SwedishOfficialIdJsonConverter(format), format)
                .ConfigureAwait(false);
        }
    }

    public class DefaultConstruction
    {
        [Test]
        public async Task ParameterlessConstructor_WritesLongFormat()
        {
            var id = Person(Bearer.CentenarianPersonnummer);

            var json = JsonSerializer.Serialize<SwedishOfficialId>(id, Opts);

            await UnprintedAssert.AreEqual(json, $"\"{id.LongFormat()}\"").ConfigureAwait(false);
        }

        [Test]
        public async Task AttributeOnProperty_UsesParameterlessConstructor()
        {
            var holder = new SwedishOfficialIdHolder { Id = Person(Bearer.CentenarianPersonnummer) };

            var json = JsonSerializer.Serialize(holder, SwedishOfficialIdAttributeContext.Default.SwedishOfficialIdHolder);

            await UnprintedAssert.AreEqual(json, $"{{\"Id\":\"{holder.Id.LongFormat()}\"}}").ConfigureAwait(false);
        }
    }
}

internal sealed class SwedishOfficialIdHolder
{
    [JsonConverter(typeof(SwedishOfficialIdJsonConverter))]
    public required SwedishOfficialId Id { get; init; }
}

[JsonSerializable(typeof(SwedishOfficialIdHolder))]
internal sealed partial class SwedishOfficialIdAttributeContext : JsonSerializerContext;
