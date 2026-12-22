using System.Globalization;
using Civitas.Id.Sweden.Fakers.Internal;
using Civitas.Id.Sweden.Internal;

namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>Numbers from the pinned files, split into the parts a draft holds.</summary>
internal static class OfficialDrafts
{
    public static IReadOnlyList<IdDraft> Personnummer { get; } = Of<OfficialPersonnummer>();

    public static IReadOnlyList<IdDraft> Samordningsnummer { get; } = Of<OfficialSamordningsnummer>();

    public static IReadOnlyList<IdDraft> LegalPersons { get; } =
    [
        Of(LegalPersonNumbers.Aktiebolag.Digits), Of(LegalPersonNumbers.OtherAktiebolag.Digits),
        Of(LegalPersonNumbers.Aktiebolag559.Digits)
    ];

    public static IdDraft Of(string digits)
    {
        ArgumentNullException.ThrowIfNull(digits);
        var hasCentury = digits.Length == NumberLayout.LongLength;
        var body = hasCentury ? digits[NumberLayout.CenturyLength..] : digits;
        return new IdDraft
        {
            Century = hasCentury ? Number(digits[..NumberLayout.CenturyLength]) : null,
            Year = Number(body[BodyParts.Year]),
            Month = Number(body[BodyParts.Month]),
            Day = Number(body[BodyParts.Day]),
            Serial = Number(body[BodyParts.Serial])
        };
    }

    /// <summary>The numbers of one kind that encode a calendar date.</summary>
    private static IReadOnlyList<IdDraft> Of<TNumber>()
        where TNumber : OfficialNumber
    {
        return
        [
            .. OfficialNumbers.All.OfType<TNumber>()
                .Where(number => number.CalendarDate is not null)
                .Select(number => Of(number.Long))
        ];
    }

    private static int Number(string digits)
    {
        return int.Parse(digits, NumberStyles.None, CultureInfo.InvariantCulture);
    }
}
