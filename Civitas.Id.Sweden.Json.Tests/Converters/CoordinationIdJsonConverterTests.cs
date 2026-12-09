using System.Text.Json;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Converters;

namespace Civitas.Id.Sweden.Json.Tests.Converters;

public class CoordinationIdJsonConverterTests
{
    private static readonly JsonSerializerOptions Opts = ConverterTesting.OptionsFor(new CoordinationIdJsonConverter());

    private static string LongOf(BearerAge bearer) => bearer switch
    {
        BearerAge.Centenarian => OfficialNumbers.CentenarianSamordningsnummer.Long,
        BearerAge.Modern => OfficialNumbers.ModernSamordningsnummer.Long,
        _ => throw new ArgumentOutOfRangeException(nameof(bearer), bearer, null)
    };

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
        public async Task ThrowsJsonException_OnNull()
        {
            await ConverterTesting.AssertNullRejected<CoordinationId>(Opts).ConfigureAwait(false);
        }

        [Test]
        public async Task ThrowsException_OnMalformed()
        {
            await Assert.That(() => JsonSerializer.Deserialize<CoordinationId>("\"not-a-pnr\"", Opts))
                .ThrowsException();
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
    }

    public class WrittenFormats
    {
        public static IEnumerable<(PnrFormat Format, BearerAge Item)> FormatsAndBearers() =>
            ConverterTesting.AcceptedFormatsWith(Enum.GetValues<BearerAge>());

        [Test]
        [MethodDataSource(nameof(FormatsAndBearers))]
        public async Task WritesTheChosenFormat(PnrFormat format, BearerAge bearer)
        {
            var clock = ConverterTesting.WrittenClock;
            var id = CoordinationId.Parse(LongOf(bearer));

            await ConverterTesting.AssertWrites(id, OptionsFor(format, clock), id.Format(format, clock))
                .ConfigureAwait(false);
        }

        [Test]
        [MethodDataSource(nameof(FormatsAndBearers))]
        public async Task RoundTripsInTheYearWritten(PnrFormat format, BearerAge bearer)
        {
            var options = OptionsFor(format, ConverterTesting.WrittenClock);

            await ConverterTesting.AssertRoundTrips(CoordinationId.Parse(LongOf(bearer)), options, options)
                .ConfigureAwait(false);
        }
    }

    public class AcrossYears
    {
        private static readonly ConverterTesting.CentenaryCase<CoordinationId> Case =
            ConverterTesting.CentenaryOf(CoordinationId.Parse(OfficialNumbers.CentenarianSamordningsnummer.Long), OptionsFor);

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
        [MethodDataSource(typeof(ConverterTesting), nameof(ConverterTesting.RejectedFormats))]
        public async Task Constructor_RejectsFormat(PnrFormat format)
        {
            await ConverterTesting.AssertRejected(() => _ = new CoordinationIdJsonConverter(format), format)
                .ConfigureAwait(false);
        }
    }

    public class DefaultConstruction
    {
        [Test]
        public async Task ParameterlessConstructor_WritesLongFormat()
        {
            var id = CoordinationId.Parse(OfficialNumbers.CentenarianSamordningsnummer.Long);

            var json = JsonSerializer.Serialize(id, Opts);

            await UnprintedAssert.AreEqual(json, $"\"{id.LongFormat()}\"").ConfigureAwait(false);
        }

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
