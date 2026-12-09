namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>
///     The kinds of sole trader (Enskild firma) the tests cover, by the bearer's number. Test names show the kind,
///     never the number.
/// </summary>
public enum SoleTrader
{
    /// <summary>A personnummer born in 2000.</summary>
    ModernPersonnummer,

    /// <summary>A personnummer born in 1890, whose 10-digit form reads as another person's in this century.</summary>
    CentenarianPersonnummer,

    /// <summary>A samordningsnummer born in 2000.</summary>
    ModernSamordningsnummer,

    /// <summary>A samordningsnummer born in 1914.</summary>
    CentenarianSamordningsnummer
}
