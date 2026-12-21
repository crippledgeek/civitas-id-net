using Civitas.Id.Sweden.Core;

namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>Reads the birth date of either kind of person's number, in tests whose numbers have the whole date.</summary>
internal static class WholeBirthDates
{
    /// <summary>The birth date.</summary>
    /// <exception cref="InvalidOperationException">A part of it is unknown.</exception>
    public static DateOnly WholeBirthDate(this PhysicalPersonId id)
    {
        return id.KnownBirthDate.TryGetDate(out var date)
            ? date
            : throw new InvalidOperationException("A part of the birth date is unknown.");
    }
}
