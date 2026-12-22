using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Tests.Helpers;

namespace Civitas.Id.Sweden.Tests.Core;

/// <summary>Tests for <see cref="CoordinationId" />. Every one of them is shared with <see cref="PersonalId" />.</summary>
[InheritsTests]
public sealed class CoordinationIdTests : PhysicalPersonIdTests<CoordinationId>
{
    private protected override PersonIdType<CoordinationId> Type { get; } = new()
    {
        IsValid = CoordinationId.IsValid,
        Parse = CoordinationId.Parse,
        TryParse = CoordinationId.TryParse,
        ParseOn = CoordinationId.Parse,
        TryParseOn = CoordinationId.TryParse,
        ParseSpanOn = CoordinationId.Parse,
        TryParseSpanOn = CoordinationId.TryParse,
        ParseWith = CoordinationId.Parse,
        TryParseWith = CoordinationId.TryParse,
        Born = GeneratedNumbers.CoordinationPerson,
        Centenarian = OfficialNumbers.CentenarianSamordningsnummer,
        OtherGender = OfficialNumbers.CentenarianFemaleSamordningsnummer,
        Modern = OfficialNumbers.ModernSamordningsnummer,
        OtherKind = OfficialNumbers.Centenarian
    };
}
