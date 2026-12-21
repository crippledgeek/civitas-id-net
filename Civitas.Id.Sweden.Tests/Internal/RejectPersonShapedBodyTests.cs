using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Internal;
using Civitas.Id.Sweden.Tests.Helpers;

namespace Civitas.Id.Sweden.Tests.Internal;

/// <summary>
///     Tests for <c>SwedishIdParsing.RejectPersonShapedBody</c> — the
///     shared leaf that checks the serial, the birth date and the check digit for both the
///     person-ID dispatcher and OrganisationId's Enskild firma branch.
/// </summary>
public class RejectPersonShapedBodyTests
{
    private static readonly string ValidLong12 = OfficialNumbers.Modern.Long;
    private static readonly string LeapDay = OfficialNumbers.Personnummer(new DateOnly(2000, 2, 29)).Long;

    /// <summary>A personnummer with other day digits and a check digit that holds.</summary>
    private static string WithDay(int day)
    {
        return (BirthYearCases.Personnummer.Draft with { Day = day }).Render();
    }

    /// <summary>
    ///     Runs the structural parse + the leaf validation entirely synchronously
    ///     and returns whether it matched and the reason. The match itself is a <c>ref struct</c>
    ///     that cannot survive an <see langword="await"/> (CS4007), so the test
    ///     methods only ever assert on the captured primitives.
    /// </summary>
    private static (bool Matched, InvalidIdNumberReason? Reason) Run(string input, int fullYear)
    {
        return SwedishIdParsing.TryMatchSpan(input.AsSpan(), out var match)
            ? (true, SwedishIdParsing.RejectPersonShapedBody(in match, fullYear, latestBirthDate: null))
            : (false, null);
    }

    [Test]
    public async Task ValidInput_BreaksNoRule()
    {
        var (matched, reason) = Run(ValidLong12, 2000);
        await Assert.That(matched).IsTrue();
        await Assert.That(reason).IsNull();
    }

    [Test]
    public async Task DayBeyondMonthLength_IsInvalidDate()
    {
        // The 32nd. The check digit holds, so only the day stands in the way.
        var (matched, reason) = Run(WithDay(32), 2000);
        await Assert.That(matched).IsTrue();
        await Assert.That(reason).IsEqualTo(InvalidIdNumberReason.InvalidDate);
    }

    [Test]
    public async Task LeapDayInNonLeapYear_IsInvalidDate()
    {
        // 29 February with a check digit that holds, in a year that is no leap year.
        var (matched, reason) = Run(LeapDay, 2001);
        await Assert.That(matched).IsTrue();
        await Assert.That(reason).IsEqualTo(InvalidIdNumberReason.InvalidDate);
    }

    [Test]
    public async Task LeapDayInLeapYear_BreaksNoRuleIfLuhnValid()
    {
        var (matched, reason) = Run(LeapDay, 2000);
        await Assert.That(matched).IsTrue();
        await Assert.That(reason).IsNull();
    }

    [Test]
    public async Task InvalidLuhn_IsInvalidChecksum()
    {
        var (matched, reason) = Run(OfficialNumbers.Modern.WithWrongCheckDigit, 2000);
        await Assert.That(matched).IsTrue();
        await Assert.That(reason).IsEqualTo(InvalidIdNumberReason.InvalidChecksum);
    }

    /// <summary>The year is the caller's, and a calendar type throws on those below one or above 9999.</summary>
    [Test]
    [Arguments(int.MinValue, false)]
    [Arguments(-1, false)]
    [Arguments(0, false)]
    [Arguments(1799, false)]
    [Arguments(1800, true)]
    [Arguments(2099, true)]
    [Arguments(2100, false)]
    [Arguments(9999, false)]
    [Arguments(int.MaxValue, false)]
    public async Task BirthYear_IsAcceptedFrom1800To2099(int fullYear, bool expected)
    {
        var (matched, reason) = Run(ValidLong12, fullYear);
        await Assert.That(matched).IsTrue();
        await Assert.That(reason).IsEqualTo(expected ? null : InvalidIdNumberReason.InvalidDate);
    }

    [Test]
    public async Task DayZero_IsInvalidDate()
    {
        // The callers check the day digits first, but the leaf must be safe by construction.
        var (matched, reason) = Run(WithDay(0), 2000);
        await Assert.That(matched).IsTrue();
        await Assert.That(reason).IsEqualTo(InvalidIdNumberReason.InvalidDate);
    }
}
