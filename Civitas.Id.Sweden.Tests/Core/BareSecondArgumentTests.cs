using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Tests.Helpers;

namespace Civitas.Id.Sweden.Tests.Core;

/// <summary>
///     A bare <see langword="null" /> or <see langword="default" /> as the second argument of <c>Parse</c> or
///     <c>TryParse</c> selects the overload that takes a character span and a format provider, which is ignored: not a
///     clock, and not a date. Only a number without its century would be read differently on another date.
/// </summary>
public class BareSecondArgumentTests
{
    private static readonly string Person = OfficialNumbers.EighteenIn2026.ShortWithHyphen;
    private static readonly string Coordination = OfficialNumbers.ModernSamordningsnummer.ShortWithHyphen;
    private static readonly string Organisation = LegalPersonNumbers.Aktiebolag.Digits; // in testorganisationsnummer_extended.csv

    // The bare null and default are the test, and the provider is ignored.
    // ReSharper disable InvocationIsCultureSensitive, PreferConcreteValueOverDefault
    private static readonly IReadOnlyList<(string Text, Func<string?, SwedishOfficialId> Parse)> Parsers =
    [
        (Person, static text => PersonalId.Parse(text, null)),
        (Person, static text => PersonalId.Parse(text, default)),
        (Coordination, static text => CoordinationId.Parse(text, null)),
        (Coordination, static text => CoordinationId.Parse(text, default)),
        (Organisation, static text => OrganisationId.Parse(text, null)),
        (Organisation, static text => OrganisationId.Parse(text, default))
    ];

    private static readonly IReadOnlyList<(string Text, Func<string?, SwedishOfficialId?> TryParse)> TryParsers =
    [
        (Person, static text => PersonalId.TryParse(text, null, out var id) ? id : null),
        (Person, static text => PersonalId.TryParse(text, default, out var id) ? id : null),
        (Coordination, static text => CoordinationId.TryParse(text, null, out var id) ? id : null),
        (Coordination, static text => CoordinationId.TryParse(text, default, out var id) ? id : null),
        (Organisation, static text => OrganisationId.TryParse(text, null, out var id) ? id : null),
        (Organisation, static text => OrganisationId.TryParse(text, default, out var id) ? id : null)
    ];
    // ReSharper restore InvocationIsCultureSensitive, PreferConcreteValueOverDefault

    [Test]
    public async Task Parse_ReadsTheNumberAsWithoutIt()
    {
        await Assert.That(Parsers.IndexesWhere(static p => p.Parse(p.Text) != SwedishOfficialId.ParseAny(p.Text)))
            .IsEmpty();
    }

    [Test]
    public async Task TryParse_ReadsTheNumberAsWithoutIt()
    {
        await Assert.That(TryParsers.IndexesWhere(static p => p.TryParse(p.Text) != SwedishOfficialId.ParseAny(p.Text)))
            .IsEmpty();
    }

    /// <summary>The overload takes a span, in which a null text is an empty one.</summary>
    [Test]
    public async Task Parse_NullText_IsRejectedAsEmpty()
    {
        await Assert.That(Parsers.IndexesWhere(static p =>
                Rejections.ReasonOf(() => p.Parse(null)) != InvalidIdNumberReason.Empty))
            .IsEmpty();
    }

    /// <summary>A null text is an empty one, which TryParse rejects without throwing.</summary>
    [Test]
    public async Task TryParse_NullText_ReturnsNothing()
    {
        await Assert.That(TryParsers.IndexesWhere(static p => p.TryParse(null) is not null)).IsEmpty();
    }
}
