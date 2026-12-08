using System.ComponentModel.DataAnnotations;
using Civitas.Id.Sweden.Format;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Json.Options;

/// <summary>Options for the Civitas.Id.Sweden System.Text.Json integration.</summary>
[PublicAPI]
public sealed class CivitasIdSwedenJsonOptions
{
    /// <summary>
    /// The format used when serializing personnummer / samordningsnummer.
    /// Defaults to <see cref="PnrFormat.LongFormat"/>.
    /// </summary>
    [EnumDataType(typeof(PnrFormat))]
    public PnrFormat PersonnummerFormat { get; set; } = PnrFormat.LongFormat;
}
