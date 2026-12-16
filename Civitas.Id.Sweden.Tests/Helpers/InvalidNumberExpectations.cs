using Civitas.Id.Sweden.Errors;

namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>
///     What each line of <c>invalid_swedish_ids.csv</c> is rejected for, and whether its digits also fail the
///     check digit, which is checked last. A line is a place in the file, so a plain <see cref="int" />.
/// </summary>
internal static class InvalidNumberExpectations
{
    private const InvalidIdNumberReason WrongLength = InvalidIdNumberReason.InvalidLength;
    private const InvalidIdNumberReason WrongForm = InvalidIdNumberReason.InvalidFormat;
    private const InvalidIdNumberReason WrongDate = InvalidIdNumberReason.InvalidDate;

    private static readonly IReadOnlyDictionary<int, Expectation> ByLine = new Dictionary<int, Expectation>
    {
        [1] = new(WrongLength, FailsChecksum: true), // letters only
        [2] = new(WrongLength, FailsChecksum: true), // three digits
        [3] = new(WrongDate, FailsChecksum: false), // ten zeros: the check digit holds, the month does not
        [4] = new(WrongLength, FailsChecksum: false), // fourteen nines: too long, and the last ten digits hold the check digit
        [5] = new(WrongDate, FailsChecksum: true), // month 13 in 2024
        [6] = new(WrongDate, FailsChecksum: true), // day 32 in July 2024
        [7] = new(WrongDate, FailsChecksum: true), // 30 February 2024
        [8] = new(WrongDate, FailsChecksum: true), // month 13 in 1999
        [9] = new(WrongDate, FailsChecksum: true), // month 00 and day 32
        [10] = new(WrongForm, FailsChecksum: false), // SE before a legal person's number with the prefix 16 and a hyphen
        [11] = new(WrongForm, FailsChecksum: false), // SE before a 12-digit person's number
        [12] = new(WrongForm, FailsChecksum: false) // SE before a 12-digit person's number with a plus
    };

    /// <summary>The lines of the file that have an expectation.</summary>
    public static IReadOnlyCollection<int> Lines => [.. ByLine.Keys];

    /// <exception cref="InvalidDataException">The line has no expectation.</exception>
    public static InvalidNumberRow Of(FixtureRow row)
    {
        if (!ByLine.TryGetValue(row.Line, out var expected))
            throw new InvalidDataException($"{row.Source}: no expected reason for the line.");

        return new InvalidNumberRow
        {
            Source = row.Source,
            Number = row.Cells[0],
            Reason = expected.Reason,
            FailsChecksum = expected.FailsChecksum
        };
    }

    private sealed record Expectation(InvalidIdNumberReason Reason, bool FailsChecksum);
}
