using Civitas.Id.Sweden.Errors;

namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>Asserts the first accepted birth year of a reader that throws. A number is never printed.</summary>
internal static class BirthYearFloorAssert
{
    /// <summary>
    ///     Fails unless <paramref name="read" /> takes the accepted numbers and rejects the early ones for
    ///     <paramref name="early" />: their date, or, for a reader of several types, that they are of none. The latter
    ///     says the same of a wrong check digit.
    /// </summary>
    public static async Task HoldsAsync(
        Func<string, object?> read, IReadOnlyList<BirthYearCases> kinds, InvalidIdNumberReason early)
    {
        var wrongCheckDigit = early is InvalidIdNumberReason.InvalidDate ? InvalidIdNumberReason.InvalidChecksum : early;
        foreach (var cases in kinds)
        {
            await Assert.That(read(cases.Accepted) is not null).IsTrue();

            await Assert.That(Rejections.ReasonOf(() => read(cases.WithWrongCheckDigit))).IsEqualTo(wrongCheckDigit);
            foreach (var text in cases.Early)
                await Assert.That(Rejections.ReasonOf(() => read(text))).IsEqualTo(early);
        }
    }
}
