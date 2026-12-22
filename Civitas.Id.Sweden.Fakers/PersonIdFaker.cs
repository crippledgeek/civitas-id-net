using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Fakers.Internal;
using Civitas.Id.Sweden.Internal;
using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Fakers;

/// <summary>
///     The common base of <see cref="PersonalIdFaker" /> and <see cref="CoordinationIdFaker" />. Its constructor is
///     private protected, so code outside this library and its friend assemblies cannot derive from it.
/// </summary>
/// <remarks>
///     <inheritdoc cref="IIdFaker{T}" />
/// </remarks>
/// <typeparam name="TId">The ID type generated.</typeparam>
[PublicAPI]
public abstract class PersonIdFaker<TId> : IPersonIdFaker<TId>
    where TId : PhysicalPersonId
{
    private readonly Func<string, TId> _fromValidated;

    private protected PersonIdFaker(Func<int, int, int> next, PersonIdKind<TId> kind)
    {
        Next = next;
        _fromValidated = kind.FromValidated;
        Generator = new PersonIdGenerator(kind.Draft, kind.Defects, next);
        SupportedDefects = kind.Defects.Supported;
    }

    /// <summary>The random source.</summary>
    private protected Func<int, int, int> Next { get; }

    /// <summary>Draws and corrupts this kind of number.</summary>
    private protected PersonIdGenerator Generator { get; }

    /// <summary>The defects a number of this kind can have, in a stable order.</summary>
    internal IReadOnlyList<IdDefect> SupportedDefects { get; }

    /// <inheritdoc />
    public string CountryCode => SwedishOfficialId.CountryCode;

    /// <inheritdoc />
    public TId Generate()
    {
        return Generate(Generation.RandomBirthDate(Next));
    }

    /// <inheritdoc />
    public TId Generate(DateOnly birthDate)
    {
        return GenerateFor(birthDate, null);
    }

    /// <inheritdoc />
    public TId Generate(int year, int month, int day)
    {
        return Generate(Generation.ParseBirthDateOrThrow(year, month, day));
    }

    /// <inheritdoc />
    public TId GenerateMale()
    {
        return GenerateMale(Generation.RandomBirthDate(Next));
    }

    /// <inheritdoc />
    public TId GenerateMale(DateOnly birthDate)
    {
        return GenerateFor(birthDate, IdGender.Male);
    }

    /// <inheritdoc />
    public TId GenerateMale(int year, int month, int day)
    {
        return GenerateMale(Generation.ParseBirthDateOrThrow(year, month, day));
    }

    /// <inheritdoc />
    public TId GenerateFemale()
    {
        return GenerateFemale(Generation.RandomBirthDate(Next));
    }

    /// <inheritdoc />
    public TId GenerateFemale(DateOnly birthDate)
    {
        return GenerateFor(birthDate, IdGender.Female);
    }

    /// <inheritdoc />
    public TId GenerateFemale(int year, int month, int day)
    {
        return GenerateFemale(Generation.ParseBirthDateOrThrow(year, month, day));
    }

    /// <inheritdoc />
    public TId GenerateCentenarian(TimeProvider? timeProvider = null)
    {
        var today = SwedenClock.Today(timeProvider ?? TimeProvider.System);
        var birth = Generation.RandomCentenarianBirthDate(Next, today);
        return Generate(birth);
    }

    /// <summary>Generates a valid number, or one with a random defect that goes together with the date.</summary>
    /// <param name="validity">Whether the number is valid.</param>
    /// <param name="birthDate">The date of birth, or <see langword="null" /> for a random one.</param>
    /// <param name="gender">The gender, or <see langword="null" /> for a random one.</param>
    /// <returns>The number in the form with 12 digits, or an invalid number made from that form.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="validity" /> or <paramref name="gender" /> is not defined, or <paramref name="birthDate" /> is
    ///     before 1800 or after 2099.
    /// </exception>
    public GeneratedId Generate(IdValidity validity, DateOnly? birthDate = null, IdGender? gender = null)
    {
        return Generator.Generate(validity, birthDate, gender);
    }

    /// <summary>Generates a number with one defect, keeping every given part that the defect does not replace.</summary>
    /// <param name="defect">The rule to break.</param>
    /// <param name="birthDate">The date of birth, or <see langword="null" /> for a random one.</param>
    /// <param name="gender">The gender, or <see langword="null" /> for a random one.</param>
    /// <returns>The invalid number, made from the form with 12 digits.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    ///     <paramref name="defect" /> is <see cref="IdDefect.LeadingZero" />, which only a legal person's number can have,
    ///     or <paramref name="defect" /> or <paramref name="gender" /> is not defined, or <paramref name="birthDate" />
    ///     is before 1800 or after 2099.
    /// </exception>
    /// <exception cref="ArgumentException">
    ///     <paramref name="defect" /> is <see cref="IdDefect.NonLeapFebruary29" /> and <paramref name="birthDate" /> is
    ///     in a leap year.
    /// </exception>
    public InvalidGeneratedId Generate(IdDefect defect, DateOnly? birthDate = null, IdGender? gender = null)
    {
        return Generator.Generate(defect, birthDate, gender);
    }

    /// <summary>Makes the ID from drawn parts.</summary>
    /// <param name="draft">The parts of a valid number.</param>
    /// <returns>The ID.</returns>
    private protected TId FromDraft(IdDraft draft)
    {
        return _fromValidated(draft.Render());
    }

    private TId GenerateFor(DateOnly birthDate, IdGender? gender)
    {
        return FromDraft(Generator.Draw(birthDate, gender));
    }
}
