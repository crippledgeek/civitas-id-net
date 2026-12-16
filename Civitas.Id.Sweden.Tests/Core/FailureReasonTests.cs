using System.Globalization;
using System.Text;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Internal;
using Civitas.Id.Sweden.Tests.Helpers;

namespace Civitas.Id.Sweden.Tests.Core;

/// <summary>
///     The reasons that no generated defect and no row of the data files shows. Those are in
///     <see cref="Fakers.DefectCatalogTests" /> and the row tests.
/// </summary>
public class FailureReasonTests
{
    [Test]
    [Arguments("")]
    [Arguments(" ")]
    [Arguments("\t \n")]
    public async Task EmptyInput_IsEmptyToEveryParser(string text)
    {
        await Assert.That(ExpectedRejection.NotRejected(text, ExpectedRejection.ByEveryType(InvalidIdNumberReason.Empty)))
            .IsEmpty();
    }

    /// <summary>Text that is no number gets the same reason as its UTF-8 bytes.</summary>
    [Test]
    [Arguments("\u00A0\u00A0\u00A0", InvalidIdNumberReason.Empty)]
    [Arguments("\u00E5\u00E4\u00F6", InvalidIdNumberReason.InvalidLength)]
    [Arguments("\u00E5\u00E4\u00F6\u00E5\u00E4\u00F6\u00E5\u00E4\u00F6\u00E5", InvalidIdNumberReason.InvalidFormat)]
    public async Task NonAsciiInput_HasTheReasonOfItsText(string text, InvalidIdNumberReason reason)
    {
        await Assert.That(ExpectedRejection.NotRejected(text, ExpectedRejection.ByEveryType(reason))).IsEmpty();
    }

    /// <summary>Read in full, the first would be empty and the second, without its plus signs, malformed.</summary>
    [Test]
    [Arguments("", ' ')]
    [Arguments("abcdefghij", '+')]
    public async Task InputOverTheLimit_HasTheWrongLength(string end, char padding)
    {
        ArgumentNullException.ThrowIfNull(end);
        var text = end.PadLeft(SwedishIdParsing.MaxInputLength + 1, padding);

        await Assert.That(ExpectedRejection.NotRejected(text, ExpectedRejection.ByEveryType(InvalidIdNumberReason.InvalidLength)))
            .IsEmpty();
    }

    /// <summary>
    ///     The limit counts characters, surrounding whitespace included, and not the bytes that UTF-8 needs for them.
    /// </summary>
    [Test]
    [Arguments(' ')]
    [Arguments('\u00A0')]
    [Arguments('\u3000')]
    public async Task PaddedNumber_IsReadUpToTheLimit(char padding)
    {
        var atTheLimit = OfficialNumbers.Modern.Long.PadLeft(SwedishIdParsing.MaxInputLength, padding);

        await Assert.That(ExpectedAcceptance.NotAccepted(atTheLimit,
            typeof(PersonalId), typeof(OrganisationId), typeof(SwedishOfficialId))).IsEmpty();
        await Assert.That(ExpectedRejection.NotRejected(padding + atTheLimit,
            ExpectedRejection.ByEveryType(InvalidIdNumberReason.InvalidLength))).IsEmpty();
    }

    /// <summary>The limit itself is still read.</summary>
    [Test]
    [Arguments(' ')]
    [Arguments('\u3000')]
    public async Task WhitespaceUpToTheLimit_IsEmpty(char whitespace)
    {
        var text = new string(whitespace, SwedishIdParsing.MaxInputLength);

        await Assert.That(ExpectedRejection.NotRejected(text, ExpectedRejection.ByEveryType(InvalidIdNumberReason.Empty)))
            .IsEmpty();
    }

    /// <summary>The exception counts characters, also of those that take several bytes.</summary>
    [Test]
    [Arguments("\u00E5", 60, 60)]
    [Arguments("\u20AC", 100, 100)]
    [Arguments("\u20AC", 101, 100)]
    public async Task RedactedInput_OfUtf8_CountsCharacters(string character, int count, int expected)
    {
        var utf8 = Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat(character, count)));

        var thrown = await Assert.That(() => PersonalId.Parse(utf8, CultureInfo.InvariantCulture)).Throws<InvalidIdNumberException>();

        await Assert.That(thrown?.RedactedInput?.Length).IsEqualTo(expected);
    }

    /// <summary>The form comes before the check digit, so a wrong one changes nothing.</summary>
    [Test]
    public async Task SoleTraderWithoutCentury_IsMalformedAsAnOrganisationNumber()
    {
        IReadOnlyList<OfficialNumber> bearers = [OfficialNumbers.Modern, OfficialNumbers.TwentiethCenturySamordningsnummer];
        foreach (var bearer in bearers)
        {
            await Assert.That(ReasonOfOrganisation(bearer.Short)).IsEqualTo(InvalidIdNumberReason.InvalidFormat);
            await Assert.That(ReasonOfOrganisation(bearer.WithWrongCheckDigit[2..])).IsEqualTo(InvalidIdNumberReason.InvalidFormat);
        }
    }

    [Test]
    public async Task LegalPersonWithAnotherCenturyThan16_IsMalformed()
    {
        var number = LegalPersonNumbers.Aktiebolag.Digits;

        await Assert.That(ReasonOfOrganisation("16" + number)).IsNull();
        await Assert.That(ReasonOfOrganisation("20" + number)).IsEqualTo(InvalidIdNumberReason.InvalidFormat);
    }

    private static InvalidIdNumberReason? ReasonOfOrganisation(string text)
    {
        return Rejections.ReasonOf(() => OrganisationId.Parse(text));
    }
}
