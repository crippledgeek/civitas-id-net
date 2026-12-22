using System.Diagnostics;
using System.Globalization;
using System.Text;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Internal;
using Civitas.Id.Sweden.Tests.Helpers;

namespace Civitas.Id.Sweden.Tests.Core;

/// <summary>
///     Tests for the static companion methods on <see cref="SwedishOfficialId" />.
/// </summary>
public class SwedishOfficialIdTests
{
    // One valid number of each subtype; THIRD-PARTY-DATA.md says where the fixture files come from.
    private static readonly string ValidPersonalId = OfficialNumbers.Centenarian.Long;
    private static readonly string ValidCoordinationId = OfficialNumbers.CentenarianSamordningsnummer.Long;
    private static readonly string ValidOrganisationId = LegalPersonNumbers.Aktiebolag.Digits; // aktiebolag, in testorganisationsnummer_extended.csv

    public class TryParseAny
    {
        [Test]
        public async Task PersonalIdInput_ReturnsPersonalId()
        {
            var ok = SwedishOfficialId.TryParseAny(ValidPersonalId, out var id);
            await Assert.That(ok).IsTrue();
            await Assert.That(id).IsTypeOf<PersonalId>();
        }

        [Test]
        public async Task CoordinationIdInput_ReturnsCoordinationId()
        {
            var ok = SwedishOfficialId.TryParseAny(ValidCoordinationId, out var id);
            await Assert.That(ok).IsTrue();
            await Assert.That(id).IsTypeOf<CoordinationId>();
        }

        [Test]
        public async Task OrganisationIdInput_ReturnsOrganisationId()
        {
            var ok = SwedishOfficialId.TryParseAny(ValidOrganisationId, out var id);
            await Assert.That(ok).IsTrue();
            await Assert.That(id).IsTypeOf<OrganisationId>();
        }

        [Test]
        [Arguments(null)]
        [Arguments("")]
        [Arguments("garbage")]
        public async Task InvalidInput_ReturnsFalse(string? input)
        {
            var ok = SwedishOfficialId.TryParseAny(input, out var id);
            await Assert.That(ok).IsFalse();
            await Assert.That(id).IsNull();
        }
    }

    public class ParseAny
    {
        [Test]
        public async Task ValidPersonalId_ReturnsInstance()
        {
            var id = SwedishOfficialId.ParseAny(ValidPersonalId);
            await Assert.That(id).IsTypeOf<PersonalId>();
        }

        [Test]
        public async Task WrongLength_ThrowsInvalidIdNumberExceptionWithThatReason()
        {
            try
            {
                _ = SwedishOfficialId.ParseAny("garbage");
                throw new InvalidOperationException("Expected exception not thrown.");
            }
            catch (InvalidIdNumberException ex)
            {
                await Assert.That(ex.Reason).IsEqualTo(InvalidIdNumberReason.InvalidLength);
                await Assert.That(ex.RedactedInput).IsEqualTo("*******");
            }
        }

        [Test]
        public async Task Null_ThrowsArgumentNullException()
        {
            await Assert.That(() => SwedishOfficialId.ParseAny(null!))
                .Throws<ArgumentNullException>();
        }
    }

    public class IsValid
    {
        public static IEnumerable<string> AcceptsAllThreeTypesInputs()
        {
            yield return ValidPersonalId;
            yield return ValidCoordinationId;
            yield return ValidOrganisationId;
        }

        [Test]
        [MethodDataSource(nameof(AcceptsAllThreeTypesInputs))]
        public async Task AcceptsAllThreeTypes(string input)
        {
            await Assert.That(SwedishOfficialId.IsValid(input)).IsTrue();
        }

        [Test]
        [Arguments(null)]
        [Arguments("")]
        [Arguments("garbage")]
        public async Task RejectsInvalid(string? input)
        {
            await Assert.That(SwedishOfficialId.IsValid(input)).IsFalse();
        }
    }

    public class PatternMatching
    {
        private static readonly string[] ExpectedLabels = ["person", "coord", "org"];

        [Test]
        public async Task SwitchExpression_DispatchesByConcreteType()
        {
            // Compile-time verification of the closed-set switch with UnreachableException safety net.
            // C# 14 does NOT recognise sealed-record hierarchies as closed for exhaustiveness;
            // the `_ =>` arm is the documented workaround per the design spec.
            SwedishOfficialId id = PersonalId.Parse(ValidPersonalId);
            var label = id switch
            {
                PersonalId => "person",
                CoordinationId => "coord",
                OrganisationId => "org",
                _ => throw new UnreachableException()
            };
            await Assert.That(label).IsEqualTo("person");
        }

        [Test]
        public async Task SwitchExpression_HandlesAllThreeSubtypes()
        {
            var ids = new SwedishOfficialId[]
            {
                PersonalId.Parse(ValidPersonalId),
                CoordinationId.Parse(ValidCoordinationId),
                OrganisationId.Parse(ValidOrganisationId)
            };

            var labels = ids.Select(id => id switch
            {
                PersonalId => "person",
                CoordinationId => "coord",
                OrganisationId => "org",
                _ => throw new UnreachableException()
            }).ToArray();

            await Assert.That(labels).IsEquivalentTo(ExpectedLabels);
        }
    }

    public class ParseAnyWithTimeProvider
    {
        [Test]
        public async Task ParseAny_NullTimeProvider_Throws()
        {
            await Assert.That(() => SwedishOfficialId.ParseAny(OfficialNumbers.EighteenIn2026.ShortWithHyphen, null!))
                .Throws<ArgumentNullException>();
        }

        [Test]
        public async Task TryParseAny_NullTimeProvider_Throws()
        {
            await Assert.That(() => SwedishOfficialId.TryParseAny(OfficialNumbers.EighteenIn2026.ShortWithHyphen, null!, out _))
                .Throws<ArgumentNullException>();
        }

        [Test]
        public async Task TryParseAny_WithTimeProvider_DispatchesToCoordinationIdBranch()
        {
            var fake = NoonClock.On(new DateOnly(2026, 1, 1));
            var success = SwedishOfficialId.TryParseAny(ValidCoordinationId, fake, out var id);

            await Assert.That(success).IsTrue();
            await Assert.That(id).IsTypeOf<CoordinationId>();
        }

        [Test]
        public async Task TryParseAny_WithTimeProvider_DispatchesToOrganisationIdBranch()
        {
            var fake = NoonClock.On(new DateOnly(2026, 1, 1));
            var success = SwedishOfficialId.TryParseAny(ValidOrganisationId, fake, out var id);

            await Assert.That(success).IsTrue();
            await Assert.That(id).IsTypeOf<OrganisationId>();
        }
    }

    public class ParseAnyWithExplicitToday
    {
        [Test]
        public async Task TryParseAny_StringDateOnly_DispatchesToPersonalIdBranch()
        {
            var ok = SwedishOfficialId.TryParseAny(
                ValidPersonalId, new DateOnly(2026, 5, 10), out var id);
            await Assert.That(ok).IsTrue();
            await Assert.That(id).IsTypeOf<PersonalId>();
        }

        [Test]
        public async Task TryParseAny_StringDateOnly_DispatchesToCoordinationIdBranch()
        {
            var ok = SwedishOfficialId.TryParseAny(
                ValidCoordinationId, new DateOnly(2026, 5, 10), out var id);
            await Assert.That(ok).IsTrue();
            await Assert.That(id).IsTypeOf<CoordinationId>();
        }

        [Test]
        public async Task TryParseAny_StringDateOnly_DispatchesToOrganisationIdBranch()
        {
            var ok = SwedishOfficialId.TryParseAny(
                ValidOrganisationId, new DateOnly(2026, 5, 10), out var id);
            await Assert.That(ok).IsTrue();
            await Assert.That(id).IsTypeOf<OrganisationId>();
        }

        [Test]
        public async Task ParseAny_StringDateOnly_ValidInput_ReturnsParsed()
        {
            var id = SwedishOfficialId.ParseAny(ValidPersonalId, new DateOnly(2026, 5, 10));
            await Assert.That(id).IsTypeOf<PersonalId>();
        }

        [Test]
        public async Task ParseAny_StringDateOnly_InvalidInput_Throws()
        {
            await Assert.That(() =>
                    SwedishOfficialId.ParseAny("not-an-id", new DateOnly(2026, 5, 10)))
                .Throws<InvalidIdNumberException>();
        }

        [Test]
        public async Task TryParseAny_SpanDateOnly_EquivalentToStringOverload()
        {
            var today = new DateOnly(2026, 5, 10);
            var okString = SwedishOfficialId.TryParseAny(ValidPersonalId, today, out var fromString);
            var okSpan = SwedishOfficialId.TryParseAny(
                ValidPersonalId.AsSpan(), today, out var fromSpan);
            await Assert.That(okString).IsTrue();
            await Assert.That(okSpan).IsTrue();
            await Assert.That(fromSpan).IsEqualTo(fromString);
        }

        [Test]
        public async Task TryParseAny_SpanDateOnly_DispatchesToCoordinationIdBranch()
        {
            var ok = SwedishOfficialId.TryParseAny(
                ValidCoordinationId.AsSpan(), new DateOnly(2026, 5, 10), out var id);
            await Assert.That(ok).IsTrue();
            await Assert.That(id).IsTypeOf<CoordinationId>();
        }

        [Test]
        public async Task TryParseAny_SpanDateOnly_DispatchesToOrganisationIdBranch()
        {
            var ok = SwedishOfficialId.TryParseAny(
                ValidOrganisationId.AsSpan(), new DateOnly(2026, 5, 10), out var id);
            await Assert.That(ok).IsTrue();
            await Assert.That(id).IsTypeOf<OrganisationId>();
        }

        [Test]
        public async Task TryParseAny_SpanDateOnly_InvalidInput_ReturnsFalse()
        {
            var ok = SwedishOfficialId.TryParseAny(
                "not-an-id".AsSpan(), new DateOnly(2026, 5, 10), out var id);
            await Assert.That(ok).IsFalse();
            await Assert.That(id).IsNull();
        }

        [Test]
        public async Task ParseAny_SpanDateOnly_InvalidInput_Throws()
        {
            await Assert.That(() =>
                    SwedishOfficialId.ParseAny("not-an-id".AsSpan(), new DateOnly(2026, 5, 10)))
                .Throws<InvalidIdNumberException>();
        }
    }

    public class FormattingThroughTheBase
    {
        private static SwedishOfficialId Centenarian => SwedishOfficialId.ParseAny(OfficialNumbers.Centenarian.Long);

        [Test]
        [Arguments(0, true)]
        [Arguments(-1, false)]
        public async Task EveryDeterministicOverload_InfersTheSeparatorFromToday(int yearsFromTurning100, bool plus)
        {
            var id = Centenarian;
            var hundredthBirthday = OfficialNumbers.Centenarian.BirthDate.AddYears(CentenarySeparator.CentenaryAge);
            var today = hundredthBirthday.AddYears(yearsFromTurning100);
            var expected = plus ? OfficialNumbers.Centenarian.ShortWithPlus : OfficialNumbers.Centenarian.ShortWithHyphen;
            Span<char> chars = stackalloc char[expected.Length];
            Span<byte> bytes = stackalloc byte[expected.Length];
            var wroteChars = id.TryFormat(chars, PnrFormat.ShortFormatWithSeparator, today, out var charCount);
            var wroteBytes = id.TryFormat(bytes, PnrFormat.ShortFormatWithSeparator, today, out var byteCount);
            string[] written =
            [
                id.Format(PnrFormat.ShortFormatWithSeparator, today),
                wroteChars ? new string(chars[..charCount]) : string.Empty,
                wroteBytes ? Encoding.UTF8.GetString(bytes[..byteCount]) : string.Empty
            ];
            await Assert.That(written.IndexesWhere(text => text != expected)).IsEmpty();
        }

        [Test]
        public async Task SpanFormatting_RefusesADestinationOneTooShort()
        {
            var id = Centenarian;
            var length = OfficialNumbers.Centenarian.Long.Length;
            bool[] wrote =
            [
                id.TryFormat(new char[length - 1], out _, "L", CultureInfo.InvariantCulture),
                id.TryFormat(new byte[length - 1], out _, "L", CultureInfo.InvariantCulture)
            ];
            await Assert.That(wrote).DoesNotContain(true);
        }
    }

    public class CountryCodeProperty
    {
        [Test]
        public async Task CountryCode_StaticProperty_IsSE()
        {
            await Assert.That(SwedishOfficialId.CountryCode).IsEqualTo("SE");
        }
    }

    public class RoundTripString
    {
        [Test]
        public async Task MaxRoundTripLength_IsTheLongestForm()
        {
            SwedishOfficialId[] ids =
            [
                PersonalId.Parse(ValidPersonalId),
                CoordinationId.Parse(ValidCoordinationId),
                OrganisationId.Parse(SoleTraders.Number(SoleTraders.All.First()).Long),
                OrganisationId.Parse(ValidOrganisationId)
            ];
            var lengths = ids.Select(id => id.ToRoundTripString().Length).ToList();

            await Assert.That(lengths.Max()).IsEqualTo(SwedishOfficialId.MaxRoundTripLength);
            await Assert.That(lengths.Min()).IsLessThan(SwedishOfficialId.MaxRoundTripLength);
        }

        [Test]
        public async Task PersonalId_IsTheTwelveDigitLongFormat()
        {
            SwedishOfficialId id = PersonalId.Parse(ValidPersonalId);
            await UnprintedAssert.AreEqual(id.ToRoundTripString(), ValidPersonalId).ConfigureAwait(false);
        }

        [Test]
        public async Task CoordinationId_IsTheTwelveDigitLongFormat()
        {
            SwedishOfficialId id = CoordinationId.Parse(ValidCoordinationId);
            await UnprintedAssert.AreEqual(id.ToRoundTripString(), ValidCoordinationId).ConfigureAwait(false);
        }

        [Test]
        [MethodDataSource(typeof(SoleTraders), nameof(SoleTraders.All))]
        public async Task SoleTraderThroughTheBase_IsTheBearersTwelveDigitNumber(SoleTrader kind)
        {
            var number = SoleTraders.Number(kind);
            SwedishOfficialId id = OrganisationId.Parse(number.Long);
            await UnprintedAssert.AreEqual(id.ToRoundTripString(), number.Long).ConfigureAwait(false);
        }

        [Test]
        [MethodDataSource(typeof(SoleTraders), nameof(SoleTraders.All))]
        public async Task SoleTrader_ParsesAnyBackToTheSamePerson(SoleTrader kind)
        {
            var original = OrganisationId.Parse(SoleTraders.Number(kind).Long);
            var read = SwedishOfficialId.ParseAny(original.ToRoundTripString());
            await UnprintedAssert.AreEqual(read, original.ToPhysicalPersonId()).ConfigureAwait(false);
        }
    }
}
