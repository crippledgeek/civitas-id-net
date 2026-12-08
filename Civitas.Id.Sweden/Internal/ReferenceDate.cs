using System.Diagnostics;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Internal;

/// <summary>
///     The date a number is read or written on, held unresolved so that the clock is read only where the answer
///     depends on it: inferring the century of a ten-digit number, and the inferred separator (#26). Each value names
///     its source; the default names none and does not resolve.
/// </summary>
/// <remarks>
///     Each <see cref="Resolve" /> of a clock-backed date reads the clock again, so a caller that needs the date twice
///     resolves it once and keeps the <see cref="DateOnly" />. A member that may resolve one, here or in an internal
///     helper, carries no <c>[Pure]</c>, because it reads the clock. The public entry points that read the clock
///     still carry it; #65 tracks them.
/// </remarks>
internal readonly record struct ReferenceDate
{
    private readonly Source _source;
    private readonly DateOnly _date;
    private readonly TimeProvider? _timeProvider;

    private ReferenceDate(Source source, DateOnly date, TimeProvider? timeProvider)
    {
        _source = source;
        _date = date;
        _timeProvider = timeProvider;
    }

    /// <summary>Where the date comes from. It starts at one, so the zero of a default value is no source.</summary>
    private enum Source
    {
        Fixed = 1,
        Clock,
        SystemClock
    }

    /// <summary>The current date in Sweden, read through <see cref="SwedenClock.Today()" /> when resolved.</summary>
    public static ReferenceDate Now { get; } = new(Source.SystemClock, default, null);

    /// <summary>A fixed date, which resolves without a clock.</summary>
    /// <param name="date">The date.</param>
    [Pure]
    public static ReferenceDate At(DateOnly date)
    {
        return new ReferenceDate(Source.Fixed, date, null);
    }

    /// <summary>The current date in Sweden by <paramref name="timeProvider" />, read when resolved.</summary>
    /// <param name="timeProvider">The clock.</param>
    /// <exception cref="ArgumentNullException">
    ///     <paramref name="timeProvider" /> is null; thrown here, not on <see cref="Resolve" />, so that an overload
    ///     taking a clock rejects null even for input that needs no date.
    /// </exception>
    [Pure]
    public static ReferenceDate From(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        return new ReferenceDate(Source.Clock, default, timeProvider);
    }

    /// <summary>The date: the fixed one, or the Swedish date of the clock, which this reads.</summary>
    /// <exception cref="InvalidOperationException">The clock is read and the Stockholm time zone is not available.</exception>
    /// <exception cref="UnreachableException">The value is the default, which names no source.</exception>
    public DateOnly Resolve()
    {
        return (_source, _timeProvider) switch
        {
            (Source.Fixed, _) => _date,
            (Source.Clock, { } clock) => SwedenClock.Today(clock),
            (Source.SystemClock, _) => SwedenClock.Today(),
            _ => throw new UnreachableException("A default ReferenceDate names no source.")
        };
    }
}
