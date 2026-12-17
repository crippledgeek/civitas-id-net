using System.Text.Json;
using Civitas.Id.Sweden.Format;

namespace Civitas.Id.Sweden.Tests.Format;

public class OrganisationFormTests
{
    public class CodesAndDescriptions
    {
        /// <summary>The codes are those of "Juridisk form" in SCB's API description, July 2025, and 0.</summary>
        public static IEnumerable<(OrganisationForm Form, int Code, string Description)> All()
        {
            yield return (OrganisationForm.Unspecified, 0, "Juridisk form ej angiven");
            yield return (OrganisationForm.FysiskaPersoner, 10, "Fysiska personer");
            yield return (OrganisationForm.EnklaBolag, 21, "Enkla bolag");
            yield return (OrganisationForm.Partrederier, 22, "Partrederier");
            yield return (OrganisationForm.Vardepappersfonder, 23, "Värdepappersfonder");
            yield return (OrganisationForm.HandelsbolagKommanditbolag, 31, "Handelsbolag, kommanditbolag");
            yield return (OrganisationForm.Gruvbolag, 32, "Gruvbolag");
            yield return (OrganisationForm.Bankaktiebolag, 41, "Bankaktiebolag");
            yield return (OrganisationForm.Forsakringsaktiebolag, 42, "Försäkringsaktiebolag");
            yield return (OrganisationForm.Europabolag, 43, "Europabolag");
            yield return (OrganisationForm.AktiebolagOvriga, 49, "Övriga aktiebolag");
            yield return (OrganisationForm.EkonomiskaForeningar, 51, "Ekonomiska föreningar");
            yield return (OrganisationForm.Bostadsrattsforeningar, 53, "Bostadsrättsföreningar");
            yield return (OrganisationForm.KooperativHyresrattsforening, 54, "Kooperativ Hyresrättsförening");
            yield return (OrganisationForm.EuropakooperativEgtsEric, 55, "Europakooperativ, EGTS och Eric-konsortier");
            yield return (OrganisationForm.IdeellaForeningar, 61, "Ideella föreningar");
            yield return (OrganisationForm.Samfalligheter, 62, "Samfälligheter");
            yield return (OrganisationForm.RegistreratTrossamfund, 63, "Registrerat trossamfund");
            yield return (OrganisationForm.Familjestiftelser, 71, "Familjestiftelser");
            yield return (OrganisationForm.StiftelserFonderOvriga, 72, "Övriga stiftelser och fonder");
            yield return (OrganisationForm.StatligaEnheter, 81, "Statliga enheter");
            yield return (OrganisationForm.Kommuner, 82, "Kommuner");
            yield return (OrganisationForm.Kommunalforbund, 83, "Kommunalförbund");
            yield return (OrganisationForm.Regioner, 84, "Regioner");
            yield return (OrganisationForm.AllmannaForsakringskassor, 85, "Allmänna försäkringskassor");
            yield return (OrganisationForm.OffentligaKorporationerAnstalter, 87, "Offentliga korporationer och anstalter");
            yield return (OrganisationForm.Hypoteksforeningar, 88, "Hypoteksföreningar");
            yield return (OrganisationForm.RegionalaStatligaMyndigheter, 89, "Regionala statliga myndigheter");
            yield return (OrganisationForm.OskiftadeDodsbon, 91, "Oskiftade dödsbon");
            yield return (OrganisationForm.OmsesidigaForsakringsbolag, 92, "Ömsesidiga försäkringsbolag");
            yield return (OrganisationForm.Sparbanker, 93, "Sparbanker");
            yield return (OrganisationForm.UnderstodsforeningarForsakringsforeningar, 94,
                "Understödsföreningar och Försäkringsföreningar");
            yield return (OrganisationForm.Arbetsloshetskassor, 95, "Arbetslöshetskassor");
            yield return (OrganisationForm.UtlandskaJuridiskaPersoner, 96, "Utländska juridiska personer");
            yield return (OrganisationForm.OvrigaSvenskaJuridiskaPersoner, 98,
                "Övriga svenska juridiska personer bildade enligt särskild lagstiftning");
            yield return (OrganisationForm.JuridiskFormEjUtredd, 99, "Juridisk form ej utredd");
        }

        [Test]
        [MethodDataSource(nameof(All))]
        public async Task Member_HasItsCodeAndDescription(OrganisationForm form, int code, string description)
        {
            await Assert.That(form.Code).IsEqualTo(code);
            await Assert.That(form.Description).IsEqualTo(description);
        }

        [Test]
        public async Task All_HasEveryMember()
        {
            await Assert.That(All().Select(row => row.Form)).IsEquivalentTo(Enum.GetValues<OrganisationForm>());
        }
    }

    /// <summary>Version 1 wrote <c>None</c>, with the value 0, for a sole trader.</summary>
    public class ValuesFromVersion1
    {
        [Test]
        public async Task Json_None_Throws()
        {
            await Assert.That(() => JsonSerializer.Deserialize<OrganisationForm>("\"None\"")).ThrowsExactly<JsonException>();
        }

        [Test]
        public async Task Json_Zero_IsUnspecified()
        {
            await Assert.That(JsonSerializer.Deserialize<OrganisationForm>("0")).IsEqualTo(OrganisationForm.Unspecified);
        }
    }
}
