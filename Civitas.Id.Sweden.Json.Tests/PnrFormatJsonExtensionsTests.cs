using Civitas.Id.Sweden.Format;

namespace Civitas.Id.Sweden.Json.Tests;

public class PnrFormatJsonExtensionsTests
{
    public class HasJsonConverter
    {
        [Test]
        [Arguments(PnrFormat.LongFormat)]
        [Arguments(PnrFormat.ShortFormat)]
        public async Task IsTrue_ForTheFormatsAConverterWrites(PnrFormat format)
        {
            await Assert.That(format.HasJsonConverter).IsTrue();
        }

        [Test]
        [Arguments(PnrFormat.LongFormatWithSeparator)]
        [Arguments(PnrFormat.LongFormatWithStandardSeparator)]
        [Arguments(PnrFormat.ShortFormatWithSeparator)]
        [Arguments(PnrFormat.ShortFormatWithStandardSeparator)]
        [Arguments((PnrFormat)99)] // not a member, as a cast or a numeric configuration value can produce
        public async Task IsFalse_ForAnyOtherValue(PnrFormat format)
        {
            await Assert.That(format.HasJsonConverter).IsFalse();
        }
    }
}
