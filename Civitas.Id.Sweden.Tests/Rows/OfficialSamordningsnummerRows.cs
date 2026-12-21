using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Tests.Helpers;

namespace Civitas.Id.Sweden.Tests.Rows;

/// <summary>
///     One test per number of Skatteverket's samordningsnummer files for 2019 and 2020 (see THIRD-PARTY-DATA.md). The
///     numbers whose birth date is whole or has unknown parts are taken by <see cref="CoordinationId" /> and rejected by
///     <see cref="PersonalId" />. The others have a day that their month does not have, and every type rejects them.
/// </summary>
public class OfficialSamordningsnummerRows
{
    /// <summary>The numbers of the 2019 file whose birth date passes <paramref name="matches" />.</summary>
    private static IEnumerable<NumberRow> Of2019Where(Predicate<PartialBirthDate?> matches)
    {
        return FileRows.Numbers(Fixtures.SamordningsnummerOfficial)
            .Where(row => matches(new OfficialSamordningsnummer(row.Number).KnownBirthDate));
    }

    /// <summary>The numbers of the 2019 file that have a calendar date.</summary>
    public abstract class Of2019WithDate : IRowSource<NumberRow>
    {
        public static FixtureSpec File => Fixtures.SamordningsnummerOfficial;
        public static int Pinned => 1306;
        public static int Consumers => 2;

        public static IEnumerable<NumberRow> Read()
        {
            return Of2019Where(date => date is { Precision: BirthDatePrecision.Day });
        }
    }

    /// <summary>The numbers of the 2019 file with an unknown day, month or year.</summary>
    public abstract class Of2019WithPartialDate : IRowSource<NumberRow>
    {
        public static FixtureSpec File => Fixtures.SamordningsnummerOfficial;
        public static int Pinned => 168;
        public static int Consumers => 2;

        public static IEnumerable<NumberRow> Read()
        {
            return Of2019Where(date => date is { Precision: not BirthDatePrecision.Day });
        }
    }

    /// <summary>The numbers of the 2019 file with a day that the month does not have.</summary>
    public abstract class Of2019WithImpossibleDate : IRowSource<NumberRow>
    {
        public static FixtureSpec File => Fixtures.SamordningsnummerOfficial;
        public static int Pinned => 24;
        public static int Consumers => 1;

        public static IEnumerable<NumberRow> Read()
        {
            return Of2019Where(date => date is null);
        }
    }

    /// <summary>The numbers of the 2020 file.</summary>
    public abstract class Of2020 : IRowSource<NumberRow>
    {
        public static FixtureSpec File => Fixtures.Samordningsnummer2020;
        public static int Pinned => 14;
        public static int Consumers => 2;

        public static IEnumerable<NumberRow> Read()
        {
            return FileRows.Numbers(File);
        }
    }

    [Test]
    [RowsOf<Of2019WithDate, NumberRow>]
    [RowsOf<Of2019WithPartialDate, NumberRow>]
    [RowsOf<Of2020, NumberRow>]
    public async Task Accepted_AsSamordningsnummer(NumberRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        await AcceptedPerson.SamordningsnummerAsync(new OfficialSamordningsnummer(row.Number), ReferenceDates.Undated)
            .ConfigureAwait(false);
    }

    [Test]
    [RowsOf<Of2019WithDate, NumberRow>]
    [RowsOf<Of2019WithPartialDate, NumberRow>]
    [RowsOf<Of2020, NumberRow>]
    public async Task Rejected_AsPersonnummer(NumberRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        await Assert.That(ExpectedRejection.NotRejected(row.Number, ExpectedRejection.For<PersonalId>(InvalidIdNumberReason.InvalidDate)))
            .IsEmpty();
    }

    [Test]
    [RowsOf<Of2019WithImpossibleDate, NumberRow>]
    public async Task ImpossibleDate_RejectedByEveryType(NumberRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        await Assert.That(ExpectedRejection.NotRejected(row.Number, ExpectedRejection.ByEveryType(InvalidIdNumberReason.InvalidDate))).IsEmpty();
    }

    [Test]
    [Arguments(BirthDatePrecision.YearMonth, 38)]
    [Arguments(BirthDatePrecision.Year, 127)]
    [Arguments(BirthDatePrecision.Unknown, 3)]
    public async Task PartialDates_HaveThePinnedPrecisions(BirthDatePrecision precision, int expected)
    {
        var rows = Of2019WithPartialDate.Read()
            .Count(row => new OfficialSamordningsnummer(row.Number).KnownBirthDate?.Precision == precision);

        await Assert.That(rows).IsEqualTo(expected);
    }
}
