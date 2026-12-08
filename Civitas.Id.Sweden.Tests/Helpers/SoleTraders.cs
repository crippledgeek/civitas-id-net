namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>The official number of each <see cref="SoleTrader" /> kind.</summary>
internal static class SoleTraders
{
    /// <summary>Every kind, for a data source.</summary>
    public static IEnumerable<SoleTrader> All => Enum.GetValues<SoleTrader>();

    /// <summary>The bearer's official number for <paramref name="kind" />.</summary>
    public static OfficialNumber Number(SoleTrader kind)
    {
        return kind switch
        {
            SoleTrader.ModernPersonnummer => OfficialNumbers.Modern,
            SoleTrader.CentenarianPersonnummer => OfficialNumbers.Centenarian,
            SoleTrader.ModernSamordningsnummer => OfficialNumbers.ModernSamordningsnummer,
            SoleTrader.CentenarianSamordningsnummer => OfficialNumbers.CentenarianSamordningsnummer,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
        };
    }
}
