using System.Collections.Frozen;
using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Fakers;
using Civitas.Id.Sweden.Format;

namespace NoTimeZoneProbe;

/// <summary>
///     The call of each step, which returns whether the result is the expected one. Numbers come from the Fakers through
///     paths that read no clock, so that only the library call under test can need the time zone; they are never printed.
/// </summary>
internal static class ProbeSteps
{
    private const int Seed = 1;
    private const int LongestForm = 13;
    private const string ShortSpecifier = "S";
    private const string ShortInferredSpecifier = "SI";

    /// <summary>Any date; the steps do not depend on it.</summary>
    private static readonly DateOnly BirthDate = new(1990, 6, 15);

    private static readonly PersonalId Person = PersonalIdFaker.WithSeed(Seed).Generate(BirthDate);
    private static readonly CoordinationId Coordination = CoordinationIdFaker.WithSeed(Seed).Generate(BirthDate);
    private static readonly OrganisationId LegalPerson = OrganisationIdFaker.WithSeed(Seed).GenerateOrganisationNumber();

    private static readonly FrozenDictionary<ProbeStep, Func<bool>> Calls = new Dictionary<ProbeStep, Func<bool>>
    {
        [ProbeStep.ParseLongPersonnummer] = () => PersonalId.TryParse(Person.LongFormat(), out _),
        [ProbeStep.ParseLongSamordningsnummer] = () => CoordinationId.TryParse(Coordination.LongFormat(), out _),
        [ProbeStep.ParseNull] = () => !PersonalId.TryParse(null, out _),
        [ProbeStep.ParseUtf8Personnummer] = () => PersonalId.TryParse(Utf8(Person.LongFormat()), CultureInfo.InvariantCulture, out _),
        [ProbeStep.ParseUtf8Samordningsnummer] =
            () => CoordinationId.TryParse(Utf8(Coordination.LongFormat()), CultureInfo.InvariantCulture, out _),
        [ProbeStep.ParseAnyLong] = () => SwedishOfficialId.TryParseAny(Person.LongFormat(), out _),
        [ProbeStep.FormatShort] = () => Person.Format(PnrFormat.ShortFormat) == Person.ShortFormat(),
        [ProbeStep.TryFormatShortChars] = () => Chars(Person, ShortSpecifier) == Person.ShortFormat(),
        [ProbeStep.TryFormatShortUtf8] = () => Utf8Text(Person, ShortSpecifier) == Person.ShortFormat(),
        [ProbeStep.FormatLegalPersonInferred] =
            () => LegalPerson.Format(PnrFormat.ShortFormatWithSeparator) == LegalPersonWithHyphen(),
        [ProbeStep.TryFormatLegalPersonChars] = () => Chars(LegalPerson, ShortInferredSpecifier) == LegalPersonWithHyphen(),
        [ProbeStep.TryFormatLegalPersonUtf8] =
            () => Utf8Text(LegalPerson, ShortInferredSpecifier) == LegalPersonWithHyphen(),
        [ProbeStep.ParseShortPersonnummer] = () => PersonalId.TryParse(Person.ShortFormat(), out _),
        [ProbeStep.ThrowInvalidOperation] = () => throw new InvalidOperationException(),
        [ProbeStep.ThrowNotSupported] = () => throw new NotSupportedException()
    }.ToFrozenDictionary();

    /// <summary>The call of the step named <paramref name="name" />; a step's number names none.</summary>
    public static bool TryFind(string name, [MaybeNullWhen(false)] out Func<bool> call)
    {
        call = null;
        return Enum.TryParse<ProbeStep>(name, out var step) && step.ToString() == name &&
               Calls.TryGetValue(step, out call);
    }

    /// <summary>A legal person's number with the standard separator, which needs no date and is always a hyphen.</summary>
    private static string LegalPersonWithHyphen()
    {
        return LegalPerson.Format(PnrFormat.ShortFormatWithStandardSeparator);
    }

    private static byte[] Utf8(string text)
    {
        return Encoding.UTF8.GetBytes(text);
    }

    private static string Chars(ISpanFormattable id, string specifier)
    {
        Span<char> buffer = stackalloc char[LongestForm];
        return id.TryFormat(buffer, out var written, specifier, CultureInfo.InvariantCulture) ? new string(buffer[..written]) : string.Empty;
    }

    private static string Utf8Text(IUtf8SpanFormattable id, string specifier)
    {
        Span<byte> buffer = stackalloc byte[LongestForm];
        return id.TryFormat(buffer, out var written, specifier, CultureInfo.InvariantCulture)
            ? Encoding.UTF8.GetString(buffer[..written])
            : string.Empty;
    }
}
