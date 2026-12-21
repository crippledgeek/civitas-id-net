using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Internal;
using Civitas.Id.Sweden.Tests.Helpers;
using Microsoft.Extensions.Time.Testing;

namespace Civitas.Id.Sweden.Tests.Core;

/// <summary>
///     The inferred separator from the calendar year a person turns 100, for every way a number is written for a
///     date. A number is never printed.
/// </summary>
public class CentenarySeparatorFormattingTests
{
    private static readonly DateOnly BirthDate = GeneratedNumbers.Centenary;
    private static readonly DateOnly HundredthBirthday = BirthDate.AddYears(CentenarySeparator.CentenaryAge);
    private static readonly DateOnly FirstDayOfTheCentenaryYear = new(HundredthBirthday.Year, 1, 1);
    private static readonly DateOnly LastDayBeforeTheCentenaryYear = FirstDayOfTheCentenaryYear.AddDays(-1);

    /// <summary>Swedish normal time, UTC+1 (förordning (1979:988) om svensk normaltid), in force at New Year.</summary>
    private static readonly TimeSpan SwedishNormalTime = TimeSpan.FromHours(1);

    /// <summary>Midnight on 1 January of the centenary year in Stockholm.</summary>
    private static readonly DateTimeOffset FirstInstantOfTheCentenaryYear =
        new(FirstDayOfTheCentenaryYear, TimeOnly.MinValue, SwedishNormalTime);

    /// <summary>The last whole second before it.</summary>
    private static readonly DateTimeOffset LastInstantBeforeTheCentenaryYear = FirstInstantOfTheCentenaryYear.AddSeconds(-1);

    /// <summary>Whose number is written.</summary>
    public enum Bearer
    {
        /// <summary>A personnummer.</summary>
        Personnummer,

        /// <summary>A samordningsnummer.</summary>
        Samordningsnummer,

        /// <summary>A sole trader's organisation number, which is the personnummer.</summary>
        SoleTrader
    }

    /// <summary>The ways a number is written for a date.</summary>
    public enum Writer
    {
        /// <summary><c>Format(PnrFormat, DateOnly)</c>.</summary>
        Text,

        /// <summary><c>TryFormat(Span&lt;char&gt;, PnrFormat, DateOnly, out int)</c>.</summary>
        Chars,

        /// <summary><c>TryFormat(Span&lt;byte&gt;, PnrFormat, DateOnly, out int)</c>.</summary>
        Utf8
    }

    /// <summary>The first and last days of the year the person turns 100, and the days around the birthday.</summary>
    public static IEnumerable<DateOnly> DaysOfTheCentenaryYear()
    {
        yield return FirstDayOfTheCentenaryYear;
        yield return HundredthBirthday.AddDays(-1);
        yield return HundredthBirthday;
        yield return FirstDayOfTheCentenaryYear.AddYears(1).AddDays(-1);
    }

    /// <summary>The days before and in the centenary year.</summary>
    public static IEnumerable<DateOnly> DaysAroundTheCentenaryYear()
    {
        return DaysOfTheCentenaryYear().Prepend(LastDayBeforeTheCentenaryYear);
    }

    /// <summary>The overload of <paramref name="forms" /> that <paramref name="writer" /> names.</summary>
    internal static Func<PnrFormat, DateOnly, string> WriterOf(DatedForms forms, Writer writer)
    {
        return writer switch
        {
            Writer.Text => forms.Text,
            Writer.Chars => forms.Chars,
            Writer.Utf8 => forms.Utf8,
            _ => throw new ArgumentOutOfRangeException(nameof(writer), writer, null)
        };
    }

    /// <summary>The overloads of a number of <paramref name="bearer" />, born on the centenary birth date.</summary>
    internal static DatedForms FormsOf(Bearer bearer)
    {
        return bearer switch
        {
            Bearer.Personnummer => DatedForms.Of(GeneratedNumbers.Person(BirthDate)),
            Bearer.Samordningsnummer => DatedForms.Of(GeneratedNumbers.CoordinationPerson(BirthDate)),
            Bearer.SoleTrader => DatedForms.Of(GeneratedNumbers.Person(BirthDate).ToOrganisationId()),
            _ => throw new ArgumentOutOfRangeException(nameof(bearer), bearer, null)
        };
    }

    public class ByDate
    {
        [Test]
        [MatrixDataSource]
        public async Task OnTheLastDayBeforeTheCentenaryYear_IsHyphen(
            [Matrix] Bearer bearer,
            [Matrix] Writer writer,
            [Matrix(PnrFormat.LongFormatWithSeparator, PnrFormat.ShortFormatWithSeparator)] PnrFormat format)
        {
            var text = WriterOf(FormsOf(bearer), writer)(format, LastDayBeforeTheCentenaryYear);

            await UnprintedAssert.HasSeparator(text, '-').ConfigureAwait(false);
        }

        [Test]
        [MatrixDataSource]
        public async Task ThroughoutTheCentenaryYear_IsPlus(
            [Matrix] Bearer bearer,
            [Matrix] Writer writer,
            [Matrix(PnrFormat.LongFormatWithSeparator, PnrFormat.ShortFormatWithSeparator)] PnrFormat format,
            [MatrixMethod<CentenarySeparatorFormattingTests>(nameof(DaysOfTheCentenaryYear))] DateOnly today)
        {
            var text = WriterOf(FormsOf(bearer), writer)(format, today);

            await UnprintedAssert.HasSeparator(text, '+').ConfigureAwait(false);
        }

        [Test]
        [MatrixDataSource]
        public async Task LegalPerson_IsAlwaysHyphen(
            [Matrix] Writer writer,
            [Matrix(PnrFormat.LongFormatWithSeparator, PnrFormat.ShortFormatWithSeparator)] PnrFormat format,
            [MatrixMethod<CentenarySeparatorFormattingTests>(nameof(DaysAroundTheCentenaryYear))] DateOnly today)
        {
            var legalPerson = GeneratedNumbers.LegalPerson();

            var text = WriterOf(DatedForms.Of(legalPerson), writer)(format, today);

            await UnprintedAssert.IsNull(legalPerson.ToPhysicalPersonId()).ConfigureAwait(false);
            await UnprintedAssert.HasSeparator(text, '-').ConfigureAwait(false);
        }
    }

    public class ByClock
    {
        [Test]
        [MatrixDataSource]
        public async Task BeforeMidnightInStockholm_IsHyphen(
            [Matrix] Bearer bearer,
            [Matrix(PnrFormat.LongFormatWithSeparator, PnrFormat.ShortFormatWithSeparator)] PnrFormat format)
        {
            var clock = new FakeTimeProvider(LastInstantBeforeTheCentenaryYear);

            await UnprintedAssert.HasSeparator(FormsOf(bearer).Clocked(format, clock), '-').ConfigureAwait(false);
        }

        [Test]
        [MatrixDataSource]
        public async Task FromMidnightInStockholm_IsPlus(
            [Matrix] Bearer bearer,
            [Matrix(PnrFormat.LongFormatWithSeparator, PnrFormat.ShortFormatWithSeparator)] PnrFormat format)
        {
            var clock = new FakeTimeProvider(FirstInstantOfTheCentenaryYear);

            await UnprintedAssert.HasSeparator(FormsOf(bearer).Clocked(format, clock), '+').ConfigureAwait(false);
        }
    }

    /// <summary>The short form with the inferred separator parses back as the same person on the day it is written.</summary>
    public class RoundTrip
    {
        [Test]
        [MatrixDataSource]
        public async Task ShortForm_ReadsBackAsTheSamePerson(
            [Matrix(Bearer.Personnummer, Bearer.Samordningsnummer)] Bearer bearer,
            [MatrixMethod<CentenarySeparatorFormattingTests>(nameof(DaysAroundTheCentenaryYear))] DateOnly today)
        {
            PhysicalPersonId person = bearer == Bearer.Personnummer
                ? GeneratedNumbers.Person(BirthDate)
                : GeneratedNumbers.CoordinationPerson(BirthDate);

            await Assert.That(ShortFormRoundTrip.ReadsBack(person, today)).IsTrue();
        }
    }
}
