using System.Globalization;
using System.Text;
using System.Text.Json;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Converters;
using Civitas.Id.Sweden.Json.Tests.Converters;

namespace Civitas.Id.Sweden.Json.Tests.Snapshots;

/// <summary>
///     Snapshot tests pinning the JSON converters' <see cref="PnrFormat.ShortFormatWithSeparator" /> outputs, written
///     in <see cref="ConverterTesting.WrittenClock" />'s year so the separator does not change with the day they run.
///     Verified files live in VerifiedSnapshots/ next to this source and are committed;
///     received files are gitignored.
/// </summary>
public sealed class ShortFormatWithSeparatorConverterSnapshotTests
{
    private static readonly DateOnly[] PersonalDates =
    [
        new(2000, 1, 1),
        new(2005, 7, 14),
        new(2000, 2, 29),  // leap-day birthday
        new(2008, 12, 31)
    ];

    private static readonly DateOnly[] CoordinationDates =
    [
        new(1955, 8, 11),
        new(1981, 12, 15),
        new(2000, 6, 6),
        new(2008, 12, 27),
        new(2020, 2, 29)   // leap-day birthday
    ];

    /// <summary>a) PersonalIdJsonConverter wire outputs across a representative date set.</summary>
    [Test]
    public Task PersonalId_ShortFormatWithSeparator()
    {
        var opts = ConverterTesting.OptionsFor(
            new PersonalIdJsonConverter(PnrFormat.ShortFormatWithSeparator, ConverterTesting.WrittenClock));

        return Verify(WireForms(PersonalDates, date => PersonalId.Parse(OfficialNumbers.Personnummer(date).Long), opts));
    }

    /// <summary>b) CoordinationIdJsonConverter wire outputs across a representative date set.</summary>
    [Test]
    public Task CoordinationId_ShortFormatWithSeparator()
    {
        var opts = ConverterTesting.OptionsFor(
            new CoordinationIdJsonConverter(PnrFormat.ShortFormatWithSeparator, ConverterTesting.WrittenClock));

        return Verify(WireForms(
            CoordinationDates, date => CoordinationId.Parse(OfficialNumbers.Samordningsnummer(date).Long), opts));
    }

    /// <summary>
    ///     c) SwedishOfficialIdJsonConverter polymorphic dispatch:
    ///     PersonalId and CoordinationId use ShortFormatWithSeparator; a legal person's OrganisationId is written in
    ///     10 digits.
    /// </summary>
    [Test]
    public Task SwedishOfficialId_ShortFormatWithSeparator_PolymorphicDispatch()
    {
        var opts = ConverterTesting.OptionsFor(
            new SwedishOfficialIdJsonConverter(PnrFormat.ShortFormatWithSeparator, ConverterTesting.WrittenClock));
        var sb = new StringBuilder();

        var personalId = PersonalId.Parse(OfficialNumbers.Modern.Long);
        SwedishOfficialId asBase = personalId;
        sb.AppendLine("PersonalId (via base type):");
        sb.AppendLine(CultureInfo.InvariantCulture, $"  LongFormat (canonical) = {personalId.LongFormat()}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"  JSON wire form         = {JsonSerializer.Serialize(asBase, opts)}");
        sb.AppendLine();

        var coordId = CoordinationId.Parse(OfficialNumbers.TwentiethCenturySamordningsnummer.Long);
        asBase = coordId;
        sb.AppendLine("CoordinationId (via base type):");
        sb.AppendLine(CultureInfo.InvariantCulture, $"  LongFormat (canonical) = {coordId.LongFormat()}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"  JSON wire form         = {JsonSerializer.Serialize(asBase, opts)}");
        sb.AppendLine();

        var legalOrg = OrganisationId.Parse(LegalPersonNumbers.Aktiebolag.Digits);
        asBase = legalOrg;
        sb.AppendLine("OrganisationId/LegalPerson (via base type, 10 digits):");
        sb.AppendLine(CultureInfo.InvariantCulture, $"  LongFormat (canonical) = {legalOrg.LongFormat()}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"  JSON wire form         = {JsonSerializer.Serialize(asBase, opts)}");
        sb.AppendLine();

        return Verify(sb.ToString());
    }

    /// <summary>Each person born on one of <paramref name="dates" />, by birth date, canonical form and wire form.</summary>
    private static string WireForms<T>(DateOnly[] dates, Func<DateOnly, T> bornOn, JsonSerializerOptions options)
        where T : PhysicalPersonId
    {
        var sb = new StringBuilder();
        foreach (var date in dates)
        {
            var id = bornOn(date);
            sb.AppendLine(CultureInfo.InvariantCulture, $"BirthDate={date:yyyy-MM-dd}");
            sb.AppendLine(CultureInfo.InvariantCulture, $"  LongFormat (canonical) = {id.LongFormat()}");
            sb.AppendLine(CultureInfo.InvariantCulture, $"  JSON wire form         = {JsonSerializer.Serialize(id, options)}");
            sb.AppendLine();
        }

        return sb.ToString();
    }

    private static SettingsTask Verify(string target)
    {
        return Verifier.Verify(target).UseDirectory("VerifiedSnapshots");
    }
}
