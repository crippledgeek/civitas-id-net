using Civitas.Id.Sweden.Internal;
using Civitas.Id.Sweden.Tests.Helpers;
using Microsoft.Extensions.Time.Testing;

namespace Civitas.Id.Sweden.Tests.Internal;

public class SwedenClockTests
{
    public class TimeZoneProperty
    {
        [Test]
        public async Task TimeZone_Returns_EuropeStockholm()
        {
            await Assert.That(SwedenClock.TimeZone.Id).IsEqualTo("Europe/Stockholm");
        }

        [Test]
        public async Task TimeZone_HasDaylightSavingTime()
        {
            await Assert.That(SwedenClock.TimeZone.SupportsDaylightSavingTime).IsTrue();
        }
    }

    public class Today
    {
        [Test]
        public async Task Today_ReturnsDateOnly_NotThrowing()
        {
            // Smoke — proves the call resolves the IANA id and produces a value.
            var today = SwedenClock.Today();
            await Assert.That(today.Year).IsGreaterThanOrEqualTo(2026);
        }

        [Test]
        public async Task Today_TimeProvider_ReturnsExpectedDate()
        {
            // A fixed UTC instant that is midnight Stockholm time (UTC+2 in summer):
            // 2026-07-15 22:00:00 UTC  →  2026-07-16 00:00:00 CEST.
            var fixedUtc = new DateTimeOffset(2026, 7, 15, 22, 0, 0, TimeSpan.Zero);
            var provider = new FakeTimeProvider(fixedUtc);
            var result = SwedenClock.Today(provider);
            await Assert.That(result).IsEqualTo(new DateOnly(2026, 7, 16));
        }

        [Test]
        public async Task Today_NullTimeProvider_ThrowsArgumentNullException()
        {
            var ex = await Assert.That(() => SwedenClock.Today(null!)).Throws<ArgumentNullException>();
            await Assert.That(ex!.ParamName).IsEqualTo("timeProvider");
        }
    }

    public class TimeZoneResolution
    {
        [Test]
        public async Task TimeZone_Resolves_OnNormalHost()
        {
            // Smoke — proves the lazy resolves successfully on the test runner host.
            await Assert.That(SwedenClock.TimeZone).IsNotNull();
        }

        [Test]
        public async Task TimeZone_Id_IsEither_EuropeStockholm_Or_WEuropeStandardTime()
        {
            // Probe 1 (IANA) succeeds on Linux/macOS and on Windows with ICU.
            // Probe 2 (Windows) succeeds on Windows with NLS or non-ICU configs.
            // The library does not care which probe wins — both refer to the
            // same civil offset/DST rules.
            var id = SwedenClock.TimeZone.Id;
            var ok = id is "Europe/Stockholm" or "W. Europe Standard Time";
            await Assert.That(ok).IsTrue();
        }

        /// <summary>
        ///     Summer time runs from 01:00 UTC on the last Sunday of March to 01:00 UTC on the last Sunday of October
        ///     (förordning (2001:127) om sommartid): two hours ahead of UTC then, one hour otherwise.
        /// </summary>
        [Test]
        [Arguments("2026-03-29T00:59:59Z", 1)]
        [Arguments("2026-03-29T01:00:00Z", 2)]
        [Arguments("2026-10-25T00:59:59Z", 2)]
        [Arguments("2026-10-25T01:00:00Z", 1)]
        public async Task TimeZone_ChangesOffset_AtTheClockChanges(string instantIso, int hoursAheadOfUtc)
        {
            var offset = SwedenClock.TimeZone.GetUtcOffset(Instants.Parse(instantIso));
            await Assert.That(offset).IsEqualTo(TimeSpan.FromHours(hoursAheadOfUtc));
        }
    }
}
