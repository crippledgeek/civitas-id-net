using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;

namespace Civitas.Id.Sweden.EntityFrameworkCore.Tests.Converters;

public class CoordinationIdConverterTests
{
    public class Encode
    {
        [Test]
        public async Task ConvertToProvider_ValidId_ReturnsTwelveDigitString()
        {
            var sut = new CoordinationIdConverter();
            var id = CoordinationId.Parse(OfficialNumbers.CentenarianSamordningsnummer.Long);

            var encoded = (string?)sut.ConvertToProvider(id);

            await Assert.That(encoded).IsEqualTo(OfficialNumbers.CentenarianSamordningsnummer.Long);
            await Assert.That(encoded!.Length).IsEqualTo(12);
        }
    }

    public class Decode
    {
        [Test]
        public async Task ConvertFromProvider_LuhnTamperedString_Throws()
        {
            var sut = new CoordinationIdConverter();
            // An official number with another last digit.
            var tampered = OfficialNumbers.CentenarianSamordningsnummer.WithWrongCheckDigit;

            await Assert.That(() => sut.ConvertFromProvider(tampered))
                .Throws<InvalidIdNumberException>();
        }

        [Test]
        public async Task ConvertFromProvider_PersonShapedDay_Throws()
        {
            var sut = new CoordinationIdConverter();
            // A valid PersonalId (day=01, in 01-31 range),
            // which is NOT a valid CoordinationId (day must be in 60-91 range).
            var personShaped = OfficialNumbers.Centenarian.Long;

            await Assert.That(() => sut.ConvertFromProvider(personShaped))
                .Throws<InvalidIdNumberException>();
        }
    }
}
