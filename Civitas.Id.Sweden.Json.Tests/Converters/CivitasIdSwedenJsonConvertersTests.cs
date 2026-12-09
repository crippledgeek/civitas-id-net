using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Converters;

namespace Civitas.Id.Sweden.Json.Tests.Converters;

public class CivitasIdSwedenJsonConvertersTests
{
    public class IsSupported
    {
        [Test]
        [MatrixDataSource]
        public async Task IsSupported_AcceptsTheFourFormats(
            [Matrix(PnrFormat.LongFormat, PnrFormat.LongFormatWithSeparator,
                PnrFormat.LongFormatWithStandardSeparator, PnrFormat.ShortFormatWithSeparator)]
            PnrFormat format)
        {
            await Assert.That(CivitasIdSwedenJsonConverters.IsSupported(format)).IsTrue();
        }

        [Test]
        [Arguments((int)PnrFormat.ShortFormat)]
        [Arguments((int)PnrFormat.ShortFormatWithStandardSeparator)]
        [Arguments(99)]
        public async Task IsSupported_RejectsShortFormatShortFormatWithStandardSeparatorAndUndefined(int value)
        {
            await Assert.That(CivitasIdSwedenJsonConverters.IsSupported((PnrFormat)value)).IsFalse();
        }
    }

    public class Add
    {
        [Test]
        public async Task Add_AddsOneConverterPerType()
        {
            List<JsonConverter> converters = [];

            CivitasIdSwedenJsonConverters.Add(converters, PnrFormat.LongFormat);

            await Assert.That(converters.Select(converter => converter.GetType())).IsEquivalentTo(
                [
                    typeof(PersonalIdJsonConverter),
                    typeof(CoordinationIdJsonConverter),
                    typeof(OrganisationIdJsonConverter),
                    typeof(SwedishOfficialIdJsonConverter)
                ],
                TUnit.Assertions.Enums.CollectionOrdering.Matching);
        }

        [Test]
        [Arguments((int)PnrFormat.ShortFormat)]
        [Arguments((int)PnrFormat.ShortFormatWithStandardSeparator)]
        [Arguments(99)]
        public async Task Add_RejectedFormat_ThrowsAndAddsNothing(int value)
        {
            List<JsonConverter> converters = [];

            var ex = await Assert.That(() => CivitasIdSwedenJsonConverters.Add(converters, (PnrFormat)value))
                .Throws<ArgumentOutOfRangeException>();

            await Assert.That(ex!.ParamName).IsEqualTo("format");
            await Assert.That(converters).IsEmpty();
        }

        [Test]
        public async Task Add_NullList_Throws()
        {
            await Assert.That(() => CivitasIdSwedenJsonConverters.Add(null!, PnrFormat.LongFormat))
                .Throws<ArgumentNullException>();
        }
    }
}
