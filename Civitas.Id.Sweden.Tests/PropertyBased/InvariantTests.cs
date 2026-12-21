using System.Globalization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Fakers;
using Civitas.Id.Sweden.Internal;
using Civitas.Id.Sweden.Tests.Helpers;
using FsCheck;
using FsCheck.Fluent;
using Microsoft.Extensions.Time.Testing;
using TUnit.FsCheck;

namespace Civitas.Id.Sweden.Tests.PropertyBased;

#pragma warning disable CA1822 // Property tests are instance methods by TUnit/FsCheck convention.

/// <summary>
///     Property-based invariants over the public API. Each test runs with FsCheck's default 100 iterations.
/// </summary>
public sealed class InvariantTests
{
    /// <summary>The last of the years after the birth year that the short form tells apart: a hyphen for the first hundred, a plus for the next.</summary>
    private const int LastYearTheShortFormTellsApart = 2 * CentenarySeparator.CentenaryAge - 1;

    /// <summary>The last day index of a leap year, from 1 January.</summary>
    private const int LastDayIndex = 365;

    /// <summary>Generated persons of both kinds, from seeds across the whole range, where FsCheck's own integers stay near zero.</summary>
    private static readonly Arbitrary<Func<PhysicalPersonId>> Persons =
    (
        from generate in Gen.Elements<Func<int, PhysicalPersonId>>(
            seed => new PersonalIdFaker(seed).Generate(),
            seed => new CoordinationIdFaker(seed).Generate())
        from seed in Gen.Choose(0, int.MaxValue)
        select (Func<PhysicalPersonId>)(() => generate(seed))
    ).ToArbitrary();

    /// <summary>Years after the birth year, across both centuries the short form tells apart.</summary>
    private static readonly Arbitrary<int> YearsAfterBirth = Gen.Choose(0, LastYearTheShortFormTellsApart).ToArbitrary();

    /// <summary>Days of a year, where FsCheck's own integers stay near zero.</summary>
    private static readonly Arbitrary<int> DayIndexes = Gen.Choose(0, LastDayIndex).ToArbitrary();

    /// <summary>
    ///     a) Faker output round-trips through Parse: the canonical string is parseable and equal to the source.
    /// </summary>
    [Test]
    [FsCheckProperty(MaxTest = 100)]
    public bool PersonalId_FakerOutput_RoundTripsThroughParse(int seed)
    {
        var faker = new PersonalIdFaker(seed);
        var id = faker.Generate();
        var parsed = PersonalId.Parse(id.LongFormat());
        return parsed.Equals(id);
    }

    /// <summary>
    ///     b) Luhn validation invariant: any faker-generated PersonalId is recognised as valid.
    /// </summary>
    [Test]
    [FsCheckProperty(MaxTest = 100)]
    public bool PersonalId_FakerOutput_IsValid(int seed)
    {
        var faker = new PersonalIdFaker(seed);
        var id = faker.Generate();
        return PersonalId.IsValid(id.LongFormat());
    }

    /// <summary>
    ///     c) Luhn one-digit-flip detection: tampering with any single digit inside the 10-digit
    ///     Luhn body (positions 2..11 of the 12-digit canonical form, i.e. YYMMDDXXXX) breaks
    ///     validation. The first two digits encode the century and are not part of the Luhn body,
    ///     so they are excluded from this property — flipping them yields a different but still
    ///     algorithmically valid identifier (different person).
    ///     We flip by adding 1 mod 10 — guarantees the digit changes. Luhn detects every single-
    ///     digit substitution within its body.
    /// </summary>
    [Test]
    [FsCheckProperty(MaxTest = 100)]
    public bool PersonalId_SingleDigitFlipInLuhnBody_FailsValidation(int seed, int positionSeed)
    {
        var faker = new PersonalIdFaker(seed);
        var id = faker.Generate();
        var canonical = id.LongFormat(); // 12 digits, YYYYMMDDXXXX
        var position = 2 + (positionSeed % 10 + 10) % 10; // 2..11

        var chars = canonical.ToCharArray();
        var original = chars[position] - '0';
        chars[position] = (char)('0' + (original + 1) % 10);
        var tampered = new string(chars);

        // Some flips inside positions 2..7 still yield a valid date but with a now-broken checksum;
        // some flips inside positions 8..11 directly invalidate the Luhn check. Either way the
        // overall string MUST NOT validate.
        return !PersonalId.IsValid(tampered);
    }

    /// <summary>
    ///     d) BirthDate components round-trip: Generate(y, m, d).BirthDate == DateOnly(y, m, d).
    ///     Constrained to 1970..2019 and day 1..28 to be safe across all months and the century-inference
    ///     window.
    /// </summary>
    [Test]
    [FsCheckProperty(MaxTest = 100)]
    public bool PersonalId_GenerateWithDateComponents_PreservesBirthDate(int seed, int yearOffset, int monthSeed,
        int daySeed)
    {
        var year = 1970 + (yearOffset % 50 + 50) % 50; // 1970..2019
        var month = (monthSeed % 12 + 12) % 12 + 1; // 1..12
        var day = (daySeed % 28 + 28) % 28 + 1; // 1..28
        var faker = new PersonalIdFaker(seed);
        var id = faker.Generate(year, month, day);
        return id.BirthDate == new DateOnly(year, month, day);
    }

    /// <summary>
    ///     e) CoordinationId day-encoding invariant: the day digits in the 12-digit form are in [61, 91].
    ///     Per Skatteverket: samordningsnummer encode the calendar day with a +60 offset.
    /// </summary>
    [Test]
    [FsCheckProperty(MaxTest = 100)]
    public bool CoordinationId_DayDigits_AreInExpectedRange(int seed)
    {
        var faker = new CoordinationIdFaker(seed);
        var id = faker.Generate();
        var longFormat = id.LongFormat(); // YYYYMMDDXXXX with DD in [61, 91]
        var dayDigits = int.Parse(longFormat.AsSpan(6, 2), CultureInfo.InvariantCulture);
        return dayDigits is >= 61 and <= 91;
    }

    /// <summary>The known parts of birth dates of every precision, in years that a number can tell.</summary>
    private static readonly Arbitrary<PartialBirthDate> KnownParts =
    (
        from date in Gen.Choose(new DateOnly(1801, 1, 1).DayNumber, new DateOnly(1899, 12, 31).DayNumber)
            .Select(DateOnly.FromDayNumber)
        from century in Gen.Elements(0, 1, 2)
        from parts in Gen.Elements<Func<DateOnly, PartialBirthDate>>(
            PartialBirthDate.Of,
            whole => PartialBirthDate.OfYearMonth(whole.Year, whole.Month),
            whole => PartialBirthDate.OfYear(whole.Year),
            _ => PartialBirthDate.Unknown)
        select parts(date.AddYears(century * SwedishIdParsing.YearsPerCentury))
    ).ToArbitrary();

    /// <summary>
    ///     A samordningsnummer has the parts of the birth date it was generated from, and reads back as an equal value
    ///     from its long format, as a person and as a sole trader.
    /// </summary>
    [Test]
    [FsCheckProperty(MaxTest = 400)]
    public Property CoordinationId_WithKnownParts_RoundTrips()
    {
        return Prop.ForAll(KnownParts, DayIndexes, (birthDate, seed) =>
        {
            var id = new CoordinationIdFaker(seed).Generate(birthDate);
            var read = CoordinationId.Parse(id.LongFormat());
            return read.Equals(id) && read.KnownBirthDate == birthDate &&
                   id.Equals(OrganisationId.Parse(id.LongFormat()).ToPhysicalPersonId());
        });
    }

    /// <summary>
    ///     f) For any seed → faker-generated PersonalId, parsing its LongFormat()
    ///     via the DateOnly overload with a fixed today MUST equal parsing it
    ///     via the TimeProvider overload pinned to a FakeTimeProvider at the
    ///     same Stockholm civil date. Locks the equivalence between the two
    ///     deterministic-parse paths and prevents drift.
    /// </summary>
    [Test]
    [FsCheckProperty(MaxTest = 100)]
    public bool DateOnlyParse_AndTimeProviderParse_AreEquivalent(int seed)
    {
        var today = new DateOnly(2026, 5, 10);
        // FakeTimeProvider pinned to UTC noon on 2026-05-10 → Stockholm 2026-05-10 (CEST 14:00).
        var fake = new FakeTimeProvider(new DateTimeOffset(2026, 5, 10, 12, 0, 0, TimeSpan.Zero));

        var generated = new PersonalIdFaker(seed: seed).Generate();
        var fromDateOnly = PersonalId.Parse(generated.LongFormat(), today);
        var fromTimeProvider = PersonalId.Parse(generated.LongFormat(), fake);

        return fromDateOnly.Equals(fromTimeProvider);
    }

    /// <summary>
    ///     g) The short form with the inferred separator of a personnummer or samordningsnummer reads back as the same
    ///     person on the date it was written, on any day of the two hundred years from the birth year on which the
    ///     person is born.
    /// </summary>
    [Test]
    [FsCheckProperty(MaxTest = 400)]
    public Property ShortFormWithSeparator_ReadsBackOnTheDateItWasWritten()
    {
        return Prop.ForAll(Persons, YearsAfterBirth, DayIndexes, (person, years, day) =>
        {
            var id = person();
            var today = ShortFormRoundTrip.DayOf(id.WholeBirthDate().Year + years, day);
            return today < id.WholeBirthDate() || ShortFormRoundTrip.ReadsBack(id, today);
        });
    }

    /// <summary>h) The same on any day of the year the person turns 100, the year the separator changes.</summary>
    [Test]
    [FsCheckProperty(MaxTest = 200)]
    public Property ShortFormWithSeparator_ReadsBackInTheCentenaryYear()
    {
        return Prop.ForAll(Persons, DayIndexes, (person, day) =>
        {
            var id = person();
            var today = ShortFormRoundTrip.DayOf(id.WholeBirthDate().Year + CentenarySeparator.CentenaryAge, day);
            return ShortFormRoundTrip.ReadsBack(id, today);
        });
    }
}
