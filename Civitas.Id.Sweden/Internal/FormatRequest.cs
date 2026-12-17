using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;

namespace Civitas.Id.Sweden.Internal;

/// <summary>A number to write, how to write it, and the date it is written on, which only an inferred separator resolves.</summary>
internal readonly record struct FormatRequest
{
    /// <summary>
    ///     The digits of <see cref="SwedishOfficialId.LongFormat" />, whose last ten are the short form. A
    ///     <see cref="string" /> because the ID has validated them and a form that is all of them returns it uncopied.
    /// </summary>
    public required string Digits { get; init; }

    /// <summary>
    ///     The year of birth, an <see cref="int" /> as in <see cref="DateOnly.Year" />; null for a legal person, and for
    ///     a format that <see cref="PnrFormatter.InfersSeparator" /> says does not depend on it, to save reading it.
    /// </summary>
    public required int? BirthYear { get; init; }

    /// <summary>The form to write.</summary>
    public required PnrFormat Format { get; init; }

    /// <summary>The date the number is written on.</summary>
    public required ReferenceDate WrittenOn { get; init; }
}
