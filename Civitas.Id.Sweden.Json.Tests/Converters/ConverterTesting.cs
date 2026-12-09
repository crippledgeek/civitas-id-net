using System.Text.Json;
using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Converters;

namespace Civitas.Id.Sweden.Json.Tests.Converters;

/// <summary>
///     What the converter test files share: the formats, the years, and the serialize-then-read steps.
/// </summary>
public static class ConverterTesting
{
    /// <summary>
    ///     The year the formats are written in. It is in the past, so that no test reads the real clock by accident.
    /// </summary>
    public const int WrittenYear = 2020;

    /// <summary>The year the personnummer of <c>HundredIn1995</c> turns 100.</summary>
    public const int PersonnummerBearerTurns100 = 1995;

    /// <summary>The year the samordningsnummer of <c>CentenarianSamordningsnummer</c> turns 100.</summary>
    public const int SamordningsnummerBearerTurns100 = 2014;

    /// <summary>The four formats JSON accepts.</summary>
    public static IEnumerable<PnrFormat> AcceptedFormats() =>
    [
        PnrFormat.LongFormat,
        PnrFormat.LongFormatWithSeparator,
        PnrFormat.LongFormatWithStandardSeparator,
        PnrFormat.ShortFormatWithSeparator
    ];

    /// <summary>The two short forms and an undefined value, which JSON rejects.</summary>
    public static IEnumerable<PnrFormat> RejectedFormats() =>
    [
        PnrFormat.ShortFormat,
        PnrFormat.ShortFormatWithStandardSeparator,
        (PnrFormat)99
    ];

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

    private static string ReasonFor(PnrFormat format) =>
        format is PnrFormat.ShortFormat or PnrFormat.ShortFormatWithStandardSeparator
            ? CivitasIdSwedenJsonConverters.CenturyReason
            : CivitasIdSwedenJsonConverters.UndefinedReason;
}
