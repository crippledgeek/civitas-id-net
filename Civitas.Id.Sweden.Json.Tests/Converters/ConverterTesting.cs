using System.Text.Json;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Internal;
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
    /// <summary>
    ///     The year the formats are written in. It is in the past, so that no test reads the real clock by accident.
    /// </summary>
    private const int WrittenYear = 2020;

    /// <summary>The formats' clock: the middle of <see cref="WrittenYear" />.</summary>
    public static readonly TimeProvider WrittenClock = MidYear.ClockIn(WrittenYear);

    /// <summary>The four formats JSON accepts.</summary>
    public static IEnumerable<PnrFormat> AcceptedFormats() =>
    [
        PnrFormat.LongFormat,
        PnrFormat.LongFormatWithSeparator,
        PnrFormat.LongFormatWithStandardSeparator,
        PnrFormat.ShortFormatWithSeparator
    ];

    /// <summary>Every accepted format paired with every item of <paramref name="items" />.</summary>
    public static IEnumerable<(PnrFormat Format, T Item)> AcceptedFormatsWith<T>(IEnumerable<T> items) =>
        AcceptedFormats().SelectMany(_ => items, (format, item) => (format, item));

    /// <summary>The two short forms and an undefined value, which JSON rejects.</summary>
    public static IEnumerable<PnrFormat> RejectedFormats() =>
    [
        PnrFormat.ShortFormat,
        PnrFormat.ShortFormatWithStandardSeparator,
        (PnrFormat)99
    ];

    /// <summary>Every accepted format paired with every bearer age.</summary>
    public static IEnumerable<(PnrFormat Format, BearerAge Item)> FormatsAndAges() =>
        AcceptedFormatsWith(Enum.GetValues<BearerAge>());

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

    /// <summary>Serializes <paramref name="id" /> and reads the text back with <paramref name="read" />.</summary>
    public static T? RoundTrip<T>(T id, JsonSerializerOptions write, JsonSerializerOptions read) =>
        JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(id, write), read);

    /// <summary>Fails unless <paramref name="id" /> serializes to the string <paramref name="expected" />.</summary>
    public static async Task AssertWrites<T>(T id, JsonSerializerOptions options, string expected)
    {
        // A "+" is written as +, which is the same JSON string once read.
        var written = JsonSerializer.Deserialize<string>(JsonSerializer.Serialize(id, options));
        await UnprintedAssert.AreEqual(written, expected).ConfigureAwait(false);
    }

    /// <summary>Fails unless <paramref name="id" /> written with <paramref name="write" /> reads back equal.</summary>
    public static async Task AssertRoundTrips<T>(T id, JsonSerializerOptions write, JsonSerializerOptions read)
    {
        await UnprintedAssert.AreEqual(RoundTrip(id, write, read), id).ConfigureAwait(false);
    }

    /// <summary>Fails unless constructing a converter, or adding the converters, rejects <paramref name="format" />.</summary>
    public static async Task AssertRejected(Action construct, PnrFormat format)
    {
        var ex = await Assert.That(construct).Throws<ArgumentOutOfRangeException>();
        await Assert.That(ex!.ParamName).IsEqualTo("format");
        await Assert.That(ex.Message).Contains(format.ToString());
        await Assert.That(ex.Message).Contains(ReasonFor(format));
    }

    /// <summary>Fails unless reading a JSON null as <typeparamref name="T" /> throws the converters' null message.</summary>
    public static async Task AssertNullRejected<T>(JsonSerializerOptions options)
    {
        var ex = await Assert.That(() => { _ = JsonSerializer.Deserialize<T>("null", options); }).Throws<JsonException>();
        await Assert.That(ex!.Message).IsEqualTo($"{typeof(T).Name} is null");
    }

    private static string ReasonFor(PnrFormat format) =>
        format is PnrFormat.ShortFormat or PnrFormat.ShortFormatWithStandardSeparator
            ? CivitasIdSwedenJsonConverters.CenturyReason
            : CivitasIdSwedenJsonConverters.UndefinedReason;

    /// <summary>A bearer and the options a test file builds for a format and a clock.</summary>
    internal sealed record CentenaryCase<T>(T Bearer, Func<PnrFormat, TimeProvider, JsonSerializerOptions> Options)
        where T : PhysicalPersonId
    {
        /// <summary>Options for <paramref name="format" />, read the year before the bearer turns 100.</summary>
        public JsonSerializerOptions Before(PnrFormat format) => Options(format, ClockBeforeCentenary(Bearer));

        /// <summary>Options for <paramref name="format" />, read the year the bearer turns 100.</summary>
        public JsonSerializerOptions After(PnrFormat format) => Options(format, MidYear.ClockIn(YearTurning100(Bearer)));
    }

    /// <summary>The year <paramref name="bearer" /> turns 100: the year the separator becomes "+".</summary>
    public static int YearTurning100(PhysicalPersonId bearer) => bearer.BirthDate.Year + CentenarySeparator.CentenaryAge;

    /// <summary>The year before <paramref name="bearer" /> turns 100.</summary>
    public static int YearBeforeCentenary(PhysicalPersonId bearer) => YearTurning100(bearer) - 1;

    /// <summary>A clock in the year before <paramref name="bearer" /> turns 100.</summary>
    public static TimeProvider ClockBeforeCentenary(PhysicalPersonId bearer) => MidYear.ClockIn(YearBeforeCentenary(bearer));

    /// <summary>A case for <paramref name="bearer" />.</summary>
    public static CentenaryCase<T> CentenaryOf<T>(T bearer, Func<PnrFormat, TimeProvider, JsonSerializerOptions> optionsFor)
        where T : PhysicalPersonId => new(bearer, optionsFor);

    /// <summary>Fails unless a long format written the year before reads back equal the year the bearer turns 100.</summary>
    public static async Task AssertLongFormatCrossesTheCentenary<T>(CentenaryCase<T> centenary)
        where T : PhysicalPersonId
    {
        await AssertRoundTrips(
            centenary.Bearer, centenary.Before(PnrFormat.LongFormat), centenary.After(PnrFormat.LongFormat))
            .ConfigureAwait(false);
    }

    /// <summary>Fails unless a separated short form reads back equal in the year it was written, the year before.</summary>
    public static async Task AssertShortFormRoundTripsBeforeTheCentenary<T>(CentenaryCase<T> centenary)
        where T : PhysicalPersonId
    {
        var options = centenary.Before(PnrFormat.ShortFormatWithSeparator);
        await AssertRoundTrips(centenary.Bearer, options, options).ConfigureAwait(false);
    }

    /// <summary>
    ///     Fails unless a separated short form is written with the year before's separator and reads back as another
    ///     person the year the bearer turns 100: the documented limitation.
    /// </summary>
    public static async Task AssertShortFormDoesNotCrossTheCentenary<T>(CentenaryCase<T> centenary)
        where T : PhysicalPersonId
    {
        var written = centenary.Before(PnrFormat.ShortFormatWithSeparator);
        var expected = centenary.Bearer.Format(
            PnrFormat.ShortFormatWithSeparator, MidYear.DateIn(YearBeforeCentenary(centenary.Bearer)));

        await AssertWrites(centenary.Bearer, written, expected).ConfigureAwait(false);

        var read = RoundTrip(centenary.Bearer, written, centenary.After(PnrFormat.ShortFormatWithSeparator));
        await Assert.That(EqualityComparer<T>.Default.Equals(read, centenary.Bearer)).IsFalse();
    }
}
