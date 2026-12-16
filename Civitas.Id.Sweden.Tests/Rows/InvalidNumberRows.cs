using Civitas.Id.Sweden.Tests.Helpers;

namespace Civitas.Id.Sweden.Tests.Rows;

/// <summary>
///     One test per row of <c>invalid_swedish_ids.csv</c>: each is rejected by every parser, for the reason pinned for
///     its line. Lines 3, 4 and 10 to 12 hold the check digit; the others fail it as well and are still
///     rejected for what comes before it. That a date which does not exist is rejected for that reason alone is proven by the generated
///     defects, not here.
/// </summary>
public class InvalidNumberRows
{
    /// <summary>Every row of the file.</summary>
    public abstract class All : IRowSource<InvalidNumberRow>
    {
        public static FixtureSpec File => Fixtures.InvalidIds;
        public static int Pinned => 12;
        public static int Consumers => 2;

        public static IEnumerable<InvalidNumberRow> Read()
        {
            return FileRows.InvalidNumbers();
        }
    }

    [Test]
    [RowsOf<All, InvalidNumberRow>]
    public async Task Rejected_ByEveryParser(InvalidNumberRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        await Assert.That(ExpectedRejection.NotRejected(row.Number, ExpectedRejection.ByEveryType(row.Reason))).IsEmpty();
    }

    [Test]
    [RowsOf<All, InvalidNumberRow>]
    public async Task ChecksumNote_MatchesTheDigits(InvalidNumberRow row)
    {
        ArgumentNullException.ThrowIfNull(row);
        await Assert.That(!IndependentLuhn.IsValid(WrittenNumber.Digits(row.Number))).IsEqualTo(row.FailsChecksum);
    }

    [Test]
    public async Task EveryLineOfTheFile_HasAnExpectation()
    {
        var lines = CsvLoader.Rows(Fixtures.InvalidIds).Select(row => row.Line).Order();
        await Assert.That(lines.SequenceEqual(InvalidNumberExpectations.Lines.Order())).IsTrue();
    }
}
