using System.Text.Json;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Converters;

namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>
///     What the Json and AspNetCore test projects share about JSON: the formats it accepts and rejects, through each
///     registration overload, and the checks of what a value is written as and what it reads back as.
/// </summary>
internal static class JsonFormats
{
    /// <summary>A value no <see cref="PnrFormat" /> member has.</summary>
    private const PnrFormat Undefined = (PnrFormat)99;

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
        Undefined
    ];

    /// <summary>The reason JSON gives for rejecting <paramref name="format" />, which must be rejected.</summary>
    public static string ReasonFor(PnrFormat format) =>
        CivitasIdSwedenJsonConverters.RejectionReason(format)
        ?? throw new ArgumentOutOfRangeException(nameof(format), format, "JSON accepts this format.");

    /// <summary>
    ///     The failure registration reports when the option named <paramref name="option" /> holds
    ///     <paramref name="format" />, which must be rejected.
    /// </summary>
    public static string FailureFor(string option, PnrFormat format) => $"{option} {format}: {ReasonFor(format)}";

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

    /// <summary>Serializes <paramref name="id" /> and reads the text back with <paramref name="read" />.</summary>
    public static T? RoundTrip<T>(T id, JsonSerializerOptions write, JsonSerializerOptions read) =>
        JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(id, write), read);

    /// <summary>Fails unless <paramref name="id" /> written with <paramref name="write" /> reads back equal.</summary>
    public static async Task AssertRoundTrips<T>(T id, JsonSerializerOptions write, JsonSerializerOptions read)
    {
        await UnprintedAssert.AreEqual(RoundTrip(id, write, read), id).ConfigureAwait(false);
    }

    private static IEnumerable<(RegistrationOverload Overload, PnrFormat Format)> ThroughEachOverload(
        IEnumerable<PnrFormat> formats) =>
        Enum.GetValues<RegistrationOverload>().SelectMany(_ => formats, (overload, format) => (overload, format));
}
