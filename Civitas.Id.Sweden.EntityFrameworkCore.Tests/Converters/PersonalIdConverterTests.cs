using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;

namespace Civitas.Id.Sweden.EntityFrameworkCore.Tests.Converters;

public class PersonalIdConverterTests
{
    public class Encode
    {
        [Test]
        public async Task ConvertToProvider_ValidId_ReturnsTwelveDigitString()
        {
            var sut = new PersonalIdConverter();
            var id = PersonalId.Parse(OfficialNumbers.Centenarian.Long);

            var encoded = (string?)sut.ConvertToProvider(id);

            await Assert.That(encoded).IsEqualTo(OfficialNumbers.Centenarian.Long);
            await Assert.That(encoded!.Length).IsEqualTo(12);
        }
    }

    public class Decode
    {
        [Test]
        public async Task ConvertFromProvider_LuhnTamperedString_Throws()
        {
            var sut = new PersonalIdConverter();
            // An official number with another last digit:
            var tampered = OfficialNumbers.Centenarian.WithWrongCheckDigit;

            await Assert.That(() => sut.ConvertFromProvider(tampered))
                .Throws<InvalidIdNumberException>();
        }
    }

    public class Generated
    {
        [Test]
        public async Task Valid_Converts_AndEveryDefectThrows()
        {
            var sut = new PersonalIdConverter();
            await Assert.That(sut.ConvertFromProvider(GeneratedNumbers.ValidPersonnummer) is not null).IsTrue();

            foreach (var text in GeneratedNumbers.InvalidPersonnummer())
                await Assert.That(() => { _ = sut.ConvertFromProvider(text); }).Throws<InvalidIdNumberException>();
        }
    }
}
