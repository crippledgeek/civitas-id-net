using Civitas.Id.Sweden.Errors;

namespace Civitas.Id.Sweden.Tests.Errors;

public class InvalidIdNumberReasonTests
{
    [Test]
    public async Task InvalidIdNumberReason_UnknownIsTheDefaultValue()
    {
        // Materialise the default through the array indexer to avoid both
        // ConvertToConstant.Local (Rider) and TUnitAssertions0005 (constant subject).
        var value = new[] { default(InvalidIdNumberReason) }[0];
        await Assert.That(value).IsEqualTo(InvalidIdNumberReason.Unknown);
    }

    [Test]
    public async Task InvalidIdNumberReason_KeepsTheNumbersOfVersion1()
    {
        // A reason stored as a number must read back as the same reason. 6 was UnknownOrganisationForm, removed in 2.0,
        // and is not reused.
        (InvalidIdNumberReason Reason, int Number)[] expected =
        [
            (InvalidIdNumberReason.Unknown, 0),
            (InvalidIdNumberReason.Empty, 1),
            (InvalidIdNumberReason.InvalidLength, 2),
            (InvalidIdNumberReason.InvalidFormat, 3),
            (InvalidIdNumberReason.InvalidDate, 4),
            (InvalidIdNumberReason.InvalidChecksum, 5),
            (InvalidIdNumberReason.UnsupportedIdType, 7)
        ];

        var actual = Enum.GetValues<InvalidIdNumberReason>().Select(reason => (reason, (int)reason)).ToArray();

        await Assert.That(actual).IsEquivalentTo(expected);
    }
}
