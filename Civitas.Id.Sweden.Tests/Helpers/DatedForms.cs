using System.Text;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;

namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>
///     The overloads that write one number for a date or a clock, which the ID types do not share: text, characters
///     into a span, and UTF-8 bytes into a span.
/// </summary>
internal sealed record DatedForms
{
    private const int LongestForm = 13;

    /// <summary><c>TryFormat(Span&lt;char&gt;, PnrFormat, DateOnly, out int)</c>, as the ID types declare it.</summary>
    public delegate bool CharWriter(Span<char> destination, PnrFormat format, DateOnly today, out int charsWritten);

    /// <summary><c>TryFormat(Span&lt;byte&gt;, PnrFormat, DateOnly, out int)</c>, as the ID types declare it.</summary>
    public delegate bool ByteWriter(Span<byte> destination, PnrFormat format, DateOnly today, out int bytesWritten);

    /// <summary><c>Format(PnrFormat, DateOnly)</c>.</summary>
    public required Func<PnrFormat, DateOnly, string> Text { get; init; }

    /// <summary><c>Format(PnrFormat, TimeProvider)</c>.</summary>
    public required Func<PnrFormat, TimeProvider, string> Clocked { get; init; }

    /// <summary>The character span writer.</summary>
    public required CharWriter WriteChars { get; init; }

    /// <summary>The UTF-8 span writer.</summary>
    public required ByteWriter WriteBytes { get; init; }

    /// <summary>The overloads of a personnummer or samordningsnummer.</summary>
    public static DatedForms Of(PhysicalPersonId id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return new DatedForms { Text = id.Format, Clocked = id.Format, WriteChars = id.TryFormat, WriteBytes = id.TryFormat };
    }

    /// <summary>The overloads of an organisation number.</summary>
    public static DatedForms Of(OrganisationId id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return new DatedForms { Text = id.Format, Clocked = id.Format, WriteChars = id.TryFormat, WriteBytes = id.TryFormat };
    }

    /// <summary>The text <see cref="WriteChars" /> writes.</summary>
    /// <exception cref="InvalidOperationException">The writer reports that the longest form did not fit.</exception>
    public string Chars(PnrFormat format, DateOnly today)
    {
        Span<char> buffer = stackalloc char[LongestForm];
        return WriteChars(buffer, format, today, out var written)
            ? new string(buffer[..written])
            : throw new InvalidOperationException("The buffer holds the longest form.");
    }

    /// <summary>The text of the bytes <see cref="WriteBytes" /> writes.</summary>
    /// <exception cref="InvalidOperationException">The writer reports that the longest form did not fit.</exception>
    public string Utf8(PnrFormat format, DateOnly today)
    {
        Span<byte> buffer = stackalloc byte[LongestForm];
        return WriteBytes(buffer, format, today, out var written)
            ? Encoding.UTF8.GetString(buffer[..written])
            : throw new InvalidOperationException("The buffer holds the longest form.");
    }
}
