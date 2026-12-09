using System.Text.Json;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Converters;

namespace Civitas.Id.Sweden.Json.Tests.Converters;

public class CoordinationIdJsonConverterTests
{
    private static readonly JsonSerializerOptions Opts = ConverterTesting.OptionsFor(new CoordinationIdJsonConverter());

    public enum Bearer
    {
        Centenarian,
        Modern
    }

    private static string LongOf(Bearer bearer) => bearer switch
    {
        Bearer.Centenarian => OfficialNumbers.CentenarianSamordningsnummer.Long,
        Bearer.Modern => OfficialNumbers.ModernSamordningsnummer.Long,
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
            await Assert.That(json).IsEqualTo($"\"{OfficialNumbers.CentenarianSamordningsnummer.Long}\"");
        }
    }

    public class Deserialize
    {
        [Test]
        public async Task ParsesLongFormatString()
        {
            var id = JsonSerializer.Deserialize<CoordinationId>($"\"{OfficialNumbers.CentenarianSamordningsnummer.Long}\"", Opts);
            await Assert.That(id).IsNotNull();
            await Assert.That(id!.LongFormat()).IsEqualTo(OfficialNumbers.CentenarianSamordningsnummer.Long);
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
            await Assert.That(() => JsonSerializer.Deserialize<CoordinationId>("null", Opts))
                .Throws<JsonException>();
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
        public static IEnumerable<string> RoundTripsInputs()
        {
            yield return OfficialNumbers.CentenarianSamordningsnummer.Long;
            yield return OfficialNumbers.CentenarianSamordningsnummer.LongWithHyphen;
        }

        [Test]
        [MethodDataSource(nameof(RoundTripsInputs))]
        public async Task RoundTrips(string input)
        {
            var original = CoordinationId.Parse(input);
            var json = JsonSerializer.Serialize(original, Opts);
            var roundTripped = JsonSerializer.Deserialize<CoordinationId>(json, Opts);
            await Assert.That(roundTripped).IsEqualTo(original);
        }
    }

    public class WrittenFormats
    {
        public static IEnumerable<(PnrFormat Format, Bearer Bearer)> FormatsAndBearers() =>
            ConverterTesting.AcceptedFormats().SelectMany(_ => Enum.GetValues<Bearer>(), (format, bearer) => (format, bearer));

        [Test]
        [MethodDataSource(nameof(FormatsAndBearers))]
        public async Task WritesTheChosenFormat(PnrFormat format, Bearer bearer)
        {
            var clock = MidYear.ClockIn(ConverterTesting.WrittenYear);
            var id = CoordinationId.Parse(LongOf(bearer));

            await ConverterTesting.AssertWrites(id, OptionsFor(format, clock), id.Format(format, clock))
                .ConfigureAwait(false);
        }

        [Test]
        [MethodDataSource(nameof(FormatsAndBearers))]
        public async Task RoundTripsInTheYearWritten(PnrFormat format, Bearer bearer)
        {
            var options = OptionsFor(format, MidYear.ClockIn(ConverterTesting.WrittenYear));

            await ConverterTesting.AssertRoundTrips(CoordinationId.Parse(LongOf(bearer)), options, options)
                .ConfigureAwait(false);
        }
    }

    public class AcrossYears
    {
        private const int YearBearerTurns100 = ConverterTesting.SamordningsnummerBearerTurns100;

        private static readonly JsonSerializerOptions LongBefore = OptionsFor(PnrFormat.LongFormat, MidYear.ClockIn(YearBearerTurns100 - 1));
        private static readonly JsonSerializerOptions LongAfter = OptionsFor(PnrFormat.LongFormat, MidYear.ClockIn(YearBearerTurns100));
        private static readonly JsonSerializerOptions ShortBefore = OptionsFor(PnrFormat.ShortFormatWithSeparator, MidYear.ClockIn(YearBearerTurns100 - 1));
        private static readonly JsonSerializerOptions ShortAfter = OptionsFor(PnrFormat.ShortFormatWithSeparator, MidYear.ClockIn(YearBearerTurns100));

        [Test]
        public async Task LongFormat_RoundTripsIntoTheYearTheBearerTurns100()
        {
            await ConverterTesting.AssertRoundTrips(CoordinationId.Parse(OfficialNumbers.CentenarianSamordningsnummer.Long), LongBefore, LongAfter)
                .ConfigureAwait(false);
        }

        [Test]
        public async Task ShortFormatWithSeparator_RoundTripsInTheYearBeforeTheBearerTurns100()
        {
            await ConverterTesting.AssertRoundTrips(CoordinationId.Parse(OfficialNumbers.CentenarianSamordningsnummer.Long), ShortBefore, ShortBefore)
                .ConfigureAwait(false);
        }

        [Test]
        public async Task ShortFormatWithSeparator_DoesNotRoundTripIntoTheYearTheBearerTurns100()
        {
            var id = CoordinationId.Parse(OfficialNumbers.CentenarianSamordningsnummer.Long);

            await ConverterTesting.AssertWrites(id, ShortBefore,
                id.Format(PnrFormat.ShortFormatWithSeparator, MidYear.DateIn(YearBearerTurns100 - 1))).ConfigureAwait(false);
            await Assert.That(ConverterTesting.RoundTrip(id, ShortBefore, ShortAfter) != id).IsTrue();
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
