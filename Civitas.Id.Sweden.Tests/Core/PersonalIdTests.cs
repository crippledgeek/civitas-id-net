using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Internal;
using Civitas.Id.Sweden.Tests.Helpers;

namespace Civitas.Id.Sweden.Tests.Core;

/// <summary>
///     Tests for <see cref="PersonalId" />: the ones shared with <see cref="CoordinationId" />, and the birth-date and age
///     members only a personnummer has. Its own tests are grouped by concern via nested classes (Phil Haack pattern).
/// </summary>
[InheritsTests]
public sealed class PersonalIdTests : PhysicalPersonIdTests<PersonalId>
{
    private static readonly string ValidPin12 = OfficialNumbers.Centenarian.Long;

    private protected override PersonIdType<PersonalId> Type { get; } = new()
    {
        IsValid = PersonalId.IsValid,
        Parse = PersonalId.Parse,
        TryParse = PersonalId.TryParse,
        ParseOn = PersonalId.Parse,
        TryParseOn = PersonalId.TryParse,
        ParseSpanOn = PersonalId.Parse,
        TryParseSpanOn = PersonalId.TryParse,
        ParseWith = PersonalId.Parse,
        TryParseWith = PersonalId.TryParse,
        Born = GeneratedNumbers.Person,
        Centenarian = OfficialNumbers.Centenarian,
        OtherGender = OfficialNumbers.CentenarianMale,
        Modern = OfficialNumbers.Modern,
        OtherKind = OfficialNumbers.CentenarianSamordningsnummer
    };

    public class Properties
    {
        [Test]
        public async Task BirthDate_Computed()
        {
            var id = PersonalId.Parse(ValidPin12);
            await UnprintedAssert.AreEqual(id.BirthDate, OfficialNumbers.Centenarian.BirthDate).ConfigureAwait(false);
        }
    }

    public class Age
    {
        [Test]
        public async Task GetAge_BeforeBirthday_OneLess()
        {
            var id = PersonalId.Parse(ValidPin12);
            var dayBefore = new DateOnly(1995, 12, 31);
            await Assert.That(id.GetAge(dayBefore)).IsEqualTo(105);
        }

        [Test]
        public async Task GetAge_OnBirthday_FullYears()
        {
            var id = PersonalId.Parse(ValidPin12);
            var birthday = new DateOnly(1996, 1, 1);
            await Assert.That(id.GetAge(birthday)).IsEqualTo(106);
        }

        [Test]
        public async Task GetAge_AfterBirthday_FullYears()
        {
            var id = PersonalId.Parse(ValidPin12);
            var dayAfter = new DateOnly(1996, 1, 2);
            await Assert.That(id.GetAge(dayAfter)).IsEqualTo(106);
        }

        [Test]
        public async Task IsAdult_OnExact18thBirthday_True()
        {
            var id = PersonalId.Parse(ValidPin12);
            var eighteenthBirthday = new DateOnly(1908, 1, 1);
            await Assert.That(id.IsAdult(eighteenthBirthday)).IsTrue();
            await Assert.That(id.IsChild(eighteenthBirthday)).IsFalse();
        }

        [Test]
        public async Task IsChild_DayBefore18thBirthday_True()
        {
            var id = PersonalId.Parse(ValidPin12);
            var dayBefore18 = new DateOnly(1907, 12, 31);
            await Assert.That(id.IsChild(dayBefore18)).IsTrue();
            await Assert.That(id.IsAdult(dayBefore18)).IsFalse();
        }

        [Test]
        public async Task GetAge_NoArg_ReturnsNonNegative()
        {
            var id = PersonalId.Parse(ValidPin12);
            await Assert.That(id.GetAge()).IsGreaterThanOrEqualTo(0);
        }

        [Test]
        public async Task IsAdult_NoArg_TrueForCentenarian()
        {
            // Born 1890 → adult today regardless of date
            var id = PersonalId.Parse(ValidPin12);
            await Assert.That(id.IsAdult()).IsTrue();
        }
    }

    public class TimeProviderAge
    {
        private static readonly string EighteenIn2026 = OfficialNumbers.EighteenIn2026.Long;

        [Test]
        public async Task GetAge_OnExactBirthdayMidnightStockholm_Returns18()
        {
            // 2026-05-08 00:30 CEST = 2026-05-07 22:30 UTC
            var fake = Instants.ClockAt("2026-05-07T22:30:00Z");
            var id = PersonalId.Parse(EighteenIn2026);

            await Assert.That(id.GetAge(fake)).IsEqualTo(18);
        }

        [Test]
        public async Task GetAge_OneDayBeforeBirthdayStockholm_Returns17()
        {
            // 2026-05-07 12:00 CEST = 2026-05-07 10:00 UTC
            var fake = Instants.ClockAt("2026-05-07T10:00:00Z");
            var id = PersonalId.Parse(EighteenIn2026);

            await Assert.That(id.GetAge(fake)).IsEqualTo(17);
        }

        [Test]
        public async Task GetAge_NullTimeProvider_Throws()
        {
            var id = PersonalId.Parse(EighteenIn2026);
            await Assert.That(() => id.GetAge(null!))
                .Throws<ArgumentNullException>();
        }

        [Test]
        public async Task GetAge_DelegatesToDateOnlyOverload()
        {
            // Verify the TimeProvider path produces the same answer as
            // calling GetAge(DateOnly today) directly with the equivalent date.
            var fake = MidYear.ClockIn(2026);
            var id = PersonalId.Parse(EighteenIn2026);

            var viaProvider = id.GetAge(fake);
            var viaDateOnly = id.GetAge(new DateOnly(2026, 6, 15));

            await Assert.That(viaProvider).IsEqualTo(viaDateOnly);
        }

        [Test]
        public async Task IsAdult_OnExactBirthdayMidnightStockholm_True()
        {
            var fake = Instants.ClockAt("2026-05-07T22:30:00Z");
            var id = PersonalId.Parse(EighteenIn2026);
            await Assert.That(id.IsAdult(fake)).IsTrue();
        }

        [Test]
        public async Task IsAdult_OneDayBeforeBirthdayStockholm_False()
        {
            var fake = Instants.ClockAt("2026-05-07T10:00:00Z");
            var id = PersonalId.Parse(EighteenIn2026);
            await Assert.That(id.IsAdult(fake)).IsFalse();
        }

        [Test]
        public async Task IsChild_OnExactBirthdayMidnightStockholm_False()
        {
            var fake = Instants.ClockAt("2026-05-07T22:30:00Z");
            var id = PersonalId.Parse(EighteenIn2026);
            await Assert.That(id.IsChild(fake)).IsFalse();
        }

        [Test]
        public async Task IsAdult_NullTimeProvider_Throws()
        {
            var id = PersonalId.Parse(EighteenIn2026);
            await Assert.That(() => id.IsAdult(null!)).Throws<ArgumentNullException>();
        }

        [Test]
        public async Task IsChild_NullTimeProvider_Throws()
        {
            var id = PersonalId.Parse(EighteenIn2026);
            await Assert.That(() => id.IsChild(null!)).Throws<ArgumentNullException>();
        }
    }

    public class StockholmPin
    {
        [Test]
        public async Task GetAge_OnLeapDay_PersonBornOn28FebruaryEighteenYearsEarlierIsAdult()
        {
            var leapDay = new DateOnly(2028, 2, 29);
            var id = PersonalId.Parse(GeneratedNumbers.Person(leapDay.AddYears(-Majority.Age)).LongFormat(), leapDay);

            await Assert.That(id.GetAge(leapDay)).IsEqualTo(Majority.Age);
            await Assert.That(id.IsAdult(leapDay)).IsTrue();
        }

        [Test]
        public async Task ZeroArgGetAge_AnchorsToSwedenClockToday()
        {
            var today = SwedenClock.Today();
            // On 29 February the person is born on 28 February, eighteen years earlier.
            var birthDate = today.AddYears(-Majority.Age);
            var id = PersonalId.Parse(GeneratedNumbers.Person(birthDate).LongFormat());
            await Assert.That(id.IsAdult()).IsTrue();
            await Assert.That(id.GetAge()).IsEqualTo(Majority.Age);
        }

        [Test]
        public async Task ZeroArgGetAge_AndDateOnlyOverloadWithSwedenClockToday_AreEqual()
        {
            var today = SwedenClock.Today();
            var id = PersonalId.Parse(OfficialNumbers.EighteenIn2026.Long);

            await Assert.That(id.GetAge()).IsEqualTo(id.GetAge(today));
        }
    }
}
