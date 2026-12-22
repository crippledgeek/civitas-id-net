namespace Civitas.Id.Sweden.Internal;

/// <summary>
///     Allocation-free value-type result of <see cref="SwedishIdParsing.TryMatchSpan"/>.
///     Holds indices/values into the source span and parsed integer components.
///     Sole structural-match result type for all Swedish ID parsing (no Match/Group
///     object graph is allocated).
/// </summary>
internal readonly ref struct SwedishIdSpanMatch
{
    /// <summary>The trimmed source span (without leading/trailing whitespace).</summary>
    public ReadOnlySpan<char> Source { get; init; }

    /// <summary>True if the input contained an explicit 2-digit century prefix.</summary>
    public bool HasCentury { get; init; }

    /// <summary>Parsed century (e.g. 19 or 20). 0 when <see cref="HasCentury"/> is false.</summary>
    public int CenturyValue { get; init; }

    /// <summary>The 2-digit short year as an int (0..99).</summary>
    public int Year { get; init; }

    /// <summary>The 2-digit month as an int (00..12 person, where only a samordningsnummer has 00; ≥20 legal person).</summary>
    public int Month { get; init; }

    /// <summary>The 2-digit day as an int (1..31 personnummer, 60..91 samordningsnummer, any value for a legal person).</summary>
    public int Day { get; init; }

    /// <summary>'-' or '+' when a delimiter was present, otherwise default ('\0').</summary>
    public char Delimiter { get; init; }

    /// <summary>Start index within Source of the six digits YYMMDD.</summary>
    public int YearStart { get; init; }

    /// <summary>Start index of 4-digit unique text within Source.</summary>
    public int UniqueStart { get; init; }

    /// <summary>Allocation-free span over the 4-digit unique suffix.</summary>
    public ReadOnlySpan<char> UniqueSpan => Source.Slice(UniqueStart, NumberLayout.SuffixLength);

    /// <summary>The three digits before the check digit.</summary>
    public ReadOnlySpan<char> SerialSpan => UniqueSpan[..NumberLayout.SerialLength];

    /// <summary>Writes the ten digits, without century or separator, to the start of <paramref name="destination"/>.</summary>
    public void CopyTenDigitsTo(Span<char> destination)
    {
        Source.Slice(YearStart, NumberLayout.DateLength).CopyTo(destination);
        UniqueSpan.CopyTo(destination[NumberLayout.DateLength..]);
    }
}
