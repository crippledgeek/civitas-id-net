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
        foreach (var cases in kinds)
        {
            foreach (var text in cases.Accepted)
                await Assert.That(read(text) is not null).IsTrue();

            await Assert.That(Rejections.ReasonOf(() => read(cases.WithWrongCheckDigit))).IsEqualTo(wrongCheckDigit);
            foreach (var text in cases.Rejected)
                await Assert.That(Rejections.ReasonOf(() => read(text))).IsEqualTo(expected);
        }
    }
}
