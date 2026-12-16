using Civitas.Id.Sweden.Errors;

namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>Asserts the first and the last accepted birth year of a reader that throws. A number is never printed.</summary>
internal static class BirthYearLimitsAssert
{
    /// <summary>
    ///     Fails unless <paramref name="read" /> takes the accepted numbers and rejects the others for
    ///     <paramref name="expected" />: their date, or, for a reader of several types, that they are of none. The latter
    ///     says the same of a wrong check digit.
    /// </summary>
    public static async Task HoldsAsync(
        Func<string, object?> read, IReadOnlyList<BirthYearCases> kinds, InvalidIdNumberReason expected)
    {
        var wrongCheckDigit =
            expected is InvalidIdNumberReason.InvalidDate ? InvalidIdNumberReason.InvalidChecksum : expected;

        await Assert.That(kinds.SelectMany(cases => cases.Accepted).IndexesWhere(text => read(text) is null)).IsEmpty();
        await Assert.That(kinds.Select(cases => cases.WithWrongCheckDigit)
            .IndexesWhere(text => Rejections.ReasonOf(() => read(text)) != wrongCheckDigit)).IsEmpty();
        await Assert.That(kinds.SelectMany(cases => cases.Rejected)
            .IndexesWhere(text => Rejections.ReasonOf(() => read(text)) != expected)).IsEmpty();
    }
}
