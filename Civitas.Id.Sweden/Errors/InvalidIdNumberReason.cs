namespace Civitas.Id.Sweden.Errors;

/// <summary>
///     Discriminator describing why a Swedish ID number string failed to parse: the first rule that it broke, in the
///     order empty, length, format, date, check digit. One exception: a month or a day that the type never has, such as
///     month 13, is found before the serial 000.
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
    ///     Input over 100 characters, surrounding whitespace included, always gets this reason.
    /// </summary>
    InvalidLength,

    /// <summary>
    ///     The input did not match the expected pattern of digits and separators, or is a person's number with the
    ///     serial 000, which is never issued, or a legal person's that starts with 0, which the library does not
    ///     accept. A sole trader's organisation number without its century also gets this reason, and so does a
    ///     samordningsnummer with an unknown birth year, a <c>+</c> and no century.
    /// </summary>
    InvalidFormat,

    /// <summary>
    ///     The encoded date is not one the ID type can have: a month or a day that does not exist, a birth year before
    ///     1800 or after 2099, the date of the other person type, or, in a number without its century, a birth date
    ///     after the date it is read on. The unknown parts that a samordningsnummer can have are not errors.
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
