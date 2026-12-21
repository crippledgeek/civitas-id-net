using System.Text.Json;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Fakers.Internal;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Converters;
using Civitas.Id.Sweden.Tests.Helpers;
using Microsoft.Extensions.Time.Testing;

namespace Civitas.Id.Sweden.Tests.Core;

/// <summary>
///     Samordningsnummer whose day, month or year of birth is unknown. The official numbers are in
///     <see cref="Rows.OfficialSamordningsnummerRows" />; these come from the Fakers and are never printed.
/// </summary>
public class UnknownBirthDatePartsTests
{
    private static readonly int Year = GeneratedNumbers.Centenary.Year;
    private const int Month = 2;

    /// <summary>The parts of a samordningsnummer, for the tests to put other digits into.</summary>
    private static IdDraft Draft => BirthYearCases.Samordningsnummer.Draft;

    private static IReadOnlyList<CoordinationId> People => UnknownBirthDateParts.People;

    /// <summary>The digits of a number in a year with a month and a day as written.</summary>
    private static string Digits(int year, int month, int day)
    {
        return (Draft.BornIn(year) with { Month = month, Day = day }).Render();
    }

    /// <summary>The same without the century.</summary>
    private static string TenDigits(int year, int month, int day)
    {
        return Digits(year, month, day)[2..];
    }

    public class TwelveDigits
    {
        /// <summary>The first and last day digits, with the ones next to them; and the months around 00 and 12.</summary>
        [Test]
        [Arguments(1926, 0, 59, false)]
        [Arguments(1926, 0, 60, true)]
        [Arguments(1926, 0, 61, true)]
        [Arguments(1926, 0, 91, true)]
        [Arguments(1926, 0, 92, false)]
        [Arguments(1926, 1, 59, false)]
        [Arguments(1926, 1, 60, true)]
        [Arguments(1926, 12, 60, true)]
        [Arguments(1926, 13, 60, false)]
        [Arguments(1926, 2, 89, false)]
        [Arguments(1900, 0, 59, false)]
        [Arguments(1900, 0, 60, true)]
        [Arguments(1900, 0, 91, true)]
        [Arguments(1900, 0, 92, false)]
        [Arguments(1700, 0, 60, false)]
        [Arguments(1800, 0, 60, true)]
        [Arguments(2000, 0, 60, true)]
        [Arguments(2100, 0, 60, false)]
        [Arguments(1799, 0, 60, false)]
        [Arguments(2099, 1, 60, true)]
        public async Task Digits_AreAcceptedOrRejectedForTheDate(int year, int month, int day, bool accepted)
        {
            var text = Digits(year, month, day);

            if (accepted)
                await Assert.That(ExpectedAcceptance.NotAccepted(
                    text, typeof(CoordinationId), typeof(OrganisationId), typeof(SwedishOfficialId))).IsEmpty();
            else
                await Assert.That(ExpectedRejection.NotRejected(
                    text, ExpectedRejection.ByEveryType(InvalidIdNumberReason.InvalidDate))).IsEmpty();
        }

        /// <summary>A personnummer always has the whole date.</summary>
        [Test]
        [Arguments(0, 1)]
        [Arguments(0, 31)]
        [Arguments(1, 0)]
        [Arguments(0, 0)]
        public async Task Personnummer_WithAnUnknownPart_IsRejectedByEveryType(int month, int day)
        {
            await Assert.That(ExpectedRejection.NotRejected(
                Digits(Year, month, day), ExpectedRejection.ByEveryType(InvalidIdNumberReason.InvalidDate))).IsEmpty();
        }

        [Test]
        [Arguments(1800)]
        [Arguments(1900)]
        [Arguments(2000)]
        public async Task UnknownYear_KeepsTheCentury(int year)
        {
            var text = Digits(year, 0, 60);
            var id = CoordinationId.Parse(text);

            await UnprintedAssert.AreEqual(id.LongFormat(), text).ConfigureAwait(false);
            await Assert.That(id.KnownBirthDate).IsEqualTo(PartialBirthDate.Unknown);
        }

        /// <summary>The century is written out, so a plus beside it changes nothing, as for any other number.</summary>
        [Test]
        public async Task UnknownYear_WithAPlus_IsAccepted()
        {
            var text = Digits(2000, 0, 60);

            await UnprintedAssert.AreEqual(CoordinationId.Parse(text.Insert(8, "+")).LongFormat(), text).ConfigureAwait(false);
        }

        /// <summary>Only month 00 makes a year 00 unknown.</summary>
        [Test]
        public async Task YearEndingInZeros_WithAMonth_IsKnown()
        {
            await Assert.That(CoordinationId.Parse(Digits(2000, Month, 60)).KnownBirthDate)
                .IsEqualTo(PartialBirthDate.OfYearMonth(2000, Month));
        }
    }

    public class TextWithoutCentury
    {
        private static readonly DateOnly LastOfJanuary = new(2026, 1, 31);

        /// <summary>The day is unknown, so the number is accepted from the first day the person can be born on.</summary>
        [Test]
        public async Task UnknownDay_IsAcceptedFromTheFirstDayOfTheMonth()
        {
            var text = TenDigits(2026, Month, 60);

            await Assert.That(Rejections.ReasonOf(() => CoordinationId.Parse(text, LastOfJanuary)))
                .IsEqualTo(InvalidIdNumberReason.InvalidDate);
            await Assert.That(CoordinationId.Parse(text, LastOfJanuary.AddDays(1)).KnownBirthDate)
                .IsEqualTo(PartialBirthDate.OfYearMonth(2026, Month));
        }

        [Test]
        [Arguments("", 2026)]
        [Arguments("-", 2026)]
        [Arguments("+", 1926)]
        public async Task UnknownMonth_IsReadInTheInferredCentury(string separator, int expected)
        {
            var text = TenDigits(2026, 0, 60).Insert(6, separator);

            await Assert.That(CoordinationId.Parse(text, new DateOnly(2026, 1, 1)).KnownBirthDate)
                .IsEqualTo(PartialBirthDate.OfYear(expected));
        }

        /// <summary>The century is 20 whatever the date is.</summary>
        [Test]
        [Arguments("", 1850)]
        [Arguments("-", 1999)]
        [Arguments("-", 2150)]
        public async Task UnknownYear_GetsTheSameCenturyOnEveryDate(string separator, int readIn)
        {
            var id = CoordinationId.Parse(TenDigits(2000, 0, 60).Insert(6, separator), new DateOnly(readIn, 1, 1));

            await UnprintedAssert.AreEqual(id.LongFormat(), Digits(2000, 0, 60)).ConfigureAwait(false);
        }

        [Test]
        public async Task UnknownYear_WithAPlus_IsMalformed()
        {
            var text = TenDigits(2000, 0, 60).Insert(6, "+");

            await Assert.That(ExpectedRejection.NotRejected(text,
                ExpectedRejection.For<CoordinationId>(InvalidIdNumberReason.InvalidFormat),
                ExpectedRejection.For<PersonalId>(InvalidIdNumberReason.InvalidDate),
                ExpectedRejection.For<OrganisationId>(InvalidIdNumberReason.InvalidFormat),
                ExpectedRejection.ByAny(InvalidIdNumberReason.InvalidDate))).IsEmpty();
        }

        [Test]
        public async Task SoleTrader_NeedsTheCentury()
        {
            await Assert.That(ExpectedRejection.NotRejected(
                TenDigits(Year, 0, 60), ExpectedRejection.For<OrganisationId>(InvalidIdNumberReason.InvalidFormat))).IsEmpty();
        }
    }

    public class SoleTrader
    {
        [Test]
        public async Task PartialNumber_ComesBackFromTheOrganisationNumber()
        {
            foreach (var person in People)
            {
                var organisation = OrganisationId.Parse(person.LongFormat());

                await UnprintedAssert.AreEqual(organisation.ToPhysicalPersonId(), person).ConfigureAwait(false);
                await UnprintedAssert.AreEqual(person.ToOrganisationId(), organisation).ConfigureAwait(false);
            }

            await RoundTripAssert.HoldsAsync(
                UnknownBirthDateParts.SoleTraders, id => OrganisationId.Parse(id.ToRoundTripString())).ConfigureAwait(false);
        }
    }

    public class Writing
    {
        /// <summary>The day the separator of <see cref="Year" /> changes, and the day before.</summary>
        [Test]
        [Arguments(2025, 12, 31, "---")]
        [Arguments(2026, 1, 1, "++-")]
        public async Task InferredSeparator_GoesByTheYearWhenItIsKnown(int year, int month, int day, string expected)
        {
            var today = new DateOnly(year, month, day);

            await Assert.That(SeparatorsOf(People.Select(DatedForms.Of), today)).IsEqualTo(expected);
            await Assert.That(SeparatorsOf(People.Select(person => DatedForms.Of(person.ToOrganisationId())), today))
                .IsEqualTo(expected);
        }

        private static string SeparatorsOf(IEnumerable<DatedForms> forms, DateOnly today)
        {
            return string.Concat(forms.Select(form => form.Text(PnrFormat.ShortFormatWithSeparator, today)[^5]));
        }

        [Test]
        [MatrixDataSource]
        public async Task EveryFormat_IsTheSameTextFromEveryWriter([Matrix] PnrFormat format)
        {
            var today = new DateOnly(Year + 100, 1, 1);
            var forms = People.SelectMany(person => new[] { DatedForms.Of(person), DatedForms.Of(person.ToOrganisationId()) });

            await Assert.That(forms.IndexesWhere(form =>
                form.Chars(format, today) != form.Text(format, today) || form.Utf8(format, today) != form.Text(format, today))).IsEmpty();
        }

        [Test]
        public async Task ToString_IsTheLongFormat()
        {
            await Assert.That(People.IndexesWhere(person => person.ToString() != person.LongFormat())).IsEmpty();
        }

        /// <summary>The short form of an unknown year reads back only with the century that a missing one is given.</summary>
        [Test]
        [Arguments(1900, false)]
        [Arguments(2000, true)]
        public async Task ShortJson_IsWrittenOnlyWhenItReadsBack(int year, bool written)
        {
            var options = new JsonSerializerOptions();
            CivitasIdSwedenJsonConverters.Add(options.Converters, PnrFormat.ShortFormatWithSeparator, new FakeTimeProvider());
            var id = CoordinationId.Parse(Digits(year, 0, 60));

            if (written)
                await UnprintedAssert.AreEqual(
                    JsonSerializer.Deserialize<CoordinationId>(JsonSerializer.Serialize(id, options), options), id).ConfigureAwait(false);
            else
                await Assert.That(() => { _ = JsonSerializer.Serialize(id, options); }).Throws<JsonException>();
        }
    }

    public class Age
    {
        [Test]
        public async Task TryGetAge_HasNoAnswer()
        {
            await Assert.That(People.IndexesWhere(person => person.TryGetAge(out _))).IsEmpty();
        }

        /// <summary>
        ///     Born in February 1926: 18 on 1 February 1944 at the earliest, and on 28 February at the latest. Born in 1926:
        ///     on 1 January and 31 December.
        /// </summary>
        [Test]
        [Arguments(1944, 1, 31, false, null)]
        [Arguments(1944, 2, 1, null, null)]
        [Arguments(1944, 2, 27, null, null)]
        [Arguments(1944, 2, 28, true, null)]
        [Arguments(1943, 12, 31, false, false)]
        [Arguments(1944, 1, 1, false, null)]
        [Arguments(1944, 12, 30, true, null)]
        [Arguments(1944, 12, 31, true, true)]
        public async Task TryIsAdult_AnswersWhenEveryPossibleDateAgrees(
            int year, int month, int day, bool? unknownDay, bool? unknownMonth)
        {
            var today = new DateOnly(year, month, day);
            var answers = People.Select(person => person.TryIsAdult(today, out var adult) ? adult : (bool?)null).ToList();

            await Assert.That(answers[0]).IsEqualTo(unknownDay);
            await Assert.That(answers[1]).IsEqualTo(unknownMonth);
            await Assert.That(answers[2]).IsNull();
        }
    }
}
