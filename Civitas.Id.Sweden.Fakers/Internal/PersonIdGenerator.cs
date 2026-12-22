namespace Civitas.Id.Sweden.Fakers.Internal;

/// <summary>What the two person fakers share; they differ only in the values they pass in.</summary>
/// <param name="draft">Puts a birth date, a serial and a gender digit into the parts of this kind of number.</param>
/// <param name="defects">The defects this kind of number supports.</param>
/// <param name="next">The random source.</param>
internal sealed class PersonIdGenerator(
    Func<DateOnly, int, int, IdDraft> draft,
    DefectCatalog defects,
    Func<int, int, int> next)
{
    /// <summary>The sides of the coin that decides the gender when none is asked for.</summary>
    private const int CoinSides = 2;

    /// <summary>Draws the parts of a valid number. Seeded output depends on the order of these draws.</summary>
    /// <param name="birthDate">The date of birth.</param>
    /// <param name="gender">The gender, or <see langword="null" /> for a random one.</param>
    /// <returns>The parts.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="gender" /> is not defined, or <paramref name="birthDate" /> is in a
    ///     year that the library does not accept.
    /// </exception>
    public IdDraft Draw(DateOnly birthDate, IdGender? gender)
    {
        RequireAccepted(birthDate);
        var serial = Generation.RandomSerial(next);
        var male = gender switch
        {
            IdGender.Male => true,
            IdGender.Female => false,
            null => next(0, CoinSides) == 1,
            _ => throw new ArgumentOutOfRangeException(nameof(gender), gender, null)
        };
        return draft(birthDate, serial, Generation.RandomGenderDigit(next, male, serial));
    }

    /// <inheritdoc cref="PersonIdFaker{TId}.Generate(IdValidity, DateOnly?, IdGender?)" />
    public GeneratedId Generate(IdValidity validity, DateOnly? birthDate, IdGender? gender)
    {
        RequireAccepted(birthDate);
        return validity.Match(
            () => new ValidGeneratedId(DrawFor(birthDate, gender)),
            () => Generate(defects.Pick(birthDate, next), birthDate, gender));
    }

    /// <inheritdoc cref="PersonIdFaker{TId}.Generate(IdDefect, DateOnly?, IdGender?)" />
    public InvalidGeneratedId Generate(IdDefect defect, DateOnly? birthDate, IdGender? gender)
    {
        RequireAccepted(birthDate);
        return defects.Allows(defect, birthDate)
            ? defects.Corrupt(defect, DrawFor(birthDate, gender), next)
            : throw new ArgumentException($"{defect} cannot be made from this date.", nameof(birthDate));
    }

    /// <summary>Called before anything is drawn or decided, so that a rejected date always gives the same exception.</summary>
    private static void RequireAccepted(DateOnly? birthDate)
    {
        if (birthDate is { } date) Generation.RequireAcceptedBirthYear(date.Year, nameof(birthDate));
    }

    private IdDraft DrawFor(DateOnly? birthDate, IdGender? gender)
    {
        return Draw(birthDate ?? Generation.RandomBirthDate(next), gender);
    }
}
