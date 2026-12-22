using System.Text.Json;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Fakers;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Converters;

namespace Civitas.Id.Sweden.Json.Tests.Converters;

/// <summary>
///     What every JSON converter of an ID type has in common: it reads only a JSON string, throws
///     <see cref="InvalidIdNumberException" /> for a string that is not an ID, leaves null to the serializer, refuses to
///     write without a writer or a value, and reads and writes a dictionary key as it does a value.
/// </summary>
public class SwedishIdJsonConverterTests
{
    /// <summary>A format other than the default, so a key written in the default would not match.</summary>
    private const PnrFormat ConfiguredFormat = PnrFormat.ShortFormatWithSeparator;

    public static IEnumerable<Func<GivenConverter>> Converters()
    {
        yield return static () =>
            new GivenConverter<PersonalId>(new PersonalIdJsonConverter(), PersonalIdFaker.Default.Generate());
        yield return static () =>
            new GivenConverter<CoordinationId>(
                new CoordinationIdJsonConverter(), CoordinationIdFaker.Default.Generate());
        yield return static () =>
            new GivenConverter<PhysicalPersonId>(
                new PhysicalPersonIdJsonConverter(), PersonalIdFaker.Default.Generate());
        yield return static () =>
            new GivenConverter<OrganisationId>(
                new OrganisationIdJsonConverter(), OrganisationIdFaker.Default.GenerateOrganisationNumber());
        yield return static () =>
            new GivenConverter<SwedishOfficialId>(
                new SwedishOfficialIdJsonConverter(), OrganisationIdFaker.Default.GenerateOrganisationNumber());
        yield return static () =>
            new GivenConverter<PersonalId>(
                new PersonalIdJsonConverter(ConfiguredFormat, ConverterTesting.WrittenClock),
                PersonalIdFaker.Default.Generate(), ConfiguredFormat);
        yield return static () =>
            new GivenConverter<CoordinationId>(
                new CoordinationIdJsonConverter(ConfiguredFormat, ConverterTesting.WrittenClock),
                CoordinationIdFaker.Default.Generate(), ConfiguredFormat);
        yield return static () =>
            new GivenConverter<PhysicalPersonId>(
                new PhysicalPersonIdJsonConverter(ConfiguredFormat, ConverterTesting.WrittenClock),
                CoordinationIdFaker.Default.Generate(), ConfiguredFormat);
        yield return static () =>
            new GivenConverter<SwedishOfficialId>(
                new SwedishOfficialIdJsonConverter(ConfiguredFormat, ConverterTesting.WrittenClock),
                PersonalIdFaker.Default.Generate(), ConfiguredFormat);
    }

    /// <summary>A converter's steps, whatever its ID type: public, because test methods take it.</summary>
    public abstract class GivenConverter
    {
        /// <summary>Writes the ID without a writer.</summary>
        public abstract void WriteWithoutAWriter();

        /// <summary>Writes a null ID.</summary>
        public abstract void WriteWithoutAValue();

        /// <summary>Writes the ID as a dictionary key without a writer.</summary>
        public abstract void WriteKeyWithoutAWriter();

        /// <summary>Writes a null ID as a dictionary key.</summary>
        public abstract void WriteKeyWithoutAValue();

        /// <summary>Reads <paramref name="json" /> as the converter's ID type.</summary>
        public abstract void Read(string json);

        /// <summary>Fails unless a null ID is written as a JSON null and reads back as null.</summary>
        public abstract Task AssertNullRoundTrips();

        /// <summary>
        ///     Fails unless the ID, as a dictionary's key, is written as the text written for it as a value and reads back
        ///     equal.
        /// </summary>
        public abstract Task AssertKeyRoundTrips();

        /// <summary>
        ///     Fails unless the ID's text with another check digit is rejected as a key for the reason, and with the
        ///     message, it is rejected as a value, and unless that message leaves the text out.
        /// </summary>
        public abstract Task AssertInvalidKeyIsRejectedAsAValueIs();
    }

    /// <summary>
    ///     A converter and an ID of its type, named in test output by the converter's type and any format it was given.
    /// </summary>
    private sealed class GivenConverter<TId>(SwedishIdJsonConverter<TId> converter, TId id, PnrFormat? format = null)
        : GivenConverter
        where TId : SwedishOfficialId
    {
        private const int Entry = ConverterTesting.Entry;

        private readonly JsonSerializerOptions _options = ConverterTesting.OptionsFor(converter);

        /// <inheritdoc />
        public override void WriteWithoutAWriter() => converter.Write(null!, id, _options);

        /// <inheritdoc />
        public override void WriteWithoutAValue()
        {
            using var writer = new Utf8JsonWriter(Stream.Null);
            converter.Write(writer, null!, _options);
        }

        /// <inheritdoc />
        public override void WriteKeyWithoutAWriter() => converter.WriteAsPropertyName(null!, id, _options);

        /// <inheritdoc />
        public override void WriteKeyWithoutAValue()
        {
            using var writer = new Utf8JsonWriter(Stream.Null);
            converter.WriteAsPropertyName(writer, null!, _options);
        }

        /// <inheritdoc />
        public override void Read(string json) => JsonSerializer.Deserialize<TId>(json, _options);

        /// <inheritdoc />
        public override Task AssertNullRoundTrips() => ConverterTesting.AssertNullRoundTrips<TId>(_options);

        /// <inheritdoc />
        public override async Task AssertKeyRoundTrips()
        {
            var json = JsonSerializer.Serialize(new Dictionary<TId, int> { [id] = Entry }, _options);
            var read = JsonSerializer.Deserialize<Dictionary<TId, int>>(json, _options)!;

            await Assert.That(json == WithKey(JsonSerializer.Serialize(id, _options))).IsTrue();
            await UnprintedAssert.AreEqual(read.Single().Key, id).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public override async Task AssertInvalidKeyIsRejectedAsAValueIs()
        {
            var text = CheckDigits.Replaced(JsonSerializer.Deserialize<string>(JsonSerializer.Serialize(id, _options))!);
            var written = JsonSerializer.Serialize(text);

            var asValue = await Assert.That(() => { _ = JsonSerializer.Deserialize<TId>(written, _options); })
                .Throws<InvalidIdNumberException>();
            var asKey = await Assert
                .That(() => { _ = JsonSerializer.Deserialize<Dictionary<TId, int>>(WithKey(written), _options); })
                .Throws<InvalidIdNumberException>();

            await Assert.That(asKey!.Reason).IsEqualTo(asValue!.Reason);
            await Assert.That(asKey.Message == asValue.Message).IsTrue();
            await Assert.That(asKey.Message.Contains(text, StringComparison.Ordinal)).IsFalse();
        }

        /// <summary>A JSON object with one entry, whose key is the JSON string <paramref name="key" />.</summary>
        private static string WithKey(string key) => $"{{{key}:{Entry}}}";

        /// <inheritdoc />
        public override string ToString() => format is null ? converter.GetType().Name : $"{converter.GetType().Name} {format}";
    }

    [Test]
    [MethodDataSource(nameof(Converters))]
    public async Task Write_WithoutAWriter_Throws(GivenConverter given)
    {
        ArgumentNullException.ThrowIfNull(given);
        await Assert.That(given.WriteWithoutAWriter).Throws<ArgumentNullException>();
    }

    [Test]
    [MethodDataSource(nameof(Converters))]
    public async Task Write_WithoutAValue_Throws(GivenConverter given)
    {
        ArgumentNullException.ThrowIfNull(given);
        await Assert.That(given.WriteWithoutAValue).Throws<ArgumentNullException>();
    }

    [Test]
    [MethodDataSource(nameof(Converters))]
    public async Task WriteKey_WithoutAWriter_Throws(GivenConverter given)
    {
        ArgumentNullException.ThrowIfNull(given);
        await Assert.That(given.WriteKeyWithoutAWriter).Throws<ArgumentNullException>();
    }

    [Test]
    [MethodDataSource(nameof(Converters))]
    public async Task WriteKey_WithoutAValue_Throws(GivenConverter given)
    {
        ArgumentNullException.ThrowIfNull(given);
        await Assert.That(given.WriteKeyWithoutAValue).Throws<ArgumentNullException>();
    }

    [Test]
    [MethodDataSource(nameof(Converters))]
    public async Task Read_AJsonNumber_Throws(GivenConverter given)
    {
        ArgumentNullException.ThrowIfNull(given);
        await Assert.That(() => given.Read("42")).Throws<JsonException>();
    }

    [Test]
    [MethodDataSource(nameof(Converters))]
    public async Task Read_AStringThatIsNotAnId_Throws(GivenConverter given)
    {
        ArgumentNullException.ThrowIfNull(given);
        await Assert.That(() => given.Read("\"not-an-id\"")).Throws<InvalidIdNumberException>();
    }

    [Test]
    [MethodDataSource(nameof(Converters))]
    public async Task Null_RoundTrips(GivenConverter given)
    {
        ArgumentNullException.ThrowIfNull(given);
        await given.AssertNullRoundTrips().ConfigureAwait(false);
    }

    [Test]
    [MethodDataSource(nameof(Converters))]
    public async Task Key_RoundTripsAsItsValueText(GivenConverter given)
    {
        ArgumentNullException.ThrowIfNull(given);
        await given.AssertKeyRoundTrips().ConfigureAwait(false);
    }

    [Test]
    [MethodDataSource(nameof(Converters))]
    public async Task Key_WithAWrongCheckDigit_IsRejectedAsAValueIs(GivenConverter given)
    {
        ArgumentNullException.ThrowIfNull(given);
        await given.AssertInvalidKeyIsRejectedAsAValueIs().ConfigureAwait(false);
    }
}
