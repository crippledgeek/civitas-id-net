using System.Text.Json;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Converters;

namespace Civitas.Id.Sweden.Json.Tests.Converters;

public class PersonalIdJsonConverterTests
{
    private static readonly JsonSerializerOptions Opts = ConverterTesting.OptionsFor(new PersonalIdJsonConverter());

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

    private static JsonSerializerOptions OptionsFor(PnrFormat format, TimeProvider clock) =>
        ConverterTesting.OptionsFor(new PersonalIdJsonConverter(format, clock));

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
        public static IEnumerable<(PnrFormat Format, Bearer Bearer)> FormatsAndBearers() =>
            ConverterTesting.AcceptedFormats().SelectMany(_ => Enum.GetValues<Bearer>(), (format, bearer) => (format, bearer));

        [Test]
        [MethodDataSource(nameof(FormatsAndBearers))]
        public async Task WritesTheChosenFormat(PnrFormat format, Bearer bearer)
        {
            var clock = MidYear.ClockIn(ConverterTesting.WrittenYear);
            var id = PersonalId.Parse(LongOf(bearer));

            await ConverterTesting.AssertWrites(id, OptionsFor(format, clock), id.Format(format, clock))
                .ConfigureAwait(false);
        }

        [Test]
        [MethodDataSource(nameof(FormatsAndBearers))]
        public async Task RoundTripsInTheYearWritten(PnrFormat format, Bearer bearer)
        {
            var options = OptionsFor(format, MidYear.ClockIn(ConverterTesting.WrittenYear));

            await ConverterTesting.AssertRoundTrips(PersonalId.Parse(LongOf(bearer)), options, options)
                .ConfigureAwait(false);
        }
    }

    public class AcrossYears
    {
        private const int YearBearerTurns100 = ConverterTesting.PersonnummerBearerTurns100;

        private static readonly JsonSerializerOptions LongBefore = OptionsFor(PnrFormat.LongFormat, MidYear.ClockIn(YearBearerTurns100 - 1));
        private static readonly JsonSerializerOptions LongAfter = OptionsFor(PnrFormat.LongFormat, MidYear.ClockIn(YearBearerTurns100));
        private static readonly JsonSerializerOptions ShortBefore = OptionsFor(PnrFormat.ShortFormatWithSeparator, MidYear.ClockIn(YearBearerTurns100 - 1));
        private static readonly JsonSerializerOptions ShortAfter = OptionsFor(PnrFormat.ShortFormatWithSeparator, MidYear.ClockIn(YearBearerTurns100));

        [Test]
        public async Task LongFormat_RoundTripsIntoTheYearTheBearerTurns100()
        {
            await ConverterTesting.AssertRoundTrips(PersonalId.Parse(OfficialNumbers.HundredIn1995.Long), LongBefore, LongAfter)
                .ConfigureAwait(false);
        }

        [Test]
        public async Task ShortFormatWithSeparator_RoundTripsInTheYearBeforeTheBearerTurns100()
        {
            await ConverterTesting.AssertRoundTrips(PersonalId.Parse(OfficialNumbers.HundredIn1995.Long), ShortBefore, ShortBefore)
                .ConfigureAwait(false);
        }

        [Test]
        public async Task ShortFormatWithSeparator_DoesNotRoundTripIntoTheYearTheBearerTurns100()
        {
            var id = PersonalId.Parse(OfficialNumbers.HundredIn1995.Long);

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
            await ConverterTesting.AssertRejected(() => _ = new PersonalIdJsonConverter(format), format)
                .ConfigureAwait(false);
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
