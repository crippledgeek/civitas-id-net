using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Options;

namespace Civitas.Id.Sweden.Json.Tests.Options;

public class PersonnummerFormatRuleTests
{
    // The registration tests cover the rule's own name; these cover what it does with any other.
    public class Validate
    {
        private static readonly PersonnummerFormatRule Rule = new(Microsoft.Extensions.Options.Options.DefaultName);

        [Test]
        public async Task OtherName_IsSkipped()
        {
            var result = Rule.Validate("other",
                new CivitasIdSwedenJsonOptions { PersonnummerFormat = PnrFormat.ShortFormat });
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
