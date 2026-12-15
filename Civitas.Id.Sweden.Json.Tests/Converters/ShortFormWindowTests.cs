using System.Text.Json;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Internal;

namespace Civitas.Id.Sweden.Json.Tests.Converters;

/// <summary>
///     The years a separated short form can be written in: from the bearer's birth year until the year before they turn
///     200. Outside them the text does not read back as the bearer, so writing it throws. The clock moves and the bearer
///     stays, and no number is printed.
/// </summary>
public class ShortFormWindowTests
{
    /// <summary>The converter a person is written and read through: public, because test methods take it.</summary>
    public enum Through
    {
        /// <summary>The converter of the person's own type.</summary>
        OwnType,

        /// <summary>The converter of <see cref="SwedishOfficialId" />.</summary>
        BaseType
    }

    /// <summary>A year of writing, relative to the bearer: public, because test methods take it.</summary>
    public enum WritingYear
    {
        /// <summary>The year before the bearer is born.</summary>
        BeforeBirth,

        /// <summary>The bearer's birth year, the first that can be written.</summary>
        OfBirth,

        /// <summary>The last year that can be written.</summary>
        LastReadable,

        /// <summary>The year the bearer turns 200.</summary>
        AfterLastReadable
    }

    private static Type DeclaredType(Through through, PhysicalPersonId bearer) => through switch
    {
        Through.OwnType => bearer.GetType(),
        Through.BaseType => typeof(SwedishOfficialId),
        _ => throw new ArgumentOutOfRangeException(nameof(through), through, null)
    };

    /// <summary>The last year the text reads back as the bearer: a "+" moves the inferred century back once only.</summary>
    private static int LastReadable(PhysicalPersonId bearer) =>
        CentenaryYears.Before(bearer) + CentenarySeparator.CentenaryAge;

    private static int YearOf(WritingYear year, PhysicalPersonId bearer) => year switch
    {
        WritingYear.BeforeBirth => bearer.BirthDate.Year - 1,
        WritingYear.OfBirth => bearer.BirthDate.Year,
        WritingYear.LastReadable => LastReadable(bearer),
        WritingYear.AfterLastReadable => LastReadable(bearer) + 1,
        _ => throw new ArgumentOutOfRangeException(nameof(year), year, null)
    };

    private static PhysicalPersonId Bearer(NumberKind kind, BearerAge age) =>
        ConverterTesting.BearerOf(ConverterTesting.Person(kind, age));

    private static JsonSerializerOptions OptionsIn(WritingYear year, PhysicalPersonId bearer, PnrFormat format) =>
        ConverterTesting.OptionsFromAdd(format, MidYear.ClockIn(YearOf(year, bearer)));

    private static async Task AssertReadsBack(PhysicalPersonId bearer, Through through, JsonSerializerOptions options)
    {
        var type = DeclaredType(through, bearer);
        var read = JsonSerializer.Deserialize(JsonSerializer.Serialize(bearer, type, options), type, options);
        await UnprintedAssert.AreEqual(read, bearer).ConfigureAwait(false);
    }

    public class InsideTheWindow
    {
        [Test]
        [MatrixDataSource]
        public async Task ShortFormatWithSeparator_ReadsBackAsTheSamePerson(
            [Matrix] Through through,
            [Matrix] NumberKind kind,
            [Matrix] BearerAge age,
            [Matrix(WritingYear.OfBirth, WritingYear.LastReadable)] WritingYear year)
        {
            var bearer = Bearer(kind, age);
            var options = OptionsIn(year, bearer, PnrFormat.ShortFormatWithSeparator);

            await AssertReadsBack(bearer, through, options).ConfigureAwait(false);
        }
    }

    public class OutsideTheWindow
    {
        // The message is compared whole, so that nothing of the number, such as its digits, can be added to it unseen.
        [Test]
        [MatrixDataSource]
        public async Task ShortFormatWithSeparator_ThrowsWithoutTheNumber(
            [Matrix] Through through,
            [Matrix] NumberKind kind,
            [Matrix] BearerAge age,
            [Matrix(WritingYear.BeforeBirth, WritingYear.AfterLastReadable)] WritingYear year)
        {
            var bearer = Bearer(kind, age);
            var options = OptionsIn(year, bearer, PnrFormat.ShortFormatWithSeparator);

            var exception = await Assert
                .That(() => { _ = JsonSerializer.Serialize(bearer, DeclaredType(through, bearer), options); })
                .Throws<JsonException>();

            await Assert.That(exception!.Message.Any(char.IsDigit)).IsFalse();
            await UnprintedAssert.AreEqual(
                exception.Message,
                $"{bearer.GetType().Name} cannot be written as ShortFormatWithSeparator: " +
                "the text would not read back as the same person on the date of writing. Use a long format.")
                .ConfigureAwait(false);
        }

        [Test]
        [MatrixDataSource]
        public async Task LongFormat_ReadsBackAsTheSamePerson(
            [Matrix(PnrFormat.LongFormat, PnrFormat.LongFormatWithSeparator, PnrFormat.LongFormatWithStandardSeparator)]
            PnrFormat format,
            [Matrix] Through through,
            [Matrix] NumberKind kind,
            [Matrix(WritingYear.BeforeBirth, WritingYear.AfterLastReadable)] WritingYear year)
        {
            var bearer = Bearer(kind, BearerAge.Centenarian);

            await AssertReadsBack(bearer, through, OptionsIn(year, bearer, format)).ConfigureAwait(false);
        }
    }

    public class ClockReads
    {
        /// <summary>More than a year from the middle of one year, and less than two: into the next year.</summary>
        private static readonly TimeSpan IntoTheNextYear = TimeSpan.FromDays(366);

        // The clock moves into the next year each time it is read, and the separator changes between the two: a second
        // read would check the hyphen against the year the bearer turns 100.
        [Test]
        [MatrixDataSource]
        public async Task ShortFormatWithSeparator_IsWrittenAndCheckedOnOneDate(
            [Matrix] Through through, [Matrix] NumberKind kind)
        {
            const PnrFormat format = PnrFormat.ShortFormatWithSeparator;
            var bearer = Bearer(kind, BearerAge.Centenarian);
            var yearBefore = CentenaryYears.Before(bearer);
            var clock = MidYear.ClockIn(yearBefore);
            clock.AutoAdvanceAmount = IntoTheNextYear;

            var json = JsonSerializer.Serialize(
                bearer, DeclaredType(through, bearer), ConverterTesting.OptionsFromAdd(format, clock));

            await UnprintedAssert.AreEqual(
                JsonSerializer.Deserialize<string>(json), bearer.Format(format, MidYear.DateIn(yearBefore)))
                .ConfigureAwait(false);
        }

        [Test]
        [MatrixDataSource]
        public async Task FormatWithoutAnInferredSeparator_ReadsNoClock(
            [Matrix(PnrFormat.LongFormat, PnrFormat.LongFormatWithStandardSeparator)] PnrFormat format,
            [Matrix] Through through)
        {
            var bearer = Bearer(NumberKind.Personnummer, BearerAge.Centenarian);
            var year = CentenaryYears.Before(bearer);
            var clock = MidYear.ClockIn(year);
            clock.AutoAdvanceAmount = IntoTheNextYear;

            _ = JsonSerializer.Serialize(
                bearer, DeclaredType(through, bearer), ConverterTesting.OptionsFromAdd(format, clock));

            await Assert.That(clock.GetUtcNow().Year).IsEqualTo(year);
        }
    }
}
