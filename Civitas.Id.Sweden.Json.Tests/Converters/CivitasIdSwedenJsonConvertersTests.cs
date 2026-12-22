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
        [MethodDataSource(typeof(JsonFormats), nameof(JsonFormats.AcceptedFormats))]
        public async Task IsSupported_AcceptsTheFourFormats(PnrFormat format)
        {
            await Assert.That(CivitasIdSwedenJsonConverters.IsSupported(format)).IsTrue();
        }

        [Test]
        [MethodDataSource(typeof(JsonFormats), nameof(JsonFormats.RejectedFormats))]
        public async Task IsSupported_RejectsShortFormatShortFormatWithStandardSeparatorAndUndefined(PnrFormat format)
        {
            await Assert.That(CivitasIdSwedenJsonConverters.IsSupported(format)).IsFalse();
        }
    }

    public class RejectionReason
    {
        private const string OptionName = "Format";

        [Test]
        [MethodDataSource(typeof(JsonFormats), nameof(JsonFormats.AcceptedFormats))]
        public async Task RejectionReason_IsNullForAnAcceptedFormat(PnrFormat format)
        {
            await Assert.That(CivitasIdSwedenJsonConverters.RejectionReason(format)).IsNull();
        }

        [Test]
        [MethodDataSource(typeof(JsonFormats), nameof(JsonFormats.RejectedFormats))]
        public async Task RejectionReason_IsGivenForARejectedFormat(PnrFormat format)
        {
            await Assert.That(CivitasIdSwedenJsonConverters.RejectionReason(format)).IsNotNull();
        }

        // The reasons are public output: RejectionReason returns them and every rejection message carries one.
        [Test]
        [MethodDataSource(typeof(JsonFormats), nameof(JsonFormats.RejectedFormats))]
        public async Task RejectionReason_IsTheCenturyForADefinedFormatAndUndefinedOtherwise(PnrFormat format)
        {
            var expected = Enum.IsDefined(format)
                ? "a person aged 100 or more would read back as someone born a century later"
                : "it is not defined";
            await Assert.That(CivitasIdSwedenJsonConverters.RejectionReason(format)).IsEqualTo(expected);
        }

        // The message every constructor and Add throw for a rejected format; the exception appends the parameter and
        // the value after it.
        [Test]
        [MethodDataSource(typeof(JsonFormats), nameof(JsonFormats.RejectedFormats))]
        public async Task Rejection_MessageNamesTheFormatAndTheReason(PnrFormat format)
        {
            var ex = await Assert.That(() => CivitasIdSwedenJsonConverters.Add([], format))
                .Throws<ArgumentOutOfRangeException>();
            await Assert.That(ex!.Message).StartsWith($"JSON cannot write {format}: {JsonFormats.ReasonFor(format)}.");
        }

        [Test]
        [MethodDataSource(typeof(JsonFormats), nameof(JsonFormats.AcceptedFormats))]
        public async Task RejectionMessage_IsNullForAnAcceptedFormat(PnrFormat format)
        {
            await Assert.That(CivitasIdSwedenJsonConverters.RejectionMessage(OptionName, format)).IsNull();
        }

        [Test]
        [MethodDataSource(typeof(JsonFormats), nameof(JsonFormats.RejectedFormats))]
        public async Task RejectionMessage_NamesTheOptionTheFormatAndTheReason(PnrFormat format)
        {
            await Assert.That(CivitasIdSwedenJsonConverters.RejectionMessage(OptionName, format))
                .IsEqualTo(JsonFormats.FailureFor(OptionName, format));
        }

        [Test]
        [Arguments(null)]
        [Arguments("")]
        [Arguments(" ")]
        public async Task RejectionMessage_RequiresAnOptionName(string? optionName)
        {
            await Assert.That(() => CivitasIdSwedenJsonConverters.RejectionMessage(optionName!, PnrFormat.ShortFormat))
                .Throws<ArgumentException>();
        }

        [Test]
        public async Task RejectionReason_DiffersBetweenADroppedCenturyAndAnUndefinedValue()
        {
            var rejected = JsonFormats.RejectedFormats().ToLookup(static format => Enum.IsDefined(format), JsonFormats.ReasonFor);

            await Assert.That(rejected[true]).IsNotEmpty();
            await Assert.That(rejected[false]).IsNotEmpty();
            await Assert.That(rejected[true].Intersect(rejected[false], StringComparer.Ordinal)).IsEmpty();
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
                    typeof(PhysicalPersonIdJsonConverter),
                    typeof(OrganisationIdJsonConverter),
                    typeof(SwedishOfficialIdJsonConverter)
                ],
                TUnit.Assertions.Enums.CollectionOrdering.Matching);
        }

        [Test]
        [MethodDataSource(typeof(JsonFormats), nameof(JsonFormats.AcceptedFormats))]
        public async Task Add_PassesTheFormatAndTheClockToThePersonalIdConverter(PnrFormat format)
        {
            var id = PersonalId.Parse(OfficialNumbers.HundredIn1995.Long);

            await AssertAddWrites(id, id, format).ConfigureAwait(false);
        }

        [Test]
        [MethodDataSource(typeof(JsonFormats), nameof(JsonFormats.AcceptedFormats))]
        public async Task Add_PassesTheFormatAndTheClockToTheCoordinationIdConverter(PnrFormat format)
        {
            var id = CoordinationId.Parse(OfficialNumbers.CentenarianSamordningsnummer.Long);

            await AssertAddWrites(id, id, format).ConfigureAwait(false);
        }

        [Test]
        [MethodDataSource(typeof(JsonFormats), nameof(JsonFormats.AcceptedFormats))]
        public async Task Add_PassesTheFormatAndTheClockToThePhysicalPersonIdConverter(PnrFormat format)
        {
            PhysicalPersonId person = PersonalId.Parse(OfficialNumbers.HundredIn1995.Long);

            await AssertAddWrites(person, person, format).ConfigureAwait(false);
        }

        [Test]
        [MethodDataSource(typeof(JsonFormats), nameof(JsonFormats.AcceptedFormats))]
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

            await JsonFormats.AssertWrites(id, ConverterTesting.OptionsFromAdd(format, clock), bearer.Format(format, clock))
                .ConfigureAwait(false);
        }

        [Test]
        [MethodDataSource(typeof(JsonFormats), nameof(JsonFormats.RejectedFormats))]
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
