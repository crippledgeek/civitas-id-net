using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Internal;
using Microsoft.Extensions.Time.Testing;

namespace Civitas.Id.Sweden.Tests.Helpers;

public class DatedFormsTests
{
    private const string WrittenAsText = "text";
    private const string WrittenAsChars = "chars";
    private const string WrittenAsBytes = "bytes";

    private static readonly DateOnly Today = new(GeneratedNumbers.Centenary.Year + CentenarySeparator.CentenaryAge, 1, 1);

    /// <summary>Noon UTC is the same calendar day in Stockholm in every season.</summary>
    private static readonly TimeOnly NoonUtc = new(12, 0);

    /// <summary>A clock at noon UTC on <see cref="Today" />.</summary>
    private static readonly FakeTimeProvider Clock = new(new DateTimeOffset(Today, NoonUtc, TimeSpan.Zero));

    /// <summary>The kinds of number the forms are taken from.</summary>
    public enum Kind
    {
        /// <summary>A personnummer.</summary>
        Personnummer,

        /// <summary>A samordningsnummer.</summary>
        Samordningsnummer,

        /// <summary>A sole trader's organisation number.</summary>
        SoleTrader,

        /// <summary>A legal person's organisation number.</summary>
        LegalPerson
    }

    /// <summary>
    ///     The forms of a number of <paramref name="kind" />, with the number's own <c>Format</c> for a date and for a
    ///     clock, which the forms are checked against across overloads.
    /// </summary>
    private static (DatedForms Forms, Func<PnrFormat, string> OnDate, Func<PnrFormat, string> OnClock) Of(Kind kind)
    {
        switch (kind)
        {
            case Kind.Personnummer:
                var personal = GeneratedNumbers.Person(GeneratedNumbers.Centenary);
                return (DatedForms.Of(personal), format => personal.Format(format, Today),
                    format => personal.Format(format, Clock));
            case Kind.Samordningsnummer:
                var coordination = GeneratedNumbers.CoordinationPerson(GeneratedNumbers.Centenary);
                return (DatedForms.Of(coordination), format => coordination.Format(format, Today),
                    format => coordination.Format(format, Clock));
            case Kind.SoleTrader:
                var soleTrader = GeneratedNumbers.Person(GeneratedNumbers.Centenary).ToOrganisationId();
                return (DatedForms.Of(soleTrader), format => soleTrader.Format(format, Today),
                    format => soleTrader.Format(format, Clock));
            case Kind.LegalPerson:
                var legalPerson = GeneratedNumbers.LegalPerson();
                return (DatedForms.Of(legalPerson), format => legalPerson.Format(format, Today),
                    format => legalPerson.Format(format, Clock));
            default:
                throw new ArgumentOutOfRangeException(nameof(kind), kind, null);
        }
    }

    private static DatedForms Fake(bool fits)
    {
        return new DatedForms
        {
            Text = (_, _) => WrittenAsText,
            Clocked = (_, _) => WrittenAsText,
            WriteChars = (destination, _, _, out written) =>
            {
                WrittenAsChars.CopyTo(destination);
                written = WrittenAsChars.Length;
                return fits;
            },
            WriteBytes = (destination, _, _, out written) =>
            {
                written = System.Text.Encoding.UTF8.GetBytes(WrittenAsBytes, destination);
                return fits;
            }
        };
    }

    [Test]
    [MatrixDataSource]
    public async Task EveryWriter_AgreesWithAnotherOverload([Matrix] Kind kind, [Matrix] PnrFormat format)
    {
        var (forms, onDate, onClock) = Of(kind);

        await UnprintedAssert.AreEqual(forms.Text(format, Today), onClock(format)).ConfigureAwait(false);
        await UnprintedAssert.AreEqual(forms.Clocked(format, Clock), onDate(format)).ConfigureAwait(false);
        await UnprintedAssert.AreEqual(forms.Chars(format, Today), onDate(format)).ConfigureAwait(false);
        await UnprintedAssert.AreEqual(forms.Utf8(format, Today), onDate(format)).ConfigureAwait(false);
    }

    [Test]
    public async Task EachWriter_UsesItsOwnOverload()
    {
        var forms = Fake(fits: true);

        await Assert.That(forms.Chars(PnrFormat.ShortFormatWithSeparator, Today)).IsEqualTo(WrittenAsChars);
        await Assert.That(forms.Utf8(PnrFormat.ShortFormatWithSeparator, Today)).IsEqualTo(WrittenAsBytes);
    }

    [Test]
    public async Task AWriterThatReportsNoRoom_Throws()
    {
        var forms = Fake(fits: false);

        await Assert.That(() => forms.Chars(PnrFormat.ShortFormatWithSeparator, Today))
            .Throws<InvalidOperationException>();
        await Assert.That(() => forms.Utf8(PnrFormat.ShortFormatWithSeparator, Today))
            .Throws<InvalidOperationException>();
    }
}
