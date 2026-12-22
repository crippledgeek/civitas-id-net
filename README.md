# Civitas.Id.Sweden

A standalone .NET 10 library for validating, parsing, and formatting Swedish official ID numbers:

- **Personnummer** — personal identification numbers
- **Samordningsnummer** — coordination numbers (day component offset by +60)
- **Organisationsnummer** — organisation numbers, with the kind of organisation that the first three digits suggest

Native AOT compatible. Zero third-party runtime dependencies. Strict analyzers enforced (`TreatWarningsAsErrors=true`, `AnalysisMode=All`).

## Packages

| Package | Purpose |
|---|---|
| `Civitas.Id.Sweden` | Core parser/formatter library |
| `Civitas.Id.Sweden.Fakers` | Algorithmic generators for synthetic IDs for test data: valid ones, and invalid ones with a known defect. One can match the number of a real person, or hold enough of it to recover it, so do not publish them. Default constructor uses cryptographically secure RNG; seeded constructors exist for deterministic test fixtures. |

## Streaming consumers

For high-throughput scenarios (parsing millions of IDs from a file, log ingestion, ETL pipelines), Civitas.Id.Sweden
has no async or streaming API of its own, and needs none: parsing is synchronous, so parse each line as it arrives.

```csharp
using Civitas.Id.Sweden.Core;
using Civitas.Id.Time;

// One date for the whole run, in Stockholm civil time (never UTC), so that century inference cannot change
// part-way through the file.
var today = Sweden.Stockholm.Today();

await foreach (var line in File.ReadLinesAsync(path, ct))
{
    if (PersonalId.TryParse(line, today, out var id))
    {
        // downstream work
    }
}
```

This pattern provides:

- **Back pressure**: the next line is read only when the work on the previous one is done.
- **Cancellation**: when `ct` is cancelled, the `await foreach` throws `OperationCanceledException`; handle it where a
  cancelled run is expected, such as on shutdown.
- **Determinism**: an explicit `today` makes century inference the same for every line, and `TryParse` reads no
  clock.
- **No exceptions per row**: a line that is not a personnummer makes `TryParse` return false.
- **AOT cleanliness**: everything used here is AOT-safe.

`Sweden.Stockholm` comes from `Civitas.Id.Time`, which `Civitas.Id.Sweden` depends on. Pass the string itself to
`TryParse`: the `ReadOnlySpan<char>` overload copies the text into a new string. To parse on one task and do slow
downstream work on another, a bounded `Channel<T>` works only when the two run at the same time: start the reader
before the writer can fill the channel.

## Parse overload surface

Each ID type (`PersonalId`, `CoordinationId`, `OrganisationId`) exposes the same parse surface:

| Overload | Clock | Use case |
|---|---|---|
| `Parse(string s)` / `TryParse(string?, out)` | Reads today's date in Stockholm civil time, only for ten-digit input without a century | Live application code |
| `Parse(ReadOnlySpan<char>, IFormatProvider?)` | As `Parse(string s)`: today's Stockholm date, only for ten-digit input without a century (`IFormatProvider` is unused) | `ISpanParsable<T>` contract |
| `Parse(string, IFormatProvider?)` | (same) | `IParsable<T>` contract |
| `Parse(string, TimeProvider)` / `TryParse(string?, TimeProvider, out)` | Reads `tp.GetUtcNow()`, only for ten-digit input without a century; a null `tp` throws at once | Dependency-injected clock; testable via `FakeTimeProvider` |
| `Parse(string, DateOnly today)` / `Parse(ReadOnlySpan<char>, DateOnly today)` / `TryParse(*, DateOnly today, out)` | **No clock read** | Deterministic; data migrations, batch processing, deterministic test fixtures |

All of them, and the UTF-8 overloads, read the same input: whitespace around the number is ignored, and input over 100 characters, that whitespace included, is rejected.

Reading today's date needs time zone data for `Europe/Stockholm`. On a host without it, such as a minimal container, every member that reads the date throws `InvalidOperationException`, `TryParse` and `IsValid` included, so install it: on Alpine, `apk add --no-cache tzdata`.

`OrganisationId` infers no century, so its parse overloads never read a clock: it has no `TimeProvider` overload, and its `DateOnly today` parameter is accepted and ignored.

`SwedishOfficialId.ParseAny` / `TryParseAny` mirror this surface as a composite that dispatches across the three subtypes in resolution order: `PersonalId` → `CoordinationId` → `OrganisationId`.

## License

(See `LICENSE` for details.)
