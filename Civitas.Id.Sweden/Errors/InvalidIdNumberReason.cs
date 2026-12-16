namespace Civitas.Id.Sweden.Errors;

/// <summary>
///     Discriminator describing why a Swedish ID number string failed to parse: the first rule that it broke, in the
///     order empty, length, format, date, check digit.
/// </summary>
public enum InvalidIdNumberReason
{
    /// <summary>Failure reason was not specified.</summary>
    Unknown = 0,

    /// <summary>The input was null, empty, or at most 100 characters of whitespace.</summary>
    Empty,

    /// <summary>
    ///     The input is not 10 or 12 characters long, not counting surrounding whitespace, <c>-</c>, <c>+</c> and an
    ///     upper-case <c>SE</c> right before the number. Every other character counts, also a space inside the number.
    ///     UTF-8 input over 100 bytes always gets this reason. So does rejected text over 100 characters, unless it is
    ///     written as a number with whitespace around it, which gets the reason that the number has.
    /// </summary>
    InvalidLength,

    /// <summary>
    ///     The input did not match the expected pattern of digits and separators. A sole trader's organisation number
    ///     without its century is one such input.
    /// </summary>
    InvalidFormat,

    /// <summary>
    ///     The encoded date is not one the ID type can have: no calendar date, a birth year before 1800, or the date of
    ///     the other person type.
    /// </summary>
    InvalidDate,

    /// <summary>The Luhn check digit does not match the computed value.</summary>
    InvalidChecksum,

    /// <summary>Not reported by any parser: a number with an unknown organisation form is accepted.</summary>
    UnknownOrganisationForm,

    /// <summary>
    ///     The input did not match any supported Swedish ID type. Reading a number of any type reports this for
    ///     everything but empty input and a wrong length.
    /// </summary>
    UnsupportedIdType
}
