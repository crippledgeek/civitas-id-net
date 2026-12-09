using System.ComponentModel.DataAnnotations;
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
    /// Defaults to <see cref="PnrFormat.LongFormat"/>.
    /// Registration fails at startup for a format <see cref="CivitasIdSwedenJsonConverters.IsSupported"/> rejects:
    /// <see cref="PnrFormat.ShortFormat"/>, <see cref="PnrFormat.ShortFormatWithStandardSeparator"/> or an undefined
    /// value.
    /// </summary>
    [EnumDataType(typeof(PnrFormat))]
    public PnrFormat PersonnummerFormat { get; set; } = PnrFormat.LongFormat;
}
