using System.Text.Json.Serialization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Json.Converters;

namespace Civitas.Id.Sweden.Json.Tests.Converters;

public class CivitasIdSwedenJsonConvertersTests
{
    public class IsSupported
    {
        [Test]
        [MethodDataSource(typeof(ConverterTesting), nameof(ConverterTesting.AcceptedFormats))]
        public async Task IsSupported_AcceptsTheFourFormats(PnrFormat format)
        {
            await Assert.That(CivitasIdSwedenJsonConverters.IsSupported(format)).IsTrue();
        }

        [Test]
        [MethodDataSource(typeof(ConverterTesting), nameof(ConverterTesting.RejectedFormats))]
        public async Task IsSupported_RejectsShortFormatShortFormatWithStandardSeparatorAndUndefined(PnrFormat format)
        {
            await Assert.That(CivitasIdSwedenJsonConverters.IsSupported(format)).IsFalse();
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
        [MethodDataSource(typeof(ConverterTesting), nameof(ConverterTesting.AcceptedFormats))]
        public async Task Add_PassesTheFormatAndTheClockToThePersonalIdConverter(PnrFormat format)
        {
            var id = PersonalId.Parse(OfficialNumbers.HundredIn1995.Long);

            await AssertAddWrites(id, id, format).ConfigureAwait(false);
        }

        [Test]
        [MethodDataSource(typeof(ConverterTesting), nameof(ConverterTesting.AcceptedFormats))]
        public async Task Add_PassesTheFormatAndTheClockToTheCoordinationIdConverter(PnrFormat format)
        {
            var id = CoordinationId.Parse(OfficialNumbers.CentenarianSamordningsnummer.Long);

            await AssertAddWrites(id, id, format).ConfigureAwait(false);
        }

        [Test]
        [MethodDataSource(typeof(ConverterTesting), nameof(ConverterTesting.AcceptedFormats))]
        public async Task Add_PassesTheFormatAndTheClockToTheSwedishOfficialIdConverter(PnrFormat format)
        {
            PhysicalPersonId person = PersonalId.Parse(OfficialNumbers.HundredIn1995.Long);

            await AssertAddWrites<SwedishOfficialId>(person, person, format).ConfigureAwait(false);
        }

        /// <summary>
        ///     Writes <paramref name="id" /> as the type it is serialized as, through the converters <c>Add</c> builds, in
        ///     the year before <paramref name="bearer" /> turns 100: the separator and the century depend on the clock.
        /// </summary>
        private static async Task AssertAddWrites<T>(T id, PhysicalPersonId bearer, PnrFormat format)
        {
            var clock = ConverterTesting.ClockBeforeCentenary(bearer);

            await ConverterTesting.AssertWrites(id, ConverterTesting.OptionsFromAdd(format, clock), bearer.Format(format, clock))
                .ConfigureAwait(false);
        }

        [Test]
        [MethodDataSource(typeof(ConverterTesting), nameof(ConverterTesting.RejectedFormats))]
        public async Task Add_RejectedFormat_ThrowsAndAddsNothing(PnrFormat format)
        {
            List<JsonConverter> converters = [];

            await ConverterTesting.AssertRejected(() => CivitasIdSwedenJsonConverters.Add(converters, format), format)
                .ConfigureAwait(false);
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
