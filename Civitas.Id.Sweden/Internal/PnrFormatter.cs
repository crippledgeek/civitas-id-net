using System.Diagnostics;
using System.Text;
using Civitas.Id.Sweden.Format;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Internal;

/// <summary>Writes every ID type as text or UTF-8. Only an inferred separator of a number with a birth year reads the clock.</summary>
internal static class PnrFormatter
{
    private const int SerialLength = 4;

    /// <summary>YYYYMMDD-XXXX.</summary>
    private const int LongestLength = 13;

    /// <summary>The format that <paramref name="specifier" /> names, in either case.</summary>
    /// <exception cref="FormatException"><paramref name="specifier" /> names none.</exception>
    [Pure]
    public static PnrFormat FormatOf(ReadOnlySpan<char> specifier)
    {
        return specifier switch
        {
            [] or ['L' or 'l' or 'G' or 'g'] => PnrFormat.LongFormat,
            ['S' or 's'] => PnrFormat.ShortFormat,
            ['L' or 'l', 'D' or 'd'] => PnrFormat.LongFormatWithStandardSeparator,
            ['L' or 'l', 'I' or 'i'] => PnrFormat.LongFormatWithSeparator,
            ['S' or 's', 'D' or 'd'] => PnrFormat.ShortFormatWithStandardSeparator,
            ['S' or 's', 'I' or 'i'] => PnrFormat.ShortFormatWithSeparator,
            _ => throw new FormatException(
                $"Unrecognised format specifier '{specifier}'. Use \"L\"/\"S\"/\"LD\"/\"SD\"/\"LI\"/\"SI\" or null.")
        };
    }

    /// <summary>Whether <paramref name="format" /> has a separator that depends on the birth year.</summary>
    [Pure]
    public static bool InfersSeparator(PnrFormat format)
    {
        return format is PnrFormat.LongFormatWithSeparator or PnrFormat.ShortFormatWithSeparator;
    }

    /// <summary>The number as text, which is <see cref="FormatRequest.Digits" /> itself when those are all of it.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The format is undefined.</exception>
    public static string Write(in FormatRequest request)
    {
        var length = LengthOf(in request);
        if (length == request.Digits.Length) return request.Digits;

        return string.Create(length, request, static (buffer, state) =>
        {
            var fits = TryWrite(buffer, in state, out _);
            Debug.Assert(fits);
        });
    }

    /// <summary>Writes the number as characters, or nothing when <paramref name="destination" /> is too small.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The format is undefined.</exception>
    public static bool TryWrite(Span<char> destination, in FormatRequest request, out int charsWritten)
    {
        var length = LengthOf(in request);
        if (destination.Length < length)
        {
            charsWritten = 0;
            return false;
        }

        var digits = DigitsOf(request.Digits, request.Format);
        if (HasSeparator(request.Format))
        {
            var date = digits[..^SerialLength];
            date.CopyTo(destination);
            destination[date.Length] = SeparatorOf(in request);
            digits[^SerialLength..].CopyTo(destination[(date.Length + 1)..]);
        }
        else
        {
            digits.CopyTo(destination);
        }

        charsWritten = length;
        return true;
    }

    /// <summary>Writes the number as UTF-8, or nothing when <paramref name="utf8Destination" /> is too small.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The format is undefined.</exception>
    public static bool TryWrite(Span<byte> utf8Destination, in FormatRequest request, out int bytesWritten)
    {
        // No longer than the destination, so that one too small is refused before the separator reads the clock.
        Span<char> text = stackalloc char[LongestLength];
        if (TryWrite(text[..Math.Min(text.Length, utf8Destination.Length)], in request, out var length))
            return Encoding.ASCII.TryGetBytes(text[..length], utf8Destination, out bytesWritten);

        bytesWritten = 0;
        return false;
    }

    private static int LengthOf(in FormatRequest request)
    {
        return DigitsOf(request.Digits, request.Format).Length + (HasSeparator(request.Format) ? 1 : 0);
    }

    /// <summary>The digits that <paramref name="format" /> writes.</summary>
    private static ReadOnlySpan<char> DigitsOf(string digits, PnrFormat format)
    {
        return format switch
        {
            PnrFormat.LongFormat
                or PnrFormat.LongFormatWithSeparator
                or PnrFormat.LongFormatWithStandardSeparator => digits,
            PnrFormat.ShortFormat
                or PnrFormat.ShortFormatWithSeparator
                or PnrFormat.ShortFormatWithStandardSeparator => digits.AsSpan()[^SwedishIdParsing.ShortLength..],
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, null)
        };
    }

    private static bool HasSeparator(PnrFormat format)
    {
        return format is not (PnrFormat.LongFormat or PnrFormat.ShortFormat);
    }

    private static char SeparatorOf(in FormatRequest request)
    {
        return InfersSeparator(request.Format)
            ? CentenarySeparator.Inferred(request.BirthYear, request.WrittenOn)
            : CentenarySeparator.Hyphen;
    }
}
