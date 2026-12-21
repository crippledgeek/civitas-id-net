using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Internal;
using Civitas.Id.Sweden.Tests.Helpers;

namespace Civitas.Id.Sweden.Tests.Core;

/// <summary>
///     Pins the explicit-interface <see cref="ISwedishPersonIdHooks{TSelf}"/>
///     implementations on the sealed subtypes. Explicit static-abstract members
///     are NOT accessible by concrete type name (C# 11+ spec) — tests dispatch
///     through a constrained generic helper.
/// </summary>
public class HookContractTests
{
    // Generic helpers — only way to invoke explicit-interface static abstract members.
    private static bool HasDateDigits<TSelf>(int month, int day)
        where TSelf : PhysicalPersonId, ISwedishPersonIdHooks<TSelf>
        => TSelf.HasDateDigits(month, day);

    private static TSelf FromValidated<TSelf>(string n)
        where TSelf : PhysicalPersonId, ISwedishPersonIdHooks<TSelf>
        => TSelf.FromValidated(n);

    public class PersonalIdHooks
    {
        [Test]
        [Arguments(0, 1, false)]
        [Arguments(1, 1, true)]
        [Arguments(12, 31, true)]
        [Arguments(13, 1, false)]
        [Arguments(1, 0, false)]
        [Arguments(1, 32, false)]
        [Arguments(1, 60, false)]
        [Arguments(1, 61, false)]
        public async Task HasDateDigits_AcceptsTheCalendarRange(int month, int day, bool expected)
        {
            await Assert.That(HasDateDigits<PersonalId>(month, day)).IsEqualTo(expected);
        }

        [Test]
        public async Task FromValidated_RoundTripsThroughLongFormat()
        {
            var p = FromValidated<PersonalId>(OfficialNumbers.Modern.Long);
            await Assert.That(p.LongFormat()).IsEqualTo(OfficialNumbers.Modern.Long);
        }
    }

    public class CoordinationIdHooks
    {
        [Test]
        [Arguments(0, 60, true)]
        [Arguments(12, 91, true)]
        [Arguments(13, 61, false)]
        [Arguments(1, 59, false)]
        [Arguments(1, 60, true)]
        [Arguments(1, 92, false)]
        [Arguments(0, 92, false)]
        [Arguments(1, 15, false)]
        public async Task HasDateDigits_AcceptsTheRangeOfNavet(int month, int day, bool expected)
        {
            await Assert.That(HasDateDigits<CoordinationId>(month, day)).IsEqualTo(expected);
        }

        [Test]
        public async Task FromValidated_RoundTripsThroughLongFormat()
        {
            var c = FromValidated<CoordinationId>(OfficialNumbers.ModernSamordningsnummer.Long);
            await Assert.That(c.LongFormat()).IsEqualTo(OfficialNumbers.ModernSamordningsnummer.Long);
        }
    }
}
