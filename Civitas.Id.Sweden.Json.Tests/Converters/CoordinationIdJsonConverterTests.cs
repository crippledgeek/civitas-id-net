using System.Text.Json;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Converters;

namespace Civitas.Id.Sweden.Json.Tests.Converters;

public class CoordinationIdJsonConverterTests
{
    private static readonly JsonSerializerOptions Opts = ConverterTesting.OptionsFor(new CoordinationIdJsonConverter());

    private static readonly CoordinationId NineteenHundreds =
        (CoordinationId)ConverterTesting.BornInTheNineteenHundreds(NumberKind.Samordningsnummer);

    private static string LongOf(BearerAge bearer) => ConverterTesting.Person(NumberKind.Samordningsnummer, bearer).Long;

    private static JsonSerializerOptions OptionsFor(PnrFormat format, TimeProvider clock) =>
        ConverterTesting.OptionsFor(new CoordinationIdJsonConverter(format, clock));

    public class Serialize
    {
        [Test]
        public async Task WritesLongFormatString()
        {
            var id = CoordinationId.Parse(OfficialNumbers.CentenarianSamordningsnummer.Long);
            var json = JsonSerializer.Serialize(id, Opts);
            await UnprintedAssert.AreEqual(json, $"\"{OfficialNumbers.CentenarianSamordningsnummer.Long}\"").ConfigureAwait(false);
        }
    }

    public class Deserialize
    {
        [Test]
        public async Task ParsesLongFormatString()
        {
            var id = JsonSerializer.Deserialize<CoordinationId>($"\"{OfficialNumbers.CentenarianSamordningsnummer.Long}\"", Opts);
            await Assert.That(id).IsNotNull();
            await UnprintedAssert.AreEqual(id!.LongFormat(), OfficialNumbers.CentenarianSamordningsnummer.Long).ConfigureAwait(false);
        }

        [Test]
        public async Task ParsesShortFormatString()
        {
            var id = JsonSerializer.Deserialize<CoordinationId>($"\"{OfficialNumbers.CentenarianSamordningsnummer.ShortWithHyphen}\"", Opts);
            await Assert.That(id).IsNotNull();
        }

        [Test]
        [MatrixDataSource]
        public async Task ParsesShortFormatDigits(Era era)
        {
            await ConverterTesting.AssertReadsShortFormatDigits<CoordinationId>(
                ConverterTesting.ShortDigitsOf(NumberKind.Samordningsnummer, era), OptionsFor)
                .ConfigureAwait(false);
        }

        [Test]
        public async Task ThrowsJsonException_OnNull()
        {
            await ConverterTesting.AssertNullRejected<CoordinationId>(Opts).ConfigureAwait(false);
        }

        [Test]
        public async Task ThrowsInvalidIdNumberException_OnMalformed()
        {
            await Assert.That(() => JsonSerializer.Deserialize<CoordinationId>("\"not-a-pnr\"", Opts))
                .Throws<InvalidIdNumberException>();
        }

        [Test]
        public async Task HandlesNull()
        {
            await Assert.That(new CoordinationIdJsonConverter().HandleNull).IsTrue();
        }
    }

    public class RoundTrip
    {
        [Test]
        [Arguments(WrittenForm.Digits)]
        [Arguments(WrittenForm.Hyphenated)]
        public async Task RoundTrips(WrittenForm form)
        {
            var original = CoordinationId.Parse(ConverterTesting.Written(OfficialNumbers.CentenarianSamordningsnummer, form));
            var json = JsonSerializer.Serialize(original, Opts);
            var roundTripped = JsonSerializer.Deserialize<CoordinationId>(json, Opts);
            await UnprintedAssert.AreEqual(roundTripped, original).ConfigureAwait(false);
        }

        [Test]
        public async Task ShortFormatWithSeparator_RoundTripsPersonOfTheNineteenHundreds()
        {
            var options = OptionsFor(PnrFormat.ShortFormatWithSeparator, ConverterTesting.WrittenClock);
            await JsonFormats.AssertRoundTrips(NineteenHundreds, options, options).ConfigureAwait(false);
        }
    }

    public class WrittenFormats
    {
        [Test]
        [MethodDataSource(typeof(ConverterTesting), nameof(ConverterTesting.FormatsAndAges))]
        public async Task WritesTheChosenFormat(PnrFormat format, BearerAge bearer)
        {
            var clock = ConverterTesting.WrittenClock;
            var id = CoordinationId.Parse(LongOf(bearer));

            await JsonFormats.AssertWrites(id, OptionsFor(format, clock), id.Format(format, clock))
                .ConfigureAwait(false);
        }

        [Test]
        [MethodDataSource(typeof(ConverterTesting), nameof(ConverterTesting.FormatsAndAges))]
        public async Task RoundTripsInTheYearWritten(PnrFormat format, BearerAge bearer)
        {
            var options = OptionsFor(format, ConverterTesting.WrittenClock);

            await JsonFormats.AssertRoundTrips(CoordinationId.Parse(LongOf(bearer)), options, options)
                .ConfigureAwait(false);
        }
    }

    public class AcrossYears
    {
        private static readonly ConverterTesting.CentenaryCase<CoordinationId, CoordinationId> Case =
            new(CoordinationId.Parse(OfficialNumbers.CentenarianSamordningsnummer.Long), OptionsFor);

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
            await ConverterTesting.AssertRejected(() => _ = new CoordinationIdJsonConverter(format), format)
                .ConfigureAwait(false);
        }
    }

    public class DefaultConstruction
    {
        [Test]
        public async Task AttributeOnProperty_UsesParameterlessConstructor()
        {
            var holder = new CoordinationIdHolder { Id = CoordinationId.Parse(OfficialNumbers.CentenarianSamordningsnummer.Long) };

            var json = JsonSerializer.Serialize(holder, CoordinationIdAttributeContext.Default.CoordinationIdHolder);

            await UnprintedAssert.AreEqual(json, $"{{\"Id\":\"{holder.Id.LongFormat()}\"}}").ConfigureAwait(false);
        }
    }
}

internal sealed class CoordinationIdHolder
{
    [JsonConverter(typeof(CoordinationIdJsonConverter))]
    public required CoordinationId Id { get; init; }
}

[JsonSerializable(typeof(CoordinationIdHolder))]
internal sealed partial class CoordinationIdAttributeContext : JsonSerializerContext;
