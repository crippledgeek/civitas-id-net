using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Tests.Helpers;
using Civitas.Id.Sweden.TypeConverters;
using Microsoft.Extensions.Time.Testing;

namespace Civitas.Id.Sweden.Tests.Core;

/// <summary>The first and the last accepted birth year, at every way in. A number is never printed.</summary>
public class BirthYearLimitsTests
{
    private const int YearsPerCentury = 100;
    private const int SeparatorForms = 3;

    private static readonly IReadOnlyList<int> EarlyReferenceYears = [1, 50, 99, 100, 199, 200, 1799];

    public class ExplicitCentury
    {
        [Test]
        [Arguments(BirthYearCases.FirstAcceptedYear)]
        [Arguments(1899)]
        [Arguments(1900)]
        [Arguments(1999)]
        [Arguments(2000)]
        [Arguments(BirthYearCases.LastAcceptedYear)]
        public async Task AcceptedYear_IsKept(int year)
        {
            await Assert.That(PersonalId.Parse(BirthYearCases.Personnummer.BornIn(year)).BirthDate.Year).IsEqualTo(year);
            await Assert.That(CoordinationId.Parse(BirthYearCases.Samordningsnummer.BornIn(year)).WholeBirthDate().Year)
                .IsEqualTo(year);
            foreach (var cases in BirthYearCases.All)
                await Assert.That(OrganisationId.Parse(cases.BornIn(year)).ToPhysicalPersonId()?.WholeBirthDate().Year)
                    .IsEqualTo(year);
        }

        /// <summary>No calendar type holds year zero, so a check that asks one about it throws.</summary>
        [Test]
        [Arguments(0)]
        [Arguments(1)]
        [Arguments(1799)]
        [Arguments(2100)]
        [Arguments(9999)]
        public async Task YearOutsideTheLimits_IsAcceptedByNoEntryPoint(int year)
        {
            foreach (var cases in BirthYearCases.All)
                await Assert.That(ParserProbe.AcceptedBy(cases.BornIn(year))).IsEmpty();
        }

        [Test]
        public async Task YearsOutsideTheLimits_AreRejectedByEveryEntryPointForTheirDate()
        {
            foreach (var cases in BirthYearCases.All)
            {
                await Assert.That(cases.Rejected).IsNotEmpty();
                await Assert.That(cases.Rejected.IndexesWhere(text => ExpectedRejection
                    .NotRejected(text, ExpectedRejection.ByEveryType(InvalidIdNumberReason.InvalidDate)).Count > 0)).IsEmpty();
            }
        }

        /// <summary>The accepted numbers show that only the year stands in the way of these forms.</summary>
        [Test]
        public async Task DecoratedForms_AreAcceptedWithinTheLimits()
        {
            IReadOnlyList<(string EntryPoint, BirthYearCases Cases)> kinds =
            [
                ("PersonalId/plain", BirthYearCases.Personnummer),
                ("CoordinationId/plain", BirthYearCases.Samordningsnummer)
            ];
            foreach (var (entryPoint, cases) in kinds)
            {
                string[] expected = [entryPoint, "OrganisationId/plain"];

                await Assert.That(cases.Accepted.SelectMany(BirthYearForms.DecoratedForms)
                    .IndexesWhere(text => expected.Except(ParserProbe.AcceptedBy(text)).Any())).IsEmpty();
                await Assert.That(cases.Rejected.SelectMany(BirthYearForms.DecoratedForms)
                    .IndexesWhere(text => ParserProbe.AcceptedBy(text).Count > 0)).IsEmpty();
            }
        }

        [Test]
        public async Task LegalPerson_HasNoBirthYear()
        {
            var number = LegalPersonNumbers.Aktiebolag;

            await Assert.That(OrganisationId.IsValid(number.Digits)).IsTrue();
            await Assert.That(OrganisationId.IsValid(number.WithSixteenPrefix)).IsTrue();
        }
    }

    public class InferredCentury
    {
        /// <summary>Each way in that takes a clock, with the kind it reads and a number of that kind.</summary>
        private static readonly IReadOnlyList<(OfficialNumber Number, Type Kind, Func<string, TimeProvider, SwedishOfficialId?> Read)>
            ClockReaders =
            [
                (OfficialNumbers.EighteenIn2026, typeof(PersonalId), PersonalId.Parse),
                (OfficialNumbers.EighteenIn2026, typeof(PersonalId),
                    static (text, clock) => PersonalId.TryParse(text, clock, out var id) ? id : null),
                (OfficialNumbers.EighteenIn2026, typeof(PersonalId), SwedishOfficialId.ParseAny),
                (OfficialNumbers.EighteenIn2026, typeof(PersonalId),
                    static (text, clock) => SwedishOfficialId.TryParseAny(text, clock, out var id) ? id : null),
                (OfficialNumbers.ModernSamordningsnummer, typeof(CoordinationId), CoordinationId.Parse),
                (OfficialNumbers.ModernSamordningsnummer, typeof(CoordinationId),
                    static (text, clock) => CoordinationId.TryParse(text, clock, out var id) ? id : null),
                (OfficialNumbers.ModernSamordningsnummer, typeof(CoordinationId), SwedishOfficialId.ParseAny),
                (OfficialNumbers.ModernSamordningsnummer, typeof(CoordinationId),
                    static (text, clock) => SwedishOfficialId.TryParseAny(text, clock, out var id) ? id : null)
            ];

        /// <summary>
        ///     The clock's year decides the century: in the birth year a short form reads as that year, and in the year
        ///     before it reads as a century earlier.
        /// </summary>
        [Test]
        [Arguments(0, 0)]
        [Arguments(-1, -YearsPerCentury)]
        public async Task ClockYear_DecidesTheCentury(int clockYearsFromBirth, int birthYearsFromTheNumber)
        {
            await Assert.That(ClockReaders.IndexesWhere(reader =>
            {
                var birth = reader.Number.BirthDate;
                var id = reader.Read(reader.Number.ShortWithHyphen, MidYear.ClockIn(birth.Year + clockYearsFromBirth));
                return id?.GetType() != reader.Kind ||
                       ((PhysicalPersonId)id).WholeBirthDate() != birth.AddYears(birthYearsFromTheNumber);
            })).IsEmpty();
        }

        [Test]
        public async Task EarlyReferenceYear_RejectsEveryShortForm()
        {
            var samples = EarlyReferenceYears.SelectMany(year => BirthYearCases.All
                    .SelectMany(cases => Enumerable.Range(0, YearsPerCentury).SelectMany(cases.ShortForms))
                    .Select(text => (Today: MidYear.DateIn(year), Clock: MidYear.ClockIn(year), Text: text)))
                .ToList();

            await Assert.That(samples.Count)
                .IsEqualTo(EarlyReferenceYears.Count * BirthYearCases.All.Count * YearsPerCentury * SeparatorForms);
            await Assert.That(samples.IndexesWhere(s =>
                PersonalId.TryParse(s.Text, s.Today, out _) || PersonalId.TryParse(s.Text.AsSpan(), s.Today, out _) ||
                PersonalId.TryParse(s.Text, s.Clock, out _))).IsEmpty();
            await Assert.That(samples.IndexesWhere(s =>
                CoordinationId.TryParse(s.Text, s.Today, out _) ||
                CoordinationId.TryParse(s.Text.AsSpan(), s.Today, out _) ||
                CoordinationId.TryParse(s.Text, s.Clock, out _))).IsEmpty();
            await Assert.That(samples.IndexesWhere(s =>
                SwedishOfficialId.TryParseAny(s.Text, s.Today, out _) ||
                SwedishOfficialId.TryParseAny(s.Text.AsSpan(), s.Today, out _) ||
                SwedishOfficialId.TryParseAny(s.Text, s.Clock, out _))).IsEmpty();
        }

        [Test]
        public async Task EarlyReferenceYear_ParseRejectsTheDate()
        {
            var samples = EarlyReferenceYears
                .SelectMany(_ => BirthYearCases.Personnummer.ShortForms(0), (year, text) => (Year: year, Text: text))
                .ToList();

            foreach (var (year, text) in samples)
            {
                await Assert.That(Rejections.ReasonOf(() => PersonalId.Parse(text, MidYear.DateIn(year))))
                    .IsEqualTo(InvalidIdNumberReason.InvalidDate);
                await Assert.That(Rejections.ReasonOf(() => SwedishOfficialId.ParseAny(text, MidYear.ClockIn(year))))
                    .IsEqualTo(InvalidIdNumberReason.UnsupportedIdType);
            }
        }

        /// <summary>The birth years of the form without separator, with a hyphen and with a plus. Zero is rejected.</summary>
        [Test]
        [Arguments(1800, 0, new[] { 1800, 1800, 0 })]
        [Arguments(1800, 1, new[] { 0, 0, 0 })]
        [Arguments(1899, 99, new[] { 1899, 1899, 0 })]
        [Arguments(1900, 0, new[] { 1900, 1900, 1800 })]
        [Arguments(1900, 1, new[] { 1801, 1801, 0 })]
        [Arguments(2099, 99, new[] { 2099, 2099, 1999 })]
        [Arguments(2100, 0, new[] { 0, 0, 2000 })]
        [Arguments(2100, 1, new[] { 2001, 2001, 1901 })]
        [Arguments(2199, 99, new[] { 0, 0, 2099 })]
        [Arguments(9999, 0, new[] { 0, 0, 0 })]
        public async Task ReferenceYear_DecidesWhetherAShortFormIsAccepted(
            int referenceYear, int twoDigitYear, int[] expected)
        {
            // The last day of the year, so that no birth date in it is in the future.
            var today = new DateOnly(referenceYear, 12, 31);

            var personal = BirthYearCases.Personnummer.ShortForms(twoDigitYear)
                .Select(text => PersonalId.TryParse(text, today, out var id) ? id.BirthDate.Year : 0);
            var coordination = BirthYearCases.Samordningsnummer.ShortForms(twoDigitYear)
                .Select(text => CoordinationId.TryParse(text, today, out var id) ? id.WholeBirthDate().Year : 0);

            await Assert.That(personal.SequenceEqual(expected)).IsTrue();
            await Assert.That(coordination.SequenceEqual(expected)).IsTrue();
        }
    }

    public class ExtremeDates
    {
        private static readonly PersonalId Person = PersonalId.Parse(BirthYearCases.Personnummer.BornIn(2000));

        [Test]
        public async Task Format_OnAnyDate_ChoosesTheSeparator()
        {
            DateOnly[] before = [DateOnly.MinValue, new(99, 12, 31), new(100, 1, 1)];
            foreach (var today in before)
                await UnprintedAssert.HasSeparator(Person.Format(PnrFormat.ShortFormatWithSeparator, today), '-')
                    .ConfigureAwait(false);
            await UnprintedAssert
                .HasSeparator(Person.Format(PnrFormat.ShortFormatWithSeparator, DateOnly.MaxValue), '+')
                .ConfigureAwait(false);
        }

        [Test]
        public async Task Clock_AtEitherEnd_IsRead()
        {
            var first = new FakeTimeProvider(DateTimeOffset.MinValue);
            var last = new FakeTimeProvider(DateTimeOffset.MaxValue);
            var text = BirthYearCases.Personnummer.ShortForms(0)[0];

            foreach (var clock in new[] { first, last })
                await Assert.That(Rejections.ReasonOf(() => PersonalId.Parse(text, clock)))
                    .IsEqualTo(InvalidIdNumberReason.InvalidDate);
            await Assert.That(Person.IsAdult(first)).IsFalse();
            await Assert.That(Person.IsAdult(last)).IsTrue();
        }
    }

    public class ConvertFrom
    {
        [Test]
        public async Task YearsOutsideTheLimits_AreRejected()
        {
            await BirthYearLimitsAssert
                .HoldsAsync(new PersonalIdTypeConverter().ConvertFromInvariantString,
                    [BirthYearCases.Personnummer], InvalidIdNumberReason.InvalidDate)
                .ConfigureAwait(false);
            await BirthYearLimitsAssert
                .HoldsAsync(new CoordinationIdTypeConverter().ConvertFromInvariantString,
                    [BirthYearCases.Samordningsnummer], InvalidIdNumberReason.InvalidDate)
                .ConfigureAwait(false);
            await BirthYearLimitsAssert
                .HoldsAsync(new OrganisationIdTypeConverter().ConvertFromInvariantString,
                    BirthYearCases.All, InvalidIdNumberReason.InvalidDate)
                .ConfigureAwait(false);
            await BirthYearLimitsAssert
                .HoldsAsync(new SwedishOfficialIdTypeConverter().ConvertFromInvariantString,
                    BirthYearCases.All, InvalidIdNumberReason.UnsupportedIdType)
                .ConfigureAwait(false);
        }
    }
}
