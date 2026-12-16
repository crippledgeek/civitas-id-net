using System.Text.Json.Serialization;

namespace Civitas.Id.Sweden.Format;

/// <summary>The kind of organisation that the first three digits of an organisation number suggest.</summary>
/// <remarks>
///     <para>
///         An observation, not a rule: the members come from counts of Bolagsverket's and SCB's open registers in
///         November 2026, and nothing guarantees them for other numbers. Bolagsverket writes: "Det går inte att helt
///         säkert säga vilken företagsform som finns bakom ett organisationsnummer" (it cannot be said with full
///         certainty which form of enterprise is behind an organisation number).
///     </para>
///     <para>
///         The exact legal form is not in the number at all. Skatteverket's SKV 709 says that its code "inte ingår i
///         ett organisationsnummer" (is not part of an organisation number). Read it from a register.
///     </para>
/// </remarks>
[JsonConverter(typeof(JsonStringEnumConverter<OrganisationNumberSeries>))]
public enum OrganisationNumberSeries
{
    /// <summary>The digits suggest no kind, as for every person's number and most other series.</summary>
    Unknown = 0,

    /// <summary>
    ///     Aktiebolag (limited company): 556 and 559. Of about 1.48 million in Bolagsverket's register, all were
    ///     limited companies of some kind except one, which had no form.
    /// </summary>
    LimitedCompany,

    /// <summary>
    ///     Handelsbolag or kommanditbolag (trading or limited partnership): 916 and 969. The exceptions were 1 of
    ///     375,700 in Bolagsverket's register and 47 of 36,033 in SCB's.
    /// </summary>
    Partnership,

    /// <summary>
    ///     Ekonomisk förening, bostadsrättsförening or similar (cooperative or housing association): 769. The
    ///     exceptions were none of 44,189 in Bolagsverket's register and 24 of 27,498 in SCB's.
    /// </summary>
    CooperativeOrHousing,

    /// <summary>
    ///     A public body, such as a state authority, a municipality or a region: 202, 212 and 232. There was no
    ///     exception among the 566 in SCB's register.
    /// </summary>
    PublicBody
}
