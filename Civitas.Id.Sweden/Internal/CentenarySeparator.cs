using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Internal;

/// <summary>
///     The separator written between a person's birth date and serial number when it is inferred: a plus from the
///     calendar year in which the person turns <see cref="CentenaryAge" />, a hyphen before it.
/// </summary>
/// <remarks>
///     <para>
///         Personnummer: folkbokföringslag (1991:481) 18 §, the hyphen "byts mot ett plustecken det år en person
///         fyller 100 år". The rule goes by the year, from 1 January, not by the birthday.
///     </para>
///     <para>
///         Samordningsnummer: the law covers personnummer only. Skatteverket's Teknisk beskrivning CRS, edition 1.1,
///         published December 2026, section 8.2.1, applies the same rule to both as agency practice: "plustecken (+)
///         används från och med det år en person fyller 100 år".
///         https://www.skatteverket.se/download/18.5fb2fa71a0b0adb74a1c35/1796225951833/teknisk-beskrivning-CRS.pdf
///     </para>
///     <para>
///         <see cref="SwedishIdParsing.ResolveBirthYear" /> inverts this rule by moving a plus one century back, which
///         is exact only while <see cref="CentenaryAge" /> equals <see cref="SwedishIdParsing.YearsPerCentury" />.
///     </para>
/// </remarks>
internal static class CentenarySeparator
{
    /// <summary>The age a person turns in the first year their number is written with a plus.</summary>
    public const int CentenaryAge = 100;

    /// <summary>The separator from the year a person turns <see cref="CentenaryAge" />.</summary>
    public const char Plus = '+';

    /// <summary>The separator before that year.</summary>
    public const char Hyphen = '-';

    /// <summary>
    ///     The separator of a number with this birth year, written in <paramref name="referenceYear" />. The result
    ///     is the character as written, so callers write it or compare it as it is.
    /// </summary>
    /// <param name="birthYear">
    ///     The year of birth, an <see cref="int" /> as in <see cref="DateOnly.Year" />; null when the number has none,
    ///     as a legal person's has not.
    /// </param>
    /// <param name="referenceYear">
    ///     The year it is written in, normally the current one in Sweden. An <see cref="int" />, as in
    ///     <see cref="DateOnly.Year" />.
    /// </param>
    /// <returns><see cref="Plus" /> when the year is known and the person turns 100 or more in it; otherwise <see cref="Hyphen" />.</returns>
    [Pure]
    public static char For(int? birthYear, int referenceYear)
    {
        return birthYear is { } year && referenceYear - year >= CentenaryAge ? Plus : Hyphen;
    }

    /// <summary>
    ///     The separator of a number with this birth year, written on <paramref name="writtenOn" />, which is resolved
    ///     only when there is a birth year: without one the separator is always <see cref="Hyphen" /> (#26).
    /// </summary>
    /// <param name="birthYear">The year of birth, as for <see cref="For" />; null when the number has none.</param>
    /// <param name="writtenOn">The date it is written on.</param>
    /// <returns>As <see cref="For" />, for the year of <paramref name="writtenOn" />.</returns>
    public static char Inferred(int? birthYear, ReferenceDate writtenOn)
    {
        return birthYear is null ? Hyphen : For(birthYear, writtenOn.Resolve().Year);
    }
}
