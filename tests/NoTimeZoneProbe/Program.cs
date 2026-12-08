using Civitas.Id.Time;
using NoTimeZoneProbe;

// Runs the named step, one per process as the library caches a failure to find the zone (StockholmZoneFound reads it
// back), and exits with its ProbeOutcome. Of an exception only the type name is printed; a message may carry a number.
return (int)Run(args);

static ProbeOutcome Run(string[] args)
{
    try
    {
        if (args is not [var name] || !ProbeSteps.TryFind(name, out var call))
            return ProbeOutcome.UnknownStep;
        return call() ? ProbeOutcome.AsExpected : ProbeOutcome.Unexpected;
    }
    catch (Exception exception) when (exception is not OutOfMemoryException) // CA1031: a filter, not a catch-all.
    {
        Console.Error.WriteLine(exception.GetType().Name);
        return exception switch
        {
            InvalidOperationException when !StockholmZoneFound() => ProbeOutcome.TimeZoneUnavailable,
            InvalidOperationException => ProbeOutcome.Unexpected,
            _ => ProbeOutcome.Crashed
        };
    }
}

static bool StockholmZoneFound()
{
    try
    {
        _ = Sweden.Stockholm.TimeZone;
        return true;
    }
    catch (InvalidOperationException)
    {
        return false;
    }
}
