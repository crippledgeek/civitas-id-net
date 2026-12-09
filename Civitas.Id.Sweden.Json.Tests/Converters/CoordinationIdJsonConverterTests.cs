using System.Text.Json;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Converters;

namespace Civitas.Id.Sweden.Json.Tests.Converters;

public class CoordinationIdJsonConverterTests
{
    private static readonly JsonSerializerOptions Opts = new()
    {
        Converters = { new CoordinationIdJsonConverter() }
    };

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

    private static JsonSerializerOptions OptionsFor(PnrFormat format, TimeProvider clock) => new()
    {
        Converters = { new CoordinationIdJsonConverter(format, clock) }
    };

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
        [Test]
        [MatrixDataSource]
        public async Task WritesTheChosenFormat(
            [Matrix(PnrFormat.LongFormat, PnrFormat.LongFormatWithSeparator,
                PnrFormat.LongFormatWithStandardSeparator, PnrFormat.ShortFormatWithSeparator)]
            PnrFormat format,
            [Matrix(Bearer.Centenarian, Bearer.Modern)] Bearer bearer)
        {
            var clock = MidYear.ClockIn(2026);
            var id = CoordinationId.Parse(LongOf(bearer));

            var json = JsonSerializer.Serialize(id, OptionsFor(format, clock));

            // A "+" is written as \u002B, which is the same JSON string once read.
            await UnprintedAssert.AreEqual(JsonSerializer.Deserialize<string>(json), id.Format(format, clock)).ConfigureAwait(false);
        }

        [Test]
        [MatrixDataSource]
        public async Task RoundTripsInTheYearWritten(
            [Matrix(PnrFormat.LongFormat, PnrFormat.LongFormatWithSeparator,
                PnrFormat.LongFormatWithStandardSeparator, PnrFormat.ShortFormatWithSeparator)]
            PnrFormat format,
            [Matrix(Bearer.Centenarian, Bearer.Modern)] Bearer bearer)
        {
            var options = OptionsFor(format, MidYear.ClockIn(2026));
            var id = CoordinationId.Parse(LongOf(bearer));

            var read = JsonSerializer.Deserialize<CoordinationId>(JsonSerializer.Serialize(id, options), options);

            await UnprintedAssert.AreEqual(read, id).ConfigureAwait(false);
        }
    }

    public class AcrossYears
    {
        private const int YearBearerTurns100 = 2014;

        [Test]
        public async Task LongFormat_RoundTripsIntoTheYearTheBearerTurns100()
        {
            var id = CoordinationId.Parse(OfficialNumbers.CentenarianSamordningsnummer.Long);
            var written = JsonSerializer.Serialize(id, OptionsFor(PnrFormat.LongFormat, MidYear.ClockIn(YearBearerTurns100 - 1)));

            var read = JsonSerializer.Deserialize<CoordinationId>(written, OptionsFor(PnrFormat.LongFormat, MidYear.ClockIn(YearBearerTurns100)));

            await UnprintedAssert.AreEqual(read, id).ConfigureAwait(false);
        }

        [Test]
        public async Task ShortFormatWithSeparator_DoesNotRoundTripIntoTheYearTheBearerTurns100()
        {
            var id = CoordinationId.Parse(OfficialNumbers.CentenarianSamordningsnummer.Long);
            var written = JsonSerializer.Serialize(id, OptionsFor(PnrFormat.ShortFormatWithSeparator, MidYear.ClockIn(YearBearerTurns100 - 1)));

            var read = JsonSerializer.Deserialize<CoordinationId>(written, OptionsFor(PnrFormat.ShortFormatWithSeparator, MidYear.ClockIn(YearBearerTurns100)));

            await UnprintedAssert.AreEqual(
                JsonSerializer.Deserialize<string>(written),
                id.Format(PnrFormat.ShortFormatWithSeparator, MidYear.DateIn(YearBearerTurns100 - 1))).ConfigureAwait(false);
            await Assert.That(read != id).IsTrue();
        }
    }

    public class Rejections
    {
        [Test]
        [Arguments((int)PnrFormat.ShortFormat)]
        [Arguments((int)PnrFormat.ShortFormatWithStandardSeparator)]
        [Arguments(99)]
        public async Task Constructor_RejectsFormat(int value)
        {
            var format = (PnrFormat)value;

            var ex = await Assert.That(() => new CoordinationIdJsonConverter(format)).Throws<ArgumentOutOfRangeException>();

            await Assert.That(ex!.ParamName).IsEqualTo("format");
            await Assert.That(ex.Message).Contains(format.ToString());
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
