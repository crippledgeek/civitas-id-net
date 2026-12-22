using Civitas.Id.Sweden.Errors;

namespace Civitas.Id.Sweden.Dapper.Tests.Handlers;

public class PersonalIdHandlerTests
{
    [Test]
    public async Task Generated_Valid_Parses_AndEveryDefectThrows()
    {
        await Assert.That(() => { _ = PersonalIdHandler.Default.Parse(GeneratedNumbers.ValidPersonnummer); })
            .ThrowsNothing();

        foreach (var text in GeneratedNumbers.InvalidPersonnummer())
            await Assert.That(() => { _ = PersonalIdHandler.Default.Parse(text); })
                .Throws<InvalidIdNumberException>();
    }
}
