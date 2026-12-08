using Civitas.Id.Sweden.Internal;
using Civitas.Id.Sweden.Tests.Helpers;

namespace Civitas.Id.Sweden.Tests.Internal;

public class CentenarySeparatorTests
{
    private const int ReferenceYear = 2026;

    public class ForMethod
    {
        [Test]
        [Arguments(100)]
        [Arguments(101)]
        [Arguments(199)]
        public async Task FromTheYearOfTheHundredthBirthday_IsPlus(int ageInYears)
        {
            var separator = CentenarySeparator.For(ReferenceYear - ageInYears, ReferenceYear);

            await Assert.That(separator).IsEqualTo(CentenarySeparator.Plus);
        }

        [Test]
        [Arguments(99)]
        [Arguments(0)]
        [Arguments(-1)]
        public async Task BeforeThatYear_IsHyphen(int ageInYears)
        {
            var separator = CentenarySeparator.For(ReferenceYear - ageInYears, ReferenceYear);

            await Assert.That(separator).IsEqualTo(CentenarySeparator.Hyphen);
        }

        [Test]
        public async Task WithoutABirthYear_IsHyphen()
        {
            var separator = CentenarySeparator.For(null, ReferenceYear);

            await Assert.That(separator).IsEqualTo(CentenarySeparator.Hyphen);
        }
    }

    public class InferredMethod
    {
        /// <summary>The birth year of a person who turns 100 in the reference year.</summary>
        private const int CentenaryBirthYear = ReferenceYear - CentenarySeparator.CentenaryAge;

        private static readonly DateOnly FirstDayOfTheReferenceYear = new(ReferenceYear, 1, 1);

        [Test]
        public async Task WithoutABirthYear_IsHyphenAndReadsNoClock()
        {
            var clock = new CountingClock();

            var separator = CentenarySeparator.Inferred(null, ReferenceDate.From(clock));

            await Assert.That(separator).IsEqualTo(CentenarySeparator.Hyphen);
            await Assert.That(clock.Reads).IsEqualTo(0);
        }

        [Test]
        public async Task WithABirthYear_ReadsTheClockOnce()
        {
            var clock = new CountingClock();

            _ = CentenarySeparator.Inferred(ReferenceYear, ReferenceDate.From(clock));

            await Assert.That(clock.Reads).IsEqualTo(1);
        }

        [Test]
        public async Task OnTheFirstDayOfTheCentenaryYear_IsPlus()
        {
            var separator = CentenarySeparator.Inferred(CentenaryBirthYear, ReferenceDate.At(FirstDayOfTheReferenceYear));

            await Assert.That(separator).IsEqualTo(CentenarySeparator.Plus);
        }

        [Test]
        public async Task OnTheDayBefore_IsHyphen()
        {
            var separator = CentenarySeparator.Inferred(CentenaryBirthYear, ReferenceDate.At(FirstDayOfTheReferenceYear.AddDays(-1)));

            await Assert.That(separator).IsEqualTo(CentenarySeparator.Hyphen);
        }
    }

    public class InverseOfParsing
    {
        /// <summary>The last age the ten-digit form tells apart: a hyphen for the first hundred years, a plus for the next.</summary>
        private const int LastAgeTheShortFormTellsApart = 2 * CentenarySeparator.CentenaryAge - 1;

        /// <summary>Parsing moves a plus back one century, which inverts the rule only while the two are equal.</summary>
        [Test]
        [Arguments(CentenarySeparator.CentenaryAge, SwedishIdParsing.YearsPerCentury)]
        public async Task CentenaryAge_IsTheCenturyAPlusMovesBack(int centenaryAge, int yearsPerCentury)
        {
            await Assert.That(centenaryAge).IsEqualTo(yearsPerCentury);
        }

        [Test]
        [MatrixDataSource]
        public async Task ResolveBirthYear_ReadsBackTheYearItsSeparatorWasChosenFor(
            [MatrixRange<int>(0, LastAgeTheShortFormTellsApart)] int ageInYears)
        {
            var birthYear = ReferenceYear - ageInYears;
            var digits = new BirthYearDigits
            {
                ExplicitCentury = null,
                TwoDigitYear = birthYear % SwedishIdParsing.YearsPerCentury,
                PlusSeparator = CentenarySeparator.For(birthYear, ReferenceYear) == CentenarySeparator.Plus
            };

            var reference = ReferenceDate.At(MidYear.DateIn(ReferenceYear));

            await Assert.That(SwedishIdParsing.ResolveBirthYear(digits, reference)).IsEqualTo(birthYear);
        }
    }
}
