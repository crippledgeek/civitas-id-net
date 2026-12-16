using Civitas.Id.Sweden.Fakers.Internal;

namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>The numbers on both sides of each birth-year limit that every reader is asked about.</summary>
internal static class BirthYearSamples
{
    private const int Seed = 1;

    /// <summary>Year zero, which no calendar type holds, edges of centuries, and the years next to the limits.</summary>
    private static readonly IReadOnlyList<int> RejectedYears =
    [
        0, 1, 99, 100, 1599, 1600, 1699, 1700, BirthYearCases.FirstAcceptedYear - 1,
        BirthYearCases.LastAcceptedYear + 1, 2199, 2200, 9999
    ];

    extension(BirthYearCases cases)
    {
        /// <summary>The numbers of someone born in the first and in the last accepted year.</summary>
        public IReadOnlyList<string> Accepted =>
            [cases.BornIn(BirthYearCases.FirstAcceptedYear), cases.BornIn(BirthYearCases.LastAcceptedYear)];

        /// <summary>Numbers of someone born too early or too late.</summary>
        public IReadOnlyList<string> Rejected =>
        [
            .. RejectedYears.Select(cases.BornIn),
            cases.WithDefect(IdDefect.BirthYearBelowMinimum),
            cases.WithDefect(IdDefect.BirthYearAboveMaximum)
        ];

        /// <summary>A number that is rejected for its check digit, as the others must be.</summary>
        public string WithWrongCheckDigit => cases.WithDefect(IdDefect.WrongCheckDigit);

        private string WithDefect(IdDefect defect)
        {
            return cases.Defects.Corrupt(defect, cases.Draft, new Random(Seed).Next).Text;
        }
    }
}
