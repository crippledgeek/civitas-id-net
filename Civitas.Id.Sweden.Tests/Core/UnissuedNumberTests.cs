using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Fakers;
using Civitas.Id.Sweden.Fakers.Internal;
using Civitas.Id.Sweden.Tests.Helpers;

namespace Civitas.Id.Sweden.Tests.Core;

/// <summary>
///     Numbers next to the rejected ones: a person's with the serial 000, which is never issued, and a legal person's
///     with a leading 0, which is library policy. A number is never printed.
///     <see cref="Fakers.DefectCatalogTests" /> has the rejected ones at every entry point.
/// </summary>
public class UnissuedNumberTests
{
    private const int Seed = 1;
    private const int Draws = 100_000;

    /// <summary>One nonzero digit, in each of the three places, is enough.</summary>
    [Test]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(10)]
    [Arguments(100)]
    public async Task SerialWithOneNonzeroDigit_IsAccepted(int serial)
    {
        await Assert.That(ExpectedAcceptance.NotAccepted(WithSerial(BirthYearCases.Personnummer, serial),
            typeof(PersonalId), typeof(OrganisationId), typeof(SwedishOfficialId))).IsEmpty();
        await Assert.That(ExpectedAcceptance.NotAccepted(WithSerial(BirthYearCases.Samordningsnummer, serial),
            typeof(CoordinationId), typeof(OrganisationId), typeof(SwedishOfficialId))).IsEmpty();
    }

    /// <summary>The short forms have no century, which is inferred before the serial is looked at.</summary>
    [Test]
    public async Task SerialZeroInAShortForm_IsMalformed()
    {
        var today = new DateOnly(2026, 6, 15);
        foreach (var text in SerialZeroShortForms(BirthYearCases.Personnummer))
            await Assert.That(Rejections.ReasonOf(() => PersonalId.Parse(text, today)))
                .IsEqualTo(InvalidIdNumberReason.InvalidFormat);
        foreach (var text in SerialZeroShortForms(BirthYearCases.Samordningsnummer))
            await Assert.That(Rejections.ReasonOf(() => CoordinationId.Parse(text, today)))
                .IsEqualTo(InvalidIdNumberReason.InvalidFormat);
    }

    /// <summary>The serial comes before the birth year and the check digit among the reasons.</summary>
    [Test]
    public async Task SerialZeroWithAnEarlyYear_IsMalformed()
    {
        var draft = BirthYearCases.Personnummer.Draft with { Serial = 0 };

        await Assert.That(Rejections.ReasonOf(() =>
                PersonalId.Parse(draft.BornIn(BirthYearCases.FirstAcceptedYear - 1).Render())))
            .IsEqualTo(InvalidIdNumberReason.InvalidFormat);
    }

    /// <summary>A month that no person's number has is found before the serial.</summary>
    [Test]
    public async Task SerialZeroWithAnImpossibleMonth_IsAnInvalidDate()
    {
        await Assert.That(ExpectedRejection.NotRejected(
            (BirthYearCases.Personnummer.Draft with { Serial = 0, Month = 13 }).Render(),
            ExpectedRejection.For<PersonalId>(InvalidIdNumberReason.InvalidDate),
            ExpectedRejection.For<CoordinationId>(InvalidIdNumberReason.InvalidDate),
            ExpectedRejection.For<OrganisationId>(InvalidIdNumberReason.InvalidDate))).IsEmpty();
    }

    /// <summary>
    ///     The employer declaration's schema also leaves out 40-49, 65, 67 and 69, but no other source does, and some
    ///     of them are legal forms.
    /// </summary>
    [Test]
    public async Task LegalPerson_AnyFirstTwoDigitsFrom10_AreAccepted()
    {
        var rejected = Enumerable.Range(10, 90).Where(digits =>
            ExpectedAcceptance.NotAccepted(StartingWith(digits).Render(), typeof(OrganisationId), typeof(SwedishOfficialId))
                .Count > 0);

        await Assert.That(rejected).IsEmpty();
    }

    [Test]
    public async Task LegalPerson_LeadingZero_IsMalformedWithAndWithoutThePrefix()
    {
        IReadOnlyList<ExpectedRejection> malformed =
        [
            ExpectedRejection.For<OrganisationId>(InvalidIdNumberReason.InvalidFormat),
            ExpectedRejection.ByAny(InvalidIdNumberReason.InvalidFormat)
        ];
        foreach (var digits in Enumerable.Range(0, 10))
        {
            var id = new ValidGeneratedId(StartingWith(digits));

            await Assert.That(ExpectedRejection.NotRejected(id.Text, malformed)).IsEmpty();
            await Assert.That(ExpectedRejection.NotRejected(id.Render(IdNotation.SixteenPrefix), malformed)).IsEmpty();
        }
    }

    /// <summary>About a thousand of the serials start with two zeros, and a hundred were 000 in version 1.</summary>
    [Test]
    public async Task PersonFakers_GenerateOnlyAcceptedNumbers()
    {
        var personnummer = new PersonalIdFaker(Seed);
        var samordningsnummer = new CoordinationIdFaker(Seed);

        await Assert.That(Enumerable.Range(0, Draws)
            .Count(_ => !PersonalId.IsValid(personnummer.Generate().LongFormat()))).IsEqualTo(0);
        await Assert.That(Enumerable.Range(0, Draws)
            .Count(_ => !CoordinationId.IsValid(samordningsnummer.Generate().LongFormat()))).IsEqualTo(0);
    }

    private static string WithSerial(BirthYearCases cases, int serial)
    {
        return (cases.Draft with { Serial = serial }).Render();
    }

    private static IReadOnlyList<string> SerialZeroShortForms(BirthYearCases cases)
    {
        var text = (cases.Draft with { Century = null, Serial = 0 }).Render();
        return [text, OfficialNumber.Separated(text, "-"), OfficialNumber.Separated(text, "+")];
    }

    private static IdDraft StartingWith(int twoDigits)
    {
        return OfficialDrafts.LegalPersons[0] with { Year = twoDigits };
    }
}
