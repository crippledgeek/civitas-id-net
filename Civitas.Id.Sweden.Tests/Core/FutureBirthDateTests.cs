using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Fakers.Internal;
using Civitas.Id.Sweden.Internal;
using Civitas.Id.Sweden.Tests.Helpers;
using Microsoft.Extensions.Time.Testing;

namespace Civitas.Id.Sweden.Tests.Core;

/// <summary>
///     A birth date after the date of reading: rejected in ten digits, kept in twelve. A number is never printed.
/// </summary>
public class FutureBirthDateTests
{
    private const int Year = 2026;
    private const int Seed = 1;

    /// <summary>The birth date of the ten-digit numbers of <see cref="BirthYearCases" />, read in its year.</summary>
    private static readonly DateOnly Birth = new(Year, 12, 18);

    private static readonly DateOnly DayBefore = Birth.AddDays(-1);

    /// <summary>Each kind's numbers, and its own type's way to read one on a date.</summary>
    private static readonly IReadOnlyList<(BirthYearCases Cases, Func<string, DateOnly, PhysicalPersonId> Parse)> Kinds =
    [
        (BirthYearCases.Personnummer, PersonalId.Parse),
        (BirthYearCases.Samordningsnummer, CoordinationId.Parse)
    ];

    private static IReadOnlyList<string> ShortForms(BirthYearCases cases)
    {
        return cases.ShortForms(Year % SwedishIdParsing.YearsPerCentury);
    }

    private static FakeTimeProvider DayBeforeAt(int utcHour)
    {
        return new FakeTimeProvider(new DateTimeOffset(DayBefore, new TimeOnly(utcHour, 0), TimeSpan.Zero));
    }

    public class TenDigits
    {
        [Test]
        public async Task DayBeforeBirth_IsRejectedForItsDate()
        {
            foreach (var (cases, parse) in Kinds)
            {
                var withoutPlus = ShortForms(cases).Take(2).ToList();

                await Assert.That(withoutPlus.IndexesWhere(text =>
                    Rejections.ReasonOf(() => parse(text, DayBefore)) != InvalidIdNumberReason.InvalidDate)).IsEmpty();
                await Assert.That(withoutPlus.IndexesWhere(text =>
                    SwedishOfficialId.TryParseAny(text, DayBeforeAt(12), out _))).IsEmpty();
            }
        }

        [Test]
        public async Task BirthDate_IsAccepted()
        {
            foreach (var (cases, parse) in Kinds)
                await Assert.That(ShortForms(cases).Take(2).IndexesWhere(text => parse(text, Birth).WholeBirthDate() != Birth))
                    .IsEmpty();
        }

        /// <summary>A plus moves the year a century back, so the date is never in the future.</summary>
        [Test]
        public async Task Plus_IsReadACenturyEarlier()
        {
            foreach (var (cases, parse) in Kinds)
                await Assert.That(parse(ShortForms(cases)[2], DayBefore).WholeBirthDate()).IsEqualTo(Birth.AddYears(-SwedishIdParsing.YearsPerCentury));
        }

        /// <summary>The date is the Swedish one, an hour ahead of UTC in December.</summary>
        [Test]
        [Arguments(22, false)]
        [Arguments(23, true)]
        public async Task Clock_IsReadInSwedishTime(int utcHourTheDayBefore, bool accepted)
        {
            var clock = DayBeforeAt(utcHourTheDayBefore);

            await Assert.That(PersonalId.TryParse(ShortForms(BirthYearCases.Personnummer)[0], clock, out _))
                .IsEqualTo(accepted);
            await Assert.That(CoordinationId.TryParse(ShortForms(BirthYearCases.Samordningsnummer)[0], clock, out _))
                .IsEqualTo(accepted);
        }

        /// <summary>
        ///     New Year in Sweden, an hour before New Year in UTC, moves the next year's two digits into this century.
        /// </summary>
        [Test]
        [Arguments("2026-12-31T22:59:59Z", Year + 1 - SwedishIdParsing.YearsPerCentury)]
        [Arguments("2026-12-31T23:00:00Z", Year + 1)]
        public async Task NewYear_IsReadInSwedishTime(string instantIso, int birthYear)
        {
            var newYearsDay = new DateOnly(Year + 1, 1, 1);
            var clock = Instants.ClockAt(instantIso);
            var person = GeneratedNumbers.Person(newYearsDay).Format(PnrFormat.ShortFormat, newYearsDay);
            var coordinationPerson = GeneratedNumbers.CoordinationPerson(newYearsDay).Format(PnrFormat.ShortFormat, newYearsDay);
            var born = new DateOnly(birthYear, 1, 1);

            await Assert.That(PersonalId.Parse(person, clock).WholeBirthDate()).IsEqualTo(born);
            await Assert.That(CoordinationId.Parse(coordinationPerson, clock).WholeBirthDate()).IsEqualTo(born);
        }

        /// <summary>The date comes after the serial and before the check digit, as for any other wrong date.</summary>
        [Test]
        public async Task SeveralFaults_GiveTheFirstReason()
        {
            foreach (var (cases, parse) in Kinds)
            {
                var draft = cases.Draft with { Century = null, Year = Year % SwedishIdParsing.YearsPerCentury };
                var wrongCheckDigit = DefectCatalog
                    .TenDigitsWithWrongCheckDigit(cases.Draft.BornIn(Year), new Random(Seed).Next).Text;

                await Assert.That(Rejections.ReasonOf(() => parse((draft with { Serial = 0 }).Render(), DayBefore)))
                    .IsEqualTo(InvalidIdNumberReason.InvalidFormat);
                await Assert.That(Rejections.ReasonOf(() => parse(wrongCheckDigit, DayBefore)))
                    .IsEqualTo(InvalidIdNumberReason.InvalidDate);
                await Assert.That(Rejections.ReasonOf(() => parse(wrongCheckDigit, Birth)))
                    .IsEqualTo(InvalidIdNumberReason.InvalidChecksum);
            }
        }
    }

    /// <summary>With its century, such a number is read. <see cref="AgeFromKnownPartsTests" /> has the Try methods.</summary>
    public class TwelveDigits
    {
        private const string TodayParameter = "today";

        private static readonly PersonalId Unborn = PersonalId.Parse(BirthYearCases.Personnummer.BornIn(Year), DayBefore);

        [Test]
        public async Task DayBeforeBirth_IsAChild()
        {
            await Assert.That(Unborn.IsChild(DayBefore)).IsTrue();
            await Assert.That(Unborn.IsAdult(DayBefore)).IsFalse();
        }

        /// <summary>The message does not say when the person is born, which is personal data.</summary>
        [Test]
        public async Task GetAge_ThrowsBeforeBirth_WithoutTheDate()
        {
            await Assert.That(Unborn.GetAge(Birth)).IsEqualTo(0);

            var ofDate = await Assert.That(() => Unborn.GetAge(DayBefore)).ThrowsExactly<ArgumentOutOfRangeException>();
            await Assert.That(ofDate!.ParamName).IsEqualTo(TodayParameter);
            await Assert.That(ofDate.ActualValue).IsNull();
            await Assert.That(ofDate.Message).DoesNotContain("20");
            var ofClock = await Assert.That(() => Unborn.GetAge(DayBeforeAt(12)))
                .ThrowsExactly<InvalidOperationException>();
            await Assert.That(ofClock!.Message).DoesNotContain("20");
        }

        [Test]
        public async Task GetAge_WithoutArgument_ThrowsForNextYear()
        {
            var unborn = GeneratedNumbers.Person(SwedenClock.Today().AddYears(1));

            await Assert.That(unborn.GetAge).ThrowsExactly<InvalidOperationException>();
            await Assert.That(unborn.IsAdult()).IsFalse();
            await Assert.That(unborn.IsChild()).IsTrue();
        }
    }
}
