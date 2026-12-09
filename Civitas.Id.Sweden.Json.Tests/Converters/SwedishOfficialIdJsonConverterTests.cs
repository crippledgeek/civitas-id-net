using System.Text.Json;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Converters;

namespace Civitas.Id.Sweden.Json.Tests.Converters;

public class SwedishOfficialIdJsonConverterTests
{
    private static readonly JsonSerializerOptions Opts = ConverterTesting.OptionsFor(new SwedishOfficialIdJsonConverter());

    private static PhysicalPersonId PersonId(NumberKind kind, BearerAge age) =>
        ConverterTesting.BearerOf(ConverterTesting.Person(kind, age));

    private static JsonSerializerOptions OptionsFor(PnrFormat format, TimeProvider clock) =>
        ConverterTesting.OptionsFor(new SwedishOfficialIdJsonConverter(format, clock));

    public class Deserialize
    {
        public enum Subject
        {
            Personnummer,
            Samordningsnummer,
            LegalPerson
        }

        [Test]
        [Arguments(Subject.Personnummer)]
        [Arguments(Subject.Samordningsnummer)]
        [Arguments(Subject.LegalPerson)]
        public async Task MaterializesCorrectSubtype(Subject subject)
        {
            var (input, expectedType) = subject switch
            {
                Subject.Personnummer => (ConverterTesting.Person(NumberKind.Personnummer, BearerAge.Centenarian).Long, typeof(PersonalId)),
                Subject.Samordningsnummer => (ConverterTesting.Person(NumberKind.Samordningsnummer, BearerAge.Centenarian).Long, typeof(CoordinationId)),
                Subject.LegalPerson => (LegalPersonNumbers.Aktiebolag.Digits, typeof(OrganisationId)),
                _ => throw new ArgumentOutOfRangeException(nameof(subject), subject, null)
            };

            var id = JsonSerializer.Deserialize<SwedishOfficialId>($"\"{input}\"", Opts);

            await Assert.That(id?.GetType()).IsEqualTo(expectedType);
        }

        [Test]
        [MatrixDataSource]
        public async Task ParsesShortFormatDigits(NumberKind kind, Era era)
        {
            await ConverterTesting.AssertReadsShortFormatDigits<SwedishOfficialId>(
                ConverterTesting.ShortDigitsOf(kind, era), OptionsFor)
                .ConfigureAwait(false);
        }

        [Test]
        public async Task ThrowsJsonException_OnNull()
        {
            await ConverterTesting.AssertNullRejected<SwedishOfficialId>(Opts).ConfigureAwait(false);
        }

        [Test]
        public async Task ThrowsInvalidIdNumberException_OnMalformed()
        {
            await Assert.That(() => JsonSerializer.Deserialize<SwedishOfficialId>("\"not-an-id\"", Opts))
                .Throws<InvalidIdNumberException>();
        }
    }

    public class Serialize
    {
        [Test]
        public async Task WritesLongFormat_ForPersonalId()
        {
            SwedishOfficialId id = PersonalId.Parse(OfficialNumbers.Centenarian.Long);
            var json = JsonSerializer.Serialize(id, Opts);
            await UnprintedAssert.AreEqual(json, $"\"{OfficialNumbers.Centenarian.Long}\"").ConfigureAwait(false);
        }

        [Test]
        public async Task WritesLongFormat_ForCoordinationId()
        {
            SwedishOfficialId id = CoordinationId.Parse(OfficialNumbers.CentenarianSamordningsnummer.Long);
            var json = JsonSerializer.Serialize(id, Opts);
            await UnprintedAssert.AreEqual(json, $"\"{OfficialNumbers.CentenarianSamordningsnummer.Long}\"").ConfigureAwait(false);
        }

        [Test]
        public async Task WritesTenDigits_ForLegalPerson()
        {
            SwedishOfficialId id = OrganisationId.Parse(LegalPersonNumbers.Aktiebolag.Digits);
            var json = JsonSerializer.Serialize(id, Opts);
            await UnprintedAssert.AreEqual(json, $"\"{LegalPersonNumbers.Aktiebolag.Digits}\"").ConfigureAwait(false);
        }
    }

    public class WrittenFormats
    {
        public static IEnumerable<(PnrFormat Format, NumberKind Kind, BearerAge Age)> FormatsAndBearers() =>
            JsonFormats.AcceptedFormatsWith(ConverterTesting.KindsAndAges())
                .Select(pair => (pair.Format, pair.Item.Kind, pair.Item.Age));

        [Test]
        [MethodDataSource(nameof(FormatsAndBearers))]
        public async Task WritesTheChosenFormat(PnrFormat format, NumberKind kind, BearerAge age)
        {
            var clock = ConverterTesting.WrittenClock;
            var person = PersonId(kind, age);

            await JsonFormats.AssertWrites<SwedishOfficialId>(person, OptionsFor(format, clock), person.Format(format, clock))
                .ConfigureAwait(false);
        }

        [Test]
        [MethodDataSource(nameof(FormatsAndBearers))]
        public async Task RoundTripsInTheYearWritten(PnrFormat format, NumberKind kind, BearerAge age)
        {
            var options = OptionsFor(format, ConverterTesting.WrittenClock);

            await JsonFormats.AssertRoundTrips<SwedishOfficialId>(PersonId(kind, age), options, options)
                .ConfigureAwait(false);
        }

        [Test]
        [MethodDataSource(typeof(JsonFormats), nameof(JsonFormats.AcceptedFormats))]
        public async Task WritesLegalPersonAsRoundTripString_InEveryFormat(PnrFormat format)
        {
            var id = OrganisationId.Parse(LegalPersonNumbers.Aktiebolag.Digits);

            await JsonFormats.AssertWrites<SwedishOfficialId>(
                id, OptionsFor(format, ConverterTesting.WrittenClock), id.ToRoundTripString())
                .ConfigureAwait(false);
        }
    }

    public class RoundTrip
    {
        [Test]
        [MethodDataSource(typeof(JsonFormats), nameof(JsonFormats.AcceptedFormats))]
        public async Task RoundTripsLegalPerson_InEveryFormat(PnrFormat format)
        {
            var options = OptionsFor(format, ConverterTesting.WrittenClock);

            await JsonFormats.AssertRoundTrips<SwedishOfficialId>(
                OrganisationId.Parse(LegalPersonNumbers.Aktiebolag.Digits), options, options)
                .ConfigureAwait(false);
        }

        [Test]
        [Arguments(NumberKind.Personnummer)]
        [Arguments(NumberKind.Samordningsnummer)]
        public async Task ShortFormatWithSeparator_RoundTripsPersonOfTheNineteenHundreds(NumberKind kind)
        {
            var options = OptionsFor(PnrFormat.ShortFormatWithSeparator, ConverterTesting.WrittenClock);

            await JsonFormats.AssertRoundTrips<SwedishOfficialId>(
                ConverterTesting.BornInTheNineteenHundreds(kind), options, options)
                .ConfigureAwait(false);
        }
    }

    public class AcrossYears
    {
        private static readonly ConverterTesting.CentenaryCase<PersonalId, SwedishOfficialId> Case =
            new(PersonalId.Parse(OfficialNumbers.HundredIn1995.Long), OptionsFor);

        [Test]
        public async Task LongFormat_RoundTripsIntoTheYearTheBearerTurns100()
        {
            await ConverterTesting.AssertLongFormatCrossesTheCentenary(Case).ConfigureAwait(false);
        }

        [Test]
        public async Task ShortFormatWithSeparator_RoundTripsInTheYearBeforeTheBearerTurns100()
        {
            await ConverterTesting.AssertShortFormRoundTripsBeforeTheCentenary(Case).ConfigureAwait(false);
        }

        [Test]
        public async Task ShortFormatWithSeparator_DoesNotRoundTripIntoTheYearTheBearerTurns100()
        {
            await ConverterTesting.AssertShortFormDoesNotCrossTheCentenary(Case).ConfigureAwait(false);
        }
    }

    public class Rejections
    {
        [Test]
        [MethodDataSource(typeof(JsonFormats), nameof(JsonFormats.RejectedFormats))]
        public async Task Constructor_RejectsFormat(PnrFormat format)
        {
            await ConverterTesting.AssertRejected(() => _ = new SwedishOfficialIdJsonConverter(format), format)
                .ConfigureAwait(false);
        }
    }

    public class DefaultConstruction
    {
        [Test]
        public async Task AttributeOnProperty_UsesParameterlessConstructor()
        {
            var holder = new SwedishOfficialIdHolder { Id = PersonId(NumberKind.Personnummer, BearerAge.Centenarian) };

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
