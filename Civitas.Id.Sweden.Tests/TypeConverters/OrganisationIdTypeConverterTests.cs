using System.Globalization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Tests.Helpers;
using Civitas.Id.Sweden.TypeConverters;

namespace Civitas.Id.Sweden.Tests.TypeConverters;

/// <summary>
///     Tests for <see cref="OrganisationIdTypeConverter" />.
/// </summary>
public class OrganisationIdTypeConverterTests
{
    private static readonly string ValidLegalPerson = LegalPersonNumbers.Aktiebolag.Digits; // 10-digit Aktiebolag
    private static readonly string ValidLegalPersonWithHyphen = LegalPersonNumbers.Aktiebolag.WithHyphen;
    private static readonly string ValidEnskildFirma = OfficialNumbers.Centenarian.Long; // 12-digit personnummer shape

    public class CanConvertFrom
    {
        [Test]
        public async Task ReturnsTrue_ForString()
        {
            var sut = new OrganisationIdTypeConverter();
            await Assert.That(sut.CanConvertFrom(typeof(string))).IsTrue();
        }

        [Test]
        public async Task ReturnsFalse_ForInt()
        {
            var sut = new OrganisationIdTypeConverter();
            await Assert.That(sut.CanConvertFrom(typeof(int))).IsFalse();
        }
    }

    public class CanConvertTo
    {
        [Test]
        public async Task ReturnsTrue_ForString()
        {
            var sut = new OrganisationIdTypeConverter();
            await Assert.That(sut.CanConvertTo(typeof(string))).IsTrue();
        }

        [Test]
        public async Task ReturnsFalse_ForInt()
        {
            var sut = new OrganisationIdTypeConverter();
            await Assert.That(sut.CanConvertTo(typeof(int))).IsFalse();
        }
    }

    public class ConvertFrom
    {
        public static IEnumerable<string> ParsesValidStringInputs()
        {
            yield return ValidLegalPerson;
            yield return ValidLegalPersonWithHyphen;
            yield return ValidEnskildFirma;
        }

        [Test]
        [MethodDataSource(nameof(ParsesValidStringInputs))]
        public async Task Parses_ValidString(string input)
        {
            var sut = new OrganisationIdTypeConverter();
            var result = sut.ConvertFrom(null, CultureInfo.InvariantCulture, input);
            await Assert.That(result).IsTypeOf<OrganisationId>();
        }

        [Test]
        public async Task Throws_InvalidIdNumberException_OnMalformedString()
        {
            var sut = new OrganisationIdTypeConverter();
            var ex = await Assert.That(() => sut.ConvertFrom(null, CultureInfo.InvariantCulture, "not-an-org"))
                .Throws<InvalidIdNumberException>();
            await Assert.That(ex!.Reason).IsEqualTo(InvalidIdNumberReason.InvalidFormat);
        }

        [Test]
        public async Task Throws_OnEmptyString()
        {
            var sut = new OrganisationIdTypeConverter();
            await Assert.That(() => sut.ConvertFrom(null, CultureInfo.InvariantCulture, ""))
                .Throws<InvalidIdNumberException>();
        }

        [Test]
        public async Task Delegates_ToBase_OnNonStringValue()
        {
            var sut = new OrganisationIdTypeConverter();
            await Assert.That(() => sut.ConvertFrom(null, CultureInfo.InvariantCulture, 42L))
                .Throws<NotSupportedException>();
        }
    }

    public class ConvertTo
    {
        [Test]
        public async Task ReturnsLongFormat_ForLegalPerson()
        {
            // Legal-person LongFormat is the 10-digit form.
            var sut = new OrganisationIdTypeConverter();
            var id = OrganisationId.Parse(ValidLegalPerson);
            var result = sut.ConvertTo(null, CultureInfo.InvariantCulture, id, typeof(string));
            await Assert.That(result).IsEqualTo(ValidLegalPerson);
        }

        [Test]
        [MethodDataSource(typeof(SoleTraders), nameof(SoleTraders.All))]
        public async Task ReturnsTheBearersTwelveDigitNumber_ForSoleTrader(SoleTrader kind)
        {
            // The 10-digit form drops the century, so ConvertFrom could not read it back (#95).
            var sut = new OrganisationIdTypeConverter();
            var number = SoleTraders.Number(kind);
            var result = sut.ConvertTo(null, CultureInfo.InvariantCulture, OrganisationId.Parse(number.Long), typeof(string));
            await UnprintedAssert.AreEqual(result, number.Long).ConfigureAwait(false);
        }

        [Test]
        [MethodDataSource(typeof(SoleTraders), nameof(SoleTraders.All))]
        public async Task RoundTrips_SoleTrader(SoleTrader kind)
        {
            var sut = new OrganisationIdTypeConverter();
            var original = OrganisationId.Parse(SoleTraders.Number(kind).Long);
            var written = sut.ConvertTo(null, CultureInfo.InvariantCulture, original, typeof(string))!;
            var read = sut.ConvertFrom(null, CultureInfo.InvariantCulture, written);
            await UnprintedAssert.AreEqual(read, original).ConfigureAwait(false);
        }

        [Test]
        public async Task RoundTrips_LegalPerson()
        {
            var sut = new OrganisationIdTypeConverter();
            var id = (OrganisationId?)sut.ConvertFrom(null, CultureInfo.InvariantCulture, ValidLegalPerson);
            var roundTripped = sut.ConvertTo(null, CultureInfo.InvariantCulture, id, typeof(string));
            await Assert.That(roundTripped).IsEqualTo(ValidLegalPerson);
        }

        [Test]
        public async Task Delegates_ToBase_WhenDestinationTypeIsNotString()
        {
            var sut = new OrganisationIdTypeConverter();
            var id = OrganisationId.Parse(ValidLegalPerson);
            await Assert.That(() => sut.ConvertTo(null, CultureInfo.InvariantCulture, id, typeof(int)))
                .Throws<NotSupportedException>();
        }

    }
}
