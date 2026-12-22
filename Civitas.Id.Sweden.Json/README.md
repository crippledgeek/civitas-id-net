# Civitas.Id.Sweden.Json

[![NuGet](https://img.shields.io/nuget/v/Civitas.Id.Sweden.Json.svg)](https://www.nuget.org/packages/Civitas.Id.Sweden.Json)

`System.Text.Json` options, registration and a source-generated context for the Swedish official ID types from
[Civitas.Id.Sweden](https://www.nuget.org/packages/Civitas.Id.Sweden). AOT-clean (no
reflection, no `[Serializable]`).

The converters themselves are in `Civitas.Id.Sweden`, in the namespace `Civitas.Id.Sweden.Json.Converters`. An app that
only reads and writes IDs as JSON does not need this package.

## Install

```sh
dotnet add package Civitas.Id.Sweden.Json
```

## Usage

An ID is written as a string, with no setup:

```csharp
using System.Text.Json;
using Civitas.Id.Sweden.Core;

var json = JsonSerializer.Serialize(id);                     // the 12-digit number
var back = JsonSerializer.Deserialize<PersonalId>(json);
```

To write persons in another format, add the converters to your `JsonSerializerOptions`:

```csharp
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Converters;

var options = new JsonSerializerOptions();
CivitasIdSwedenJsonConverters.Add(options.Converters, PnrFormat.LongFormatWithSeparator);
```

Both cover `PersonalId`, `CoordinationId`, `PhysicalPersonId`, `OrganisationId` and `SwedishOfficialId`.

- A sole trader's `OrganisationId` written through a `SwedishOfficialId` property reads back as the bearer's
  `PersonalId` or `CoordinationId`.
- A JSON `null` reads as `null`, also for a property that is not nullable. Set `RespectNullableAnnotations` on the
  options to reject it for properties and constructor parameters. Nothing rejects it as an element of a collection,
  and `JsonSerializer` itself accepts it as the whole JSON text, so check those yourself. A property missing from the JSON is also null, unless it is
  `required`.
- Text that is not a valid number throws `InvalidIdNumberException`, not `JsonException`. ASP.NET Core then answers 500
  in a minimal API, unless you use the package below together with `app.UseExceptionHandler()`, or handle the exception
  yourself.
- An ID can be the key of a dictionary. A key is written and read like a value, in the same format, and an invalid
  key throws the same `InvalidIdNumberException`. Two things to know:
  - When anything in the entry of a valid key fails to read, the `JsonException` has the key in its `Path` and its
    message, so the number reaches your logs, and in MVC the keys of `errors`.
  - Two keys that read as one ID, such as two spellings of a number or a sole trader and the bearer in a dictionary
    keyed by `SwedishOfficialId`, keep the last entry read. Set `AllowDuplicateProperties = false` to throw instead;
    that `JsonException` names the key too.

For an `HttpClient` that talks to a web API, start from `new JsonSerializerOptions(JsonSerializerDefaults.Web)`.
With plain options, a property sent as `id` does not match `Id` and stays `null`, with no error.

### ASP.NET Core

Use [`Civitas.Id.Sweden.AspNetCore`](https://www.nuget.org/packages/Civitas.Id.Sweden.AspNetCore) and call
`AddCivitasIdSwedenAspNetCore()`. Set the format for minimal APIs and MVC with its `JsonFormat` option, or with
`PersonnummerFormat` through `AddCivitasIdSwedenJson`. When both are set, `JsonFormat` wins, in either order, but a
`PersonnummerFormat` that JSON cannot write still stops the app.

`AddCivitasIdSwedenJson()` in this package does not change any serializer options. It registers
`CivitasIdSwedenJsonOptions` and validates the format when the host starts.

### Source generation and NativeAOT

A source-generated context of your own writes the IDs in your types as their numbers, with no setup. For another format,
chain the context onto options that have the converters:

```csharp
options.TypeInfoResolverChain.Add(MyContext.Default);
var json = JsonSerializer.Serialize(customer, options);
```

For an ID that is serialized on its own and not inside one of your types, use or chain the library's
`CivitasIdSwedenJsonContext.Default` (`using Civitas.Id.Sweden.Json;`).

## Formats

The format applies to personnummer and samordningsnummer. `OrganisationId` is always written as 10 digits for a legal
person and as the bearer's 12-digit number for a sole trader (Enskild firma).

| `PnrFormat` | Characters | Note |
|---|---|---|
| `LongFormat` (default) | 12 | Reads back as the same person whenever it is read |
| `LongFormatWithSeparator` | 13 | `+` instead of `-` from the calendar year the person turns 100 |
| `LongFormatWithStandardSeparator` | 13 | Always `-` |
| `ShortFormatWithSeparator` | 11 | `+` or `-` marks the century, which is right only in the calendar year it was written. Writing a birth year outside the 200 up to that year, a birth date after the date of writing, or an unknown birth year read with century 18 or 19, throws `JsonException` |

`ShortFormat` and `ShortFormatWithStandardSeparator` cannot be chosen for writing: a person aged 100 or more would read
back as someone born a century later. Prefer a long format unless the receiver needs the short one.

The format does not limit what is read. Every form the library parses is accepted, which has two consequences:

- A 10-digit value is read with a century inferred from the clock, so a person aged 100 or more sent without a `+`
  becomes someone born a century later. Ask senders for 12 digits.
- With `ShortFormatWithSeparator`, a stored person it cannot write makes every response that contains them fail, lists
  included. Reject such birth dates on input, or use a long format.

A `+` may be written as `\u002B`, depending on the `Encoder` of the options and on how ASP.NET Core sends the response.
JSON parsers read both as `+`; a receiver that compares the raw text must handle both.

## Documentation

See the [main repository](https://github.com/crippledgeek/civitas-id-net) for full documentation.
