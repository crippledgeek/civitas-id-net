using Civitas.Id.Sweden.AspNetCore.Options;
using Civitas.Id.Sweden.Format;

namespace Civitas.Id.Sweden.AspNetCore.Tests.Options;

public class JsonFormatRuleTests
{
    // The registration tests cover the rule's own name; these cover what it does with any other.
    public class Validate
    {
        private static readonly JsonFormatRule Rule = new(Microsoft.Extensions.Options.Options.DefaultName);

        [Test]
        public async Task OtherName_IsSkipped()
        {
            var result = Rule.Validate("other",
                new CivitasIdSwedenAspNetCoreOptions { JsonFormat = PnrFormat.ShortFormat });
            await Assert.That(result.Skipped).IsTrue();
        }

        [Test]
        public async Task NullOptions_Throws()
        {
            await Assert.That(() => Rule.Validate(Microsoft.Extensions.Options.Options.DefaultName, null!))
                .Throws<ArgumentNullException>();
        }
    }
}
