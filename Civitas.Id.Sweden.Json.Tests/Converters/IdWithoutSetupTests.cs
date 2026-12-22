using System.Text.Json;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;

namespace Civitas.Id.Sweden.Json.Tests.Converters;

/// <summary>
///     An ID is written as its number when nobody has added a converter (#113): through plain <see cref="JsonSerializer" />,
///     the library's context and an app's own context. Converters in the options still win.
/// </summary>
public class IdWithoutSetupTests
{
    private static readonly PersonalId Person = PersonalId.Parse(OfficialNumbers.Centenarian.Long);

    private static readonly CoordinationId Coordinated =
        CoordinationId.Parse(OfficialNumbers.CentenarianSamordningsnummer.Long);

    private static readonly OrganisationId Organisation = OrganisationId.Parse(LegalPersonNumbers.Aktiebolag.Digits);

    private const int Entry = ConverterTesting.Entry;

    private static readonly IdHolder Holder = new(Person, Coordinated, Organisation, Organisation, Coordinated);

    /// <summary>How an app serializes without adding a converter: public, because test methods take it.</summary>
    public enum Setup
    {
        /// <summary>No options.</summary>
        None,

        /// <summary><see cref="CivitasIdSwedenJsonContext" /> alone.</summary>
        LibraryContext,

        /// <summary>A context of the app's own.</summary>
        AppContext
    }

    private static JsonSerializerOptions OptionsFor(Setup setup) => setup switch
    {
        Setup.None => JsonSerializerOptions.Default,
        Setup.LibraryContext => CivitasIdSwedenJsonContext.Default.Options,
        Setup.AppContext => IdHolderContext.Default.Options,
        _ => throw new ArgumentOutOfRangeException(nameof(setup), setup, null)
    };

    [Test]
    [MatrixDataSource]
    public async Task EachType_IsWrittenAsItsNumberAndReadBack(Setup setup)
    {
        var options = OptionsFor(setup);

        await AssertNumber(Person, options, OfficialNumbers.Centenarian.Long).ConfigureAwait(false);
        await AssertNumber(Coordinated, options, OfficialNumbers.CentenarianSamordningsnummer.Long).ConfigureAwait(false);
        await AssertNumber(Organisation, options, LegalPersonNumbers.Aktiebolag.Digits).ConfigureAwait(false);
        await AssertNumber<PhysicalPersonId>(Person, options, OfficialNumbers.Centenarian.Long).ConfigureAwait(false);
        await AssertNumber<SwedishOfficialId>(Organisation, options, LegalPersonNumbers.Aktiebolag.Digits)
            .ConfigureAwait(false);
    }

    [Test]
    [Arguments(Setup.None)]
    [Arguments(Setup.AppContext)]
    public async Task EveryPropertyType_RoundTrips(Setup setup)
    {
        var options = OptionsFor(setup);

        await JsonFormats.AssertRoundTrips(Holder, options, options).ConfigureAwait(false);
    }

    [Test]
    [Arguments(Setup.None)]
    [Arguments(Setup.AppContext)]
    public async Task ConvertersInTheOptions_DecideTheFormat(Setup setup)
    {
        const PnrFormat format = PnrFormat.LongFormatWithStandardSeparator;
        var options = ConverterTesting.OptionsFromAdd(format, ConverterTesting.WrittenClock);
        options.TypeInfoResolver = OptionsFor(setup).TypeInfoResolver;

        using var json = JsonDocument.Parse(JsonSerializer.Serialize(Holder, options));

        await AssertProperty(json, nameof(IdHolder.Person), Person.Format(format)).ConfigureAwait(false);
        await AssertProperty(json, nameof(IdHolder.Coordinated), Coordinated.Format(format)).ConfigureAwait(false);
        await AssertProperty(json, nameof(IdHolder.AnyPerson), Coordinated.Format(format)).ConfigureAwait(false);
    }

    [Test]
    public async Task NullProperty_RoundTrips()
    {
        var json = JsonSerializer.Serialize(new OptionalId(null));

        await Assert.That(json).IsEqualTo("""{"Id":null}""");
        await UnprintedAssert.IsNull(JsonSerializer.Deserialize<OptionalId>(json)!.Id).ConfigureAwait(false);
    }

    // The README points here for an app that must reject null.
    [Test]
    public async Task NullForANonNullableProperty_IsRejectedWithRespectNullableAnnotations()
    {
        var options = new JsonSerializerOptions { RespectNullableAnnotations = true };

        await Assert.That(() => { _ = JsonSerializer.Deserialize<IdHolder>("""{"Person":null}""", options); })
            .Throws<JsonException>();
    }

    // The README says so: RespectNullableAnnotations does not cover these.
    [Test]
    public async Task NullElementAndNullRoot_AreReadAsNullWithRespectNullableAnnotations()
    {
        var options = new JsonSerializerOptions { RespectNullableAnnotations = true };

        var element = JsonSerializer.Deserialize<PersonalId[]>("[null]", options)!.Single();
        var root = JsonSerializer.Deserialize<PersonalId>("null", options);

        await UnprintedAssert.IsNull(element).ConfigureAwait(false);
        await UnprintedAssert.IsNull(root).ConfigureAwait(false);
    }

    [Test]
    public async Task MissingRequiredProperty_IsRejected()
    {
        await Assert.That(() => { _ = JsonSerializer.Deserialize<SwedishOfficialIdHolder>("{}"); }).Throws<JsonException>();
    }

    // #154: the converter on the type also reads and writes a dictionary key, as its number.
    [Test]
    public async Task DictionaryKey_IsWrittenAsItsNumberAndReadBack()
    {
        var json = JsonSerializer.Serialize(new Dictionary<PersonalId, int> { [Person] = Entry });

        await Assert.That(json == $$"""{"{{OfficialNumbers.Centenarian.Long}}":{{Entry}}}""").IsTrue();
        await UnprintedAssert.AreEqual(JsonSerializer.Deserialize<Dictionary<PersonalId, int>>(json)!.Single().Key, Person)
            .ConfigureAwait(false);
    }

    // The READMEs warn about this: the serializer names the key of an entry that fails, and the key is the number.
    [Test]
    public async Task DictionaryKey_OfAnEntryThatFailsToRead_IsInTheExceptionPath()
    {
        var number = OfficialNumbers.Centenarian.Long;

        var exception = await Assert
            .That(() => { _ = JsonSerializer.Deserialize<Dictionary<PersonalId, int>>($$"""{"{{number}}":"not a number"}"""); })
            .Throws<JsonException>();

        await Assert.That(exception!.Path?.Contains(number, StringComparison.Ordinal) == true).IsTrue();
    }

    private static async Task AssertNumber<T>(T id, JsonSerializerOptions options, string number)
    {
        await JsonFormats.AssertWrites(id, options, number).ConfigureAwait(false);
        await JsonFormats.AssertRoundTrips(id, options, options).ConfigureAwait(false);
    }

    private static async Task AssertProperty(JsonDocument json, string name, string expected)
    {
        await UnprintedAssert.AreEqual(json.RootElement.GetProperty(name).GetString(), expected).ConfigureAwait(false);
    }
}

/// <summary>One property of each ID type.</summary>
internal sealed record IdHolder(
    PersonalId Person,
    CoordinationId Coordinated,
    OrganisationId Organisation,
    SwedishOfficialId Any,
    PhysicalPersonId AnyPerson);

/// <summary>An ID that may be missing.</summary>
internal sealed record OptionalId(PersonalId? Id);

[JsonSerializable(typeof(IdHolder))]
internal sealed partial class IdHolderContext : JsonSerializerContext;
