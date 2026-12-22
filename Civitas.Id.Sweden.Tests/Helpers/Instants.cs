using System.Globalization;
using Microsoft.Extensions.Time.Testing;

namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>Dates and instants written as ISO 8601 text in test arguments, read the same on every host.</summary>
internal static class Instants
{
    /// <summary>The instant, read with the invariant culture.</summary>
    public static DateTimeOffset Parse(string iso)
    {
        return DateTimeOffset.Parse(iso, CultureInfo.InvariantCulture);
    }

    /// <summary>The date, read with the invariant culture.</summary>
    public static DateOnly Date(string iso)
    {
        return DateOnly.Parse(iso, CultureInfo.InvariantCulture);
    }

    /// <summary>A clock stopped at the instant.</summary>
    public static FakeTimeProvider ClockAt(string iso)
    {
        return new FakeTimeProvider(Parse(iso));
    }
}
