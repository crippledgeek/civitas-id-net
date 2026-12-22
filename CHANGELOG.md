# Changelog

All notable changes to `Civitas.Id.Sweden` are documented here.
Format: [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

_When cut, rename this heading to `## [2.0.0] - YYYY-MM-DD` and add a fresh empty
`## [Unreleased]` above it (Keep a Changelog convention)._

### BREAKING CHANGES
- **Civitas.Id.Sweden**: samordningsnummer with unknown birth date parts are accepted by every entry point, also as a
  sole trader's organisation number: day 60 for an unknown day, and month 00 with a day from 60 to 91 for an unknown
  month. Year 00 with month 00 is an unknown year. A person's number of that kind is given century 20 when it has none,
  and the century says nothing about the birth year. Version 1 rejected all of these, with `InvalidFormat`, or
  `UnsupportedIdType` from `SwedishOfficialId.ParseAny`. If your code takes the birth date from the digits of an
  accepted number, use `KnownBirthDate` instead. (#31)
- **Civitas.Id.Sweden**: `BirthDate`, `GetAge`, `IsAdult` and `IsChild` are no longer on `PhysicalPersonId`, the common
  type of `PersonalId` and `CoordinationId`. A samordningsnummer can lack parts of the birth date, and then these
  members have no right answer. `PersonalId` keeps all four. On the other two types, use `TryGetAge`, `TryIsAdult` and
  `KnownBirthDate`, whose `TryGetDate` gives the date when the number has the whole of it. When `TryIsAdult` returns
  false there is no answer, so decide what your code does then: it does not mean that the person is a minor. (#31)
- **Civitas.Id.Sweden**: `PersonalId.GetAge` throws before the birth date, where it was negative:
  `ArgumentOutOfRangeException` for a date that you pass, `InvalidOperationException` for today's date or a clock's.
  A number written with its century can have a birth date in the future, and so can one read against a later date than
  today. `TryGetAge` returns false instead. `IsAdult` is still false then, and `IsChild` true. (#31)
- **Civitas.Id.Sweden**: removed `OrganisationId.Form`, `OrganisationId.NumberType`, the enum `OrganisationNumberType`,
  and `FromOrganisationNumber` and `NumberType` of `OrganisationFormExtensions`. The legal form is not part of an
  organisation number: `Form` guessed it from the first digits, and was often wrong. Every value stored from it is such
  a guess, except `None`, which meant what `IsPersonNumber` means now. Read the form from a register.
  `OrganisationId.Series` gives the kind of organisation that the digits suggest. `OrganisationId.IsPersonNumber`
  replaces `OrganisationId.NumberType`, but false does not mean that the number is not personal data. For a form from a
  register, compare with `OrganisationForm.FysiskaPersoner` instead of reading `NumberType`. (#42)
- **Civitas.Id.Sweden**: `OrganisationForm` now has the codes of SCB's list, which adds `FysiskaPersoner` (10) and
  `Vardepappersfonder` (23). `None` (0), which version 1 gave for every sole trader, is removed, and `FromCode(0)`
  returns null. JSON that holds `"None"` no longer reads. The number 0, in a database or in JSON, still does, but as the
  new `Unspecified`, which means that no form was set. Change it to 10 where the organisation number is a person's, when
  version 1 has stopped and before version 2 starts, because version 1 takes 10 for a legal person. The READMEs of
  `Civitas.Id.Sweden.EntityFrameworkCore` and `Civitas.Id.Sweden.Dapper` have a statement for that. (#42)
- **Civitas.Id.Sweden.Fakers**: removed `OrganisationIdFaker.Generate(OrganisationForm)` and
  `Generate(OrganisationNumberType)`. A number does not contain a form, so none can be asked for. Use
  `Generate(OrganisationNumberSeries)`, `GenerateOrganisationNumber()` or, for a sole trader,
  `GeneratePersonNumber()`. (#42)
- **Civitas.Id.Sweden.Fakers**: renamed `GenerateLegalPerson()` to `GenerateOrganisationNumber()` and
  `GeneratePhysicalPerson()` to `GeneratePersonNumber()`, on `OrganisationIdFaker` and `IOrganisationIdFaker`. (#42)
- **Civitas.Id.Sweden.Fakers**: `OrganisationIdFaker.Generate` with a date generates the number of a sole trader born
  on it, and so throws `ArgumentOutOfRangeException` before 1800 and after 2099. Version 1 took a registration date and
  generated a legal person's number, but such a number has no date. `SwedishOfficialIdFaker.Generate(DateOnly)` changes
  with it. Calls still compile, so check them: handle the result as a person's number, and store it with
  `ToRoundTripString()`, because `OrganisationId.Parse` does not read the ten digits of `LongFormat()` back. For a number
  that is not a person's, call `GenerateOrganisationNumber()`. (#44)
- **Civitas.Id.Sweden.Fakers**: generated organisation numbers start with the digits that the schema of Skatteverket's
  employer declaration allows: 10-39, 50-64, 66, 68 or 70-99, and then 2-9. Version 1 took the first two digits from the
  codes for legal forms, and the third was only 2 or 3. A given seed therefore gives other numbers than in version 1 for
  `OrganisationIdFaker` and `SwedishOfficialIdFaker`, and for every faker that shares a `Random` with one of them. Only
  an `OrganisationIdFaker` used for nothing but `GeneratePersonNumber()` gives what `GeneratePhysicalPerson()` gave,
  apart from the serial 000 (see below). (#44)
- **Civitas.Id.Sweden**: no concrete type outside the library can derive from `SwedishOfficialId` or
  `PhysicalPersonId`. They were documented as closed, but the copy constructor of a record let another assembly derive
  from them, and a `switch` over the library's types then met a type it did not know. `PhysicalPersonId.GenderDigit`,
  which only derived types could read, is no longer visible. (#30)
- **Civitas.Id.Sweden**: a bare `null` or `default` as the second argument of `Parse` or `TryParse` on `PersonalId`,
  `CoordinationId` and `OrganisationId`, as in `Parse(s, null)`, now means no argument: it selects the overload that
  takes a character span and a format provider, which is ignored. On the two person types `null` selected the
  `TimeProvider` overload and threw `ArgumentNullException`, and `default` did not compile. On `OrganisationId`
  `default` selected the overload that takes a date; there `Parse` threw `ArgumentNullException` for a null text, and
  `TryParse` gave the same result as now (#171). A null typed as `TimeProvider` still throws. A null text
  with a bare `null` gives `InvalidIdNumberException`, as an empty text does, because a span cannot tell them apart. An
  object that is both a `TimeProvider` and an `IFormatProvider` must be cast to `TimeProvider`. All this needs C# 13 or
  later, the default for .NET 9 and later; compiled code keeps the overload it was compiled against. (#30)
- **Civitas.Id.Sweden**: a personnummer or a samordningsnummer without its century is no longer accepted when its
  birth date is after the date it is read on: today in Sweden, or the date or clock given. Earlier versions read it as
  a person born later in the same year. The reason is `InvalidDate`, and `UnsupportedIdType` from
  `SwedishOfficialId.ParseAny`, as for any wrong date. Code that passes the first day of a year to `Parse` or
  `TryParse`, because only the year used to matter, must pass the real date. With its century, such a number is
  accepted as before, because reading it does not involve the current date. (#30)
- **Civitas.Id.Sweden**: a personnummer, a samordningsnummer or a sole trader's organisation number with a birth
  year before 1800 or after 2099 is no longer accepted, whether the century is written out or inferred. Every entry
  point, the converters, attributes and endpoints included, rejects it as it rejects any other invalid number. This is
  library policy, not law: SKV 704 and the KU schema 12.0 give a person's number the centuries 18, 19 and 20.
  Legal persons' numbers are unaffected.
  Earlier versions read and wrote such values, so stored ones no longer read: find and correct them before
  upgrading. One such row fails the whole query with `Civitas.Id.Sweden.EntityFrameworkCore` or
  `Civitas.Id.Sweden.Dapper`, whose READMEs have a query that finds them. Dapper's exception message can contain the
  stored value, as that package's README explains. (#30, #50, #109)
- **Civitas.Id.Sweden**: input that starts with `SE` is no longer accepted, for any ID type and by any entry point.
  The laws that define the numbers give them no such prefix. `SE` and 12 digits is a VAT number, and `SE` and 10
  digits an EORI number. This is library policy: no law says what a parser may accept. A few VAT numbers were read as
  a different number, with no error.
  Customs declarations write a private person's personnummer after `SE`: remove the two letters before parsing. An
  EORI number's ten digits are usually, but not always, the organisation number: foreign operators get numbers that
  start with 444 or 502 and can pass the check digit. Do not take an organisation number out of a VAT number: it
  also ends with `01`, and a VAT group's digits are not the number of any member.
  No version of the library wrote `SE`, but if your own code stored such values, they no longer read: find and
  correct them before upgrading. One such row fails the whole query with `Civitas.Id.Sweden.EntityFrameworkCore` or
  `Civitas.Id.Sweden.Dapper`, whose READMEs have a query that finds them. Dapper's exception message can contain the
  stored value. (#30)
- **Civitas.Id.Sweden**: two kinds of number are no longer accepted, by any entry point: a personnummer, a
  samordningsnummer or a sole trader's organisation number with the serial 000, and a legal person's organisation
  number that starts with 0. The reason is `InvalidFormat`. The serial 000 is never issued: SKV 704 and SKV 707 give
  persons the series 001 to 999. Rejecting the leading 0 is library policy: the schema of the employer declaration
  leaves it out. Stored ones no longer read, and one such row fails the whole query with
  `Civitas.Id.Sweden.EntityFrameworkCore` or `Civitas.Id.Sweden.Dapper`, whose READMEs have a query that finds them in
  a column of canonical values. Dapper's exception message can contain the stored value. (#30)
- **Civitas.Id.Sweden.Fakers**: `PersonalIdFaker`, `CoordinationIdFaker`, `OrganisationIdFaker` (for sole traders) and
  `SwedishOfficialIdFaker` no longer generate the serial 000. Version 1 did for about one in five hundred women, so
  test data generated and stored with it can hold numbers that version 2 rejects. This rule changes only those
  numbers for a given seed; organisation numbers change too, see above. (#30)
- **Civitas.Id.Sweden.Fakers**: for a person's birth date before 1800 or after 2099, `Generate`, `GenerateMale` and
  `GenerateFemale` throw `ArgumentOutOfRangeException`, and so does `SwedishOfficialIdFaker.Generate(DateOnly)`,
  whichever type it would draw. `GenerateCentenarian` throws it with a clock before 1900 or after 2209 and, from 1900
  to 1909 and from 2200 to 2209, generates no one born outside those years. This changes no other seeded output.
  (#30, #50)
- **Civitas.Id.Sweden.DataAnnotations**: a value of the wrong type, such as an `int`, now fails the four `Valid*Id`
  attributes with the attribute's error message, as it does for any `ValidationAttribute`, where it gave
  "Type Int32 is not a PersonalId." and its like. (#57)
- **Civitas.Id.Sweden.DataAnnotations**: the four `Valid*Id` attributes now name the field in their default message
  by the context's `DisplayName`, as `ValidationAttribute` does, and the `ValidationResult` carries the context's
  `MemberName` in `MemberNames`. The text changes where the display name differs from the member name: a property
  with `[Display(Name = ...)]` under MVC, minimal APIs or `Validator`, and a `ValidationContext` with no
  `MemberName`, which gave "value" and now gives its display name, by default the type name. Error keys in
  ProblemDetails responses are unchanged. (#57)
- **Civitas.Id.Sweden.Json**: a sole trader's (Enskild firma) `OrganisationId` is now written as the bearer's
  12-digit personnummer or samordningsnummer, by `OrganisationIdJsonConverter` and by
  `SwedishOfficialIdJsonConverter`. The 10-digit form that 1.x wrote, through `OrganisationIdJsonConverter` and the
  `SwedishOfficialId` converters, drops the century: `OrganisationIdJsonConverter` could not read it back, and the
  `SwedishOfficialId` converters read a centenarian's back as another person, born a century later. Legal persons
  are still written in 10 digits. Through `SwedishOfficialIdJsonConverter` a sole trader reads back as the bearer's
  `PersonalId` or `CoordinationId`, since no string can say it was an organisation number as well. A schema, a
  check or a column that allows 10 digits only, such as `varchar(10)`, must now allow 12 for sole traders. (#95)
- **Civitas.Id.Sweden**: `OrganisationIdTypeConverter` and `SwedishOfficialIdTypeConverter` now write a sole
  trader's `OrganisationId` as the bearer's 12-digit number, for the same reason: `OrganisationIdTypeConverter`
  could not read its 10-digit output back, and `SwedishOfficialIdTypeConverter` read a centenarian's back as
  another person. (#95)
- **Civitas.Id.Sweden**, **Civitas.Id.Sweden.Json**: values that 1.x wrote stay as they were. A sole trader's
  `OrganisationId` that version 1.x wrote through a JSON converter or a type converter is 10 digits, and the
  century cannot be recovered from it. `OrganisationIdJsonConverter` and `OrganisationIdTypeConverter` throw on
  such a value. `SwedishOfficialIdJsonConverter` and `SwedishOfficialIdTypeConverter` read it as a
  `PersonalId` or `CoordinationId`, and for a bearer who turns 100 in or before the year the value is read, that is
  another person, born a century later, with no error. Find these values and rewrite them from a source that knows
  the century before upgrading. The EF Core and Dapper packages already stored 12 digits. (#95)
- **Civitas.Id.Sweden**: `System.Text.Json` now writes every ID type as a string with no converter added, and reads one
  from a string. It wrote an object without the number. A converter in the options, or on the property, still decides.
  Before upgrading, look for code that serializes objects holding an ID to a log, a cache or a message without the
  converters: that output now contains the full number.
  The converters moved here from `Civitas.Id.Sweden.Json` and kept their namespace, `Civitas.Id.Sweden.Json.Converters`.
  `OrganisationIdJsonConverter`, the only one of them 1.x had, is forwarded, so compiled code still finds it. Upgrade
  all `Civitas.Id.Sweden.*` packages together. (#113)
- **Civitas.Id.Sweden**: a null ID is now written as a JSON `null`, and a JSON `null` reads as null, as for other
  reference types. The converters threw `ArgumentNullException` and `JsonException`, so an optional ID without a value
  could not be sent. A `null` sent for a property that is not nullable is therefore no longer rejected by the converter:
  set `JsonSerializerOptions.RespectNullableAnnotations` to reject it. Without it, an `[ApiController]` action still
  answers 400, because MVC treats such a property as required, and a minimal API handler gets the null. Nothing rejects
  a null element of a collection, such as `[null]` for a `List<PersonalId>`, and `JsonSerializer` itself accepts a null
  that is the whole JSON text: check those yourself. (#113)
- **Civitas.Id.Sweden.Json**: removed `CivitasIdSwedenJsonOptions.OrganisationIdLongFormat`. No converter read it;
  the form is now always the one above. Remove it from code and configuration. (#95)
- **Civitas.Id.Sweden.Json**: removed `PersonalIdLongFormatJsonConverter`, `PersonalIdShortFormatJsonConverter`,
  `CoordinationIdLongFormatJsonConverter`, `CoordinationIdShortFormatJsonConverter`,
  `SwedishOfficialIdLongFormatJsonConverter` and `SwedishOfficialIdShortFormatJsonConverter`. Use
  `PersonalIdJsonConverter`, `CoordinationIdJsonConverter` and `SwedishOfficialIdJsonConverter`, which take the
  format as a constructor argument. `new PersonalIdJsonConverter()` writes `LongFormat`, as the long-format
  converter did. The short-format converters have no direct replacement, because the new constructors reject
  `ShortFormat` as well. Pass one of the four formats they accept; the next entry names them and what limits
  `ShortFormatWithSeparator`.
  Registration through `AddCivitasIdSwedenJson` and `AddCivitasIdSwedenAspNetCore` needs no change
  unless it set a short format, as the next entry says. (#96, #98)
- **Civitas.Id.Sweden.Json**, **Civitas.Id.Sweden.AspNetCore**: `AddCivitasIdSwedenJson` (option
  `PersonnummerFormat`) and `AddCivitasIdSwedenAspNetCore` (option `JsonFormat`) now reject `PnrFormat.ShortFormat`
  and `PnrFormat.ShortFormatWithStandardSeparator`, as they reject an undefined value. The app fails at start with a
  message that gives the reason. Ten digits with no marker cannot tell a person aged 100 or more from one born a
  century later, so a centenarian read back as someone else, with no error. Version 1.x accepted `ShortFormat`; an
  app that sets it must choose one of the four accepted formats: `LongFormat`, `LongFormatWithSeparator`,
  `LongFormatWithStandardSeparator` or `ShortFormatWithSeparator`. The last marks the century with a `+` or `-`, is
  right only in the year it was written, and cannot write a birth year outside the 200 up to that year, a birth date
  after the date of writing, or an unknown birth year read with century 18 or 19: the converter throws `JsonException`.
  The written value grows from 10 characters to 11 with `ShortFormatWithSeparator`, to 12 with `LongFormat` and to 13
  with `LongFormatWithSeparator` or `LongFormatWithStandardSeparator`, so a column or check sized for 10 must change.
  (#98)
- **Civitas.Id.Sweden.Json**, **Civitas.Id.Sweden.AspNetCore**: `CivitasIdSwedenJsonOptions.PersonnummerFormat` and
  `CivitasIdSwedenAspNetCoreOptions.JsonFormat` no longer carry `[EnumDataType]`. An undefined value now fails with
  one validation failure per options type instead of two, with the message that names the format and the reason
  `CivitasIdSwedenJsonConverters.RejectionReason` gives. Code that reads the attribute from these properties finds
  none.
  `Civitas.Id.Sweden.Json` no longer depends on `Microsoft.Extensions.Options.DataAnnotations`. (#96)
- **Civitas.Id.Sweden**, **Civitas.Id.Sweden.AspNetCore**: `InvalidIdNumberException.Reason`, its message and the
  `reason` member of the 400 response now say what is wrong with the number: the first of `Empty`, `InvalidLength`,
  `InvalidFormat`, `InvalidDate` and `InvalidChecksum`, except that a month or a day that the type never has, such as
  month 13, is found before the serial 000. From `PersonalId`, `CoordinationId` and `OrganisationId` it
  was always `InvalidFormat`. A number of another type has a date that the type cannot have, so a samordningsnummer
  read as a `PersonalId` gives `InvalidDate`. `SwedishOfficialId.ParseAny` still gives `UnsupportedIdType`, except for
  empty input and a wrong length. This does not change what is accepted. Code that compares the reason with
  `InvalidFormat` no longer matches every failure. (#30)
- **Civitas.Id.Sweden**: input over 100 characters, surrounding whitespace included, is no longer accepted by any entry
  point. Strings and spans were trimmed first, whatever their length, while UTF-8 already had the limit, in bytes. A
  stored number with that much whitespace around it, which only a column wider than 100 characters can hold, no longer
  reads: find and trim such values before upgrading. One such row fails the whole query with
  `Civitas.Id.Sweden.EntityFrameworkCore` or `Civitas.Id.Sweden.Dapper`, whose READMEs have a query that finds them.
  UTF-8 input now follows the same rules as text: it accepts every whitespace around the number that text does, such as
  a no-break space, and its limit counts characters. (#30)
- **Civitas.Id.Sweden**, **Civitas.Id.Sweden.AspNetCore**: `InvalidIdNumberException.RedactedInput` masks every
  character and shows only the length. It kept the first two characters and the last four, which for a 10-digit
  number are the birth year, the serial number and the check digit. The `input` member of the 400 response changes
  with it, and a `RedactInput` delegate now receives the masked text. Code and log searches that match on the
  visible characters no longer find them. For input over 100 characters it shows 100. (#106, #30)
- **Civitas.Id.Sweden.AspNetCore**: the app no longer starts if `ProblemDetailsTypeBaseUri` has a query, a fragment,
  whitespace, a character outside ASCII or another that a URI must percent-encode. The library appends `bad-request` or
  `invalid-id-number` to the configured text to form the `type` of its 400 responses, so after a query or a fragment
  the name became part of that, and the other characters gave a `type` that is no valid URI. A base such as
  `https://example.com/#/` worked as a link in 1.x: use a path instead. Percent-encode other characters, and write an
  international host name in its `xn--` form. An empty user name, a bare `@` before the host, is now rejected like any
  other user info. (#91)
- **Civitas.Id.Sweden.AspNetCore**: `ProblemDetailsTypeBaseUri` no longer carries `[Required]`. An empty value, or a
  null set in code, is still rejected, now with one failure instead of two. Code that reads the attribute finds none.
  (#91)
- **Civitas.Id.Sweden.Json**, **Civitas.Id.Sweden.AspNetCore**: a named instance of the packages' options, which an
  app configures and reads itself, is now validated like the default one. (#93)
- **Civitas.Id.Sweden.AspNetCore**: `CivitasIdSwedenAspNetCoreOptions.JsonFormat` is now a `PnrFormat?` that defaults
  to null, also when configuration gives it an empty value. Unset, it leaves the format to `PersonnummerFormat` of
  `AddCivitasIdSwedenJson`, which defaults to `LongFormat` as before. Set, it replaces that format, whatever the order
  of the two calls, and a `PersonnummerFormat` that JSON cannot write still stops the app. In 1.x the later of the two
  calls decided: called before `AddCivitasIdSwedenAspNetCore()`, `AddCivitasIdSwedenJson` set a format that the API
  did not write, with no error; called after, it replaced a `JsonFormat` that the app had set. Code that reads
  `JsonFormat` gets null where it got `LongFormat`. (#126)
- **Civitas.Id.Sweden**: removed `NullableExtensions` (`Map`, `Filter`, `Match` and `Bind` on a nullable reference type,
  in `Civitas.Id.Sweden.Extensions`). Nothing in the library used them, and they have nothing to do with ID numbers.
  Write the expression instead: `x is null ? null : f(x)` for `Map` and `Bind` (or `x?.Member` when `f` reads a
  member), `x is not null && p(x) ? x : null` for `Filter`, and `x is null ? none() : some(x)` for `Match`. (#128)
- **Civitas.Id.Sweden**: removed `InvalidIdNumberReason.UnknownOrganisationForm`, which no parser reported, so code
  that handled it never ran. Delete that case. The other reasons keep their numbers, `UnsupportedIdType` 7 included,
  and 6 is not reused. (#128)

### Added
- **Civitas.Id.Sweden**: `SwedishOfficialId` implements `ISpanFormattable` and `IUtf8SpanFormattable`, and every
  `Format` and `TryFormat` overload, the date and clock ones included, can be called on a `SwedishOfficialId` without
  first finding out which kind of number it is. (#171)
- **Civitas.Id.Sweden**: `ToOrganisationId()` is declared on `PhysicalPersonId`, so it can be called on a person's
  number without first finding out whether it is a personnummer or a samordningsnummer. (#171)
- **Civitas.Id.Sweden**: `SwedishIdTypeConverter<TId>` and `SwedishIdJsonConverter<TId>`, the common base classes of
  the four type converters and of the JSON converters of the five ID types, which now derive from them instead of
  directly from `TypeConverter` and `JsonConverter<T>`. Their constructors are `private protected`, so code outside the
  library and its friend assemblies cannot derive from them. The converters read and write as before. (#32)
- **Civitas.Id.Sweden.EntityFrameworkCore**: `SwedishIdValueConverter<TId>`, the common base class of the three
  value converters, which now derive from it instead of directly from `ValueConverter<TModel, TProvider>`. Its
  constructor is `private protected`, so code outside the package and its friend assemblies cannot derive from it. The
  converters store and read as before. (#32)
- **Civitas.Id.Sweden.Dapper**: `SwedishIdTypeHandler<TId>`, the common base class of the three type handlers, which
  now derive from it instead of directly from `SqlMapper.TypeHandler<T>`. Its constructor is `private protected`, so
  code outside the package and its friend assemblies cannot derive from it. The handlers write and read as before,
  apart from a null ID, which is now typed (see Fixed);
  `Parse` is now declared to return a non-nullable ID, which it always did. (#32)
- **Civitas.Id.Sweden.DataAnnotations**: `SwedishIdValidationAttribute<TId>`, the common base class of the four
  `Valid*Id` attributes, which now derive from it instead of directly from `ValidationAttribute`. Its constructor is
  `private protected`, so code outside the package and its friend assemblies cannot derive from it. The attributes
  accept, reject and word their messages as before, on the same targets. (#32)
- **Civitas.Id.Sweden.Fakers**: `PersonIdFaker<TId>`, the common base class of `PersonalIdFaker` and
  `CoordinationIdFaker`, which now derive from it and keep their constructors, `Default` and `WithSeed`. Its
  constructor is `private protected`, so code outside the package and its friend assemblies cannot derive from it.
  The two fakers have the same public members as before, and a seed gives the same numbers. (#32)
- **Civitas.Id.Sweden**: `PartialBirthDate`, a birth date whose day, month or year may be unknown, and
  `BirthDatePrecision`, which says what is known. An unknown part is null and is never filled in. In JSON it is
  `"1984-07-05"`, `"1984-07"`, `"1984"` or null, through `PartialBirthDateJsonConverter`. `Parse` and `TryParse` read
  the same text, so ASP.NET Core binds it from a route, query or form value. (#31, #142)
- **Civitas.Id.Sweden**: `PhysicalPersonId.KnownBirthDate`, `TryGetAge` and `TryIsAdult`. Both methods take a date, a
  `TimeProvider` or neither, and return whether there is an answer. `TryGetAge` has one when the number has the whole
  birth date, but not before that date. `TryIsAdult` has one when every birth date that the number allows gives the
  same. (#31)
- **Civitas.Id.Sweden**: `OrganisationId.Series`, the kind of organisation that the first three digits suggest:
  `LimitedCompany`, `Partnership`, `CooperativeOrHousing`, `PublicBody` or `Unknown`. It is observed in the open
  registers of Bolagsverket and SCB, not guaranteed. (#42)
- **Civitas.Id.Sweden**: `OrganisationId.IsPersonNumber`, true when the number is a person's personnummer or
  samordningsnummer, as a sole trader's is. False does not mean that the number is not personal data: natural persons
  can hold other organisation numbers too, such as those that start with 302. (#42)
- **Civitas.Id.Sweden.Fakers**: `OrganisationIdFaker.Generate(OrganisationNumberSeries)`, a number that starts with the
  digits of the series. (#42)
- **Civitas.Id.Sweden.Fakers**: `PersonalIdFaker`, `CoordinationIdFaker` and `OrganisationIdFaker` generate invalid
  numbers. `Generate(IdValidity)` returns a `GeneratedId`, which is a `ValidGeneratedId` or an `InvalidGeneratedId`, and
  `Generate(IdDefect)` returns an `InvalidGeneratedId` that breaks that rule and no other. The number is in `Text`, and
  `ToString()` leaves it out. On the two person fakers both take an optional birth date and `IdGender`. (#132)
- **Civitas.Id.Sweden.Fakers**: `CoordinationIdFaker.Generate(PartialBirthDate, IdGender?)`, a samordningsnummer with
  only the known parts of a birth date. (#132)
- **Civitas.Id.Sweden.AspNetCore**: `AddCivitasIdSwedenSchemas` describes `PartialBirthDate`: a string or null, with a
  pattern for its three forms. The schema is written in place, not in `components`, and a property's own
  description and example are kept. A `PartialBirthDate?` that is the whole request body or response still gets
  ASP.NET Core's "null or this schema", of which null matches both. ASP.NET Core can document a route, query,
  header or form value as a plain string without the pattern, depending on how it is bound. (#142)
- **Civitas.Id.Sweden**: `SwedishOfficialId.ToRoundTripString()`, the form to store or send and read back: a
  person's 12 digits, and for an `OrganisationId` the form `OrganisationId.Parse` reads back as an equal value,
  10 digits for a legal person and the bearer's 12 for a sole trader. `SwedishOfficialIdTypeConverter` writes
  it for every value. `OrganisationIdJsonConverter`, `SwedishOfficialIdJsonConverter`, `OrganisationIdTypeConverter`,
  the EF Core `OrganisationIdConverter` and the Dapper `OrganisationIdHandler` write it for an `OrganisationId`.
  `SwedishOfficialIdJsonConverter` writes a person in the format it was given, 12 digits by default. (#95)
- **Civitas.Id.Sweden**: `SwedishOfficialId.MaxRoundTripLength`, 12, the most characters `ToRoundTripString()` returns.
  The EF Core converters and the Dapper handlers size their column and parameter from it. (#171)
- **Civitas.Id.Sweden**: `PhysicalPersonIdJsonConverter`, which reads a personnummer or a samordningsnummer and rejects a
  legal person's number. `AddCivitasIdSwedenSchemas` describes `PhysicalPersonId` too. (#113)
- **Civitas.Id.Sweden**: `CivitasIdSwedenJsonConverters`, a static class with `IsSupported(PnrFormat)`,
  `RejectionReason(PnrFormat)`, which returns null for a supported format and the reason otherwise,
  `RejectionMessage(string, PnrFormat)`, the failure an options rule reports for the option of that name, and
  `Add(IList<JsonConverter>, PnrFormat, TimeProvider?)`, which adds the five converters for a format. (#96, #113, #171)
- **Civitas.Id.Sweden**: `PersonalIdJsonConverter`, `CoordinationIdJsonConverter` and
  `SwedishOfficialIdJsonConverter` take a `PnrFormat` and an optional `TimeProvider`. The formats are `LongFormat`,
  `LongFormatWithSeparator`, `LongFormatWithStandardSeparator` and `ShortFormatWithSeparator`; the constructor
  throws `ArgumentOutOfRangeException` with the reason for any other. Reading accepts every form. The inferred
  separator of `LongFormatWithSeparator` and `ShortFormatWithSeparator` is `+` from the calendar year the person
  turns 100, read from the `TimeProvider` or, without one, the system clock in Stockholm civil time.
  `LongFormatWithStandardSeparator` always writes a hyphen and reads no clock. A separated short form is right only
  in the year it was written: read in a later year, a person who has turned 100 since comes back as someone born a
  century later, so a long format is the safer choice for stored data. A separated short form can express
  only the 200 birth years up to and including the year of writing, 1827 to 2026 in 2026, and the library accepts
  others. Writing a person born outside them or after the date of writing, or one whose unknown birth year was read
  with century 18 or 19, as `ShortFormatWithSeparator` throws `JsonException`, because the text would not read back as
  the same person. The message names the type and the reason, not the number. The long formats write every person.
  Reading still accepts such a number when it has its century, so an app that stores one then fails every time it writes
  JSON that contains it, lists with other people included. With this format, reject such birth dates on input, or use a
  long format. (#96, #98)
- **Civitas.Id.Sweden.Json**, **Civitas.Id.Sweden.AspNetCore**: `PersonnummerFormat` and `JsonFormat` can now be
  `LongFormatWithSeparator`, `LongFormatWithStandardSeparator` and `ShortFormatWithSeparator`, which 1.x refused.
  (#96)
- **Civitas.Id.Sweden.AspNetCore**: the inferred separator written to JSON, and the century and the latest birth date
  accepted of a 10-digit value read from JSON, are decided by the `TimeProvider` registered in the app's services, so
  a test can fix the date. Without one, the system clock in Stockholm civil time decides them. Route and query binding
  do not use the registered `TimeProvider`: a 10-digit value there is always read against the system clock. (#96)

### Fixed
- **Civitas.Id.Sweden.Json**: an ID can be the key of a dictionary. Every ID converter reads and writes a key as it
  does a value, in the format it was given, and rejects an invalid key with the same `InvalidIdNumberException`. The
  serializer threw `NotSupportedException`. When anything in the entry of a valid key fails to read, the
  `JsonException` names the key in its `Path` and message, and two keys that read as one ID keep the last entry
  unless `AllowDuplicateProperties` is false; the README says so. (#154)
- **Civitas.Id.Sweden.Dapper**: a null ID sent as a query parameter now goes as `DbType.AnsiString` of size 12, like
  any other ID. Dapper hands a null to the handler as `DBNull`, which its base class wrote without a type, so the
  database provider chose the parameter's type itself. (#32)
- **Civitas.Id.Sweden.AspNetCore**: `AddCivitasIdSwedenSchemas` gives a list, an array or a dictionary of a described
  type the schema of its elements, written in place. The document said only that the value was an array or an
  object, so a generated client did not know the type of the elements. Schema transformers that an app adds after
  the call see the element; those added before it do not. (#145)
- **Civitas.Id.Sweden.Json**, **Civitas.Id.Sweden.AspNetCore**: calling `AddCivitasIdSwedenJson` or
  `AddCivitasIdSwedenAspNetCore` more than once, or both, registered the options rules again each time, so the
  `OptionsValidationException` repeated each failure. An app that failed to start also reported each failure of the
  ASP.NET Core options twice, even after one call. Each failure is now reported once. (#93)
- **Civitas.Id.Sweden.AspNetCore**: a second `AddCivitasIdSwedenAspNetCore` call no longer overrides a
  `PersonnummerFormat` the app set on the Json options after the first. (#93)
- **Civitas.Id.Sweden.Json**, **Civitas.Id.Sweden.AspNetCore**: the overloads that take an `IConfiguration` no longer
  use reflection, so a trimmed or Native AOT app can call them without a warning. Their documentation told the app to
  set `EnableConfigurationBindingGenerator`, which had no effect on them. In configuration, a `null` for
  `ProblemDetailsTypeBaseUri` and an empty text for `JsonFormat` or `PersonnummerFormat` now keep the default, where
  they stopped the app from starting. (#93)
- **Civitas.Id.Sweden.Json**, **Civitas.Id.Sweden.AspNetCore**: a value JSON writes no longer reads a person aged 100
  or more back as someone born a century later: a long format never does, and a separated short form does not in the
  year it was written. JSON no longer writes the short form without a separator, which caused it: registration
  refuses it when the app starts and the converters refuse it in their constructors. Every format that remains writes
  the century, or a separator that marks it in the year of writing; where the separator cannot mark it, because the
  birth year is not among the 200 up to the year of writing, the birth date is after the date of writing, or the
  birth year is unknown and was read with century 18 or 19, the converter throws `JsonException` instead of writing a
  number that does not read back as the same person. Values that 1.x wrote, and 10-digit input, are covered under
  BREAKING CHANGES and Added. (#98)
- **Civitas.Id.Sweden**: an ID no longer loses its number in JSON when the converters are missing. It was then written
  as an object with the birth date and sex, or the organisation form, with no error. This happened with plain
  `JsonSerializer`, with `CivitasIdSwedenJsonContext` or a context of your own, and always for a property declared as
  `PhysicalPersonId`. The READMEs told manual and client setups to add only the context. Check JSON you stored that
  way: the number is not in it. (#97, #113)
- **Civitas.Id.Sweden.AspNetCore**: the OpenAPI pattern for `OrganisationId` allowed 10 digits only, so it
  rejected the 12-digit number the JSON converter writes for a sole trader, and input with a separator or the
  "16" prefix, which the parser accepts. It now allows 10 or 12 digits with an optional separator. (#95)
- **Civitas.Id.Sweden.AspNetCore**: the OpenAPI patterns of all ID types now describe the structure the parser accepts.
  Those for `PersonalId` and `CoordinationId` allowed 11 digits, and that for `SwedishOfficialId` any number of digits
  from 10 to 16. They also used `\d`, which matches digits of other scripts in some languages. Surrounding whitespace,
  which the parser trims, is left out on purpose. Regenerate clients that validate against the pattern. (#99)
- **Civitas.Id.Sweden**: the inferred separator of `PnrFormat.LongFormatWithSeparator` and
  `PnrFormat.ShortFormatWithSeparator` (`"LI"`, `"SI"`) is now `+` from 1 January of the year the person turns 100,
  for personnummer, samordningsnummer and a sole trader's organisation number: as folkbokföringslag (1991:481) 18 §
  says for personnummer ("det år en person fyller 100 år"), and as Skatteverket applies to samordningsnummer
  (Teknisk beskrivning CRS, edition 1.1, 8.2.1). It switched on the 100th birthday, so from 1 January until the day
  before, the short form read back as a person born 100 years later. (#25)

- **Civitas.Id.Sweden**: parsing a number that carries its century no longer reads the clock or needs the
  `Europe/Stockholm` time zone; only a ten-digit number, whose century is inferred, reads today's date. The overloads
  that take a `TimeProvider` still reject null at once. (#26)

- **Civitas.Id.Sweden**: formatting without an inferred separator no longer reads the clock or needs the
  `Europe/Stockholm` time zone. Only the inferred separator of a number with a birth year reads today's date; a legal
  person's inferred separator, always `-`, reads none. The overloads that take a `TimeProvider` still reject null at
  once. (#26)

- **Civitas.Id.Sweden**, **Civitas.Id.Time**: the public members that read today's date no longer carry JetBrains
  `[Pure]`, which told Rider and ReSharper their result depends only on their arguments. They are the `Parse`,
  `TryParse` and `IsValid` overloads of `PersonalId` and `CoordinationId`, and the `ParseAny`, `TryParseAny` and
  `IsValid` overloads of `SwedishOfficialId`, that take no date; `GetAge`, `IsAdult`, `IsChild` and `Format` with a
  `TimeProvider`; `ToString(string?, IFormatProvider?)`; and `CivilClock.Today`. The overloads that take a `DateOnly`
  keep it, and so does `OrganisationId` parsing, which never reads the clock. The library never reads the attribute,
  so its behaviour does not change, only what the IDE infers. (#65)

- **Civitas.Id.Sweden**: a number with the year 0000, and a ten-digit number read on a date in one of the first
  centuries, made `TryParse`, `IsValid` and `Parse` throw `ArgumentOutOfRangeException`. They are now rejected
  as any invalid number. (#50)

- **Civitas.Id.Sweden.AspNetCore**: the OpenAPI example of `CoordinationId` was not a valid number. The
  examples of the person ID types are now numbers from Skatteverket's published test sets. (#23)

- **Civitas.Id.Sweden**: the README example called `ShortFormat` with a format, which does not compile, and
  now calls `Format`. Its valid numbers are from published test data. (#23)

- **Civitas.Id.Sweden.DataAnnotations**: `IsValid(object)` on `ValidPersonalIdAttribute`,
  `ValidCoordinationIdAttribute`, `ValidOrganisationIdAttribute` and `ValidSwedishOfficialIdAttribute` threw
  `ArgumentNullException` for any non-null value, because `ValidationAttribute` calls the context overload with no
  context. It now returns the verdict. Failures with a context are as described under BREAKING CHANGES. (#54)

- **Civitas.Id.Sweden.DataAnnotations**: the four `Valid*Id` attributes ignored `ErrorMessage`,
  `ErrorMessageResourceName` and `ErrorMessageResourceType`, because each overrode `FormatErrorMessage` with a
  fixed text. They now honour them like any `ValidationAttribute`, with `{0}` for the field name. Without one, the
  default text is used. (#57)

- **Civitas.Id.Sweden.AspNetCore**: a malformed value for a typed ID parameter now gives the
  documented 400 in Development too with `UseExceptionHandler()`, where ASP.NET Core answered 500. (#41)

- **Civitas.Id.Sweden.AspNetCore**: the app's and the library's `CustomizeProblemDetails` no longer
  replace each other; both run, the app's last. Apps that registered theirs after the library now
  get the library's `type` on 400 responses, unless they set one. (#43)

- **Civitas.Id.Sweden.AspNetCore**: `CustomizeProblemDetails` also runs on the body written for an
  `InvalidIdNumberException` when no `IProblemDetailsWriter` claims the response, and its context
  now carries the exception. That body is now the same JSON as on the normal path, including
  `instance`, members of derived types, the JSON form of extension values, and null handling; an
  empty `status` is filled in. Errors from the customization and from serializing its result
  surface; the startup check covers `ProblemDetails` itself only. The fallback log events
  (Warning 2, Debug 3) are removed. (#43)

### Changed
- **Civitas.Id.Sweden.AspNetCore**: with `AddCivitasIdSwedenAspNetCore()`, a
  `BadHttpRequestException` that reaches `UseExceptionHandler()` answers with its own status instead
  of 500, on every endpoint and in every environment. An app's own `StatusCodeSelector`,
  `ExceptionHandler` or `ExceptionHandlingPath`, and settings passed to `UseExceptionHandler(...)`,
  are kept. An `IExceptionHandler` service starts from the exception's status instead of 500. (#41)
- **Civitas.Id.Sweden** (internal — no public API or behavior change): `SwedenClock`
  time-zone resolution was refactored to an injectable probe seam to make the fallback
  branches testable. The resolved zone (`Europe/Stockholm`), the probe order, and the
  `InvalidOperationException` message are byte-for-byte unchanged. (#7)
- **Civitas.Id.Sweden.Json**, **Civitas.Id.Sweden.EntityFrameworkCore**,
  **Civitas.Id.Sweden.Dapper**: the minimum versions of their dependencies are raised and now
  fixed in the build. The Microsoft.Extensions packages (Json) and Microsoft.EntityFrameworkCore
  go from 10.0.9 in 1.0.0 to 10.0.15, and Dapper from 2.1.79 to 2.1.100.
  `Civitas.Id.Sweden.AspNetCore` gets the Json minimums through Json. A project that pins one of
  these dependencies below the new minimum gets NU1605 on upgrade. Before, the build floated on
  `10.0.*` and `2.1.*`, so each minimum was the newest patch on the day of the build. (#29)

### Security
- **Civitas.Id.Sweden.AspNetCore**: the minimum `Microsoft.AspNetCore.OpenApi` is now 10.0.11,
  which brings Microsoft.OpenApi 2.7.5 and clears GHSA-v5pm-xwqc-g5wc. (#22)
- **Civitas.Id.Sweden.AspNetCore**: when MVC cannot bind a route, query, form or header value to an ID type or a
  `PartialBirthDate`, the 400 response no longer repeats the value. The message is ASP.NET Core's
  "The supplied value is invalid." instead of "The value '...' is not valid.", each followed by "for" and the name where
  MVC has a display or property name. Other types keep theirs. `AddCivitasIdSwedenAspNetCore` sets this up. An app
  that set its own wording with `SetNonPropertyAttemptedValueIsInvalidAccessor` or
  `SetAttemptedValueIsInvalidAccessor` now gets, for those types, the wording set with
  `SetNonPropertyUnknownValueIsInvalidAccessor` or `SetUnknownValueIsInvalidAccessor`. (#108)

## [1.0.0] - 2026-06-21

Initial v1.0.0 release. Highlights:

- **Civitas.Id.Sweden**: AOT-clean core parsing + validation + formatting for personnummer,
  samordningsnummer, organisationsnummer.
- **Civitas.Id.Sweden.Fakers**: deterministic algorithmic fakers (cryptographically secure
  default; seeded overload for deterministic test fixtures).
- **Civitas.Id.Sweden.Json**: System.Text.Json source-gen converters.
- **Civitas.Id.Sweden.DataAnnotations**: ValidationAttribute family for string DTOs.
- **Civitas.Id.Sweden.AspNetCore**: ASP.NET Core 10 integration — `IExceptionHandler`,
  `ProblemDetails`, OpenAPI schema transformer, dual `Http.Json` + `Mvc.Json` bridge.

See the per-package README on NuGet for usage. See
`docs/superpowers/specs/2026-05-18-aspnetcore-audit-remediation-design.md` for the audit-
remediation design that drove the AspNetCore package's final shape.

### Added
- `Civitas.Id.Sweden.Dapper` companion package: Dapper 2.x `TypeHandler<T>` implementations for `PersonalId`, `CoordinationId`, `OrganisationId` with one-call registration via `CivitasIdSwedenDapperSetup.Register()`. Storage is `varchar(12)` ASCII (legal-person organisations: 10 characters; Enskild firma: 12 characters with lossless century-preserving Encode). Sets `DbType.AnsiString` + `Size = 12` in `SetValue` to enable SQL Server index seeks. SQLite-validated round-trip including the Enskild firma regression guard. Known limitation: Dapper `IN @ids` expansion bypasses TypeHandlers ([Dapper #1649](https://github.com/DapperLib/Dapper/issues/1649)) — README documents the canonical workaround.
- New companion package `Civitas.Id.Sweden.EntityFrameworkCore` — EF Core 10 `ValueConverter`s for `PersonalId`, `CoordinationId`, `OrganisationId`, plus a one-line `UseCivitasIdSweden()` extension on `ModelConfigurationBuilder`. Single-column storage (`varchar(12)` for all three; `OrganisationId` column is variable-width 10/12 chars to support Enskild firma 12-digit canonical roundtrip via `ToPhysicalPersonId()?.LongFormat() ?? LongFormat()`). Polymorphic `SwedishOfficialId` mapping is not in v1.0 — documented as a README pattern using a raw `string` column. Targets `net10.0`. `IsAotCompatible` deliberately omitted while EF Core 10's NativeAOT remains experimental upstream.
- New companion package `Civitas.Id.Sweden.AspNetCore` — full ASP.NET Core 10 integration:
  - `AddCivitasIdSwedenAspNetCore` extension methods (3 overloads: no-arg, `Action<TOptions>`, `IConfiguration`) following the canonical .NET 10 Options pattern (`AddOptions<T>().Configure/Bind().Validate().ValidateOnStart()` + `TryAddEnumerable` for idempotency).
  - `CivitasIdSwedenAspNetCoreOptions` (sealed, mutable properties) + source-generated `[OptionsValidator]` validator; `JsonFormat` propagates into `CivitasIdSwedenJsonOptions.PersonnummerFormat` via DI-aware cross-options bridge.
  - `InvalidIdNumberExceptionHandler` — `IExceptionHandler` translating `InvalidIdNumberException` into RFC 9457 `ProblemDetails` 400 responses with caller-overridable PII redaction (defaults to the exception's built-in `RedactedInput`).
  - `SwedishIdSchemaTransformer` — `IOpenApiSchemaTransformer` augmenting component schemas for `PersonalId`/`CoordinationId`/`OrganisationId`/`SwedishOfficialId` with `format`, `pattern`, `example`, `description`. Registered via `AddOpenApi(opts => opts.AddSchemaTransformer<T>())` on the default document.
  - `CivitasIdHttpJsonOptionsSetup` — `IConfigureOptions<JsonOptions>` that chains `CivitasIdSwedenJsonContext` AND registers the 4 `JsonConverter<T>` instances on `JsonSerializerOptions.Converters` so body deserialization of typed-ID DTOs works under AOT.
  - `WithCivitasIdSwedenMetadata` — `IEndpointConventionBuilder` extension that attaches `ProducesResponseTypeMetadata(400, typeof(ProblemDetails), "application/problem+json")` to individual endpoints or `MapGroup` calls accepting typed Swedish IDs.
  - Uses `FrameworkReference Microsoft.AspNetCore.App` (NOT the legacy `Microsoft.AspNetCore.Http.Abstractions` 2.x NuGet package). AOT-clean (`IL3058` suppressed for the shared-framework `[IsTrimmable]`-but-not-`[IsAotCompatible]` assembly metadata gap).
- New companion package `Civitas.Id.Sweden.DataAnnotations` — System.ComponentModel.DataAnnotations validation attributes:
  - `ValidSwedishOfficialIdAttribute` (composite — accepts any of the three subtypes via `SwedishOfficialId.TryParseAny`).
  - `ValidPersonalIdAttribute`, `ValidCoordinationIdAttribute`, `ValidOrganisationIdAttribute` (type-strict).
  - Each attribute accepts both `string` and typed-instance values; `null` short-circuits to `ValidationResult.Success` per DataAnnotations convention (use `[Required]` for null-rejection separately).
  - Cross-type rejection enforced at instance level for all three per-type attributes. Note: at the string level, a 12-digit personnummer can legitimately parse as `OrganisationId` (Enskild firma per Lag 1974:174) — documented inline.
  - Zero dependency on ASP.NET Core or System.Text.Json. Consumable standalone by MAUI, WPF, Avalonia, Blazor.
- New companion package `Civitas.Id.Sweden.Json` — System.Text.Json integration:
  - Per-type `JsonConverter<T>` for `PersonalId`, `CoordinationId`, `OrganisationId`.
  - Polymorphic `SwedishOfficialIdJsonConverter` materializing the correct subtype via `TryParseAny`.
  - Source-generated `CivitasIdSwedenJsonContext : JsonSerializerContext` (public, composable via `TypeInfoResolverChain.Add`) for AOT-friendly serialization.
  - `CivitasIdSwedenJsonOptions` (sealed class, mutable properties) + source-generated `[OptionsValidator]` validator.
  - `AddCivitasIdSwedenJson` extension methods (3 overloads: no-arg, `Action<TOptions>`, `IConfiguration`) following the canonical .NET 10 Options pattern (`AddOptions<T>().Configure().Validate().ValidateOnStart()` + `TryAddEnumerable` for idempotency).
  - All converters AOT-clean, all carry `[PublicAPI]`. Zero dependency on ASP.NET Core.
- `PersonalIdTypeConverter`, `CoordinationIdTypeConverter`, `OrganisationIdTypeConverter`,
  `SwedishOfficialIdTypeConverter` — `System.ComponentModel.TypeConverter` implementations
  in `Civitas.Id.Sweden.TypeConverters` namespace. Closes the IConfiguration / Options
  reflection-binder gap so consumers can bind `PersonalId`-typed settings from
  `appsettings.json` without writing custom converters. AOT-clean (no `Reflection.Emit`).
- `[TypeConverter]` attributes applied to `PersonalId`, `CoordinationId`, `OrganisationId`
  record declarations, enabling automatic discovery via `TypeDescriptor.GetConverter`.
  Round-trip through `LongFormat()` (10/12-digit canonical form per type).
- New companion package `Civitas.Id.Sweden.Fakers` providing algorithmic generators for valid Swedish official IDs (`PersonalIdFaker`, `CoordinationIdFaker`, `OrganisationIdFaker`, `SwedishOfficialIdFaker`). Pattern B distribution: regular NuGet, consumer-choice (test or production). AOT-clean. Closes deferred task #4. **Default constructor uses cryptographically secure RNG** (`System.Security.Cryptography.RandomNumberGenerator.GetInt32`). The seeded `(int seed)` and caller-injected `(Random)` constructor overloads exist for deterministic test fixtures only — do NOT rely on those paths for security-sensitive scenarios.
- `OrganisationId.FromValidated(string)` internal factory — used by the fakers package to skip redundant Luhn re-validation. Not exposed publicly.
- JetBrains code-annotation attributes applied to the public surface via `JetBrains.Annotations.Sources` (compile-time only, `PrivateAssets="all"`, zero IL impact, no transitive consumer dependency): `[PublicAPI]` on every public type, `[Pure]` on stateless query methods (`Parse`/`TryParse`/`IsValid`/`Format`/`LongFormat`/`ShortFormat`/`GetAge(DateOnly|TimeProvider)`/etc.), `[ContractAnnotation]` stacked alongside `[NotNullWhen]` on every `TryParse*` overload, `[NonNegativeValue]` on `GetAge`. Improves consumer-side static analysis (Rider/ReSharper) without affecting Roslyn behavior.
- `GetAge(TimeProvider)`, `IsAdult(TimeProvider)`, `IsChild(TimeProvider)` overloads on `PersonalId` and `CoordinationId`. The provider's `GetLocalNow()` determines "today" — caller-controlled.
- `Parse(string, TimeProvider)` and `TryParse(string, TimeProvider, out)` overloads on `PersonalId` and `CoordinationId`. The provider's local year drives century inference.
- `Format(PnrFormat, TimeProvider)` overload on `PersonalId` and `CoordinationId`. The provider's local date determines the centenarian "+" separator.
- `ParseAny(string, TimeProvider)` and `TryParseAny(string, TimeProvider, out)` on `SwedishOfficialId`.
- Test-only dependency on `Microsoft.Extensions.TimeProvider.Testing` (`FakeTimeProvider`) for deterministic time-injection tests.
- `Parse(string, DateOnly today)`, `Parse(ReadOnlySpan<char>, DateOnly today)`, `TryParse(string?, DateOnly today, out)`, `TryParse(ReadOnlySpan<char>, DateOnly today, out)` overloads on `PersonalId`, `CoordinationId`, `OrganisationId`. Fully deterministic — does not read any clock. The `today` parameter is the reference date used for two-digit-year century inference (PersonalId, CoordinationId; ignored on OrganisationId for API-consistency only). Closes deferred task #10.
- `Format(PnrFormat, DateOnly today)` overload on `PersonalId`, `CoordinationId`, and `OrganisationId`. The `today` parameter determines the centenarian `+`/`-` separator deterministically (active for PersonalId, CoordinationId, and Enskild firma OrganisationId; legal-person OrganisationId always uses `-`).
- `ParseAny(string, DateOnly today)`, `ParseAny(ReadOnlySpan<char>, DateOnly today)`, `TryParseAny(string?, DateOnly today, out)`, `TryParseAny(ReadOnlySpan<char>, DateOnly today, out)` on `SwedishOfficialId`. Composite dispatch delegates to each subtype's DateOnly TryParse.
- All new DateOnly overloads carry `[Pure]` (deterministic, no clock read); the `TryParse*` overloads carry `[ContractAnnotation]` for Rider/ReSharper null-flow analysis alongside `[MaybeNullWhen(false)]` on the `out` parameter for Roslyn.

### Fixed
- **Documentation**: `CLAUDE.md` "Critical behavioural rules" — corrected stale claim that `OrganisationId.LongFormat()` returns 12 digits for Enskild firma. It returns 10 digits unconditionally per Lag (1974:174) §4; the 12-digit personnummer view is exposed via `OrganisationId.ToPhysicalPersonId()`.
- **HIGH (domain correctness)**: `OrganisationId.Form` now correctly returns
  `OrganisationForm.AktiebolagOvriga` for orgnummer with the `556…` (pre-2015)
  and `559…` (post-2015) prefixes — previously misclassified as
  `EuropakooperativEgtsEric` due to two-digit form-code extraction. This affected
  essentially every real-world Swedish Aktiebolag (including `5560160680` =
  Telefonaktiebolaget LM Ericsson). Per Bolagsverket's 2015-01-12 announcement,
  the pre-2015 `556…` series was exhausted (last `556999-9997`) and Aktiebolag
  are now issued in the `559…` range (first `559000-0005`). Other `55x` prefixes
  (`5500`–`5559`, excluding `556`) remain `EuropakooperativEgtsEric`.

### Removed (corrective API break in `Civitas.Id.Sweden.Fakers`)
- `IOrganisationIdFaker.GeneratePhysicalPerson(TimeProvider? timeProvider = null)` — the `TimeProvider?` parameter was removed. The interface XML doc claimed the provider influenced the underlying birth date's century, but no implementation honoured it: the bearer is generated by `PersonalIdFaker.Generate()` / `CoordinationIdFaker.Generate()` using a 1970–2019 birth-date range, where century is implicit. The parameter was non-functional. Callers passing an explicit `TimeProvider` should drop the argument; the resulting orgnummer is unchanged in semantics.

### Changed (legal-correctness fix — silent behavior change)
- The zero-argument `GetAge()`, `IsAdult()`, `IsChild()` methods on `PersonalId` and `CoordinationId` now anchor "today" to **Sweden's civil timezone** (`Europe/Stockholm`) instead of UTC. Previously, in UTC-deployed containers (the AWS/GCP/Azure default) these methods returned the wrong age for the 1–2 hour window between Stockholm midnight and UTC midnight on a birthday. The new behavior matches Föräldrabalken 9 kap 1 § + Lag (1930:173) §1 + SFS 1979:988 / SFS 2001:127.
- The same Stockholm pin applies to:
  - `Parse(string)` century inference (year-end UTC vs. Stockholm boundary).
  - `Format(PnrFormat)` centenarian "+" separator inference.
- For deterministic results in tests, callers should pass an explicit `DateOnly today` or `TimeProvider`.

### Migration notes
- No public API was removed. Existing zero-arg method signatures are unchanged.
- The behavior change is only observable for callers running in non-Stockholm host timezones (typically UTC containers) AT the boundary instant of a birthday or year-rollover. Passing `DateOnly.FromDateTime(DateTime.UtcNow)` as the explicit `DateOnly today` argument reproduces the prior behavior.
- The legal-compliance basis for the Stockholm civil-time anchor is documented in the README and in the XML doc-remarks on the affected methods. Primary statutory sources: Föräldrabalken (1949:381) 9 kap 1 §, Lag (1930:173) §1, Förordning (1979:988) om svensk normaltid, Förordning (2001:127) om sommartid.

[unreleased]: https://github.com/crippledgeek/civitas-id-net/compare/v1.0.0...HEAD
[1.0.0]: https://github.com/crippledgeek/civitas-id-net/releases/tag/v1.0.0
