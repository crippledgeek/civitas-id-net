using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Tests.Helpers;

namespace Civitas.Id.Sweden.Tests.Core;

/// <summary><see cref="OrganisationId.Series" /> and <see cref="OrganisationId.IsPersonNumber" />.</summary>
public class OrganisationNumberSeriesTests
{
    /// <summary>The series that the registers of Bolagsverket and SCB show (#42).</summary>
    internal static readonly IReadOnlyDictionary<int, OrganisationNumberSeries> Known = new Dictionary<int, OrganisationNumberSeries>
    {
        [202] = OrganisationNumberSeries.PublicBody,
        [212] = OrganisationNumberSeries.PublicBody,
        [232] = OrganisationNumberSeries.PublicBody,
        [556] = OrganisationNumberSeries.LimitedCompany,
        [559] = OrganisationNumberSeries.LimitedCompany,
        [769] = OrganisationNumberSeries.CooperativeOrHousing,
        [916] = OrganisationNumberSeries.Partnership,
        [969] = OrganisationNumberSeries.Partnership
    };

    /// <summary>Every first three digits that a legal person's number can have: the third is at least 2.</summary>
    private static IEnumerable<int> LegalPersonPrefixes => Enumerable.Range(100, 900).Where(prefix => prefix % 10 >= 2);

    [Test]
    public async Task Series_OfEveryLegalPersonPrefix_IsTheKnownOneOrUnknown()
    {
        var wrong = LegalPersonPrefixes.Where(prefix =>
            StartingWith(prefix).Series != Known.GetValueOrDefault(prefix, OrganisationNumberSeries.Unknown));

        await Assert.That(wrong).IsEmpty();
    }

    /// <summary>302 included, which natural persons can have.</summary>
    [Test]
    public async Task IsPersonNumber_OfEveryLegalPersonPrefix_IsFalse()
    {
        await Assert.That(LegalPersonPrefixes.Where(prefix => StartingWith(prefix).IsPersonNumber)).IsEmpty();
    }

    [Test]
    [MethodDataSource(typeof(SoleTraders), nameof(SoleTraders.All))]
    public async Task SoleTrader_HasAPersonNumberAndNoSeries(SoleTrader kind)
    {
        var id = OrganisationId.Parse(SoleTraders.Number(kind).Long);

        await Assert.That(id.IsPersonNumber).IsTrue();
        await Assert.That(id.Series).IsEqualTo(OrganisationNumberSeries.Unknown);
    }

    private static OrganisationId StartingWith(int prefix)
    {
        var draft = OfficialDrafts.LegalPersons[0];
        return OrganisationId.Parse((draft with
        {
            Year = prefix / 10,
            Month = prefix % 10 * 10 + draft.Month % 10
        }).Render());
    }
}
