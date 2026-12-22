using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Format;

/// <summary>
///     Extension members and lookup helpers for <see cref="OrganisationForm" />.
/// </summary>
public static class OrganisationFormExtensions
{
    /// <summary>
    ///     Looks up an <see cref="OrganisationForm" /> by its numeric code.
    ///     Returns null when the code is not a recognised form, as 0 is not.
    /// </summary>
    /// <param name="code">The two-digit form code.</param>
    /// <returns>The matching <see cref="OrganisationForm" />, or null if unknown.</returns>
    [Pure]
    public static OrganisationForm? FromCode(int code)
    {
        var form = (OrganisationForm)code;
        return form != OrganisationForm.Unspecified && Enum.IsDefined(form) ? form : null;
    }

    // CA1034 reports the nested type the compiler emits for an extension block, which no code here declares. The
    // .NET 10 analyzers have this false positive (dotnet/sdk#51681). Its fix, dotnet/sdk#51773, ships only in the
    // .NET 11 analyzers (NetAnalyzers 11.0.x), which this repository does not take while it stays on the .NET 10 LTS.
    // The .NET 10 backport is requested in dotnet/sdk#53984, still open. Remove this pragma when a .NET 10 SDK has it.
#pragma warning disable CA1034
    extension(OrganisationForm form)
    {
        /// <summary>The two-digit form code, or 0 for <see cref="OrganisationForm.Unspecified" />.</summary>
        public int Code => (int)form;

        /// <summary>
        ///     The form in Swedish. The wording is the library's and can differ from SCB's, which has abbreviations.
        /// </summary>
        public string Description => form switch
        {
            OrganisationForm.Unspecified => "Juridisk form ej angiven",
            OrganisationForm.FysiskaPersoner => "Fysiska personer",
            OrganisationForm.EnklaBolag => "Enkla bolag",
            OrganisationForm.Partrederier => "Partrederier",
            OrganisationForm.Vardepappersfonder => "Värdepappersfonder",
            OrganisationForm.HandelsbolagKommanditbolag => "Handelsbolag, kommanditbolag",
            OrganisationForm.Gruvbolag => "Gruvbolag",
            OrganisationForm.Bankaktiebolag => "Bankaktiebolag",
            OrganisationForm.Forsakringsaktiebolag => "Försäkringsaktiebolag",
            OrganisationForm.Europabolag => "Europabolag",
            OrganisationForm.AktiebolagOvriga => "Övriga aktiebolag",
            OrganisationForm.EkonomiskaForeningar => "Ekonomiska föreningar",
            OrganisationForm.Bostadsrattsforeningar => "Bostadsrättsföreningar",
            OrganisationForm.KooperativHyresrattsforening => "Kooperativ Hyresrättsförening",
            OrganisationForm.EuropakooperativEgtsEric => "Europakooperativ, EGTS och Eric-konsortier",
            OrganisationForm.IdeellaForeningar => "Ideella föreningar",
            OrganisationForm.Samfalligheter => "Samfälligheter",
            OrganisationForm.RegistreratTrossamfund => "Registrerat trossamfund",
            OrganisationForm.Familjestiftelser => "Familjestiftelser",
            OrganisationForm.StiftelserFonderOvriga => "Övriga stiftelser och fonder",
            OrganisationForm.StatligaEnheter => "Statliga enheter",
            OrganisationForm.Kommuner => "Kommuner",
            OrganisationForm.Kommunalforbund => "Kommunalförbund",
            OrganisationForm.Regioner => "Regioner",
            OrganisationForm.AllmannaForsakringskassor => "Allmänna försäkringskassor",
            OrganisationForm.OffentligaKorporationerAnstalter => "Offentliga korporationer och anstalter",
            OrganisationForm.Hypoteksforeningar => "Hypoteksföreningar",
            OrganisationForm.RegionalaStatligaMyndigheter => "Regionala statliga myndigheter",
            OrganisationForm.OskiftadeDodsbon => "Oskiftade dödsbon",
            OrganisationForm.OmsesidigaForsakringsbolag => "Ömsesidiga försäkringsbolag",
            OrganisationForm.Sparbanker => "Sparbanker",
            OrganisationForm.UnderstodsforeningarForsakringsforeningar =>
                "Understödsföreningar och Försäkringsföreningar",
            OrganisationForm.Arbetsloshetskassor => "Arbetslöshetskassor",
            OrganisationForm.UtlandskaJuridiskaPersoner => "Utländska juridiska personer",
            OrganisationForm.OvrigaSvenskaJuridiskaPersoner =>
                "Övriga svenska juridiska personer bildade enligt särskild lagstiftning",
            OrganisationForm.JuridiskFormEjUtredd => "Juridisk form ej utredd",
            // Defensive fallback for a forced cast of an undeclared int (e.g. (OrganisationForm)9999).
            // Per CA1065, property getters MUST NOT throw — return the unknown-form description instead.
            _ => "Juridisk form ej utredd"
        };
    }
#pragma warning restore CA1034
}
