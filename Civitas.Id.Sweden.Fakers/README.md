# Civitas.Id.Sweden.Fakers

[![NuGet](https://img.shields.io/nuget/v/Civitas.Id.Sweden.Fakers.svg)](https://www.nuget.org/packages/Civitas.Id.Sweden.Fakers)

Algorithmic fakers producing deterministic, valid Swedish official ID numbers for testing.
Companion to [Civitas.Id.Sweden](https://www.nuget.org/packages/Civitas.Id.Sweden).

The default constructor uses `RandomNumberGenerator` (cryptographically secure). Seeded
and caller-injected `Random` overloads exist for deterministic test fixtures only; do not
rely on them for security-sensitive values.

## Install

```sh
dotnet add package Civitas.Id.Sweden.Fakers
```

## Usage

```csharp
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Fakers;
using Civitas.Id.Sweden.Format;

// Default — cryptographically random
PersonalId pnr = PersonalIdFaker.Default.Generate();

// Deterministic — same seed → same output
var faker = PersonalIdFaker.WithSeed(42);
PersonalId reproducible = faker.Generate();

// By gender / age
PersonalId male = faker.GenerateMale();
PersonalId female = faker.GenerateFemale();
PersonalId centenarian = faker.GenerateCentenarian();

// Other ID types
CoordinationId samordning = CoordinationIdFaker.Default.Generate();
OrganisationId org = OrganisationIdFaker.Default.GenerateOrganisationNumber();
OrganisationId aktiebolag = OrganisationIdFaker.Default.Generate(OrganisationNumberSeries.LimitedCompany);
OrganisationId soleTrader = OrganisationIdFaker.Default.GeneratePersonNumber();

// Composite faker — mixed bulk generation
var batch = SwedishOfficialIdFaker.Default.Generate(count: 100);
```

Birth dates before 1800 or after 2099 are not accepted, because the core library accepts no number with one:
`Generate`, `GenerateMale` and `GenerateFemale` for such a date throw `ArgumentOutOfRangeException`, and so does
`GenerateCentenarian` with a clock before 1900 or after 2209.

An organisation number has no date. `OrganisationIdFaker.Generate` with a date therefore gives the number of a sole
trader born on it, as `SwedishOfficialIdFaker.Generate(DateOnly)` does when it draws an organisationsnummer.
Store such a number with `ToRoundTripString()`: `OrganisationId.Parse` does not read its ten digits back.

Generated numbers are valid, so one can be the number of a real person or organisation. Do not publish them or send them
to a live service. Skatteverket publishes personnummer and samordningsnummer that are meant for test environments.

Test data that version 1 generated and you stored can hold a person's number, a sole trader's included, with the
serial 000, about one in five hundred for women. Version 2 rejects those: generate them again.

## Documentation

See the [main repository](https://github.com/crippledgeek/civitas-id-net) for full documentation.
