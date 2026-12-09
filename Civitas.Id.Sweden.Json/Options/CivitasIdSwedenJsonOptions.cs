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
    /// Registration fails at startup for a format JSON cannot write, with a message naming the format and the reason
    /// <see cref="CivitasIdSwedenJsonConverters.RejectionReason"/> gives.
    /// </summary>
    [EnumDataType(typeof(PnrFormat))]
    public PnrFormat PersonnummerFormat { get; set; } = PnrFormat.LongFormat;
}
