using System.Diagnostics;
using System.Text.Json;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Internal;
using Microsoft.Extensions.Time.Testing;

namespace Civitas.Id.Sweden.Json.Tests.Converters;

/// <summary>
///     The dates a separated short form can be written on: from the bearer's birth date until the year before they turn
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

    /// <summary>Where the person is written: public, because test methods take it.</summary>
    public enum Position
    {
        /// <summary>As a value.</summary>
        Value,

        /// <summary>As the key of a dictionary.</summary>
        Key
    }

    /// <summary>A date of writing, relative to the bearer: public, because test methods take it.</summary>
    public enum WritingDate
    {
        /// <summary>The day before the bearer is born.</summary>
        BeforeBirth,

        /// <summary>The bearer's birth date, the first that can be written.</summary>
        OfBirth,

        /// <summary>A date in the last year that can be written.</summary>
        LastReadable,

        /// <summary>A date in the year the bearer turns 200.</summary>
        AfterLastReadable
    }

    private static Type DeclaredType(Through through, PhysicalPersonId bearer) => through switch
    {
        Through.OwnType => bearer.GetType(),
        Through.BaseType => typeof(SwedishOfficialId),
        _ => throw new ArgumentOutOfRangeException(nameof(through), through, null)
    };

    /// <summary>The object that puts <paramref name="bearer" /> in <paramref name="position" />, and its declared type.</summary>
    private static (object Value, Type Type) Holding(Position position, Through through, PhysicalPersonId bearer) =>
        position switch
        {
            Position.Value => (bearer, DeclaredType(through, bearer)),
            Position.Key => (through, bearer) switch
            {
                (Through.BaseType, _) => KeyedBy<SwedishOfficialId>(bearer),
                (_, PersonalId person) => KeyedBy(person),
                (_, CoordinationId person) => KeyedBy(person),
                _ => throw new UnreachableException($"Unsupported {nameof(PhysicalPersonId)} subtype.")
            },
            _ => throw new ArgumentOutOfRangeException(nameof(position), position, null)
        };

    private static (object Value, Type Type) KeyedBy<T>(T key)
        where T : notnull =>
        (new Dictionary<T, int> { [key] = ConverterTesting.Entry }, typeof(Dictionary<T, int>));

    /// <summary>The last year the text reads back as the bearer: a "+" moves the inferred century back once only.</summary>
    private static int LastReadable(PhysicalPersonId bearer) =>
        CentenaryYears.Before(bearer) + CentenarySeparator.CentenaryAge;

    private static DateOnly DateOf(WritingDate date, PhysicalPersonId bearer) => date switch
    {
        WritingDate.BeforeBirth => bearer.WholeBirthDate().AddDays(-1),
        WritingDate.OfBirth => bearer.WholeBirthDate(),
        WritingDate.LastReadable => MidYear.DateIn(LastReadable(bearer)),
        WritingDate.AfterLastReadable => MidYear.DateIn(LastReadable(bearer) + 1),
        _ => throw new ArgumentOutOfRangeException(nameof(date), date, null)
    };

    private static PhysicalPersonId Bearer(NumberKind kind, BearerAge age) =>
        ConverterTesting.BearerOf(ConverterTesting.Person(kind, age));

    private static JsonSerializerOptions OptionsOn(WritingDate date, PhysicalPersonId bearer, PnrFormat format) =>
        ConverterTesting.OptionsFromAdd(
            format, new FakeTimeProvider(new DateTimeOffset(DateOf(date, bearer), new TimeOnly(12, 0), TimeSpan.Zero)));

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
            [Matrix(WritingDate.OfBirth, WritingDate.LastReadable)] WritingDate date)
        {
            var bearer = Bearer(kind, age);
            var options = OptionsOn(date, bearer, PnrFormat.ShortFormatWithSeparator);

            await AssertReadsBack(bearer, through, options).ConfigureAwait(false);
        }
    }

    public class OutsideTheWindow
    {
        // The message is compared whole, so that nothing of the number, such as its digits, can be added to it unseen.
        [Test]
        [MatrixDataSource]
        public async Task ShortFormatWithSeparator_ThrowsWithoutTheNumber(
            [Matrix] Position position,
            [Matrix] Through through,
            [Matrix] NumberKind kind,
            [Matrix] BearerAge age,
            [Matrix(WritingDate.BeforeBirth, WritingDate.AfterLastReadable)] WritingDate date)
        {
            var bearer = Bearer(kind, age);
            var options = OptionsOn(date, bearer, PnrFormat.ShortFormatWithSeparator);
            var (value, type) = Holding(position, through, bearer);

            var exception = await Assert.That(() => { _ = JsonSerializer.Serialize(value, type, options); })
                .Throws<JsonException>();

            await Assert.That(exception!.Message.Any(char.IsDigit)).IsFalse();
            await Assert.That(exception.Path?.Any(char.IsDigit) == true).IsFalse();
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
            [Matrix(WritingDate.BeforeBirth, WritingDate.AfterLastReadable)] WritingDate date)
        {
            var bearer = Bearer(kind, BearerAge.Centenarian);

            await AssertReadsBack(bearer, through, OptionsOn(date, bearer, format)).ConfigureAwait(false);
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
