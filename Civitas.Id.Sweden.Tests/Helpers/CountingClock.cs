namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>
///     A clock that tells the time of another and counts how often it is asked. The library reads a
///     <see cref="TimeProvider" /> only through <see cref="TimeProvider.GetUtcNow" />, so that is what is counted.
/// </summary>
internal sealed class CountingClock(TimeProvider inner) : TimeProvider
{
    private int _reads;

    /// <summary>A counting clock on <see cref="ParserProbe.Today" />.</summary>
    public CountingClock() : this(ParserProbe.Clock)
    {
    }

    /// <summary>How often the time has been asked for.</summary>
    public int Reads => Volatile.Read(ref _reads);

    /// <inheritdoc />
    public override DateTimeOffset GetUtcNow()
    {
        Interlocked.Increment(ref _reads);
        return inner.GetUtcNow();
    }
}
