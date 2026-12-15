using Civitas.Id.Sweden.AspNetCore.Options;
using Civitas.Id.Sweden.Format;

namespace Civitas.Id.Sweden.AspNetCore.Tests.Options;

public class AspNetCoreOptionsRulesTests
{
    // The registration tests cover the rules on the default instance.
    public class Validate
    {
        private static readonly AspNetCoreOptionsRules Rules = new();

        [Test]
        public async Task NamedInstance_IsValidated()
        {
            var result = Rules.Validate("other", new CivitasIdSwedenAspNetCoreOptions { JsonFormat = PnrFormat.ShortFormat });
            await Assert.That(result.Failed).IsTrue();
        }

        [Test]
        public async Task NullOptions_Throws()
        {
            await Assert.That(() => Rules.Validate(Microsoft.Extensions.Options.Options.DefaultName, null!))
                .Throws<ArgumentNullException>();
        }
    }
}
