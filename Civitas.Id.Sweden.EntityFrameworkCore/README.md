# Civitas.Id.Sweden.EntityFrameworkCore

EF Core 10 ValueConverters for the [Civitas.Id.Sweden](https://www.nuget.org/packages/Civitas.Id.Sweden) Swedish official-ID types.

## Install

```bash
dotnet add package Civitas.Id.Sweden.EntityFrameworkCore
```

## Wire it once

```csharp
using Civitas.Id.Sweden.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

public sealed class AppDbContext : DbContext
{
    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
        => builder.UseCivitasIdSweden();
}
```

That's it. Now your entities can use the domain types directly:

```csharp
public sealed class Customer
{
    public Guid Id { get; init; }
    public PersonalId TaxpayerId { get; set; } = null!;
    public CoordinationId? OptionalCoordinationId { get; set; }
}

public sealed class Company
{
    public Guid Id { get; init; }
    public OrganisationId OrgId { get; set; } = null!;
}
```

## Storage shape

| Type | DDL (SQL Server) | DDL (Postgres) | DDL (SQLite) | Notes |
|---|---|---|---|---|
| `PersonalId` | `varchar(12) NOT NULL` | `character varying(12) NOT NULL` | `TEXT NOT NULL` | Always 12 digits. |
| `CoordinationId` | `varchar(12) NOT NULL` | `character varying(12) NOT NULL` | `TEXT NOT NULL` | Always 12 digits. |
| `OrganisationId` | `varchar(12) NOT NULL` | `character varying(12) NOT NULL` | `TEXT NOT NULL` | **Variable width: 10 digits for legal-person, 12 for Enskild firma.** Do NOT add `CHECK(LEN = 12)`. |

## LINQ queries

Equality and `IN`-clause queries translate to SQL natively:

```csharp
var id = PersonalId.Parse("189001019802");
var customer = await db.Customers.SingleAsync(c => c.TaxpayerId == id);

var batch = new[] { id1, id2, id3 };
var matches = await db.Customers.Where(c => batch.Contains(c.TaxpayerId)).ToListAsync();
```

Member access on the converted value (`c.TaxpayerId.GetAge(today)`) does NOT translate — EF backlog [#35515](https://github.com/dotnet/efcore/issues/35515). Workaround: denormalise the value to a shadow column at write time.

## Polymorphic `SwedishOfficialId` column

Not supported in v1.0. If your entity has a column that could hold any of the three subtypes (audit log subject, KYC record), store it as a raw `string` and parse on read:

```csharp
public sealed class AuditLog
{
    public Guid Id { get; init; }
    public string SubjectId { get; set; } = null!;  // raw canonical string
}

// Read:
var subject = SwedishOfficialId.ParseAny(log.SubjectId);
```

## Queries on the legal form

An organisation number does not contain the legal form. If you filter by form, read it from a register and store it in a column of its own:

```csharp
public sealed class Company
{
    public Guid Id { get; init; }
    public OrganisationId OrgId { get; set; } = null!;
    public OrganisationForm Form { get; set; }  // from a register, such as SCB's
}
```

## MySQL / MariaDB collation note

With `unicode: false`, the Pomelo MySQL provider may emit `CHARACTER SET ascii` or `latin1`. If your server's default collation is `utf8mb4`, joins between an `OrgId` column and a `utf8mb4` column may raise collation-mismatch errors. Override per-property if needed:

```csharp
modelBuilder.Entity<Company>()
    .Property(c => c.OrgId)
    .UseCollation("utf8mb4_bin");
```

## Migration from existing string columns

If your column already stores the library's canonical form (12-digit for `PersonalId`/`CoordinationId`, 10-digit for legal-person `OrganisationId`, 12-digit for Enskild firma) — no migration needed, except for [values that version 2 no longer reads](#upgrading-from-version-1). Add the converter and the column just starts being parsed/formatted automatically.

If your column stores a different format (hyphenated short, "16"-prefixed 12-digit, etc.) — write a one-off `migrationBuilder.Sql` to normalise before adding the converter.

## Upgrading from version 1

An `OrganisationForm` column that your code filled from `OrganisationId.Form` holds 0 for sole traders, or `None` if it
stores the names. Version 2 reads 0 as `Unspecified`, no form set, and cannot read `None`. Change both to
`FysiskaPersoner`, 10, when version 1 has stopped and before version 2 starts: version 1 takes 10 for a legal person and
cannot read the new name. Every other value was a guess from the first digits: replace it with the form from a register.
The statement is for a column of numbers, and needs organisation numbers in the library's canonical form:

```sql
-- The twelfth character singles out twelve-character values, which a sole trader's number is. The last line leaves out
-- legal persons with the file-format prefix 16, and values that start with SE
UPDATE Company SET Form = 10
WHERE Form = 0 AND SUBSTRING(OrgId, 12, 1) BETWEEN '0' AND '9'
  AND OrgId NOT LIKE '16%' AND OrgId NOT LIKE 'SE%';
```

Version 2 accepts no birth year before 1800 or after 2099. Version 1 read and wrote values that a mistyped century
had put outside those years. Reading such a row now throws `InvalidIdNumberException`, which fails the whole query that the row
is part of. Before upgrading, find and correct those rows. The comparison is between texts of digits, so it needs a
column of canonical values:

```sql
-- PersonalId and CoordinationId
SELECT * FROM Customer WHERE TaxpayerId < '1800' OR TaxpayerId >= '2100';

-- OrganisationId: the twelfth character singles out twelve-character values, and the last line keeps legal
-- persons with the file-format prefix 16, which still read
SELECT * FROM Company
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
SELECT * FROM Company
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

## Corrupted DB row handling

If a stored row contains a malformed Civitas ID string (e.g. from a legacy
data migration, off-path writer, or DB corruption) or one that
[version 2 no longer reads](#upgrading-from-version-1), EF Core's materialiser
will throw `InvalidIdNumberException` (from `Civitas.Id.Sweden.Errors`) when
the property is read.

The exception's `RedactedInput` property masks every character and keeps only
the length, up to 100 — the raw rejected string is never carried in the exception chain. However, callers MUST NOT
log `Exception.ToString()` on EF exceptions that may surface this for paths
touching Civitas ID columns, because the call stack may still leak field
names that imply PII presence. Log structured fields (`ex.GetType().Name`,
`ex.Message`) instead.

## AOT

The core `Civitas.Id.Sweden` library is `IsAotCompatible=true`. This companion package is NOT — EF Core 10's NativeAOT support is documented as experimental upstream. Stable AOT is informally targeted for EF Core 12. We will adopt `IsAotCompatible=true` when EF makes it production-ready.

## Advanced wiring — scaffolded DbContexts

For consumers who can't override `ConfigureConventions` (e.g. scaffolded contexts that regeneration would overwrite), register per-property:

```csharp
modelBuilder.Entity<Customer>()
    .Property(c => c.TaxpayerId)
    .HasConversion(new PersonalIdConverter());
```
