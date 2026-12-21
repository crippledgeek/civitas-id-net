using System.Diagnostics;
using System.Reflection;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Fakers;
using Civitas.Id.Sweden.Fakers.Internal;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Internal;
using Civitas.Id.Sweden.Tests.Helpers;
using NoTimeZoneProbe;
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
    private const int BirthYear = 1981;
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

    /// <summary>The ten digits of a samordningsnummer that lacks a part of the birth date.</summary>
    private static string ShortOf(PartialBirthDate birthDate)
    {
        return GeneratedNumbers.CoordinationPerson(birthDate).ShortFormat();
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
            yield return Row("CoordinationId.TryParse, short form of an unknown year",
                TryCoordination(ShortOf(PartialBirthDate.Unknown)), NoRead);
            yield return Row("CoordinationId.TryParse, short form of an unknown month",
                TryCoordination(ShortOf(PartialBirthDate.OfYear(BirthYear))), OneRead);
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
            yield return Row("TryParseAny, short form of an unknown year",
                TryAny(ShortOf(PartialBirthDate.Unknown)), NoRead);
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
        public async Task Format_UnknownYear_NeverReadsTheClock([Matrix] PnrFormat format)
        {
            var clock = new CountingClock();
            var person = GeneratedNumbers.CoordinationPerson(PartialBirthDate.Unknown);

            _ = DatedForms.Of(person).Clocked(format, clock);
            _ = DatedForms.Of(person.ToOrganisationId()).Clocked(format, clock);

            await Assert.That(clock.Reads).IsEqualTo(NoRead);
        }

        [Test]
        [MatrixDataSource]
        public async Task Format_LegalPerson_NeverReadsTheClock([Matrix] PnrFormat format)
        {
            var clock = new CountingClock();

            _ = DatedForms.Of(GeneratedNumbers.LegalPerson()).Clocked(format, clock);

            await Assert.That(clock.Reads).IsEqualTo(NoRead);
        }

        /// <summary>No public overload takes both a clock and a buffer, so this asks the shared formatter.</summary>
        [Test]
        public async Task TooSmallBuffer_IsRefusedWithoutTheClock()
        {
            var clock = new CountingClock();
            var id = GeneratedNumbers.Person(GeneratedNumbers.Centenary);
            var request = new FormatRequest
            {
                Digits = id.LongFormat(),
                BirthYear = id.BirthDate.Year,
                Format = PnrFormat.LongFormatWithSeparator,
                WrittenOn = ReferenceDate.From(clock)
            };
            var tooShort = id.LongFormat().Length;

            await Assert.That(PnrFormatter.TryWrite(new char[tooShort], request, out _)).IsFalse();
            await Assert.That(PnrFormatter.TryWrite(new byte[tooShort], request, out _)).IsFalse();
            await Assert.That(clock.Reads).IsEqualTo(NoRead);
        }
    }

    /// <summary>
    ///     The entry points without a clock cannot be counted, so the probe runs them in a child process that has no
    ///     time-zone data, where reading the Stockholm date throws <see cref="InvalidOperationException" />.
    /// </summary>
    /// <remarks>
    ///     dotnet/runtime, release/10.0, src/libraries/System.Private.CoreLib/src/System:
    ///     <c>TimeZoneInfo.Unix.NonAndroid.cs</c> <c>GetTimeZoneDirectory</c> reads the tz database from the directory
    ///     in <c>TZDIR</c> when it is set (Unix only), so a directory that does not exist leaves no zone to find; and
    ///     <c>TimeZoneInfo.cs</c> sets <c>Invariant</c> from the switch <c>System.TimeZoneInfo.Invariant</c> or the
    ///     variable <c>DOTNET_SYSTEM_TIMEZONE_INVARIANT</c>, under which <c>TryGetTimeZoneUsingId</c> finds only UTC
    ///     and reports any other id as not found. That lookup is platform-neutral code, so it is a second check that
    ///     does not depend on the tz files.
    /// </remarks>
    public class WithoutTimeZoneData
    {
        private const string ProbeDirectoryKey = "NoTimeZoneProbeDirectory";
        private const string ProbeName = "NoTimeZoneProbe";

        /// <summary>Long enough for a cold start of the probe on a loaded runner.</summary>
        private static readonly TimeSpan ProbeTimeout = TimeSpan.FromMinutes(1);

        /// <summary>How the time-zone data is taken away.</summary>
        public enum Absence
        {
            /// <summary><c>TZDIR</c> names a directory that does not exist.</summary>
            TzDirNonexistent,

            /// <summary><c>DOTNET_SYSTEM_TIMEZONE_INVARIANT=1</c>.</summary>
            InvariantTimeZones
        }

        private static readonly ProbeStep[] Controls =
            [ProbeStep.ParseShortPersonnummer, ProbeStep.ThrowInvalidOperation, ProbeStep.ThrowNotSupported];

        /// <summary>Every step but the controls, without time-zone data in each way.</summary>
        public static IEnumerable<TestDataRow<(string Step, Absence Absence)>> StepsWithoutTheDate()
        {
            return
                from step in Enum.GetValues<ProbeStep>().Except(Controls)
                from absence in Enum.GetValues<Absence>()
                select new TestDataRow<(string, Absence)>((step.ToString(), absence), DisplayName: $"{step}, {absence}");
        }

        [Test]
        [MethodDataSource(nameof(StepsWithoutTheDate))]
        // string, not ProbeStep: it is internal in the shared ProbeContract.cs (CS0051).
        public async Task Step_SucceedsWithoutTimeZoneData(string step, Absence absence)
        {
            var run = await RunAsync(step, absence).ConfigureAwait(false);

            await Assert.That(run.Outcome).IsEqualTo(ProbeOutcome.AsExpected).Because(run.Errors);
        }

        [Test]
        [MatrixDataSource]
        public async Task Control_TenDigitParse_NeedsTheTimeZone([Matrix] Absence absence)
        {
            var run = await RunAsync(nameof(ProbeStep.ParseShortPersonnummer), absence).ConfigureAwait(false);

            await Assert.That(run.Outcome).IsEqualTo(ProbeOutcome.TimeZoneUnavailable).Because(run.Errors);
        }

        [Test]
        public async Task Control_WithTimeZoneData_Parses()
        {
            var run = await RunAsync(nameof(ProbeStep.ParseShortPersonnummer), absence: null).ConfigureAwait(false);

            await Assert.That(run.Outcome).IsEqualTo(ProbeOutcome.AsExpected).Because(run.Errors);
        }

        /// <summary>With the zone found, an exception is Unexpected or Crashed, printed by type name only.</summary>
        [Test]
        [Arguments(nameof(ProbeStep.ThrowInvalidOperation), nameof(ProbeOutcome.Unexpected),
            nameof(InvalidOperationException))]
        [Arguments(nameof(ProbeStep.ThrowNotSupported), nameof(ProbeOutcome.Crashed), nameof(NotSupportedException))]
        // string, not ProbeStep or ProbeOutcome: they are internal in the shared ProbeContract.cs (CS0051).
        public async Task Control_Exception_IsReportedByItsTypeName(string step, string outcome, string typeName)
        {
            var run = await RunAsync(step, absence: null).ConfigureAwait(false);

            await Assert.That(run.Outcome).IsEqualTo(Enum.Parse<ProbeOutcome>(outcome)).Because(run.Errors);
            await Assert.That(run.Errors.Trim()).IsEqualTo(typeName);
        }

        /// <summary>Only a step's own name runs it: not its number, nor a name the contract lacks.</summary>
        [Test]
        [Arguments("0")]
        [Arguments("NoSuchStep")]
        public async Task UnknownStep_RunsNothing(string argument)
        {
            var run = await RunAsync(argument, absence: null).ConfigureAwait(false);

            await Assert.That(run.Outcome).IsEqualTo(ProbeOutcome.UnknownStep).Because(run.Errors);
        }

        /// <summary>
        ///     Runs the probe with <paramref name="argument" />, inheriting neither variable, without time-zone data
        ///     unless <paramref name="absence" /> is null. A probe still running when this returns or throws is killed.
        /// </summary>
        private static async Task<ProbeRun> RunAsync(string argument, Absence? absence)
        {
            if (absence is Absence.TzDirNonexistent && OperatingSystem.IsWindows())
                Skip.Test("TZDIR is read only on Unix.");

            var start = new ProcessStartInfo(ProbePath()) { UseShellExecute = false, RedirectStandardError = true };
            start.ArgumentList.Add(argument);
            foreach (var absent in Enum.GetValues<Absence>())
                start.Environment.Remove(NameOf(absent));
            if (absence is { } way)
            {
                var (name, value) = VariableOf(way);
                start.Environment[name] = value;
            }

            using var process = Process.Start(start) ?? throw new InvalidOperationException("The probe did not start.");
            try
            {
                using var timeout = new CancellationTokenSource(ProbeTimeout);
                var errors = process.StandardError.ReadToEndAsync(timeout.Token);
                await process.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
                return new ProbeRun((ProbeOutcome)process.ExitCode, await errors.ConfigureAwait(false));
            }
            catch (OperationCanceledException exception)
            {
                throw new TimeoutException($"Probe step {argument} did not exit within {ProbeTimeout}.", exception);
            }
            finally
            {
                if (!process.HasExited)
                {
                    process.Kill(entireProcessTree: true);
                    await process.WaitForExitAsync().ConfigureAwait(false);
                }
            }
        }

        /// <summary>The variable that takes the time-zone data away in <paramref name="absence" />.</summary>
        private static string NameOf(Absence absence)
        {
            return absence switch
            {
                Absence.TzDirNonexistent => "TZDIR",
                Absence.InvariantTimeZones => "DOTNET_SYSTEM_TIMEZONE_INVARIANT",
                _ => throw new ArgumentOutOfRangeException(nameof(absence), absence, null)
            };
        }

        /// <summary>That variable with its value: a directory that does not exist, or invariant mode on.</summary>
        private static (string Name, string Value) VariableOf(Absence absence)
        {
            var value = absence is Absence.TzDirNonexistent
                ? Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))
                : "1";
            return (NameOf(absence), value);
        }

        /// <summary>The probe's exit and its standard error, which holds an exception's type name at most.</summary>
        private sealed record ProbeRun(ProbeOutcome Outcome, string Errors);

        private static string ProbePath()
        {
            var directory = typeof(WithoutTimeZoneData).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
                .Single(attribute => attribute.Key == ProbeDirectoryKey).Value;
            // A bare name would make Process.Start search the current directory and PATH for the probe.
            if (string.IsNullOrEmpty(directory) || !Path.IsPathFullyQualified(directory))
                throw new InvalidOperationException("The probe directory is not a full path.");
            return Path.Combine(directory, OperatingSystem.IsWindows() ? ProbeName + ".exe" : ProbeName);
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
            yield return Call("PersonalId.GetAge", clock => _ = id.GetAge(clock));
            yield return Call("PhysicalPersonId.TryGetAge", clock => _ = id.TryGetAge(clock, out _));
            yield return Call("PhysicalPersonId.TryIsAdult", clock => _ = id.TryIsAdult(clock, out _));
            yield return Call("PersonalId.IsAdult", clock => _ = id.IsAdult(clock));
            yield return Call("PersonalId.IsChild", clock => _ = id.IsChild(clock));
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
