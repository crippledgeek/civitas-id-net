using System.Collections.Frozen;
using System.Globalization;
using System.Text;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Tests.Helpers;
using static Civitas.Id.Sweden.Tests.Core.CentenarySeparatorFormattingTests;

namespace Civitas.Id.Sweden.Tests.Core;

/// <summary>
///     What every way of writing a number gives, for every ID type: the text of each format and specifier, the buffer
///     it needs, and what is rejected. The expected texts are slices of published numbers.
/// </summary>
public class FormattingContractTests
{
    private const string FormatParameter = "format";

    /// <summary>Any day from 2014, when the youngest centenarian gets a plus, to 2099, before the modern numbers do.</summary>
    private static readonly DateOnly Today = new(2026, 12, 17);

    private static readonly FrozenDictionary<string, PnrFormat> FormatOfSpecifier = new Dictionary<string, PnrFormat>
    {
        [""] = PnrFormat.LongFormat,
        ["L"] = PnrFormat.LongFormat,
        ["l"] = PnrFormat.LongFormat,
        ["G"] = PnrFormat.LongFormat,
        ["g"] = PnrFormat.LongFormat,
        ["S"] = PnrFormat.ShortFormat,
        ["s"] = PnrFormat.ShortFormat,
        ["LD"] = PnrFormat.LongFormatWithStandardSeparator,
        ["Ld"] = PnrFormat.LongFormatWithStandardSeparator,
        ["ld"] = PnrFormat.LongFormatWithStandardSeparator,
        ["LI"] = PnrFormat.LongFormatWithSeparator,
        ["li"] = PnrFormat.LongFormatWithSeparator,
        ["SD"] = PnrFormat.ShortFormatWithStandardSeparator,
        ["sd"] = PnrFormat.ShortFormatWithStandardSeparator,
        ["SI"] = PnrFormat.ShortFormatWithSeparator,
        ["sI"] = PnrFormat.ShortFormatWithSeparator,
        ["si"] = PnrFormat.ShortFormatWithSeparator
    }.ToFrozenDictionary();

    /// <summary>Whose number is written, with and without a plus where the separator is inferred.</summary>
    public enum Holder
    {
        /// <summary>A personnummer born in 2000.</summary>
        Personnummer,

        /// <summary>A personnummer born in 1890.</summary>
        CentenarianPersonnummer,

        /// <summary>A samordningsnummer born in 2000.</summary>
        Samordningsnummer,

        /// <summary>A samordningsnummer born in 1914.</summary>
        CentenarianSamordningsnummer,

        /// <summary>The organisation number of a sole trader born in 2000.</summary>
        SoleTrader,

        /// <summary>The organisation number of a sole trader born in 1890.</summary>
        CentenarianSoleTrader,

        /// <summary>An aktiebolag's organisation number.</summary>
        LegalPerson
    }

    /// <summary>The specifiers in upper and lower case, and the empty one.</summary>
    public static IEnumerable<string> Specifiers()
    {
        return FormatOfSpecifier.Keys;
    }

    private static Subject SubjectOf(Holder holder)
    {
        return holder switch
        {
            Holder.Personnummer => Person(PersonalId.Parse, OfficialNumbers.Modern, "-"),
            Holder.CentenarianPersonnummer => Person(PersonalId.Parse, OfficialNumbers.Centenarian, "+"),
            Holder.Samordningsnummer => Person(CoordinationId.Parse, OfficialNumbers.ModernSamordningsnummer, "-"),
            Holder.CentenarianSamordningsnummer =>
                Person(CoordinationId.Parse, OfficialNumbers.CentenarianSamordningsnummer, "+"),
            Holder.SoleTrader => Organisation(OfficialNumbers.Modern.Long, "-"),
            Holder.CentenarianSoleTrader => Organisation(OfficialNumbers.Centenarian.Long, "+"),
            Holder.LegalPerson => Organisation(LegalPersonNumbers.Aktiebolag.Digits, "-"),
            _ => throw new ArgumentOutOfRangeException(nameof(holder), holder, null)
        };
    }

    private static Subject Person(Func<string, PhysicalPersonId> parse, OfficialNumber number, string inferred)
    {
        var id = parse(number.Long);
        return new Subject(id, DatedForms.Of(id)) { Long = number.Long, Short = number.Short, Inferred = inferred };
    }

    /// <summary>An organisation number, whose long forms are the short ones.</summary>
    private static Subject Organisation(string number, string inferred)
    {
        var id = OrganisationId.Parse(number);
        var digits = number[^10..];
        return new Subject(id, DatedForms.Of(id)) { Long = digits, Short = digits, Inferred = inferred };
    }

    /// <summary>An ID and the parts of its expected texts.</summary>
    private sealed record Subject(SwedishOfficialId Id, DatedForms Forms)
    {
        public required string Long { get; init; }

        public required string Short { get; init; }

        public required string Inferred { get; init; }

        public string Expected(PnrFormat format)
        {
            return format switch
            {
                PnrFormat.LongFormat => Long,
                PnrFormat.LongFormatWithSeparator => OfficialNumber.Separated(Long, Inferred),
                PnrFormat.LongFormatWithStandardSeparator => OfficialNumber.Separated(Long, "-"),
                PnrFormat.ShortFormat => Short,
                PnrFormat.ShortFormatWithSeparator => OfficialNumber.Separated(Short, Inferred),
                PnrFormat.ShortFormatWithStandardSeparator => OfficialNumber.Separated(Short, "-"),
                _ => throw new ArgumentOutOfRangeException(nameof(format), format, null)
            };
        }
    }

    public class WrittenForms
    {
        [Test]
        [MatrixDataSource]
        public async Task EachFormat_IsWrittenTheSameWayByEveryWriter(
            [Matrix] Holder holder,
            [Matrix] Writer writer,
            [Matrix] PnrFormat format)
        {
            var subject = SubjectOf(holder);

            await Assert.That(WriterOf(subject.Forms, writer)(format, Today)).IsEqualTo(subject.Expected(format));
        }

        [Test]
        [MatrixDataSource]
        public async Task DigitsAlone_AreNotCopied([Matrix] Holder holder)
        {
            var subject = SubjectOf(holder);

            await Assert.That(ReferenceEquals(subject.Id.Format(PnrFormat.LongFormat), subject.Id.LongFormat())).IsTrue();
            await Assert.That(ReferenceEquals(subject.Id.Format(PnrFormat.ShortFormat), subject.Id.LongFormat()))
                .IsEqualTo(subject.Id is OrganisationId);
        }

        [Test]
        [MatrixDataSource]
        public async Task UndefinedFormat_IsRejectedWhateverTheBuffer([Matrix] Holder holder)
        {
            var forms = SubjectOf(holder).Forms;
            Action[] calls =
            [
                () => _ = forms.Text(UndefinedFormat.Value, Today),
                () => _ = forms.WriteChars([], UndefinedFormat.Value, Today, out _),
                () => _ = forms.WriteBytes([], UndefinedFormat.Value, Today, out _)
            ];

            foreach (var call in calls)
            {
                var exception = await Assert.That(call).ThrowsExactly<ArgumentOutOfRangeException>();
                await Assert.That(exception!.ParamName).IsEqualTo(FormatParameter);
                await Assert.That(exception.ActualValue).IsEqualTo(UndefinedFormat.Value);
            }
        }
    }

    public class BufferLengths
    {
        [Test]
        [MatrixDataSource]
        public async Task ABufferOfTheExactLength_IsFilled([Matrix] Holder holder, [Matrix] PnrFormat format)
        {
            var subject = SubjectOf(holder);
            var expected = subject.Expected(format);
            var chars = new char[expected.Length];
            var bytes = new byte[expected.Length];

            await Assert.That(subject.Forms.WriteChars(chars, format, Today, out var charsWritten)).IsTrue();
            await Assert.That(charsWritten).IsEqualTo(expected.Length);
            await Assert.That(new string(chars)).IsEqualTo(expected);
            await Assert.That(subject.Forms.WriteBytes(bytes, format, Today, out var bytesWritten)).IsTrue();
            await Assert.That(bytesWritten).IsEqualTo(expected.Length);
            await Assert.That(Encoding.UTF8.GetString(bytes)).IsEqualTo(expected);
        }

        [Test]
        [MatrixDataSource]
        public async Task ABufferOneShort_IsLeftAlone([Matrix] Holder holder, [Matrix] PnrFormat format)
        {
            var subject = SubjectOf(holder);
            var tooShort = subject.Expected(format).Length - 1;
            var chars = new char[tooShort];
            var bytes = new byte[tooShort];

            await Assert.That(subject.Forms.WriteChars(chars, format, Today, out var charsWritten)).IsFalse();
            await Assert.That(charsWritten).IsEqualTo(0);
            await Assert.That(chars.Any(c => c != '\0')).IsFalse();
            await Assert.That(subject.Forms.WriteBytes(bytes, format, Today, out var bytesWritten)).IsFalse();
            await Assert.That(bytesWritten).IsEqualTo(0);
            await Assert.That(bytes.Any(b => b != 0)).IsFalse();
        }
    }

    public class FormatSpecifiers
    {
        private const int BufferLength = 32; // longer than the longest form, 13 characters

        [Test]
        [MatrixDataSource]
        public async Task EachSpecifier_WritesItsFormat(
            [Matrix] Holder holder,
            [MatrixMethod<FormattingContractTests>(nameof(Specifiers))] string specifier)
        {
            var subject = SubjectOf(holder);
            var expected = subject.Expected(FormatOfSpecifier[specifier]);
            var chars = new char[BufferLength];
            var bytes = new byte[BufferLength];

            await Assert.That(((IFormattable)subject.Id).ToString(specifier, CultureInfo.InvariantCulture))
                .IsEqualTo(expected);
            await Assert.That(((ISpanFormattable)subject.Id)
                .TryFormat(chars, out var charsWritten, specifier, CultureInfo.InvariantCulture)).IsTrue();
            await Assert.That(new string(chars, 0, charsWritten)).IsEqualTo(expected);
            await Assert.That(((IUtf8SpanFormattable)subject.Id)
                .TryFormat(bytes, out var bytesWritten, specifier, CultureInfo.InvariantCulture)).IsTrue();
            await Assert.That(Encoding.UTF8.GetString(bytes, 0, bytesWritten)).IsEqualTo(expected);
        }

        [Test]
        [MatrixDataSource]
        public async Task AnUnknownSpecifier_IsRejected(
            [Matrix] Holder holder,
            [Matrix("X", "D", "LX", "SX", "XD", "LDD", " L")] string specifier)
        {
            var id = SubjectOf(holder).Id;
            Action[] calls =
            [
                () => _ = ((IFormattable)id).ToString(specifier, CultureInfo.InvariantCulture),
                () => _ = ((ISpanFormattable)id).TryFormat([], out _, specifier, CultureInfo.InvariantCulture),
                () => _ = ((IUtf8SpanFormattable)id).TryFormat([], out _, specifier, CultureInfo.InvariantCulture)
            ];

            foreach (var call in calls)
            {
                var exception = await Assert.That(call).ThrowsExactly<FormatException>();
                await Assert.That(exception!.Message).Contains($"'{specifier}'");
            }
        }
    }
}
