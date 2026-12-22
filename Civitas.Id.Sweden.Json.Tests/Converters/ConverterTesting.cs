using System.Text.Json;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Converters;

namespace Civitas.Id.Sweden.Json.Tests.Converters;

/// <summary>How a test writes a number it parses: public, because test methods take it.</summary>
public enum WrittenForm
{
    /// <summary>The digits alone.</summary>
    Digits,

    /// <summary>The digits with a hyphen before the last four.</summary>
    Hyphenated
}

/// <summary>Which bearer of one kind of number a test writes: public, because test methods take it.</summary>
public enum BearerAge
{
    /// <summary>A bearer who has turned 100.</summary>
    Centenarian,

    /// <summary>A bearer born recently.</summary>
    Modern
}

/// <summary>
///     Which century a short form's two-digit year resolves to in <see cref="ConverterTesting.WrittenClock" />'s year:
///     public, because test methods take it.
/// </summary>
public enum Era
{
    /// <summary>Born in 2000: the two-digit year lies at or below the clock's, so it resolves to the 2000s.</summary>
    ThisCentury,

    /// <summary>Born in 1981: the two-digit year lies above the clock's, so it resolves to the 1900s.</summary>
    NineteenHundreds
}

/// <summary>A short form with no separator and the person it is the number of.</summary>
/// <param name="Digits">The ten digits, raw parser input.</param>
/// <param name="Bearer">The person the digits read back as.</param>
internal sealed record ShortDigits(string Digits, PhysicalPersonId Bearer);

/// <summary>Which kind of number a person bears: public, because test methods take it.</summary>
public enum NumberKind
{
    /// <summary>A personnummer.</summary>
    Personnummer,

    /// <summary>A samordningsnummer.</summary>
    Samordningsnummer
}

/// <summary>
///     What the converter test files share: the formats, the years, and the serialize-then-read steps.
/// </summary>
internal static class ConverterTesting
{
    /// <summary>The value an ID key maps to in a dictionary: any value would do.</summary>
    public const int Entry = 1;

    /// <summary>
    ///     The year the formats are written in, which pins the expected output to one year. It does not tell this clock
    ///     from the real one: the bearers written here get the same separator and century under both. The
    ///     <c>AcrossYears</c> tests pin that the converters read the clock they are given.
    /// </summary>
    private const int WrittenYear = 2020;

    /// <summary>The formats' clock: the middle of <see cref="WrittenYear" />.</summary>
    public static readonly TimeProvider WrittenClock = MidYear.ClockIn(WrittenYear);

    /// <summary>Every accepted format paired with every bearer age.</summary>
    public static IEnumerable<(PnrFormat Format, BearerAge Age)> FormatsAndAges() =>
        JsonFormats.AcceptedFormatsWith(Enum.GetValues<BearerAge>());

    /// <summary>Every kind of number paired with every bearer age.</summary>
    public static IEnumerable<(NumberKind Kind, BearerAge Age)> KindsAndAges() =>
        Enum.GetValues<NumberKind>().SelectMany(_ => Enum.GetValues<BearerAge>(), (kind, age) => (kind, age));

    /// <summary>The number of <paramref name="kind" /> borne by a person of <paramref name="age" />.</summary>
    public static OfficialNumber Person(NumberKind kind, BearerAge age) => (kind, age) switch
    {
        (NumberKind.Personnummer, BearerAge.Centenarian) => OfficialNumbers.Centenarian,
        (NumberKind.Personnummer, BearerAge.Modern) => OfficialNumbers.Modern,
        (NumberKind.Samordningsnummer, BearerAge.Centenarian) => OfficialNumbers.CentenarianSamordningsnummer,
        (NumberKind.Samordningsnummer, BearerAge.Modern) => OfficialNumbers.ModernSamordningsnummer,
        _ => throw new ArgumentOutOfRangeException(Enum.IsDefined(kind) ? nameof(age) : nameof(kind), (kind, age), null)
    };

    /// <summary>
    ///     A person of <paramref name="kind" /> born in the 1900s and under 100 in <see cref="WrittenClock" />'s year: a
    ///     short form whose two-digit year lies after that year's, so it reads back in the previous century.
    /// </summary>
    public static PhysicalPersonId BornInTheNineteenHundreds(NumberKind kind) =>
        ShortDigitsOf(kind, Era.NineteenHundreds).Bearer;

    /// <summary>
    ///     The short form of a person of <paramref name="kind" /> born in <paramref name="era" />, sliced from the pinned
    ///     file wherever one holds the number.
    /// </summary>
    public static ShortDigits ShortDigitsOf(NumberKind kind, Era era) => (kind, era) switch
    {
        (_, Era.ThisCentury) => FromFile(Person(kind, BearerAge.Modern)),
        (NumberKind.Samordningsnummer, Era.NineteenHundreds) =>
            FromFile(OfficialNumbers.TwentiethCenturySamordningsnummer),
        (NumberKind.Personnummer, Era.NineteenHundreds) =>
            Formatted(GeneratedNumbers.Person(GeneratedNumbers.TwentiethCentury)),
        _ => throw new ArgumentOutOfRangeException(Enum.IsDefined(kind) ? nameof(era) : nameof(kind), (kind, era), null)
    };

    /// <summary>The person a pinned <paramref name="number" /> belongs to, parsed from its published 12 digits.</summary>
    public static PhysicalPersonId BearerOf(OfficialNumber number) =>
        (PhysicalPersonId)SwedishOfficialId.ParseAny(number.Long);

    private static ShortDigits FromFile(OfficialNumber number) => new(number.Short, BearerOf(number));

    // No pinned set holds a personnummer born 1926-1999, so a generated bearer's digits come from Format.
    private static ShortDigits Formatted(PhysicalPersonId bearer) =>
        new(bearer.Format(PnrFormat.ShortFormat, WrittenClock), bearer);

    /// <summary><paramref name="number" /> written in <paramref name="form" />.</summary>
    public static string Written(OfficialNumber number, WrittenForm form) =>
        Pick(form, number.Long, number.LongWithHyphen);

    /// <summary><paramref name="number" /> written in <paramref name="form" />.</summary>
    public static string Written(LegalPersonNumber number, WrittenForm form) =>
        Pick(form, number.Digits, number.WithHyphen);

    private static string Pick(WrittenForm form, string digits, string hyphenated) => form switch
    {
        WrittenForm.Digits => digits,
        WrittenForm.Hyphenated => hyphenated,
        _ => throw new ArgumentOutOfRangeException(nameof(form), form, null)
    };

    /// <summary>Options holding only <paramref name="converter" />.</summary>
    public static JsonSerializerOptions OptionsFor(JsonConverter converter) => new() { Converters = { converter } };

    /// <summary>Options holding the converters that <c>Add</c> puts in a list.</summary>
    public static JsonSerializerOptions OptionsFromAdd(PnrFormat format, TimeProvider clock)
    {
        var options = new JsonSerializerOptions();
        CivitasIdSwedenJsonConverters.Add(options.Converters, format, clock);
        return options;
    }

    /// <summary>Fails unless constructing a converter, or adding the converters, rejects <paramref name="format" />.</summary>
    public static async Task AssertRejected(Action construct, PnrFormat format)
    {
        var ex = await Assert.That(construct).Throws<ArgumentOutOfRangeException>();
        await Assert.That(ex!.ParamName).IsEqualTo(CivitasIdSwedenJsonConverters.FormatParameterName);
        await Assert.That(ex.Message).Contains(format.ToString());
        await Assert.That(ex.Message).Contains(JsonFormats.ReasonFor(format));
    }

    /// <summary>Fails unless a null <typeparamref name="T" /> is written as a JSON null and reads back as null.</summary>
    public static async Task AssertNullRoundTrips<T>(JsonSerializerOptions options)
        where T : SwedishOfficialId
    {
        var json = JsonSerializer.Serialize<T?>(null, options);

        await Assert.That(json).IsEqualTo("null");
        await UnprintedAssert.IsNull(JsonSerializer.Deserialize<T>(json, options)).ConfigureAwait(false);
    }

    /// <summary>
    ///     Fails unless <paramref name="sample" />'s digits, a short form with no separator, read back as a
    ///     <typeparamref name="T" /> equal to its bearer in <see cref="WrittenClock" />'s year: a form JSON reads but never
    ///     writes.
    /// </summary>
    public static async Task AssertReadsShortFormatDigits<T>(
        ShortDigits sample, Func<PnrFormat, TimeProvider, JsonSerializerOptions> optionsFor)
        where T : SwedishOfficialId
    {
        var json = JsonSerializer.Serialize(sample.Digits);
        SwedishOfficialId? read = JsonSerializer.Deserialize<T>(json, optionsFor(PnrFormat.LongFormat, WrittenClock));
        await UnprintedAssert.AreEqual(read, sample.Bearer).ConfigureAwait(false);
    }

    /// <summary>
    ///     A bearer, serialized as <typeparamref name="TWritten" />, and the options a test file builds for a format and a
    ///     clock.
    /// </summary>
    internal sealed record CentenaryCase<TBearer, TWritten>(
        TBearer Bearer, Func<PnrFormat, TimeProvider, JsonSerializerOptions> Options)
        where TBearer : PhysicalPersonId, TWritten
        where TWritten : SwedishOfficialId
    {
        /// <summary>Options for <paramref name="format" />, read the year before the bearer turns 100.</summary>
        public JsonSerializerOptions Before(PnrFormat format) => Options(format, ClockBeforeCentenary(Bearer));

        /// <summary>Options for <paramref name="format" />, read the year the bearer turns 100.</summary>
        public JsonSerializerOptions After(PnrFormat format) =>
            Options(format, MidYear.ClockIn(CentenaryYears.Turning100(Bearer)));
    }

    /// <summary>A clock in the year before <paramref name="bearer" /> turns 100.</summary>
    public static TimeProvider ClockBeforeCentenary(PhysicalPersonId bearer) =>
        MidYear.ClockIn(CentenaryYears.Before(bearer));

    /// <summary>Fails unless a long format written the year before reads back equal the year the bearer turns 100.</summary>
    public static async Task AssertLongFormatCrossesTheCentenary<TBearer, TWritten>(
        CentenaryCase<TBearer, TWritten> centenary)
        where TBearer : PhysicalPersonId, TWritten
        where TWritten : SwedishOfficialId
    {
        await JsonFormats.AssertRoundTrips<TWritten>(
            centenary.Bearer, centenary.Before(PnrFormat.LongFormat), centenary.After(PnrFormat.LongFormat))
            .ConfigureAwait(false);
    }

    /// <summary>Fails unless a separated short form reads back equal in the year it was written, the year before.</summary>
    public static async Task AssertShortFormRoundTripsBeforeTheCentenary<TBearer, TWritten>(
        CentenaryCase<TBearer, TWritten> centenary)
        where TBearer : PhysicalPersonId, TWritten
        where TWritten : SwedishOfficialId
    {
        var options = centenary.Before(PnrFormat.ShortFormatWithSeparator);
        await JsonFormats.AssertRoundTrips<TWritten>(centenary.Bearer, options, options).ConfigureAwait(false);
    }

    /// <summary>
    ///     Fails unless a separated short form is written with the year before's separator and reads back as another
    ///     person the year the bearer turns 100: the documented limitation.
    /// </summary>
    public static async Task AssertShortFormDoesNotCrossTheCentenary<TBearer, TWritten>(
        CentenaryCase<TBearer, TWritten> centenary)
        where TBearer : PhysicalPersonId, TWritten
        where TWritten : SwedishOfficialId
    {
        var written = centenary.Before(PnrFormat.ShortFormatWithSeparator);
        var expected = centenary.Bearer.Format(
            PnrFormat.ShortFormatWithSeparator, MidYear.DateIn(CentenaryYears.Before(centenary.Bearer)));

        await JsonFormats.AssertWrites<TWritten>(centenary.Bearer, written, expected).ConfigureAwait(false);

        var read = JsonFormats.RoundTrip<TWritten>(
            centenary.Bearer, written, centenary.After(PnrFormat.ShortFormatWithSeparator));
        await Assert.That(EqualityComparer<TWritten>.Default.Equals(read, centenary.Bearer)).IsFalse();
    }
}
