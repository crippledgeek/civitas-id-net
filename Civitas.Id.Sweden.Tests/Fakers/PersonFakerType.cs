using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Fakers;

namespace Civitas.Id.Sweden.Tests.Fakers;

/// <summary>
///     The ways to make one person faker, and the parser of its numbers, so that both fakers face the same tests.
/// </summary>
/// <typeparam name="TId">The number the faker generates.</typeparam>
internal sealed record PersonFakerType<TId>
    where TId : PhysicalPersonId
{
    public required Func<PersonIdFaker<TId>> Unseeded { get; init; }
    public required Func<int, PersonIdFaker<TId>> Seeded { get; init; }
    public required Func<Random, PersonIdFaker<TId>> FromRandom { get; init; }
    public required PersonIdFaker<TId> Default { get; init; }
    public required Func<int, PersonIdFaker<TId>> WithSeed { get; init; }
    public required Func<string, TId> Parse { get; init; }
}
