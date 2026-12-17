using Civitas.Id.Sweden.Format;

namespace Civitas.Id.Sweden.Tests.Format;

public class OrganisationFormExtensionsTests
{
    [Test]
    public async Task FromCode_KnownCode_ReturnsForm()
    {
        await Assert.That(OrganisationFormExtensions.FromCode(49)).IsEqualTo(OrganisationForm.AktiebolagOvriga);
    }

    [Test]
    public async Task FromCode_UnknownCode_ReturnsNull()
    {
        await Assert.That(OrganisationFormExtensions.FromCode(999)).IsNull();
        await Assert.That(OrganisationFormExtensions.FromCode(20)).IsNull();
        await Assert.That(OrganisationFormExtensions.FromCode(0)).IsNull();
    }

    /// <summary>A property getter must not throw (CA1065), so a cast of an undeclared value has a description.</summary>
    [Test]
    public async Task Description_UndeclaredValue_IsThatOfAnUnknownForm()
    {
        await Assert.That(((OrganisationForm)9999).Description).IsEqualTo("Juridisk form ej utredd");
    }
}
