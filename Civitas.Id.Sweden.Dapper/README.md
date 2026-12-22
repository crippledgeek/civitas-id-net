# Civitas.Id.Sweden.Dapper

[![NuGet](https://img.shields.io/nuget/v/Civitas.Id.Sweden.Dapper.svg)](https://www.nuget.org/packages/Civitas.Id.Sweden.Dapper/)
[![Build](https://github.com/crippledgeek/civitas-id-net/actions/workflows/ci.yml/badge.svg)](https://github.com/crippledgeek/civitas-id-net/actions/workflows/ci.yml)
[![License](https://img.shields.io/github/license/crippledgeek/civitas-id-net.svg)](https://github.com/crippledgeek/civitas-id-net/blob/master/LICENSE)

Dapper 2.x TypeHandlers for the [Civitas.Id.Sweden](https://www.nuget.org/packages/Civitas.Id.Sweden/) official ID types: `PersonalId` (personnummer), `CoordinationId` (samordningsnummer), `OrganisationId` (organisationsnummer).

## Why

Typed IDs over raw `string`s give you compile-time safety, parse-on-construction validation, and built-in accessors such as `IsAdult`. This companion package lets your Dapper consumers persist them with a single registration call, eliminating per-property `SqlMapper.AddTypeHandler` wiring across projects.

## Quick start

```csharp
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Dapper;
using Dapper;
using Microsoft.Data.Sqlite;

// 1. Register once at application startup (BEFORE any Dapper query):
CivitasIdSwedenDapperSetup.Register();

// 2. Use Civitas.Id types in your POCOs:
public sealed class Customer
{
    public Guid Id { get; init; }
    public PersonalId TaxpayerId { get; init; } = null!;
}

// 3. Query and command normally:
using var c = new SqliteConnection("Data Source=app.db");
c.Open();

c.Execute("INSERT INTO Customer (Id, TaxpayerId) VALUES (@Id, @TaxpayerId);",
    new Customer { Id = Guid.NewGuid(), TaxpayerId = PersonalId.Parse("189001019802") });

var found = c.QueryFirst<Customer>(
    "SELECT * FROM Customer WHERE TaxpayerId = @id;",
    new { id = PersonalId.Parse("189001019802") });
```

## Installation

```bash
dotnet add package Civitas.Id.Sweden.Dapper
```

## Setup

Call `CivitasIdSwedenDapperSetup.Register()` exactly once at application startup, BEFORE any Dapper query executes.

```csharp
CivitasIdSwedenDapperSetup.Register();
```

**Why the ordering matters.** Dapper caches IL deserializers at first-query time per type ([Dapper issue #885](https://github.com/DapperLib/Dapper/issues/885)). Handlers registered AFTER the first query for an affected type will be silently bypassed by the cached deserializer.

**Threading.** `SqlMapper.AddTypeHandler` was made thread-safe in a Dapper 2.x release ([issue #1815](https://github.com/DapperLib/Dapper/issues/1815) closed via PR #2107), but concurrent startup registration remains a code smell. Call `Register()` from a single thread.

**Sync vs async.** Dapper's `Query<T>` / `QueryAsync<T>` / `Execute` / `ExecuteAsync` all share the same `TypeHandlerCache<T>` lookup path; handlers behave identically for sync and async APIs.

## SQLite + `Guid` primary keys — register a `Guid` handler too

SQLite has no native `uniqueidentifier` type, and Dapper 2.x does NOT ship a built-in `Guid` ↔ `TEXT` coercion. If your entities use `Guid` primary keys against SQLite (a common combination — and the exact setup our integration test suite uses), you must register your own `SqlMapper.TypeHandler<Guid>` alongside our handlers, or `INSERT`/`SELECT` round-trips will fail with type mismatch.

```csharp
public sealed class GuidStringHandler : SqlMapper.TypeHandler<Guid>
{
    public override void SetValue(IDbDataParameter parameter, Guid value)
        => parameter.Value = value.ToString();

    public override Guid Parse(object value)
        => Guid.Parse((string)value);
}

// At startup, alongside Civitas registration:
CivitasIdSwedenDapperSetup.Register();
SqlMapper.AddTypeHandler(new GuidStringHandler());
```

This is unrelated to the Civitas types themselves, but the combination (SQLite + `Guid` PKs + Civitas IDs) is common enough that we surface it here. SQL Server, PostgreSQL, and MySQL all have native `Guid`/`uuid` types and do not need this handler.

## Supported types & SQL mappings

| CLR type | Storage | SQL Server / Postgres / MySQL | SQLite | Width |
|---|---|---|---|---|
| `PersonalId` | 12-digit canonical | `varchar(12)` | `TEXT` | fixed 12 |
| `CoordinationId` | 12-digit canonical (day+60) | `varchar(12)` | `TEXT` | fixed 12 |
| `OrganisationId` (legal) | 10-digit canonical | `varchar(12)` ¹ | `TEXT` | 10 |
| `OrganisationId` (Enskild firma) | 12-digit personnummer/samordningsnummer | `varchar(12)` ¹ | `TEXT` | 12 |

¹ The `OrganisationId` column is **variable-width** — legal-person numbers store as 10 characters; Enskild firma as 12 characters. Use `varchar(12)` to fit both. Do NOT use `varchar(10)`; Enskild firma values would be truncated. Do NOT add a `CHECK(LEN(col) = 12)` constraint; legal-person values are 10 characters.

## DDL recommendations

### SQL Server / Azure SQL

```sql
CREATE TABLE Customer (
    Id           uniqueidentifier PRIMARY KEY,
    TaxpayerId   varchar(12) NOT NULL,
    OrgId        varchar(12) NOT NULL    -- variable-width: 10 (legal) or 12 (Enskild firma)
);
```

The handler sets `DbType.AnsiString` + `Size = 12` on every parameter it writes, a null ID's included. Any null passed to `DynamicParameters.Add`, even one cast to an ID type, reaches no handler and goes untyped; pass `dbType: DbType.AnsiString, size: 12` there. A null ID property of an object passed as parameters, including through `AddDynamicParams`, is typed by the handler. This produces `@p varchar(12)` parameter declarations that index-seek correctly against `varchar` columns. Without this, Dapper's default `nvarchar(MAX)` parameter type causes `CONVERT_IMPLICIT` that defeats the seek (143× more logical reads measured in published benchmarks).

### PostgreSQL

```sql
CREATE TABLE customer (
    id           uuid PRIMARY KEY,
    taxpayer_id  character varying(12) NOT NULL,
    org_id       character varying(12) NOT NULL
);
```

### SQLite

```sql
CREATE TABLE Customer (
    Id           TEXT PRIMARY KEY,
    TaxpayerId   TEXT NOT NULL,
    OrgId        TEXT NOT NULL
);
```

### MySQL / MariaDB

```sql
CREATE TABLE Customer (
    Id          CHAR(36) PRIMARY KEY,
    TaxpayerId  varchar(12) CHARACTER SET ascii NOT NULL,
    OrgId       varchar(12) CHARACTER SET ascii NOT NULL
);
```

`CHARACTER SET ascii` matches the `DbType.AnsiString` parameter we send. Without it, joins between ASCII parameter and `utf8mb4` column can raise collation-mismatch errors.

## Upgrading from version 1

An `OrganisationForm` column that your code filled from `OrganisationId.Form` holds 0 for sole traders, or `None` if it
stores the names. Version 2 reads 0 as `Unspecified`, no form set, and cannot read `None`. Change both to
`FysiskaPersoner`, 10, when version 1 has stopped and before version 2 starts: version 1 takes 10 for a legal person and
cannot read the new name. Every other value was a guess from the first digits: replace it with the form from a register.
The statement is for a column of numbers, and needs organisation numbers in the library's canonical form:

```sql
-- The twelfth character singles out twelve-character values, which a sole trader's number is. The last line leaves out
-- legal persons with the file-format prefix 16, and values that start with SE
UPDATE Customer SET Form = 10
WHERE Form = 0 AND SUBSTRING(OrgId, 12, 1) BETWEEN '0' AND '9'
  AND OrgId NOT LIKE '16%' AND OrgId NOT LIKE 'SE%';
```

Version 2 accepts no birth year before 1800 or after 2099. Version 1 read and wrote values that a mistyped century
had put outside those years. Reading such a row now throws, which fails the whole query that the row is part of; the exception
can contain the stored value, see [Invalid stored values](#invalid-stored-values). Before upgrading, find and correct those rows. The comparison is between texts of digits, so it needs a
column of canonical values:

```sql
-- PersonalId and CoordinationId
SELECT * FROM Customer WHERE TaxpayerId < '1800' OR TaxpayerId >= '2100';

-- OrganisationId: the twelfth character singles out twelve-character values, and the last line keeps legal
-- persons with the file-format prefix 16, which still read
SELECT * FROM Customer
WHERE (OrgId < '1800' OR OrgId >= '2100')
  AND SUBSTRING(OrgId, 12, 1) BETWEEN '0' AND '9'
  AND NOT (SUBSTRING(OrgId, 1, 2) = '16' AND SUBSTRING(OrgId, 5, 2) >= '20');
```

Version 2 also rejects a value that starts with `SE`, which version 1 read. No version of the library wrote one, but
your own code may have. Run this for each ID column, and correct what it finds. Do not just remove `SE` when 12 digits
follow it: that is normally a VAT number, and what is left can read as a different number. Look up the right one.

```sql
SELECT * FROM Customer WHERE TaxpayerId LIKE '%SE%';
```

Version 2 also rejects a person's number, a sole trader's included, with 000 before the check digit, and a legal
person's that starts with 0. Version 1 read both, and `Civitas.Id.Sweden.Fakers` 1.x could generate the first. Look up
the right number, or replace the test data. Like the query for birth years, this needs a column of canonical values: it
misses a number with a separator or whitespace, and a person's without its century.

```sql
-- PersonalId and CoordinationId
SELECT * FROM Customer WHERE TaxpayerId LIKE '________000_';

-- OrganisationId: a sole trader's, then a legal person's without and with the file-format prefix 16
SELECT * FROM Customer
WHERE (OrgId LIKE '________000_' AND SUBSTRING(OrgId, 5, 2) < '20')
   OR OrgId LIKE '0_________'
   OR OrgId LIKE '160_________';
```

Version 2 also rejects a value of more than 100 characters, surrounding whitespace included. Version 1 trimmed it
first. Only a column wider than that can hold one. Run the line for your database for each such ID column:

```sql
-- SQL Server and PostgreSQL. SQL Server's LEN leaves out trailing spaces, and so does PostgreSQL's LENGTH for a
-- character(n) column. These count bytes, so they can also list shorter values, which still read.
SELECT * FROM Customer WHERE DATALENGTH(TaxpayerId) > 100;
SELECT * FROM Customer WHERE OCTET_LENGTH(TaxpayerId) > 100;

-- MySQL and SQLite
SELECT * FROM Customer WHERE CHAR_LENGTH(TaxpayerId) > 100;
SELECT * FROM Customer WHERE LENGTH(TaxpayerId) > 100;
```

Trim the whitespace on both sides and check the result. A fixed-width column pads the value again, so narrow it too, but
only after trimming: narrowing cuts from the end and can cut off the number.

## Invalid stored values

A stored value that is not a valid ID makes the query throw. Which exception you get depends on what you map to:

- **An object with an ID member:** Dapper throws a `DataException` whose message contains the stored value, with the
  library's `InvalidIdNumberException` as its inner exception. A type handler cannot prevent that.
- **The ID type itself**, as in `Query<PersonalId>(...)`: the `InvalidIdNumberException`, without the value.

Dapper does the same for every failure on a column, so the message can also contain a **valid** number: when
`Register()` was not called before the first query, or when the column is not text. The inner exception is then of
another type.

Never log that `DataException`, its message or its `ToString()`. If you do not catch it, the host's logs, the developer
exception page and crash reporters get it. Catch it at the query and throw one without the value:

```csharp
catch (DataException ex)   // using System.Data;
{
    var reason = (ex.InnerException as InvalidIdNumberException)?.Reason;   // using Civitas.Id.Sweden.Errors;
    logger.LogError("Could not read Customer: {Reason}", reason);
    throw new InvalidOperationException("Could not read Customer.");        // without ex: its message has the value
}
```

The advice in the EF Core package's README to log `ex.Message` does not apply here.

For data that may be invalid, map the column to a `string` and call `TryParse`:

```csharp
var raw = connection.Query<string>("SELECT TaxpayerId FROM Customer;");
var invalid = raw.Count(s => !PersonalId.TryParse(s, out _));
```

## Known limitations

### `WHERE col IN @ids` with `IEnumerable<PersonalId>` — handler bypassed

Dapper expands `IN @ids` to `IN (@ids0, @ids1, …)` but DOES NOT call registered `TypeHandler` instances for the expanded elements ([issue #1649](https://github.com/DapperLib/Dapper/issues/1649), open). The provider gets the `PersonalId` object itself as the parameter value. `Microsoft.Data.Sqlite` throws `InvalidOperationException` on it; we have not tested other providers.

**Workaround** — project to `IEnumerable<string>` before passing:

```csharp
// Wrong — handler bypassed, the provider gets the objects:
var ids = new[] { PersonalId.Parse("189001019802"), PersonalId.Parse("189001029819") };
var rows = await connection.QueryAsync<Customer>(
    "SELECT * FROM Customer WHERE TaxpayerId IN @ids;", new { ids });   // throws with Microsoft.Data.Sqlite

// Right — pre-convert to the stored strings:
var ids = personalIdList.Select(id => id.ToRoundTripString()).ToList();
var rows = await connection.QueryAsync<Customer>(
    "SELECT * FROM Customer WHERE TaxpayerId IN @ids;", new { ids });   // works
```

### Polymorphic `SwedishOfficialId` column — not supported

There is no `SwedishOfficialIdHandler` for the abstract base. If your column may hold any of personnummer / samordningsnummer / organisationsnummer (e.g. an audit-log subject column), use a raw `string` column and call `SwedishOfficialId.ParseAny(s)` on read.

### Queries on the legal form

An organisation number does not contain the legal form. If you filter by form, read it from a register, such as SCB's, and store it in a column of its own.

### NativeAOT — not supported

Vanilla Dapper 2.x uses runtime IL generation and reflection that are incompatible with NativeAOT. For AOT scenarios, use [Dapper.AOT](https://www.nuget.org/packages/Dapper.AOT/) (a separate source-generator package). A `Civitas.Id.Sweden.Dapper.Aot` companion is tracked for a future v1.1 release, gated on Dapper.AOT confirming its `TypeHandlerAttribute` source-gen integration.

## Framework support

- **.NET 10** (only target framework; matches the rest of the Civitas.Id.Sweden family).
- **Dapper 2.1** (the minimum is the version in the package's dependency list).

## Feedback

Open issues at [github.com/crippledgeek/civitas-id-net](https://github.com/crippledgeek/civitas-id-net).

## License

MIT. See [LICENSE](https://github.com/crippledgeek/civitas-id-net/blob/master/LICENSE).

## Build & Test

```bash
# From repo root:
dotnet build Civitas.Id.Sweden.Dapper/Civitas.Id.Sweden.Dapper.csproj
dotnet test  Civitas.Id.Sweden.Dapper.Tests/Civitas.Id.Sweden.Dapper.Tests.csproj
```

Test coverage target: ≥ 90% line coverage on the companion package.
