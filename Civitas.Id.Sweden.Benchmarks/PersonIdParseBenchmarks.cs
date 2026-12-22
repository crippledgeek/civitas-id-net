using BenchmarkDotNet.Attributes;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Fakers;
using Civitas.Id.Sweden.Format;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Benchmarks;

/// <summary>
///     Time and managed allocation of <c>TryParse</c> on the three ID types, for generated personnummer in four forms.
///     Each method returns the parsed ID, so the figures are what a caller that keeps the ID pays.
///     <para>
///         The inputs are personnummer, so <c>CoordinationId</c> measures a rejection on every input, and
///         <c>OrganisationId</c> one on every short form; it accepts the long form as a sole trader's number.
///     </para>
///     <para>
///         Measured 2026-12-22 (ShortRun, BenchmarkDotNet 0.15.8, .NET SDK 10.0.402, runtime 10.0.13, Linux x64):
///         <c>PersonalId</c> allocates 24 B for the long form and 72 B for each short form, <c>OrganisationId</c>
///         80 B for the long form, and every rejection 0 B.
///     </para>
/// </summary>
[PublicAPI]
[MemoryDiagnoser]
[ShortRunJob]
public class PersonIdParseBenchmarks
{
    private const int Seed = 1;

    private static readonly DateOnly Born2000 = new(2000, 1, 1);

    /// <summary>Over a hundred years before any day the benchmark runs, so its short form always has a "+".</summary>
    private static readonly DateOnly Born1890 = new(1890, 1, 1);

    /// <summary>
    ///     Three forms of one generated number, born in 2000, and the "+" form of one born in 1890: both the standard
    ///     sliding-window century inference and the centenarian century inference path.
    /// </summary>
    public static IEnumerable<BenchmarkInput> Inputs()
    {
        var faker = PersonalIdFaker.WithSeed(Seed);
        var modern = faker.Generate(Born2000);
        return
        [
            new BenchmarkInput("Long", modern.Format(PnrFormat.LongFormat)),
            new BenchmarkInput("Short", modern.Format(PnrFormat.ShortFormat)),
            new BenchmarkInput("ShortWithHyphen", modern.Format(PnrFormat.ShortFormatWithSeparator)),
            new BenchmarkInput("ShortWithPlus", faker.Generate(Born1890).Format(PnrFormat.ShortFormatWithSeparator))
        ];
    }

    [ParamsSource(nameof(Inputs))]
    public BenchmarkInput Input { get; set; } = null!;

    [Benchmark(Baseline = true)]
    public PersonalId? PersonalId_TryParse() => PersonalId.TryParse(Input.Text, out var id) ? id : null;

    [Benchmark]
    public CoordinationId? CoordinationId_TryParse() => CoordinationId.TryParse(Input.Text, out var id) ? id : null;

    [Benchmark]
    public OrganisationId? OrganisationId_TryParse() => OrganisationId.TryParse(Input.Text, out var id) ? id : null;
}
