using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Options;

namespace Civitas.Id.Sweden.Json.Tests.Options;

public class PersonnummerFormatRuleTests
{
    // The registration tests cover the rule on the default instance.
    public class Validate
    {
        private static readonly PersonnummerFormatRule Rule = new();

        [Test]
        public async Task NamedInstance_IsValidated()
        {
            var result = Rule.Validate("other", new CivitasIdSwedenJsonOptions { PersonnummerFormat = PnrFormat.ShortFormat });
            await Assert.That(result.Failed).IsTrue();
        }

        [Test]
        public async Task NullOptions_Throws()
        {
            await Assert.That(() => Rule.Validate(Microsoft.Extensions.Options.Options.DefaultName, null!))
                .Throws<ArgumentNullException>();
        }
    }
}
