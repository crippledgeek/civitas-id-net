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

    private static readonly PersonalId NineteenHundreds =
        (PersonalId)ConverterTesting.BornInTheNineteenHundreds(NumberKind.Personnummer);

    private static string LongOf(BearerAge bearer) => ConverterTesting.Person(NumberKind.Personnummer, bearer).Long;

    private static JsonSerializerOptions OptionsFor(PnrFormat format, TimeProvider clock) =>
        ConverterTesting.OptionsFor(new PersonalIdJsonConverter(format, clock));

    public class Serialize
    {
        [Test]
        public async Task WritesLongFormatString()
        {
            var id = PersonalId.Parse(OfficialNumbers.Centenarian.Long);
            var json = JsonSerializer.Serialize(id, Opts);
            await UnprintedAssert.AreEqual(json, $"\"{OfficialNumbers.Centenarian.Long}\"").ConfigureAwait(false);
        }
    }

    public class Deserialize
    {
        [Test]
        public async Task ParsesLongFormatString()
        {
            var id = JsonSerializer.Deserialize<PersonalId>($"\"{OfficialNumbers.Centenarian.Long}\"", Opts);
            await Assert.That(id).IsNotNull();
            await UnprintedAssert.AreEqual(id!.LongFormat(), OfficialNumbers.Centenarian.Long).ConfigureAwait(false);
        }

        [Test]
        public async Task ParsesShortFormatString()
        {
            var id = JsonSerializer.Deserialize<PersonalId>($"\"{OfficialNumbers.Centenarian.ShortWithHyphen}\"", Opts);
            await Assert.That(id).IsNotNull();
        }

        [Test]
        [MatrixDataSource]
        public async Task ParsesShortFormatDigits(Era era)
        {
            await ConverterTesting.AssertReadsShortFormatDigits<PersonalId>(
                ConverterTesting.ShortDigitsOf(NumberKind.Personnummer, era), OptionsFor)
                .ConfigureAwait(false);
        }

        [Test]
        public async Task ThrowsJsonException_OnNull()
        {
            await ConverterTesting.AssertNullRejected<PersonalId>(Opts).ConfigureAwait(false);
        }

        [Test]
        public async Task ThrowsInvalidIdNumberException_OnMalformed()
        {
            await Assert.That(() => JsonSerializer.Deserialize<PersonalId>("\"not-a-pnr\"", Opts))
                .Throws<InvalidIdNumberException>();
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
        [Test]
        [Arguments(WrittenForm.Digits)]
        [Arguments(WrittenForm.Hyphenated)]
        public async Task RoundTrips(WrittenForm form)
        {
            var original = PersonalId.Parse(ConverterTesting.Written(OfficialNumbers.Centenarian, form));
            var json = JsonSerializer.Serialize(original, Opts);
            var roundTripped = JsonSerializer.Deserialize<PersonalId>(json, Opts);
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
            var id = PersonalId.Parse(LongOf(bearer));

            await JsonFormats.AssertWrites(id, OptionsFor(format, clock), id.Format(format, clock))
                .ConfigureAwait(false);
        }

        [Test]
        [MethodDataSource(typeof(ConverterTesting), nameof(ConverterTesting.FormatsAndAges))]
        public async Task RoundTripsInTheYearWritten(PnrFormat format, BearerAge bearer)
        {
            var options = OptionsFor(format, ConverterTesting.WrittenClock);

            await JsonFormats.AssertRoundTrips(PersonalId.Parse(LongOf(bearer)), options, options)
                .ConfigureAwait(false);
        }
    }

    public class AcrossYears
    {
        private static readonly ConverterTesting.CentenaryCase<PersonalId, PersonalId> Case =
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
            await ConverterTesting.AssertRejected(() => _ = new PersonalIdJsonConverter(format), format)
                .ConfigureAwait(false);
        }
    }

    public class DefaultConstruction
    {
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
