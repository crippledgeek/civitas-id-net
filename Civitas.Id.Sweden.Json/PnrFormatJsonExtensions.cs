using System.Diagnostics.CodeAnalysis;
using Civitas.Id.Sweden.Format;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Json;

/// <summary>Extension members relating <see cref="PnrFormat"/> to this package's converters.</summary>
[PublicAPI]
[SuppressMessage(
    "Design", "CA1034:Nested types should not be visible",
    Justification = "C# 14 'extension(T)' block is compiled to a nested type by the language; not authored by us.")]
public static class PnrFormatJsonExtensions
{
    extension(PnrFormat format)
    {
        /// <summary>
        /// Whether this package has a converter that writes personnummer and samordningsnummer in
        /// <paramref name="format"/>: true for <see cref="PnrFormat.LongFormat"/> and
        /// <see cref="PnrFormat.ShortFormat"/>, false for <see cref="PnrFormat.ShortFormatWithSeparator"/> and any
        /// value that is not a <see cref="PnrFormat"/> member.
        /// </summary>
        public bool HasJsonConverter => format is PnrFormat.LongFormat or PnrFormat.ShortFormat;
    }
}
