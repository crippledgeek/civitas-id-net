using Civitas.Id.Sweden.Core;

namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>Asserts that numbers are read back as they were written. A number is never printed.</summary>
internal static class RoundTripAssert
{
    /// <summary>Fails unless what <paramref name="roundTrip" /> writes and reads back equals each of the ids.</summary>
    public static async Task HoldsAsync<T>(IReadOnlyList<T> ids, Func<T, object?> roundTrip) where T : SwedishOfficialId
    {
        await Assert.That(ids.IndexesWhere(id => !id.Equals(roundTrip(id)))).IsEmpty();
    }
}
