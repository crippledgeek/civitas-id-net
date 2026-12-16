using System.Globalization;
using System.Text;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Tests.Helpers;

namespace Civitas.Id.Sweden.Tests.Core;

/// <summary>
///     Pins <see cref="IUtf8SpanFormattable"/> + <see cref="IUtf8SpanParsable{T}"/>
///     contracts: UTF-8 bytes round-trip through Parse/TryFormat and produce
///     identical results to the UTF-16 path. Swedish IDs are pure ASCII so
///     UTF-8 == ASCII encoding (1 byte per char).
/// </summary>
public class Utf8RoundTripTests
{
    private static readonly string ValidPersonal = OfficialNumbers.Modern.Long;
    private static readonly string ValidCoordination = OfficialNumbers.ModernSamordningsnummer.Long;
    private static readonly string ValidOrg = LegalPersonNumbers.Aktiebolag.Digits;

    /// <summary>PersonalId UTF-8 parse + format round-trips bit-for-bit.</summary>
    [Test]
    public async Task PersonalId_Utf8RoundTrip_BitForBit()
    {
        var utf8 = Encoding.UTF8.GetBytes(ValidPersonal);
        var ok = PersonalId.TryParse(utf8, CultureInfo.InvariantCulture, out var pid);
        await Assert.That(ok).IsTrue();

        var buffer = new byte[16];
        var fmtOk = pid!.TryFormat(buffer, out var written, "L", CultureInfo.InvariantCulture);
        await Assert.That(fmtOk).IsTrue();
        await Assert.That(Encoding.UTF8.GetString(buffer, 0, written)).IsEqualTo(ValidPersonal);
    }

    /// <summary>CoordinationId UTF-8 parse + format round-trips bit-for-bit.</summary>
    [Test]
    public async Task CoordinationId_Utf8RoundTrip_BitForBit()
    {
        var utf8 = Encoding.UTF8.GetBytes(ValidCoordination);
        var ok = CoordinationId.TryParse(utf8, CultureInfo.InvariantCulture, out var cid);
        await Assert.That(ok).IsTrue();

        var buffer = new byte[16];
        var fmtOk = cid!.TryFormat(buffer, out var written, "L", CultureInfo.InvariantCulture);
        await Assert.That(fmtOk).IsTrue();
        await Assert.That(Encoding.UTF8.GetString(buffer, 0, written)).IsEqualTo(ValidCoordination);
    }

    /// <summary>OrganisationId UTF-8 parse + format round-trips bit-for-bit.</summary>
    [Test]
    public async Task OrganisationId_Utf8RoundTrip_BitForBit()
    {
        var utf8 = Encoding.UTF8.GetBytes(ValidOrg);
        var ok = OrganisationId.TryParse(utf8, CultureInfo.InvariantCulture, out var oid);
        await Assert.That(ok).IsTrue();

        var buffer = new byte[16];
        var fmtOk = oid!.TryFormat(buffer, out var written, "L", CultureInfo.InvariantCulture);
        await Assert.That(fmtOk).IsTrue();
        await Assert.That(Encoding.UTF8.GetString(buffer, 0, written)).IsEqualTo(ValidOrg);
    }

    /// <summary>UTF-8 parse produces semantically identical result to UTF-16 path.</summary>
    [Test]
    public async Task PersonalId_Utf8AndUtf16_PathsAgree()
    {
        var utf8 = Encoding.UTF8.GetBytes(ValidPersonal);
        var utf16Ok = PersonalId.TryParse(ValidPersonal, out var utf16);
        var utf8Ok = PersonalId.TryParse(utf8, CultureInfo.InvariantCulture, out var utf8Parsed);
        await Assert.That(utf16Ok).IsTrue();
        await Assert.That(utf8Ok).IsTrue();
        await Assert.That(utf16).IsEqualTo(utf8Parsed);
    }

    /// <summary>Non-ASCII byte in the input is rejected cleanly.</summary>
    [Test]
    public async Task PersonalId_NonAsciiUtf8_ReturnsFalse()
    {
        // Replace one ASCII byte with a UTF-8 lead byte > 127 → invalid for Swedish ID.
        var utf8 = Encoding.UTF8.GetBytes(ValidPersonal);
        utf8[0] = 0xC3; // start of a 2-byte UTF-8 sequence
        var ok = PersonalId.TryParse(utf8, CultureInfo.InvariantCulture, out var pid);
        await Assert.That(ok).IsFalse();
        await Assert.That(pid).IsNull();
    }

    /// <summary>OrganisationId rejects non-ASCII UTF-8 input cleanly.</summary>
    [Test]
    public async Task OrganisationId_NonAsciiUtf8_ReturnsFalse()
    {
        var utf8 = Encoding.UTF8.GetBytes(ValidOrg);
        utf8[1] = 0xE2; // start of a 3-byte UTF-8 sequence
        var ok = OrganisationId.TryParse(utf8, CultureInfo.InvariantCulture, out var oid);
        await Assert.That(ok).IsFalse();
        await Assert.That(oid).IsNull();
    }

    /// <summary>UTF-8 format into too-small destination returns false + zero bytesWritten.</summary>
    [Test]
    public async Task PersonalId_Utf8TryFormat_TooSmall_ReturnsFalse()
    {
        var pid = PersonalId.Parse(ValidPersonal);
        var buffer = new byte[4];
        var ok = pid.TryFormat(buffer, out var written, "L", CultureInfo.InvariantCulture);
        await Assert.That(ok).IsFalse();
        await Assert.That(written).IsEqualTo(0);
    }

    /// <summary>UTF-8 format with PnrFormat and deterministic today matches the char path.</summary>
    [Test]
    public async Task PersonalId_Utf8TryFormat_DeterministicToday_MatchesCharPath()
    {
        var pid = PersonalId.Parse(ValidPersonal);
        var today = new DateOnly(2030, 6, 1);
        var buffer = new byte[16];
        var ok = pid.TryFormat(buffer, PnrFormat.LongFormatWithStandardSeparator, today, out var written);
        await Assert.That(ok).IsTrue();
        var utf8String = Encoding.UTF8.GetString(buffer, 0, written);
        await Assert.That(utf8String).IsEqualTo(pid.Format(PnrFormat.LongFormatWithStandardSeparator, today));
    }

    /// <summary>UTF-8 Parse (throwing) on invalid input throws InvalidIdNumberException.</summary>
    [Test]
    public async Task PersonalId_Utf8Parse_InvalidInput_Throws()
    {
        var utf8 = "0000000000"u8.ToArray();
        await Assert.That(() => PersonalId.Parse(utf8, CultureInfo.InvariantCulture))
            .Throws<InvalidIdNumberException>();
    }

    // ── CoordinationId empty UTF-8 branches ──
    // SwedishIdParsing.ParseUtf8 rejects them; these reach it through the CoordinationId path.

    /// <summary>CoordinationId.TryParse returns false for an empty UTF-8 span.</summary>
    [Test]
    public async Task CoordinationId_Utf8TryParse_EmptySpan_ReturnsFalse()
    {
        var ok = CoordinationId.TryParse(ReadOnlySpan<byte>.Empty, CultureInfo.InvariantCulture, out var result);
        await Assert.That(ok).IsFalse();
        await Assert.That(result).IsNull();
    }

    /// <summary>CoordinationId.Parse throws InvalidIdNumberException for an empty UTF-8 span.</summary>
    [Test]
    public async Task CoordinationId_Utf8Parse_EmptySpan_ThrowsInvalidIdNumberException()
    {
        var emptyBytes = Array.Empty<byte>();
        await Assert.That(() => CoordinationId.Parse(emptyBytes.AsSpan(), CultureInfo.InvariantCulture))
            .Throws<InvalidIdNumberException>();
    }

    /// <summary>The length limit counts the whitespace around the number.</summary>
    [Test]
    [Arguments(100, true)]
    [Arguments(101, false)]
    public async Task PaddedUtf8_ParsesUpToTheLengthLimit(int length, bool parses)
    {
        var person = Encoding.UTF8.GetBytes(OfficialNumbers.Modern.Long.PadLeft(length));
        var organisation = Encoding.UTF8.GetBytes(LegalPersonNumbers.Aktiebolag.Digits.PadLeft(length));

        await Assert.That(PersonalId.TryParse(person, CultureInfo.InvariantCulture, out _)).IsEqualTo(parses);
        await Assert.That(OrganisationId.TryParse(organisation, CultureInfo.InvariantCulture, out _)).IsEqualTo(parses);

        InvalidIdNumberReason? expected = parses ? null : InvalidIdNumberReason.InvalidLength;
        await Assert.That(Rejections.ReasonOf(() => PersonalId.Parse(person, CultureInfo.InvariantCulture))).IsEqualTo(expected);
        await Assert.That(Rejections.ReasonOf(() => OrganisationId.Parse(organisation, CultureInfo.InvariantCulture)))
            .IsEqualTo(expected);
    }
}
