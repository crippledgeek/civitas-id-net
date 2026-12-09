using System.Text.Json;
using Civitas.Id.Sweden.Format;

namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>
///     What the Json and AspNetCore test projects share about JSON: the formats it accepts and rejects, through each
///     registration overload, and the check of what a value is written as.
/// </summary>
internal static class JsonFormats
{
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

    /// <summary>Every accepted format paired with every item of <paramref name="items" />.</summary>
    public static IEnumerable<(PnrFormat Format, T Item)> AcceptedFormatsWith<T>(IEnumerable<T> items) =>
        AcceptedFormats().SelectMany(_ => items, (format, item) => (format, item));

    /// <summary>Every registration overload paired with every accepted format.</summary>
    public static IEnumerable<(RegistrationOverload Overload, PnrFormat Format)> AcceptedThroughEachOverload() =>
        ThroughEachOverload(AcceptedFormats());

    /// <summary>Every registration overload paired with every rejected format.</summary>
    public static IEnumerable<(RegistrationOverload Overload, PnrFormat Format)> RejectedThroughEachOverload() =>
        ThroughEachOverload(RejectedFormats());

    /// <summary>
    ///     The string <paramref name="id" /> serializes to, read back from JSON: a "+" is written as \u002B, which is
    ///     the same JSON string once read.
    /// </summary>
    public static string? Written<T>(T id, JsonSerializerOptions options) =>
        JsonSerializer.Deserialize<string>(JsonSerializer.Serialize(id, options));

    /// <summary>Fails unless <paramref name="id" /> serializes to the string <paramref name="expected" />.</summary>
    public static async Task AssertWrites<T>(T id, JsonSerializerOptions options, string expected)
    {
        await UnprintedAssert.AreEqual(Written(id, options), expected).ConfigureAwait(false);
    }

    private static IEnumerable<(RegistrationOverload Overload, PnrFormat Format)> ThroughEachOverload(
        IEnumerable<PnrFormat> formats) =>
        Enum.GetValues<RegistrationOverload>().SelectMany(_ => formats, (overload, format) => (overload, format));
}
