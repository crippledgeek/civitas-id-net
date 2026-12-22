using BenchmarkDotNet.Attributes;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Fakers;
using Civitas.Id.Sweden.Format;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Benchmarks;

/// <summary>
///     Parse-throughput benchmark for the three sealed ID records.
///     Establishes a baseline before/after the CRTP dedup refactor.
///     Acceptance: Allocated must remain 0 across all three TryParse paths;
///     ns/op delta within ±20% (halt threshold per spec Section 7.3 given
///     dotnet/runtime#79927).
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
    public bool PersonalId_TryParse() => PersonalId.TryParse(Input.Text, out _);

    [Benchmark]
    public bool CoordinationId_TryParse() => CoordinationId.TryParse(Input.Text, out _);

    [Benchmark]
    public bool OrganisationId_TryParse() => OrganisationId.TryParse(Input.Text, out _);
}
