using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;

namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>
///     Whether a person's short form with the inferred separator parses back as the same person on the day it is
///     written. The answer is a <see cref="bool" />, so a failure prints no number.
/// </summary>
internal static class ShortFormRoundTrip
{
    /// <summary><c>TryParse(string?, DateOnly, out T?)</c>, as the person types declare it.</summary>
    public delegate bool TryParseOn<T>(string? text, DateOnly today, out T? result) where T : PhysicalPersonId;

    /// <summary>Whether <paramref name="id" />'s short form, written on <paramref name="today" />, reads back as it.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The ID is of a type with no parser here.</exception>
    public static bool ReadsBack(PhysicalPersonId id, DateOnly today)
    {
        return id switch
        {
            PersonalId personal => ReadsBack(personal, today, PersonalId.TryParse),
            CoordinationId coordination => ReadsBack(coordination, today, CoordinationId.TryParse),
            _ => throw new ArgumentOutOfRangeException(nameof(id), id.GetType(), "No parser for this type.")
        };
    }

    /// <summary>Whether <paramref name="tryParse" /> reads <paramref name="id" />'s short form back as it.</summary>
    public static bool ReadsBack<T>(T id, DateOnly today, TryParseOn<T> tryParse) where T : PhysicalPersonId
    {
        ArgumentNullException.ThrowIfNull(id);
        ArgumentNullException.ThrowIfNull(tryParse);
        return tryParse(id.Format(PnrFormat.ShortFormatWithSeparator, today), today, out var parsed) &&
               id.Equals(parsed);
    }

    /// <summary>The day <paramref name="dayIndex" /> days after 1 January of <paramref name="year" />, wrapping within that year.</summary>
    public static DateOnly DayOf(int year, int dayIndex)
    {
        var first = new DateOnly(year, 1, 1);
        return first.AddDays(dayIndex % (first.AddYears(1).DayNumber - first.DayNumber));
    }
}
