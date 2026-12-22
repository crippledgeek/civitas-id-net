using Civitas.Id.Sweden.Core;

namespace Civitas.Id.Sweden.Fakers.Internal;

/// <summary>What sets one kind of person's number apart in a faker: its digits, its defects and its type.</summary>
/// <param name="Draft">Puts a birth date, a serial and a gender digit into the parts of this kind of number.</param>
/// <param name="Defects">The defects this kind of number supports.</param>
/// <param name="FromValidated">Makes the ID from the 12 digits of a valid number.</param>
/// <typeparam name="TId">The ID type.</typeparam>
internal sealed record PersonIdKind<TId>(
    Func<DateOnly, int, int, IdDraft> Draft,
    DefectCatalog Defects,
    Func<string, TId> FromValidated)
    where TId : PhysicalPersonId;
