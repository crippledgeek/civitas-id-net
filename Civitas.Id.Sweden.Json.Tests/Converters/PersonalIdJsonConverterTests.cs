using System.Text.Json;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Converters;

namespace Civitas.Id.Sweden.Json.Tests.Converters;

public class PersonalIdJsonConverterTests
{
    private static readonly JsonSerializerOptions Opts = new()
    {
        Converters = { new PersonalIdJsonConverter() }
    };

    public enum Bearer
    {
        Centenarian,
        Modern
    }

    private static string LongOf(Bearer bearer) => bearer switch
    {
        Bearer.Centenarian => OfficialNumbers.Centenarian.Long,
        Bearer.Modern => OfficialNumbers.Modern.Long,
        _ => throw new ArgumentOutOfRangeException(nameof(bearer), bearer, null)
    };

    private static JsonSerializerOptions OptionsFor(PnrFormat format, TimeProvider clock) => new()
    {
        Converters = { new PersonalIdJsonConverter(format, clock) }
    };

    public class Serialize
    {
        [Test]
        public async Task WritesLongFormatString()
        {
            var id = PersonalId.Parse(OfficialNumbers.Centenarian.Long);
            var json = JsonSerializer.Serialize(id, Opts);
            await Assert.That(json).IsEqualTo($"\"{OfficialNumbers.Centenarian.Long}\"");
        }
    }

    public class Deserialize
    {
        [Test]
        public async Task ParsesLongFormatString()
        {
            var id = JsonSerializer.Deserialize<PersonalId>($"\"{OfficialNumbers.Centenarian.Long}\"", Opts);
            await Assert.That(id).IsNotNull();
            await Assert.That(id!.LongFormat()).IsEqualTo(OfficialNumbers.Centenarian.Long);
        }

        [Test]
        public async Task ParsesShortFormatString()
        {
            var id = JsonSerializer.Deserialize<PersonalId>($"\"{OfficialNumbers.Centenarian.ShortWithHyphen}\"", Opts);
            await Assert.That(id).IsNotNull();
        }

        [Test]
        public async Task ThrowsJsonException_OnNull()
        {
            await Assert.That(() => JsonSerializer.Deserialize<PersonalId>("null", Opts))
                .Throws<JsonException>();
        }

        [Test]
        public async Task ThrowsException_OnMalformed()
        {
            await Assert.That(() => JsonSerializer.Deserialize<PersonalId>("\"not-a-pnr\"", Opts))
                .ThrowsException();
        }

        [Test]
        public async Task HandlesNull()
        {
            await Assert.That(new PersonalIdJsonConverter().HandleNull).IsTrue();
        }
    }

    public class Generated
    {
        [Test]
        public async Task Valid_Parses_AndEveryDefectThrows()
        {
            var valid = JsonSerializer.Serialize(GeneratedNumbers.ValidPersonnummer);
            await Assert.That(JsonSerializer.Deserialize<PersonalId>(valid, Opts) is not null).IsTrue();

            foreach (var json in GeneratedNumbers.InvalidPersonnummer().Select(text => JsonSerializer.Serialize(text)))
                await Assert.That(() => { _ = JsonSerializer.Deserialize<PersonalId>(json, Opts); })
                    .Throws<InvalidIdNumberException>();
        }
    }

    public class RoundTrip
    {
        public static IEnumerable<string> RoundTripsInputs()
        {
            yield return OfficialNumbers.Centenarian.Long;
            yield return OfficialNumbers.Centenarian.LongWithHyphen;
        }

        [Test]
        [MethodDataSource(nameof(RoundTripsInputs))]
        public async Task RoundTrips(string input)
        {
            var original = PersonalId.Parse(input);
            var json = JsonSerializer.Serialize(original, Opts);
            var roundTripped = JsonSerializer.Deserialize<PersonalId>(json, Opts);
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
            var id = PersonalId.Parse(LongOf(bearer));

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
            var id = PersonalId.Parse(LongOf(bearer));

            var read = JsonSerializer.Deserialize<PersonalId>(JsonSerializer.Serialize(id, options), options);

            await UnprintedAssert.AreEqual(read, id).ConfigureAwait(false);
        }
    }

    public class AcrossYears
    {
        private const int YearBearerTurns100 = 1995;

        [Test]
        public async Task LongFormat_RoundTripsIntoTheYearTheBearerTurns100()
        {
            var id = PersonalId.Parse(OfficialNumbers.HundredIn1995.Long);
            var written = JsonSerializer.Serialize(id, OptionsFor(PnrFormat.LongFormat, MidYear.ClockIn(YearBearerTurns100 - 1)));

            var read = JsonSerializer.Deserialize<PersonalId>(written, OptionsFor(PnrFormat.LongFormat, MidYear.ClockIn(YearBearerTurns100)));

            await UnprintedAssert.AreEqual(read, id).ConfigureAwait(false);
        }

        [Test]
        public async Task ShortFormatWithSeparator_DoesNotRoundTripIntoTheYearTheBearerTurns100()
        {
            var id = PersonalId.Parse(OfficialNumbers.HundredIn1995.Long);
            var written = JsonSerializer.Serialize(id, OptionsFor(PnrFormat.ShortFormatWithSeparator, MidYear.ClockIn(YearBearerTurns100 - 1)));

            var read = JsonSerializer.Deserialize<PersonalId>(written, OptionsFor(PnrFormat.ShortFormatWithSeparator, MidYear.ClockIn(YearBearerTurns100)));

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

            var ex = await Assert.That(() => new PersonalIdJsonConverter(format)).Throws<ArgumentOutOfRangeException>();

            await Assert.That(ex!.ParamName).IsEqualTo("format");
            await Assert.That(ex.Message).Contains(format.ToString());
        }
    }

    public class DefaultConstruction
    {
        [Test]
        public async Task ParameterlessConstructor_WritesLongFormat()
        {
            var id = PersonalId.Parse(OfficialNumbers.Centenarian.Long);

            var json = JsonSerializer.Serialize(id, Opts);

            await UnprintedAssert.AreEqual(json, $"\"{id.LongFormat()}\"").ConfigureAwait(false);
        }

        [Test]
        public async Task AttributeOnProperty_UsesParameterlessConstructor()
        {
            var holder = new PersonalIdHolder { Id = PersonalId.Parse(OfficialNumbers.Centenarian.Long) };

            var json = JsonSerializer.Serialize(holder, PersonalIdAttributeContext.Default.PersonalIdHolder);

            await UnprintedAssert.AreEqual(json, $"{{\"Id\":\"{holder.Id.LongFormat()}\"}}").ConfigureAwait(false);
        }
    }
}

internal sealed class PersonalIdHolder
{
    [JsonConverter(typeof(PersonalIdJsonConverter))]
    public required PersonalId Id { get; init; }
}

[JsonSerializable(typeof(PersonalIdHolder))]
internal sealed partial class PersonalIdAttributeContext : JsonSerializerContext;
