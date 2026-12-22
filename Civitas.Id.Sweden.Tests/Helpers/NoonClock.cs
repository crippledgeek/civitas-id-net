using Microsoft.Extensions.Time.Testing;

namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>A clock at noon UTC, which is the same date in Stockholm all year.</summary>
internal static class NoonClock
{
    public static FakeTimeProvider On(DateOnly date)
    {
        return new FakeTimeProvider(new DateTimeOffset(date, new TimeOnly(12, 0), TimeSpan.Zero));
    }
}
