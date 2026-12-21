using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Internal;

namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>The year a bearer turns 100, from which their inferred separator is "+", and the year before it.</summary>
internal static class CentenaryYears
{
    /// <summary>The year <paramref name="bearer" /> turns 100: the year the separator becomes "+".</summary>
    public static int Turning100(PhysicalPersonId bearer) => bearer.WholeBirthDate().Year + CentenarySeparator.CentenaryAge;

    /// <summary>The year before <paramref name="bearer" /> turns 100, the last written with a hyphen.</summary>
    public static int Before(PhysicalPersonId bearer) => Turning100(bearer) - 1;
}
