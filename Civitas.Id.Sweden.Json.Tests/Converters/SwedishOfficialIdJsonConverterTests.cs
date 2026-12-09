using System.Text.Json;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Converters;

namespace Civitas.Id.Sweden.Json.Tests.Converters;

public class SwedishOfficialIdJsonConverterTests
{
    private static readonly JsonSerializerOptions Opts = new()
    {
        Converters = { new SwedishOfficialIdJsonConverter() }
    };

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

    private static JsonSerializerOptions OptionsFor(PnrFormat format, TimeProvider clock) => new()
    {
        Converters = { new SwedishOfficialIdJsonConverter(format, clock) }
    };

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
        [Test]
        [MatrixDataSource]
        public async Task WritesTheChosenFormat(
            [Matrix(PnrFormat.LongFormat, PnrFormat.LongFormatWithSeparator,
                PnrFormat.LongFormatWithStandardSeparator, PnrFormat.ShortFormatWithSeparator)]
            PnrFormat format,
            [Matrix(Bearer.CentenarianPersonnummer, Bearer.CentenarianSamordningsnummer,
                Bearer.ModernPersonnummer, Bearer.ModernSamordningsnummer)]
            Bearer bearer)
        {
            var clock = MidYear.ClockIn(2026);
            var id = Person(bearer);

            var json = JsonSerializer.Serialize<SwedishOfficialId>(id, OptionsFor(format, clock));

            // A "+" is written as \u002B, which is the same JSON string once read.
            await UnprintedAssert.AreEqual(JsonSerializer.Deserialize<string>(json), id.Format(format, clock)).ConfigureAwait(false);
        }

        [Test]
        [MatrixDataSource]
        public async Task RoundTripsInTheYearWritten(
            [Matrix(PnrFormat.LongFormat, PnrFormat.LongFormatWithSeparator,
                PnrFormat.LongFormatWithStandardSeparator, PnrFormat.ShortFormatWithSeparator)]
            PnrFormat format,
            [Matrix(Bearer.CentenarianPersonnummer, Bearer.CentenarianSamordningsnummer,
                Bearer.ModernPersonnummer, Bearer.ModernSamordningsnummer)]
            Bearer bearer)
        {
            var options = OptionsFor(format, MidYear.ClockIn(2026));
            SwedishOfficialId id = Person(bearer);

            var read = JsonSerializer.Deserialize<SwedishOfficialId>(JsonSerializer.Serialize(id, options), options);

            await UnprintedAssert.AreEqual(read, id).ConfigureAwait(false);
        }

        [Test]
        [MatrixDataSource]
        public async Task WritesOrganisationIdAsRoundTripString_InEveryFormat(
            [Matrix(PnrFormat.LongFormat, PnrFormat.LongFormatWithSeparator,
                PnrFormat.LongFormatWithStandardSeparator, PnrFormat.ShortFormatWithSeparator)]
            PnrFormat format,
            [Matrix(SoleTrader.ModernPersonnummer, SoleTrader.CentenarianPersonnummer,
                SoleTrader.ModernSamordningsnummer, SoleTrader.CentenarianSamordningsnummer)]
            SoleTrader kind)
        {
            var id = OrganisationId.Parse(SoleTraders.Number(kind).Long);

            var json = JsonSerializer.Serialize<SwedishOfficialId>(id, OptionsFor(format, MidYear.ClockIn(2026)));

            await UnprintedAssert.AreEqual(json, $"\"{id.ToRoundTripString()}\"").ConfigureAwait(false);
        }

        [Test]
        [MatrixDataSource]
        public async Task WritesLegalPersonAsRoundTripString_InEveryFormat(
            [Matrix(PnrFormat.LongFormat, PnrFormat.LongFormatWithSeparator,
                PnrFormat.LongFormatWithStandardSeparator, PnrFormat.ShortFormatWithSeparator)]
            PnrFormat format)
        {
            var id = OrganisationId.Parse(LegalPersonNumbers.Aktiebolag.Digits);

            var json = JsonSerializer.Serialize<SwedishOfficialId>(id, OptionsFor(format, MidYear.ClockIn(2026)));

            await UnprintedAssert.AreEqual(json, $"\"{id.ToRoundTripString()}\"").ConfigureAwait(false);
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

            var ex = await Assert.That(() => new SwedishOfficialIdJsonConverter(format)).Throws<ArgumentOutOfRangeException>();

            await Assert.That(ex!.ParamName).IsEqualTo("format");
            await Assert.That(ex.Message).Contains(format.ToString());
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
