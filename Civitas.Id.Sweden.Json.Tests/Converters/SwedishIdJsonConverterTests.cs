using System.Text.Json;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Fakers;
using Civitas.Id.Sweden.Json.Converters;

namespace Civitas.Id.Sweden.Json.Tests.Converters;

/// <summary>
///     What every JSON converter of an ID type has in common: it reads only a JSON string, throws
///     <see cref="InvalidIdNumberException" /> for a string that is not an ID, leaves null to the serializer, and
///     refuses to write without a writer or a value.
/// </summary>
public class SwedishIdJsonConverterTests
{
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
    }

    /// <summary>A converter's steps, whatever its ID type: public, because test methods take it.</summary>
    public abstract class GivenConverter
    {
        /// <summary>Writes the ID without a writer.</summary>
        public abstract void WriteWithoutAWriter();

        /// <summary>Writes a null ID.</summary>
        public abstract void WriteWithoutAValue();

        /// <summary>Reads <paramref name="json" /> as the converter's ID type.</summary>
        public abstract void Read(string json);

        /// <summary>Fails unless a null ID is written as a JSON null and reads back as null.</summary>
        public abstract Task AssertNullRoundTrips();
    }

    /// <summary>A converter and an ID of its type, named in test output by the converter's type alone.</summary>
    private sealed class GivenConverter<TId>(SwedishIdJsonConverter<TId> converter, TId id) : GivenConverter
        where TId : SwedishOfficialId
    {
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
        public override void Read(string json) => JsonSerializer.Deserialize<TId>(json, _options);

        /// <inheritdoc />
        public override Task AssertNullRoundTrips() => ConverterTesting.AssertNullRoundTrips<TId>(_options);

        /// <inheritdoc />
        public override string ToString() => converter.GetType().Name;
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
}
