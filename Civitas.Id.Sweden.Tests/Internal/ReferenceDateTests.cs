using System.Diagnostics;
using Civitas.Id.Sweden.Internal;
using Civitas.Id.Sweden.Tests.Helpers;
using Microsoft.Extensions.Time.Testing;

namespace Civitas.Id.Sweden.Tests.Internal;

public class ReferenceDateTests
{
    public class At
    {
        [Test]
        public async Task At_ResolvesToTheDate()
        {
            await Assert.That(ReferenceDate.At(ParserProbe.Today).Resolve()).IsEqualTo(ParserProbe.Today);
        }
    }

    public class From
    {
        [Test]
        public async Task From_NullClock_ThrowsAtOnce()
        {
            var exception = await Assert.That(() => ReferenceDate.From(null!)).Throws<ArgumentNullException>();
            await Assert.That(exception!.ParamName).IsEqualTo("timeProvider");
        }

        [Test]
        public async Task From_DoesNotReadTheClock()
        {
            var clock = new CountingClock();
            _ = ReferenceDate.From(clock);
            await Assert.That(clock.Reads).IsEqualTo(0);
        }

        [Test]
        public async Task Resolve_ReadsTheClockOncePerCall()
        {
            var clock = new CountingClock();
            var reference = ReferenceDate.From(clock);
            _ = reference.Resolve();
            _ = reference.Resolve();
            await Assert.That(clock.Reads).IsEqualTo(2);
        }

        [Test]
        public async Task Resolve_IsTheStockholmDateOfTheClock()
        {
            // 22:00 UTC is midnight in Stockholm in summer time, UTC+2, so the UTC date is the day before.
            var lateEvening = new DateTimeOffset(ParserProbe.Today, new TimeOnly(22, 0), TimeSpan.Zero);
            var clock = new CountingClock(new FakeTimeProvider(lateEvening));
            await Assert.That(ReferenceDate.From(clock).Resolve()).IsEqualTo(ParserProbe.Today.AddDays(1));
        }
    }

    public class DefaultValue
    {
        [Test]
        public async Task Resolve_OfTheDefault_Throws()
        {
            await Assert.That(() => default(ReferenceDate).Resolve()).Throws<UnreachableException>();
        }
    }

    public class Now
    {
        [Test]
        public async Task Now_IsNotTheDefault()
        {
            await Assert.That(ReferenceDate.Now).IsNotEqualTo(default);
        }

        [Test]
        public async Task Now_ResolvesToTheStockholmDateOfTheSystemClock()
        {
            var before = SwedenClock.Today();
            var resolved = ReferenceDate.Now.Resolve();
            var after = SwedenClock.Today();
            await Assert.That(resolved).IsBetween(before, after);
        }

        /// <summary>A Now that read the clock when made would equal today's fixed date.</summary>
        [Test]
        public async Task Now_IsNotAFixedDate()
        {
            await Assert.That(ReferenceDate.Now).IsNotEqualTo(ReferenceDate.At(SwedenClock.Today()));
        }
    }
}
