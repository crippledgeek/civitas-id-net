# Civitas.Id.Sweden.Json

[![NuGet](https://img.shields.io/nuget/v/Civitas.Id.Sweden.Json.svg)](https://www.nuget.org/packages/Civitas.Id.Sweden.Json)

`System.Text.Json` converters, and a source-generated context, for the Swedish official ID types from
[Civitas.Id.Sweden](https://www.nuget.org/packages/Civitas.Id.Sweden). AOT-clean (no
reflection, no `[Serializable]`).

## Install

```sh
dotnet add package Civitas.Id.Sweden.Json
```

## Usage

Add the converters to your `JsonSerializerOptions`:

```csharp
using System.Text.Json;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Converters;

var options = new JsonSerializerOptions();
CivitasIdSwedenJsonConverters.Add(options.Converters, PnrFormat.LongFormat);

var json = JsonSerializer.Serialize(id, options);            // the number as a string
var back = JsonSerializer.Deserialize<PersonalId>(json, options);
```

This covers `PersonalId`, `CoordinationId`, `OrganisationId` and `SwedishOfficialId`. The same options work for an
`HttpClient` that talks to a server using this library.

### ASP.NET Core

Use [`Civitas.Id.Sweden.AspNetCore`](https://www.nuget.org/packages/Civitas.Id.Sweden.AspNetCore) and call
`AddCivitasIdSwedenAspNetCore()`. It adds the converters for minimal APIs and MVC; set the format with its
`JsonFormat` option.

`AddCivitasIdSwedenJson()` in this package adds no converters. It registers `CivitasIdSwedenJsonOptions` and
validates the format when the host starts.

### Source generation and NativeAOT

Add the converters as above, then chain your own `JsonSerializerContext` for your types. For an ID that is serialized
on its own and not inside one of your types, also chain the library's context:

```csharp
options.TypeInfoResolverChain.Add(CivitasIdSwedenJsonContext.Default);   // using Civitas.Id.Sweden.Json;
```

Never use that context without the converters. It then writes an ID as an object with the birth date and sex, or the
organisation form, and without the number.

## Formats

The format applies to personnummer and samordningsnummer. `OrganisationId` is always written as 10 digits for a legal
person and as the bearer's 12-digit number for a sole trader (Enskild firma).

| `PnrFormat` | Characters | Note |
|---|---|---|
| `LongFormat` (default) | 12 | Reads back as the same person whenever it is read |
| `LongFormatWithSeparator` | 13 | `+` instead of `-` from the calendar year the person turns 100 |
| `LongFormatWithStandardSeparator` | 13 | Always `-` |
| `ShortFormatWithSeparator` | 11 | `+` or `-` marks the century, which is right only in the calendar year it was written. Writing a birth year outside the 200 up to that year throws `JsonException` |

`ShortFormat` and `ShortFormatWithStandardSeparator` are rejected: a person aged 100 or more would read back as
someone born a century later. Prefer a long format unless the receiver needs the short one.

`System.Text.Json` escapes `+` as `\u002B` by default. JSON parsers read it back as `+`; a receiver that compares the
raw text does not.

## Documentation

See the [main repository](https://github.com/crippledgeek/civitas-id-net) for full documentation.
