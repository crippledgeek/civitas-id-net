using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Fakers;

/// <summary>The one rule a deliberately invalid number breaks.</summary>
/// <remarks>
///     A personnummer and a samordningsnummer can have every defect but <see cref="LeadingZero" />. A legal person's
///     organisation number can have <see cref="WrongCheckDigit" />, <see cref="LeadingZero" />, <see cref="TooShort" />,
///     <see cref="TooLong" />, <see cref="NonAsciiDigit" /> and <see cref="MisplacedSeparator" />.
/// </remarks>
[PublicAPI]
public enum IdDefect
{
    /// <summary>The last digit does not match the others.</summary>
    WrongCheckDigit,

    /// <summary>The month is 13–19: too high for a date, too low for a legal person.</summary>
    ImpossibleMonth,

    /// <summary>The day is in no range that a personnummer or a samordningsnummer uses.</summary>
    ImpossibleDay,

    /// <summary>29 February in a year without one.</summary>
    NonLeapFebruary29,

    /// <summary>The date is a real one, in a year before the first accepted birth year. Year zero included.</summary>
    BirthYearBelowMinimum,

    /// <summary>The date is a real one, in a year after the last accepted birth year.</summary>
    BirthYearAboveMaximum,

    /// <summary>The three digits before the check digit are 000, which no person's number has.</summary>
    SerialZero,

    /// <summary>The first digit is 0, which the library accepts in no legal person's number.</summary>
    LeadingZero,

    /// <summary>One digit is missing.</summary>
    TooShort,

    /// <summary>There is one digit too many.</summary>
    TooLong,

    /// <summary>One digit is written with a digit character outside ASCII.</summary>
    NonAsciiDigit,

    /// <summary>A separator stands anywhere before its legal position.</summary>
    MisplacedSeparator
}
