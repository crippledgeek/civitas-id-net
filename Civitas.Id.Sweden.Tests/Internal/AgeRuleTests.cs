using System.Globalization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Internal;

namespace Civitas.Id.Sweden.Tests.Internal;

/// <summary>An age limit gets an answer only when every date that the known parts allow gives the same one.</summary>
public class AgeRuleTests
{
    private const int Adult = 18;

    private static bool? IsAdult(PartialBirthDate birthDate, string todayIso)
    {
        return AgeRule.IsAtLeast(birthDate, Adult, DateOnly.Parse(todayIso, CultureInfo.InvariantCulture));
    }

    public class WholeDate
    {
        [Test]
        [Arguments("2008-05-08", "2026-05-07", false)]
        [Arguments("2008-05-08", "2026-05-08", true)]
        [Arguments("2008-05-08", "2026-05-09", true)]
        // Skatteverket's practice: 28 February in a common year.
        [Arguments("2008-02-29", "2026-02-27", false)]
        [Arguments("2008-02-29", "2026-02-28", true)]
        [Arguments("2008-02-29", "2008-02-28", false)]
        public async Task Limit_IsReachedOnTheBirthday(string birthIso, string todayIso, bool expected)
        {
            var birthDate = PartialBirthDate.Of(DateOnly.Parse(birthIso, CultureInfo.InvariantCulture));

            await Assert.That(IsAdult(birthDate, todayIso)).IsEqualTo(expected);
        }
    }

    public class YearOnly
    {
        [Test]
        [Arguments("2007-12-31", false)]
        [Arguments("2025-12-31", false)]
        [Arguments("2026-01-01", null)]
        [Arguments("2026-12-30", null)]
        [Arguments("2026-12-31", true)]
        [Arguments("2027-01-01", true)]
        public async Task Limit_HasNoAnswerUntilTheLastDayOfTheYear(string todayIso, bool? expected)
        {
            await Assert.That(IsAdult(PartialBirthDate.OfYear(2008), todayIso)).IsEqualTo(expected);
        }
    }

    public class YearAndMonth
    {
        [Test]
        [Arguments(2008, 7, "2026-06-30", false)]
        [Arguments(2008, 7, "2026-07-01", null)]
        [Arguments(2008, 7, "2026-07-30", null)]
        [Arguments(2008, 7, "2026-07-31", true)]
        [Arguments(2008, 12, "2026-12-30", null)]
        [Arguments(2008, 12, "2026-12-31", true)]
        // The last possible day is 29 February 2008, whose birthday is 28 February in a common year.
        [Arguments(2008, 2, "2026-01-31", false)]
        [Arguments(2008, 2, "2026-02-27", null)]
        [Arguments(2008, 2, "2026-02-28", true)]
        // The last possible day is 28 February 2010, also when the birthday comes in a leap year.
        [Arguments(2010, 2, "2028-02-27", null)]
        [Arguments(2010, 2, "2028-02-28", true)]
        public async Task Limit_HasNoAnswerUntilTheLastDayOfTheMonth(
            int year, int month, string todayIso, bool? expected)
        {
            await Assert.That(IsAdult(PartialBirthDate.OfYearMonth(year, month), todayIso)).IsEqualTo(expected);
        }
    }

    /// <summary>
    ///     The answer in the form that callers get it. On this date the limit has no answer for any of the birth dates,
    ///     and the caller must not see an age or an adult.
    /// </summary>
    public class NoAnswer
    {
        [Test]
        [Arguments(null, null)]
        [Arguments(2008, null)]
        [Arguments(2008, 7)]
        public async Task IncompleteDate_GivesFalse_WithNoAgeAndNoAdult(int? year, int? month)
        {
            var birthDate = new PartialBirthDate(year, month, null);
            var today = new DateOnly(2026, 7, 15);

            await Assert.That(AgeRule.TryGetAnswer(AgeRule.AgeOn(birthDate, today), out var age)).IsFalse();
            await Assert.That(age).IsEqualTo(0);
            await Assert.That(AgeRule.TryGetAnswer(AgeRule.IsAtLeast(birthDate, Adult, today), out var adult))
                .IsFalse();
            await Assert.That(adult).IsFalse();
        }

        /// <summary>An age needs the whole birth date, also where every possible one gives the same age.</summary>
        [Test]
        public async Task LastDayOfTheYear_AnswersTheLimit_ButGivesNoAge()
        {
            var birthDate = PartialBirthDate.OfYear(2008);
            var today = new DateOnly(2026, 12, 31);

            await Assert.That(AgeRule.TryGetAnswer(AgeRule.IsAtLeast(birthDate, Adult, today), out var adult))
                .IsTrue();
            await Assert.That(adult).IsTrue();
            await Assert.That(AgeRule.AgeOn(birthDate, today)).IsNull();
        }
    }

    public class UnknownYear
    {
        [Test]
        [Arguments("1800-01-01")]
        [Arguments("2026-12-21")]
        [Arguments("9999-12-31")]
        public async Task Limit_NeverHasAnAnswer(string todayIso)
        {
            await Assert.That(IsAdult(PartialBirthDate.Unknown, todayIso)).IsNull();
        }
    }
}
