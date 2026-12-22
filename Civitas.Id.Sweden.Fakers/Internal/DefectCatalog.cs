using System.Globalization;
using Civitas.Id.Sweden.Internal;

namespace Civitas.Id.Sweden.Fakers.Internal;

/// <summary>
///     The defects one kind of number supports, in the order of <see cref="IdDefect" />. One ordered array feeds
///     both the list of supported defects and the lookup, so the two cannot disagree.
/// </summary>
internal sealed class DefectCatalog
{
    private const int DecimalBase = 10;
    private const int February = 2;
    private const int LeapDay = 29;

    /// <summary>Leap years are at least this far apart, so adding less to one gives an ordinary year.</summary>
    private const int LeapCycle = 4;

    /// <summary>ARABIC-INDIC DIGIT ZERO. Its digits follow in order and are decimal digits outside ASCII.</summary>
    private const char NonAsciiZero = '\u0660';

    private static readonly InclusiveRange ImpossibleMonths = new(13, 19);

    private static readonly InclusiveRange YearsBelowMinimum = new(0, SwedishIdParsing.MinimumBirthYear - 1);
    private static readonly InclusiveRange YearsAboveMaximum =
        new(SwedishIdParsing.MaximumBirthYear + 1, DateOnly.MaxValue.Year);

    /// <summary>One function for each step that changes a digit, 1 to 9, at index step - 1.</summary>
    private static readonly Func<string, string>[] CheckDigitRaisers =
        [.. Enumerable.Range(1, DecimalBase - 1).Select(CheckDigitRaisedBy)];

    /// <summary>Replaces the last digit with another one.</summary>
    private static readonly Func<string, Func<int, int, int>, string> BreakCheckDigit = (text, next) =>
        CheckDigitRaisers[next(1, DecimalBase) - 1](text);

    private static readonly DefectRule WrongCheckDigit = new(IdDefect.WrongCheckDigit, InText(BreakCheckDigit));

    private static readonly DefectRule[] LengthAndCharacterRules =
    [
        new(IdDefect.TooShort, InText((text, next) => text.Remove(next(0, text.Length), 1))),
        new(IdDefect.TooLong, InText((text, next) =>
            text.Insert(next(0, text.Length + 1), Digit(next(0, DecimalBase))))),
        new(IdDefect.NonAsciiDigit, InText((text, next) =>
        {
            var index = next(0, text.Length);
            return text[..index] + (char)(NonAsciiZero + (text[index] - '0')) + text[(index + 1)..];
        })),
        // The legal position is excluded: a number with its separator there is valid.
        new(IdDefect.MisplacedSeparator, InText((text, next) =>
            text.Insert(next(0, text.Length - IdDraft.DigitsAfterSeparator), CentenarySeparator.Hyphen.ToString())))
    ];

    private readonly DefectRule[] _rules;

    private DefectCatalog(DefectRule[] rules)
    {
        _rules = rules;
        Supported = Array.AsReadOnly([.. rules.Select(rule => rule.Defect)]);
    }

    /// <summary>The defects of a personnummer.</summary>
    public static DefectCatalog Personnummer { get; } = ForPersons(new InclusiveRange(32, 59), 0);

    /// <summary>The defects of a samordningsnummer.</summary>
    public static DefectCatalog Samordningsnummer { get; } =
        ForPersons(new InclusiveRange(92, 99), SwedishIdParsing.CoordinationDayOffset);

    /// <summary>The defects of a legal person's number, which has no date to break.</summary>
    public static DefectCatalog LegalPerson { get; } = new(
    [
        WrongCheckDigit,
        new DefectRule(IdDefect.LeadingZero, InFields((draft, _) => draft with { Year = draft.Year % DecimalBase })),
        .. LengthAndCharacterRules
    ]);

    /// <summary>The supported defects, in a stable order.</summary>
    public IReadOnlyList<IdDefect> Supported { get; }

    /// <summary>Whether a number for <paramref name="birthDate" /> can have <paramref name="defect" />.</summary>
    /// <param name="defect">The defect.</param>
    /// <param name="birthDate">The date to keep, or <see langword="null" /> when any date will do.</param>
    /// <returns>Whether the two go together.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="defect" /> is not supported.</exception>
    public bool Allows(IdDefect defect, DateOnly? birthDate)
    {
        return Find(defect).Allows(birthDate);
    }

    /// <summary>Picks a supported defect that goes together with <paramref name="birthDate" />.</summary>
    /// <param name="birthDate">The date to keep, or <see langword="null" /> when any date will do.</param>
    /// <param name="next">The random source.</param>
    /// <returns>The defect.</returns>
    public IdDefect Pick(DateOnly? birthDate, Func<int, int, int> next)
    {
        IdDefect[] candidates = [.. _rules.Where(rule => rule.Allows(birthDate)).Select(rule => rule.Defect)];
        return candidates[next(0, candidates.Length)];
    }

    /// <summary>Raises the last digit of a text by <paramref name="step" />, modulo ten.</summary>
    /// <param name="step">How far to raise it, 1 to 9: any other step would leave the digit as it was.</param>
    /// <returns>The text with another last digit.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="step" /> is not 1 to 9.</exception>
    public static Func<string, string> CheckDigitRaisedBy(int step)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(step, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(step, DecimalBase);
        return text => text[..^1] + Digit((text[^1] - '0' + step) % DecimalBase);
    }

    /// <summary>
    ///     Makes the ten-digit form of a person's number invalid by its check digit alone. A reader infers the century
    ///     of that form from the date before it can reject the check digit.
    /// </summary>
    /// <param name="draft">The parts of a valid personnummer or samordningsnummer.</param>
    /// <param name="next">The random source.</param>
    /// <returns>The invalid number, without its century.</returns>
    /// <exception cref="ArgumentException"><paramref name="draft" /> has no century: a legal person's.</exception>
    public static InvalidGeneratedId TenDigitsWithWrongCheckDigit(IdDraft draft, Func<int, int, int> next)
    {
        // Without its century the draft renders the ten digits; the check digit does not cover the century.
        return draft.Century is null
            ? throw new ArgumentException("A legal person's number has no century to leave out.", nameof(draft))
            : new InvalidGeneratedId(BreakCheckDigit((draft with { Century = null }).Render(), next),
                IdDefect.WrongCheckDigit);
    }

    /// <summary>Makes <paramref name="draft" /> invalid.</summary>
    /// <param name="defect">The rule to break.</param>
    /// <param name="draft">The parts of a valid number.</param>
    /// <param name="next">The random source.</param>
    /// <returns>The invalid number.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="defect" /> is not supported.</exception>
    public InvalidGeneratedId Corrupt(IdDefect defect, IdDraft draft, Func<int, int, int> next)
    {
        return new InvalidGeneratedId(Find(defect).Corrupt(draft, next), defect);
    }

    private static DefectCatalog ForPersons(InclusiveRange impossibleDays, int dayOffset)
    {
        return new DefectCatalog(
        [
            WrongCheckDigit,
            new DefectRule(IdDefect.ImpossibleMonth, InFields((draft, next) =>
                draft with { Month = ImpossibleMonths.Draw(next) })),
            new DefectRule(IdDefect.ImpossibleDay, InFields((draft, next) =>
                draft with { Day = impossibleDays.Draw(next) })),
            new DefectRule(IdDefect.NonLeapFebruary29, InFields((draft, next) =>
                draft with { Year = NonLeapYear(draft, next), Month = February, Day = LeapDay + dayOffset }))
            {
                Allows = birthDate => birthDate is not { } date || !DateTime.IsLeapYear(date.Year)
            },
            new DefectRule(IdDefect.BirthYearBelowMinimum, BornInOneOf(YearsBelowMinimum, dayOffset)),
            new DefectRule(IdDefect.BirthYearAboveMaximum, BornInOneOf(YearsAboveMaximum, dayOffset)),
            new DefectRule(IdDefect.SerialZero, InFields((draft, _) => draft with { Serial = 0 })),
            .. LengthAndCharacterRules
        ]);
    }

    /// <summary>The draft's own year when it has no leap day, else one of the years up to the next that has.</summary>
    private static int NonLeapYear(IdDraft draft, Func<int, int, int> next)
    {
        return DateTime.IsLeapYear(draft.FullYear) ? draft.Year + next(1, LeapCycle) : draft.Year;
    }

    /// <summary>Replaces the birth year with one of <paramref name="range" /> that keeps the date real.</summary>
    private static Corruption BornInOneOf(InclusiveRange range, int dayOffset)
    {
        int[] years = [.. Enumerable.Range(range.First, range.Last - range.First + 1)];
        // Not year zero, which DateTime does not hold.
        int[] leapYears = [.. years.Where(year => year > 0 && DateTime.IsLeapYear(year))];
        return InFields((draft, next) =>
        {
            var candidates = draft.Month == February && draft.Day == LeapDay + dayOffset ? leapYears : years;
            return draft.BornIn(candidates[next(0, candidates.Length)]);
        });
    }

    private static Corruption InFields(Func<IdDraft, Func<int, int, int>, IdDraft> edit)
    {
        return (draft, next) => edit(draft, next).Render();
    }

    private static Corruption InText(Func<string, Func<int, int, int>, string> edit)
    {
        return (draft, next) => edit(draft.Render(), next);
    }

    private static string Digit(int value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }

    private DefectRule Find(IdDefect defect)
    {
        return Array.Find(_rules, rule => rule.Defect == defect)
               ?? throw new ArgumentOutOfRangeException(nameof(defect), defect, "Not supported for this kind of number.");
    }

    private sealed record DefectRule(IdDefect Defect, Corruption Corrupt)
    {
        public Predicate<DateOnly?> Allows { get; init; } = static _ => true;
    }

    private readonly record struct InclusiveRange(int First, int Last)
    {
        public int Draw(Func<int, int, int> next)
        {
            return next(First, Last + 1);
        }
    }
}
