using JetBrains.Annotations;

namespace NoTimeZoneProbe;

/// <summary>
///     One call the probe makes in a process without time-zone data, named on its command line. The file is for
///     Civitas.Id.Sweden.Tests to compile in too, so the names exist once. Each zero-argument entry point whose clock
///     read #26 removed has a step; the last three are controls: one needs the date, and two throw to check how the
///     probe reports it.
/// </summary>
[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)] // Run by name; the tests enumerate steps rather than name each.
internal enum ProbeStep
{
    /// <summary><c>PersonalId.TryParse(string)</c> of a twelve-digit number: true.</summary>
    ParseLongPersonnummer,

    /// <summary><c>CoordinationId.TryParse(string)</c> of a twelve-digit number: true.</summary>
    ParseLongSamordningsnummer,

    /// <summary><c>PersonalId.TryParse(string)</c> of null: false.</summary>
    ParseNull,

    /// <summary><c>PersonalId.TryParse(ReadOnlySpan&lt;byte&gt;, IFormatProvider)</c> of a twelve-digit number: true.</summary>
    ParseUtf8Personnummer,

    /// <summary><c>CoordinationId.TryParse(ReadOnlySpan&lt;byte&gt;, IFormatProvider)</c> of a twelve-digit number: true.</summary>
    ParseUtf8Samordningsnummer,

    /// <summary><c>SwedishOfficialId.TryParseAny(string)</c> of a twelve-digit number: true.</summary>
    ParseAnyLong,

    /// <summary><c>PhysicalPersonId.Format(PnrFormat.ShortFormat)</c>: the short form.</summary>
    FormatShort,

    /// <summary><c>PhysicalPersonId.TryFormat</c> into characters with <c>"S"</c>: the short form.</summary>
    TryFormatShortChars,

    /// <summary><c>PhysicalPersonId.TryFormat</c> into UTF-8 with <c>"S"</c>: the short form.</summary>
    TryFormatShortUtf8,

    /// <summary><c>OrganisationId.Format</c> of a legal person with an inferred separator: as with the standard one.</summary>
    FormatLegalPersonInferred,

    /// <summary><c>OrganisationId.TryFormat</c> into characters with <c>"SI"</c> for a legal person: as with the standard separator.</summary>
    TryFormatLegalPersonChars,

    /// <summary><c>OrganisationId.TryFormat</c> into UTF-8 with <c>"SI"</c> for a legal person: as with the standard separator.</summary>
    TryFormatLegalPersonUtf8,

    /// <summary>The control: <c>PersonalId.TryParse(string)</c> of a ten-digit number, which needs the date.</summary>
    ParseShortPersonnummer,

    /// <summary>A control that throws <see cref="InvalidOperationException" /> with the time zone at hand.</summary>
    ThrowInvalidOperation,

    /// <summary>A control that throws <see cref="NotSupportedException" />, which the probe does not expect.</summary>
    ThrowNotSupported
}

/// <summary>The probe's exit code, for the test to read back.</summary>
internal enum ProbeOutcome
{
    /// <summary>The call returned what its step says.</summary>
    AsExpected = 0,

    /// <summary>The call returned something else, or threw an InvalidOperationException with the zone found.</summary>
    Unexpected = 1,

    /// <summary>The call threw <see cref="InvalidOperationException" /> and no Stockholm zone is found.</summary>
    TimeZoneUnavailable = 2,

    /// <summary>The command line did not name one step by its name.</summary>
    UnknownStep = 3,

    /// <summary>The call threw anything else. Of any exception the probe prints only the type name.</summary>
    Crashed = 4
}
