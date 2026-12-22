using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Fakers;
using Civitas.Id.Sweden.Fakers.Internal;
using Civitas.Id.Sweden.Internal;
using Civitas.Id.Sweden.Tests.Helpers;

namespace Civitas.Id.Sweden.Tests.Fakers;

/// <summary>
///     What each notation looks like and which entry points accept it: string, span and UTF-8 accept every one but
///     <see cref="IdNotation.OverLengthPadded" />, which all reject.
/// </summary>
public class IdNotationTests
{
    private const int Seed = 3;
    private const int Notations = 8;
    private const int PersonNotations = 5;
    private const int LegalPersonNotations = 7;
    private const int LongestAccepted = 100;

    private const int Serial = 120;
    private const int GenderDigit = 4;

    private static readonly DateOnly Today = new(2026, 6, 15);

    /// <summary>The plus is the correct separator for this person, whatever the year of the test run.</summary>
    private static readonly DateOnly Centenarian = new(1900, 1, 1);

    private static readonly IReadOnlyList<(Type Type, ValidGeneratedId Id)> Persons =
    [
        (typeof(PersonalId), (ValidGeneratedId)new PersonalIdFaker(Seed).Generate(IdValidity.Valid)),
        (typeof(CoordinationId), (ValidGeneratedId)new CoordinationIdFaker(Seed).Generate(IdValidity.Valid))
    ];

    private static readonly ValidGeneratedId LegalPerson =
        (ValidGeneratedId)new OrganisationIdFaker(Seed).Generate(IdValidity.Valid);

    private static readonly IReadOnlyList<(Type Type, ValidGeneratedId Id)> All =
        [.. Persons, (typeof(OrganisationId), LegalPerson)];

    private static async Task AssertAcceptedAsync(Type type, ValidGeneratedId id, IdNotation notation)
    {
        var text = id.Render(notation);
        if (notation == IdNotation.OverLengthPadded)
        {
            await Assert.That(ExpectedRejection.NotRejected(text,
                ExpectedRejection.ByEveryType(InvalidIdNumberReason.InvalidLength))).IsEmpty();
            return;
        }

        await Assert.That(ExpectedAcceptance.NotAccepted(text, type, typeof(SwedishOfficialId))).IsEmpty();
    }

    private static ValidGeneratedId BornIn(int year)
    {
        return (ValidGeneratedId)new PersonalIdFaker(Seed).Generate(IdValidity.Valid, new DateOnly(year, 12, 31));
    }

    private static async Task AssertWrappedAsync(string text, ValidGeneratedId id, char padding)
    {
        await UnprintedAssert.AreEqual(text[0], padding).ConfigureAwait(false);
        await UnprintedAssert.AreEqual(text[^1], padding).ConfigureAwait(false);
        await UnprintedAssert.AreEqual(text[1..^1], id.Text).ConfigureAwait(false);
    }

    private static async Task AssertPlusAsync(string text, ValidGeneratedId id)
    {
        await UnprintedAssert.HasSeparator(text, '+').ConfigureAwait(false);
        await UnprintedAssert.AreEqual(text[..^(NumberLayout.SuffixLength + 1)], id.Text[..^NumberLayout.SuffixLength])
            .ConfigureAwait(false);
        await UnprintedAssert.AreEqual(text[^NumberLayout.SuffixLength..], id.Text[^NumberLayout.SuffixLength..]).ConfigureAwait(false);
    }

    [Test]
    public async Task Render_SupportsExactlyThePinnedCombinations()
    {
        IReadOnlyList<IdNotation> legalPersonOnly =
            [IdNotation.SixteenPrefix, IdNotation.PlusOnLegalPerson, IdNotation.ZeroSerialLegalPerson];
        var notations = Enum.GetValues<IdNotation>();
        var forPersons = notations.Except(legalPersonOnly).ToList();
        var forLegalPersons = notations.Where(n => n != IdNotation.ContradictoryPlus).ToList();

        await Assert.That(notations.Length).IsEqualTo(Notations);
        await Assert.That(forPersons.Count).IsEqualTo(PersonNotations);
        await Assert.That(forLegalPersons.Count).IsEqualTo(LegalPersonNotations);

        foreach (var (person, notation) in Persons.SelectMany(_ => forPersons, (person, notation) => (person, notation)))
            await AssertAcceptedAsync(person.Type, person.Id, notation).ConfigureAwait(false);
        foreach (var (person, notation) in Persons.SelectMany(_ => legalPersonOnly, (person, notation) => (person, notation)))
            await Assert.That(() => person.Id.Render(notation)).Throws<ArgumentOutOfRangeException>();

        foreach (var notation in forLegalPersons)
            await AssertAcceptedAsync(typeof(OrganisationId), LegalPerson, notation).ConfigureAwait(false);
        await Assert.That(() => LegalPerson.Render(IdNotation.ContradictoryPlus)).Throws<ArgumentOutOfRangeException>();
    }

    /// <summary>The same parts are accepted in every one of these notations but for their year.</summary>
    [Test]
    public async Task Render_BirthYearBelowMinimum_IsRejectedInEveryNotation()
    {
        IReadOnlyList<IdNotation> notations =
            [IdNotation.Canonical, IdNotation.AsciiPadded, IdNotation.NoBreakSpacePadded];
        IReadOnlyList<IdDraft> drafts =
        [
            Generation.DraftPersonnummer(Centenarian, Serial, GenderDigit),
            Generation.DraftSamordningsnummer(Centenarian, Serial, GenderDigit)
        ];

        foreach (var (notation, draft) in notations.SelectMany(_ => drafts, (notation, draft) => (notation, draft)))
        {
            var tooEarly = draft with { Century = 0 };
            await Assert.That(ParserProbe.AcceptedBy(NotationCatalog.Render(notation, draft, Today))).IsNotEmpty();
            await Assert.That(ParserProbe.AcceptedBy(NotationCatalog.Render(notation, tooEarly, Today))).IsEmpty();
        }
    }

    [Test]
    public async Task Render_UndefinedNotation_Throws()
    {
        foreach (var (_, id) in All)
        {
            await Assert.That(() => id.Render((IdNotation)(-1))).Throws<ArgumentOutOfRangeException>();
            await Assert.That(() => id.Render((IdNotation)Notations)).Throws<ArgumentOutOfRangeException>();
        }
    }

    [Test]
    public async Task Render_ContradictoryPlusForACentenarian_Throws()
    {
        var id = (ValidGeneratedId)new PersonalIdFaker(Seed).Generate(IdValidity.Valid, Centenarian);

        await Assert.That(() => id.Render(IdNotation.ContradictoryPlus)).Throws<ArgumentOutOfRangeException>();
    }

    [Test]
    public async Task Render_ContradictoryPlusBeforeTheHundredthYear_IsWritten()
    {
        var id = BornIn(Today.Year - CentenarySeparator.CentenaryAge + 1);

        await AssertPlusAsync(id.Render(IdNotation.ContradictoryPlus, Today), id).ConfigureAwait(false);
    }

    [Test]
    public async Task Render_ContradictoryPlusInTheHundredthYear_Throws()
    {
        var id = BornIn(Today.Year - CentenarySeparator.CentenaryAge);

        await Assert.That(() => { _ = id.Render(IdNotation.ContradictoryPlus, Today); })
            .Throws<ArgumentOutOfRangeException>();
    }

    [Test]
    public async Task Render_NotationsOfEveryKind_HaveTheirShape()
    {
        foreach (var (_, id) in All)
        {
            await UnprintedAssert.AreEqual(id.Render(IdNotation.Canonical), id.Text).ConfigureAwait(false);
            await AssertWrappedAsync(id.Render(IdNotation.AsciiPadded), id, ' ').ConfigureAwait(false);
            await AssertWrappedAsync(id.Render(IdNotation.NoBreakSpacePadded), id, '\u00A0').ConfigureAwait(false);
            await Assert.That(id.Render(IdNotation.OverLengthPadded).Length).IsEqualTo(LongestAccepted + 1);
            await UnprintedAssert.AreEqual(id.Render(IdNotation.OverLengthPadded).TrimStart(' '), id.Text)
                .ConfigureAwait(false);
        }
    }

    [Test]
    public async Task Render_NotationsOfOneKind_HaveTheirShape()
    {
        foreach (var (_, id) in Persons)
            await AssertPlusAsync(id.Render(IdNotation.ContradictoryPlus), id).ConfigureAwait(false);
        await AssertPlusAsync(LegalPerson.Render(IdNotation.PlusOnLegalPerson), LegalPerson).ConfigureAwait(false);
        await UnprintedAssert.AreEqual(LegalPerson.Render(IdNotation.SixteenPrefix), "16" + LegalPerson.Text)
            .ConfigureAwait(false);

        var zeroSerial = LegalPerson.Render(IdNotation.ZeroSerialLegalPerson);
        await Assert.That(zeroSerial.Length).IsEqualTo(LegalPerson.Text.Length);
        await UnprintedAssert.AreEqual(zeroSerial[..^NumberLayout.SuffixLength], LegalPerson.Text[..^NumberLayout.SuffixLength])
            .ConfigureAwait(false);
        await UnprintedAssert.AreEqual(zeroSerial[^NumberLayout.SuffixLength..^1], "000").ConfigureAwait(false);
        await Assert.That(IndependentLuhn.IsValid(zeroSerial)).IsTrue();
    }
}
