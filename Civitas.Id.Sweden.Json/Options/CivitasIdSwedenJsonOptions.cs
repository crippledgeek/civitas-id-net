using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Converters;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Json.Options;

/// <summary>Options for the Civitas.Id.Sweden System.Text.Json integration.</summary>
[PublicAPI]
public sealed class CivitasIdSwedenJsonOptions
{
    /// <summary>
    /// The format used when serializing personnummer / samordningsnummer.
    /// Defaults to <see cref="PnrFormat.LongFormat"/>. <c>Civitas.Id.Sweden.AspNetCore</c> applies it. Its own
    /// <c>JsonFormat</c> option replaces it when set. This package alone applies it to no serializer options.
    /// The app fails to start with a format JSON cannot write, with a message naming the format and the reason
    /// <see cref="CivitasIdSwedenJsonConverters.RejectionReason"/> gives.
    /// </summary>
    /// <remarks>
    /// With <see cref="PnrFormat.ShortFormatWithSeparator"/>, writing a person whose birth year is not among the 200
    /// up to and including the year of writing, who is born after the date of writing, or whose birth year is unknown
    /// and was read with century 18 or 19, throws <see cref="System.Text.Json.JsonException"/>, because the text would
    /// not read back as the same person. The long formats write every person. Reading still accepts such a number when
    /// it has its century, so an app that stores one then fails every time it writes JSON that contains it: reject such
    /// birth dates on input, or use a long format. <see cref="CivitasIdSwedenJsonConverters"/> says how to tell an
    /// unknown birth year that cannot be written.
    /// </remarks>
    public PnrFormat PersonnummerFormat { get; set; } = PnrFormat.LongFormat;
}
