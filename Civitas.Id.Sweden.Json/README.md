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

This covers `PersonalId`, `CoordinationId`, `OrganisationId` and `SwedishOfficialId`.

- **Do not serialize a property declared as `PhysicalPersonId`.** It has no converter and is written as an object with
  the birth date and sex, without the number. Declare it as `PersonalId`, `CoordinationId` or `SwedishOfficialId`.
- A sole trader's `OrganisationId` written through a `SwedishOfficialId` property reads back as the bearer's
  `PersonalId` or `CoordinationId`.

For an `HttpClient` that talks to a web API, start from `new JsonSerializerOptions(JsonSerializerDefaults.Web)`
instead. With the plain options above, a property sent as `id` does not match `Id` and stays `null`, with no error.

### ASP.NET Core

Use [`Civitas.Id.Sweden.AspNetCore`](https://www.nuget.org/packages/Civitas.Id.Sweden.AspNetCore) and call
`AddCivitasIdSwedenAspNetCore()`. It adds the converters for minimal APIs and MVC; set the format with its
`JsonFormat` option.

`AddCivitasIdSwedenJson()` in this package adds no converters. It registers `CivitasIdSwedenJsonOptions` and
validates the format when the host starts.

### Source generation and NativeAOT

A source-generated context has no converters of its own. Without them, yours or the library's writes an ID as an object
with the birth date and sex, or the organisation form, and **without the number**. There is no error. So do not use
`MyContext.Default.Customer` as it is. Either chain the context onto options that have the converters:

```csharp
options.TypeInfoResolverChain.Add(MyContext.Default);
var json = JsonSerializer.Serialize(customer, options);
```

or put the converters on your context, which then writes `LongFormat`:

```csharp
[JsonSourceGenerationOptions(Converters = [typeof(PersonalIdJsonConverter), typeof(CoordinationIdJsonConverter),
    typeof(OrganisationIdJsonConverter), typeof(SwedishOfficialIdJsonConverter)])]
[JsonSerializable(typeof(Customer))]
internal sealed partial class MyContext : JsonSerializerContext;
```

For an ID that is serialized on its own and not inside one of your types, also chain the library's
`CivitasIdSwedenJsonContext.Default` (`using Civitas.Id.Sweden.Json;`) onto the options with the converters.

## Formats

The format applies to personnummer and samordningsnummer. `OrganisationId` is always written as 10 digits for a legal
person and as the bearer's 12-digit number for a sole trader (Enskild firma).

| `PnrFormat` | Characters | Note |
|---|---|---|
| `LongFormat` (default) | 12 | Reads back as the same person whenever it is read |
| `LongFormatWithSeparator` | 13 | `+` instead of `-` from the calendar year the person turns 100 |
| `LongFormatWithStandardSeparator` | 13 | Always `-` |
| `ShortFormatWithSeparator` | 11 | `+` or `-` marks the century, which is right only in the calendar year it was written. Writing a birth year outside the 200 up to that year throws `JsonException` |

`ShortFormat` and `ShortFormatWithStandardSeparator` cannot be chosen for writing: a person aged 100 or more would read
back as someone born a century later. Prefer a long format unless the receiver needs the short one.

The format does not limit what is read. Every form the library parses is accepted, which has two consequences:

- A 10-digit value is read with a century inferred from the clock, so a person aged 100 or more sent without a `+`
  becomes someone born a century later. Ask senders for 12 digits.
- With `ShortFormatWithSeparator`, a stored person born outside the 200 years makes every response that contains them
  fail, lists included. Reject such birth years on input, or use a long format.

A plain `JsonSerializerOptions` escapes `+` as `\u002B`. JSON parsers read it back as `+`; a receiver that compares the
raw text does not. ASP.NET Core writes `+` as it is, unless you set another `Encoder`.

## Documentation

See the [main repository](https://github.com/crippledgeek/civitas-id-net) for full documentation.
