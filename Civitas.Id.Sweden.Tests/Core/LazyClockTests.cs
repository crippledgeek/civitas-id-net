using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Fakers;
using Civitas.Id.Sweden.Fakers.Internal;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Tests.Helpers;
using static Civitas.Id.Sweden.Tests.Core.CentenarySeparatorFormattingTests;

namespace Civitas.Id.Sweden.Tests.Core;

/// <summary>
///     The overloads that take a clock read it only when the answer depends on the date (#26): to infer the century of
///     a ten-digit number, and to write the inferred separator of a number with a birth year. Numbers come from the
///     pinned sets and the Fakers and are never printed; a case is named by what it calls and with what kind of number.
/// </summary>
public class LazyClockTests
{
    private const int NoRead = 0;
    private const int OneRead = 1;
    private const int Seed = 1;
    private const string ClockParameter = "timeProvider";

    /// <summary>One call of an overload that takes a clock, and how often it reads the clock.</summary>
    /// <param name="Name">What is called, with what kind of number.</param>
    /// <param name="Call">The call, given the clock.</param>
    /// <param name="Reads">The reads expected.</param>
    public sealed record ClockUse(string Name, Action<TimeProvider> Call, int Reads)
    {
        /// <summary>The name, so that a number never reaches the test output.</summary>
        public override string ToString()
        {
            return Name;
        }
    }

    /// <summary>Calls the overload with a counting clock and checks the reads.</summary>
    private static async Task AssertReads(ClockUse use)
    {
        var clock = new CountingClock();
        use.Call(clock);
        await Assert.That(clock.Reads).IsEqualTo(use.Reads);
    }

    /// <summary>A row named by <paramref name="name" />.</summary>
    private static TestDataRow<Func<ClockUse>> Row(string name, Action<TimeProvider> call, int reads)
    {
        return new TestDataRow<Func<ClockUse>>(() => new ClockUse(name, call, reads), DisplayName: name);
    }

    private static Action<TimeProvider> TryPersonal(string? text)
    {
        return clock => _ = PersonalId.TryParse(text, clock, out _);
    }

    private static Action<TimeProvider> TryCoordination(string? text)
    {
        return clock => _ = CoordinationId.TryParse(text, clock, out _);
    }

    private static Action<TimeProvider> TryAny(string? text)
    {
        return clock => _ = SwedishOfficialId.TryParseAny(text, clock, out _);
    }

    /// <summary>A ten-digit number like <paramref name="drafts" /> with a wrong check digit, from the Fakers.</summary>
    private static string TenDigitsWithWrongCheckDigit(IReadOnlyList<IdDraft> drafts)
    {
        return DefectCatalog.TenDigitsWithWrongCheckDigit(drafts[0], new Random(Seed).Next).Text;
    }

    public class Parsing
    {
        public static IEnumerable<TestDataRow<Func<ClockUse>>> PersonalIdUses()
        {
            var number = OfficialNumbers.Modern;
            yield return Row("PersonalId.TryParse, long form", TryPersonal(number.Long), NoRead);
            yield return Row("PersonalId.TryParse, null", TryPersonal(null), NoRead);
            yield return Row("PersonalId.TryParse, short samordningsnummer",
                TryPersonal(OfficialNumbers.ModernSamordningsnummer.Short), NoRead);
            yield return Row("PersonalId.Parse, long form", clock => _ = PersonalId.Parse(number.Long, clock), NoRead);
            yield return Row("PersonalId.TryParse, short form", TryPersonal(number.Short), OneRead);
            yield return Row("PersonalId.TryParse, short form with hyphen",
                TryPersonal(number.ShortWithHyphen), OneRead);
            yield return Row("PersonalId.TryParse, short form with plus",
                TryPersonal(OfficialNumbers.Centenarian.ShortWithPlus), OneRead);
            yield return Row("PersonalId.TryParse, short form with wrong check digit",
                TryPersonal(TenDigitsWithWrongCheckDigit(OfficialDrafts.Personnummer)), OneRead);
            yield return Row("PersonalId.Parse, short form",
                clock => _ = PersonalId.Parse(number.Short, clock), OneRead);
        }

        /// <summary>Every defect the Fakers give a personnummer breaks a twelve-digit number or its shape.</summary>
        public static IEnumerable<TestDataRow<Func<ClockUse>>> InvalidUses()
        {
            var faker = PersonalIdFaker.WithSeed(Seed);
            foreach (var defect in faker.SupportedDefects)
            {
                var text = faker.Generate(defect).Text;
                yield return Row($"PersonalId.TryParse, {defect}", TryPersonal(text), NoRead);
                yield return Row($"CoordinationId.TryParse, {defect}", TryCoordination(text), NoRead);
                yield return Row($"SwedishOfficialId.TryParseAny, {defect}", TryAny(text), NoRead);
            }
        }

        public static IEnumerable<TestDataRow<Func<ClockUse>>> CoordinationIdUses()
        {
            var number = OfficialNumbers.ModernSamordningsnummer;
            yield return Row("CoordinationId.TryParse, long form", TryCoordination(number.Long), NoRead);
            yield return Row("CoordinationId.TryParse, null", TryCoordination(null), NoRead);
            yield return Row("CoordinationId.TryParse, short personnummer",
                TryCoordination(OfficialNumbers.Modern.Short), NoRead);
            yield return Row("CoordinationId.Parse, long form",
                clock => _ = CoordinationId.Parse(number.Long, clock), NoRead);
            yield return Row("CoordinationId.TryParse, short form", TryCoordination(number.Short), OneRead);
            yield return Row("CoordinationId.TryParse, short form with wrong check digit",
                TryCoordination(TenDigitsWithWrongCheckDigit(OfficialDrafts.Samordningsnummer)), OneRead);
            yield return Row("CoordinationId.Parse, short form",
                clock => _ = CoordinationId.Parse(number.Short, clock), OneRead);
        }

        /// <summary>
        ///     Each type is tried in turn, and at most one of them can need the date: the day ranges of a personnummer
        ///     and a samordningsnummer do not overlap, and OrganisationId infers no century. The legal-person rows use
        ///     an aktiebolag's number, which has no birth year at all.
        /// </summary>
        public static IEnumerable<TestDataRow<Func<ClockUse>>> AnyUses()
        {
            var person = OfficialNumbers.Modern;
            var coordination = OfficialNumbers.ModernSamordningsnummer;
            var legalPerson = LegalPersonNumbers.Aktiebolag;
            yield return Row("TryParseAny, long personnummer", TryAny(person.Long), NoRead);
            yield return Row("TryParseAny, long samordningsnummer", TryAny(coordination.Long), NoRead);
            yield return Row("TryParseAny, null", TryAny(null), NoRead);
            yield return Row("TryParseAny, aktiebolag", TryAny(legalPerson.Digits), NoRead);
            yield return Row("ParseAny, aktiebolag",
                clock => _ = SwedishOfficialId.ParseAny(legalPerson.Digits, clock), NoRead);
            yield return Row("TryParseAny, short personnummer", TryAny(person.Short), OneRead);
            yield return Row("TryParseAny, short samordningsnummer", TryAny(coordination.Short), OneRead);
            yield return Row("TryParseAny, short form with wrong check digit",
                TryAny(TenDigitsWithWrongCheckDigit(OfficialDrafts.Personnummer)), OneRead);
            yield return Row("ParseAny, short samordningsnummer",
                clock => _ = SwedishOfficialId.ParseAny(coordination.Short, clock), OneRead);
        }

        [Test]
        [MethodDataSource(nameof(PersonalIdUses))]
        [MethodDataSource(nameof(InvalidUses))]
        [MethodDataSource(nameof(CoordinationIdUses))]
        [MethodDataSource(nameof(AnyUses))]
        public async Task Parse_ReadsTheClockOnlyToInferACentury(ClockUse use)
        {
            ArgumentNullException.ThrowIfNull(use);
            await AssertReads(use).ConfigureAwait(false);
        }
    }

    public class Formatting
    {
        private static readonly PnrFormat[] InferredSeparator =
            [PnrFormat.LongFormatWithSeparator, PnrFormat.ShortFormatWithSeparator];

        [Test]
        [MatrixDataSource]
        public async Task Format_ReadsTheClockOnlyForTheInferredSeparatorOfABirthYear(
            [Matrix] Bearer bearer,
            [Matrix] PnrFormat format)
        {
            var clock = new CountingClock();

            _ = FormsOf(bearer).Clocked(format, clock);

            await Assert.That(clock.Reads).IsEqualTo(InferredSeparator.Contains(format) ? OneRead : NoRead);
        }

        [Test]
        [MatrixDataSource]
        public async Task Format_LegalPerson_NeverReadsTheClock([Matrix] PnrFormat format)
        {
            var clock = new CountingClock();

            _ = DatedForms.Of(GeneratedNumbers.LegalPerson()).Clocked(format, clock);

            await Assert.That(clock.Reads).IsEqualTo(NoRead);
        }
    }

    public class NullClock
    {
        private static TestDataRow<Func<Action<TimeProvider>>> Call(string name, Action<TimeProvider> call)
        {
            return new TestDataRow<Func<Action<TimeProvider>>>(() => call, DisplayName: name);
        }

        /// <summary>Every overload that takes a clock, with input that needs no date.</summary>
        public static IEnumerable<TestDataRow<Func<Action<TimeProvider>>>> Overloads()
        {
            var person = OfficialNumbers.Modern;
            var coordination = OfficialNumbers.ModernSamordningsnummer;
            var id = GeneratedNumbers.Person(GeneratedNumbers.TwentiethCentury);
            yield return Call("PersonalId.Parse", clock => _ = PersonalId.Parse(person.Long, clock));
            yield return Call("PersonalId.TryParse", TryPersonal(person.Long));
            yield return Call("PersonalId.TryParse of null", TryPersonal(null));
            yield return Call("CoordinationId.Parse", clock => _ = CoordinationId.Parse(coordination.Long, clock));
            yield return Call("CoordinationId.TryParse", TryCoordination(coordination.Long));
            yield return Call("CoordinationId.TryParse of null", TryCoordination(null));
            yield return Call("SwedishOfficialId.ParseAny",
                clock => _ = SwedishOfficialId.ParseAny(person.Long, clock));
            yield return Call("SwedishOfficialId.TryParseAny", TryAny(person.Long));
            yield return Call("SwedishOfficialId.TryParseAny of null", TryAny(null));
            yield return Call("PhysicalPersonId.Format", clock => _ = id.Format(PnrFormat.LongFormat, clock));
            yield return Call("OrganisationId.Format",
                clock => _ = GeneratedNumbers.LegalPerson().Format(PnrFormat.LongFormat, clock));
            yield return Call("PhysicalPersonId.GetAge", clock => _ = id.GetAge(clock));
            yield return Call("PhysicalPersonId.IsAdult", clock => _ = id.IsAdult(clock));
            yield return Call("PhysicalPersonId.IsChild", clock => _ = id.IsChild(clock));
        }

        [Test]
        [MethodDataSource(nameof(Overloads))]
        public async Task NullClock_ThrowsBeforeAnythingElse(Action<TimeProvider> call)
        {
            var exception = await Assert.That(() => call(null!)).Throws<ArgumentNullException>();
            await Assert.That(exception!.ParamName).IsEqualTo(ClockParameter);
        }
    }
}
