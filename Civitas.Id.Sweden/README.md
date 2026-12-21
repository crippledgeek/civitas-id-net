# Civitas.Id.Sweden

[![NuGet](https://img.shields.io/nuget/v/Civitas.Id.Sweden.svg)](https://www.nuget.org/packages/Civitas.Id.Sweden)

AOT-native .NET library for parsing, validating, and formatting Swedish official ID numbers
(personnummer, samordningsnummer, organisationsnummer). Zero third-party runtime dependencies.

## Install

```sh
dotnet add package Civitas.Id.Sweden
```

## Usage

```csharp
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;

// Parse and validate
var person = PersonalId.Parse("200001012384");

// Read core facts
DateOnly birth = person.BirthDate;
bool adult = person.IsAdult();

// Format
string long12 = person.LongFormat();              // "200001012384"
string short10 = person.ShortFormat();            // "0001012384"
string short11 = person.Format(PnrFormat.ShortFormatWithSeparator); // "000101-2384"

// TryParse returns false for invalid input
if (PersonalId.TryParse("198113180000", out var maybe))
{
    // ...
}

// Sealed sum type: PersonalId, CoordinationId, OrganisationId all : SwedishOfficialId
var any = SwedishOfficialId.ParseAny("5560160680");  // OrganisationId
```

`System.Text.Json` writes an ID as a string and reads it back with no setup: 12 digits for a person, 10 for a legal
person. See [Civitas.Id.Sweden.Json](https://www.nuget.org/packages/Civitas.Id.Sweden.Json) for the other formats
and for null and invalid values.

## Input

Whitespace around a number is ignored. Input over 100 characters, that whitespace included, is rejected.

A person's number without its century is read against today's date in Sweden, which needs time zone data for
`Europe/Stockholm`. On a host without it, such as a minimal container, `Parse`, `TryParse` and `IsValid` throw
`InvalidOperationException` for such a number. Install the data: on Alpine, `apk add --no-cache tzdata`. A
samordningsnummer with an unknown birth year is the exception: it is read without the date.

Two readings are library policy, because no official source settles them. A person's number without its century and
without a separator is read as if it had a hyphen. From the year a person turns 100, their number without the `+` is
therefore read as that of someone born a century later, or rejected if that birth date is in the future. A `+` in a legal
person's number is read as a hyphen.

## Birth years

A birth year before 1800 or after 2099 is not accepted in a personnummer, a samordningsnummer or a sole trader's
organisation number, whether the century is written out or inferred. This is library policy, not law: SKV 704 and the
KU schema 12.0 give a person's number the centuries 18, 19 and 20.

A number without its century is not accepted when its birth date is after the date it is read on. With its century it is
accepted, because reading it does not involve the current date. Until the birth date, `TryGetAge` returns false and
`PersonalId.GetAge` throws. When the day of birth is unknown, a number without its century is accepted from the first
day of the month.

## Unknown birth dates

A samordningsnummer can lack the day, the month or the year of birth. `KnownBirthDate` has the parts it contains, and
the others are null. Day 60 is an unknown day, and month 00 an unknown month and day. Year 00 with month 00 is an
unknown year, and also what a person born in 1800, 1900 or 2000 has when only the year is known: the two look the same.

With an unknown year, a number without its century is given century 20, which says nothing about when the person was
born. A century that is written out is kept, so store the 12 digits: the short form of a number with century 18 or 19
reads back with century 20. The separator is always a hyphen, and a `+` without a century is not accepted.

## Numbers that are not accepted

A person's number, a sole trader's included, with the serial 000 is not accepted, because it is never issued: the series
is 001 to 999 (SKV 704 and SKV 707). A legal person's number that starts with 0 is not accepted either. That is library
policy: the schema of the employer declaration leaves it out. A legal person's number may
have 000 before its check digit.

## Documentation

See the [main repository](https://github.com/crippledgeek/civitas-id-net) for the full overview,
behavioural rules (Stockholm civil-time anchor, leap-day handling, century inference), and
companion packages (`Civitas.Id.Sweden.Json`, `.DataAnnotations`, `.AspNetCore`, `.Fakers`).
