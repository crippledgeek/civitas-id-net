using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Fakers;

namespace Civitas.Id.Sweden.Tests.Fakers;

[InheritsTests]
public sealed class PersonalIdFakerTests : PersonIdFakerTests<PersonalId>
{
    private protected override PersonFakerType<PersonalId> Type { get; } = new()
    {
        Unseeded = () => new PersonalIdFaker(),
        Seeded = seed => new PersonalIdFaker(seed),
        FromRandom = random => new PersonalIdFaker(random),
        Default = PersonalIdFaker.Default,
        WithSeed = PersonalIdFaker.WithSeed,
        Parse = PersonalId.Parse
    };
}
