using System.Text.Json;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Converters;

namespace Civitas.Id.Sweden.Json.Tests.Converters;

public class PhysicalPersonIdJsonConverterTests
{
    private static readonly JsonSerializerOptions Opts = ConverterTesting.OptionsFor(new PhysicalPersonIdJsonConverter());

    [Test]
    [MatrixDataSource]
    public async Task RoundTrips_AsTheSameType(NumberKind kind, BearerAge age)
    {
        await JsonFormats
            .AssertRoundTrips(ConverterTesting.BearerOf(ConverterTesting.Person(kind, age)), Opts, Opts)
            .ConfigureAwait(false);
    }

    [Test]
    public async Task LegalPerson_IsRejected()
    {
        var json = JsonSerializer.Serialize(LegalPersonNumbers.Aktiebolag.Digits);

        var ex = await Assert.That(() => { _ = JsonSerializer.Deserialize<PhysicalPersonId>(json, Opts); })
            .Throws<InvalidIdNumberException>();
        await Assert.That(ex!.Reason).IsEqualTo(InvalidIdNumberReason.UnsupportedIdType);
    }

    [Test]
    public async Task Null_RoundTrips()
    {
        await ConverterTesting.AssertNullRoundTrips<PhysicalPersonId>(Opts).ConfigureAwait(false);
    }

    [Test]
    [MethodDataSource(typeof(JsonFormats), nameof(JsonFormats.RejectedFormats))]
    public async Task Constructor_RejectsFormat(PnrFormat format)
    {
        await ConverterTesting.AssertRejected(() => _ = new PhysicalPersonIdJsonConverter(format), format)
            .ConfigureAwait(false);
    }
}
