using System.Text;
using Civitas.Id.Sweden.Internal;

namespace Civitas.Id.Sweden.Tests.Internal;

/// <summary>Long input is cut before it is copied, and stays over the limit.</summary>
public class TextOfTests
{
    private const int FarOverTheLimit = 100_000;

    [Test]
    public async Task LongSpan_IsCutOneCharacterOverTheLimit()
    {
        var text = SwedishIdParsing.TextOf(new string('x', FarOverTheLimit).AsSpan());

        await Assert.That(text.Length).IsEqualTo(SwedishIdParsing.MaxInputLength + 1);
    }

    /// <summary>One, two and three bytes for each character, and four for two. The last is invalid UTF-8.</summary>
    [Test]
    [Arguments(new byte[] { 0x78 })]
    [Arguments(new byte[] { 0xC2, 0xA0 })]
    [Arguments(new byte[] { 0xE3, 0x80, 0x80 })]
    [Arguments(new byte[] { 0xF0, 0x9F, 0x98, 0x80 })]
    [Arguments(new byte[] { 0xF0, 0x9F, 0x98 })]
    public async Task LongUtf8_IsCutAndStaysOverTheLimit(byte[] character)
    {
        byte[] utf8 = [.. Enumerable.Repeat(character, FarOverTheLimit).SelectMany(bytes => bytes)];

        var text = SwedishIdParsing.TextOf(utf8.AsSpan());

        await Assert.That(text.Length).IsGreaterThan(SwedishIdParsing.MaxInputLength);
        await Assert.That(text.Length).IsLessThanOrEqualTo(3 * (SwedishIdParsing.MaxInputLength + 1));
    }

    [Test]
    public async Task InputAtTheLimit_IsKept()
    {
        var text = new string('\u3000', SwedishIdParsing.MaxInputLength);

        await Assert.That(SwedishIdParsing.TextOf(text.AsSpan())).IsEqualTo(text);
        await Assert.That(SwedishIdParsing.TextOf(Encoding.UTF8.GetBytes(text).AsSpan())).IsEqualTo(text);
    }
}
