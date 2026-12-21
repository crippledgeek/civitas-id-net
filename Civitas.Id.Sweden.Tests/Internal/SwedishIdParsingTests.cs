using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Internal;
using Civitas.Id.Sweden.Tests.Helpers;

namespace Civitas.Id.Sweden.Tests.Internal;

public class SwedishIdParsingTests
{
    public class BirthDateOfMethod
    {
        [Test]
        [Arguments(1, 1)]
        [Arguments(31, 31)]
        [Arguments(61, 1)]
        [Arguments(91, 31)]
        public async Task Day_IsTheSameForBothKindsOfNumber(int encodedDay, int expected)
        {
            await Assert.That(SwedishIdParsing.BirthDateOf(2000, 1, encodedDay))
                .IsEqualTo(new PartialBirthDate(2000, 1, expected));
        }

        [Test]
        [Arguments(2001, 2, 0)]
        [Arguments(2001, 2, 29)]
        [Arguments(2001, 2, 59)]
        [Arguments(2001, 2, 89)]
        [Arguments(2001, 4, 91)]
        public async Task DayThatTheMonthDoesNotHave_GivesNoDate(int year, int month, int encodedDay)
        {
            await Assert.That(SwedishIdParsing.BirthDateOf(year, month, encodedDay)).IsNull();
        }

        /// <summary>A null year is an unknown one.</summary>
        [Test]
        [Arguments(2001, 0, 60, 2001, null)]
        [Arguments(2001, 0, 91, 2001, null)]
        [Arguments(2000, 0, 60, null, null)]
        [Arguments(1800, 0, 91, null, null)]
        [Arguments(2000, 1, 60, 2000, 1)]
        [Arguments(2099, 12, 60, 2099, 12)]
        public async Task UnknownParts_AreNull(int fullYear, int month, int encodedDay, int? year, int? expectedMonth)
        {
            await Assert.That(SwedishIdParsing.BirthDateOf(fullYear, month, encodedDay))
                .IsEqualTo(new PartialBirthDate(year, expectedMonth, null));
        }
    }

    public class InferBirthYearMethod
    {
        [Test]
        [Arguments(2026, 8, 2008)]
        [Arguments(2026, 26, 2026)]
        [Arguments(2026, 27, 1927)]
        [Arguments(2026, 99, 1999)]
        [Arguments(1800, 1, 1701)]
        [Arguments(100, 0, 100)]
        [Arguments(100, 1, 1)]
        [Arguments(99, 99, 99)]
        [Arguments(50, 51, -49)]
        [Arguments(1, 99, -1)]
        public async Task WithoutPlus_IsTheLatestYearNotAfterTheReference(
            int referenceYear, int twoDigitYear, int expected)
        {
            var year = SwedishIdParsing.InferBirthYear(twoDigitYear, false, MidYear.DateIn(referenceYear));

            await Assert.That(year).IsEqualTo(expected);
        }

        [Test]
        [Arguments(2026, 26, 1926)]
        [Arguments(2026, 27, 1827)]
        [Arguments(100, 0, 0)]
        [Arguments(1, 0, -100)]
        [Arguments(1, 99, -101)]
        public async Task WithPlus_IsACenturyEarlier(int referenceYear, int twoDigitYear, int expected)
        {
            var year = SwedishIdParsing.InferBirthYear(twoDigitYear, true, MidYear.DateIn(referenceYear));

            await Assert.That(year).IsEqualTo(expected);
        }
    }
}
