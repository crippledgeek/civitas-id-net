using Civitas.Id.Sweden.Core;

namespace Civitas.Id.Sweden.Internal;

/// <summary>How old a person is on a date.</summary>
internal static class AgeRule
{
    /// <summary>The age in whole years, negative before the birth date.</summary>
    /// <remarks>
    ///     A person born on 29 February reaches an age on 28 February in a common year, as Skatteverket says.
    /// </remarks>
    private static int YearsOn(DateOnly birthDate, DateOnly today)
    {
        var age = today.Year - birthDate.Year;
        return today < birthDate.AddYears(age) ? age - 1 : age;
    }

    /// <summary>The age in whole years, or null when a part of the birth date is unknown or the date is before it.</summary>
    public static int? AgeOn(PartialBirthDate birthDate, DateOnly today)
    {
        return birthDate.TryGetDate(out var date) && date <= today ? YearsOn(date, today) : null;
    }

    /// <summary>Whether a person has reached an age, as far as the known parts of the birth date tell.</summary>
    /// <param name="birthDate">The birth date.</param>
    /// <param name="years">The age, in whole years.</param>
    /// <param name="today">The date to answer for.</param>
    /// <returns>The answer, or null when the year is unknown or the possible birth dates give different answers.</returns>
    public static bool? IsAtLeast(PartialBirthDate birthDate, int years, DateOnly today)
    {
        if (birthDate.Year is not { } year) return null;

        var lastMonth = birthDate.Month ?? DateOnly.MaxValue.Month;
        var first = new DateOnly(year, birthDate.Month ?? 1, birthDate.Day ?? 1);
        var last = new DateOnly(year, lastMonth, birthDate.Day ?? DateTime.DaysInMonth(year, lastMonth));

        // Someone born earlier is never younger, so these two answer for every date between them.
        var ifBornFirst = YearsOn(first, today) >= years;
        var ifBornLast = YearsOn(last, today) >= years;
        return ifBornFirst == ifBornLast ? ifBornFirst : null;
    }

    /// <summary>Turns an answer that may be missing into the form of a <c>Try</c> method.</summary>
    /// <param name="answer">The answer, or null when there is none.</param>
    /// <param name="value">The answer, or the default when there is none: 0, or not adult.</param>
    /// <returns>Whether there is an answer.</returns>
    public static bool TryGetAnswer<T>(T? answer, out T value) where T : struct
    {
        value = answer.GetValueOrDefault();
        return answer.HasValue;
    }
}
