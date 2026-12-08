using System.Globalization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Fakers;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Tests.Helpers;
using Microsoft.Extensions.Time.Testing;

namespace Civitas.Id.Sweden.Tests.Core;

/// <summary>
///     Tests for <see cref="OrganisationId" />, grouped by concern.
/// </summary>
public class OrganisationIdTests
{
    // From testorganisationsnummer_extended.csv:
    // Telefonaktiebolaget LM Ericsson, AktiebolagOvriga
    // (556xxx is the pre-2015 Aktiebolag range — NOT EuropakooperativEgtsEric
    // despite the "55" first-two-digit prefix; see OrganisationId.Form remarks).
    private static readonly string ValidShort = LegalPersonNumbers.Aktiebolag.Digits;
    private static readonly string ValidLong = LegalPersonNumbers.Aktiebolag.WithSixteenPrefix; // 12-digit form
    private static readonly string ValidWithHyphen = LegalPersonNumbers.Aktiebolag.WithHyphen; // hyphen separator

    public class Parsing
    {
        public static IEnumerable<string> IsValidAcceptsKnownValidInputs()
        {
            yield return ValidShort;
            yield return ValidLong;
            yield return ValidWithHyphen;
        }

        [Test]
        [MethodDataSource(nameof(IsValidAcceptsKnownValidInputs))]
        public async Task IsValid_AcceptsKnownValid(string input)
        {
            await Assert.That(OrganisationId.IsValid(input)).IsTrue();
        }

        public static IEnumerable<string?> IsValidRejectsInvalidInputs()
        {
            yield return null;
            yield return "";
            yield return "abc";
            yield return LegalPersonNumbers.Aktiebolag.WithWrongCheckDigit; // wrong checksum
            yield return LegalPersonNumbers.Aktiebolag.WithPersonCentury; // 12-digit form but century is "19", not "16"
        }

        [Test]
        [MethodDataSource(nameof(IsValidRejectsInvalidInputs))]
        public async Task IsValid_RejectsInvalid(string? input)
        {
            await Assert.That(OrganisationId.IsValid(input)).IsFalse();
        }

        public static IEnumerable<string> IsValidAcceptsEnskildFirmaInputs()
        {
            yield return OfficialNumbers.Modern.Long; // personnummer shape
            yield return OfficialNumbers.CentenarianSamordningsnummer.Long; // samordningsnummer shape
        }

        [Test]
        [MethodDataSource(nameof(IsValidAcceptsEnskildFirmaInputs))]
        public async Task IsValid_AcceptsEnskildFirma(string input)
        {
            // Re-classified from IsValid_RejectsInvalid: with Enskild firma support,
            // 12-digit person-shape orgnummer with valid Luhn now parse successfully.
            await Assert.That(OrganisationId.IsValid(input)).IsTrue();
        }

        [Test]
        public async Task Parse_TwelveDigitForm_StripsSixteenPrefix()
        {
            var id = OrganisationId.Parse(ValidLong);
            await Assert.That(id.ShortFormat()).IsEqualTo(ValidShort);
        }

        [Test]
        public async Task Parse_HyphenForm_StripsSeparator()
        {
            var id = OrganisationId.Parse(ValidWithHyphen);
            await Assert.That(id.ShortFormat()).IsEqualTo(ValidShort);
        }

        [Test]
        public async Task Parse_Invalid_ThrowsInvalidIdNumberException()
        {
            await Assert.That(() => OrganisationId.Parse("nonsense"))
                .Throws<InvalidIdNumberException>();
        }

        [Test]
        public async Task Parse_Null_ThrowsArgumentNullException()
        {
            await Assert.That(() => OrganisationId.Parse(null!))
                .Throws<ArgumentNullException>();
        }

        [Test]
        public async Task TryParse_Valid_ReturnsTrue()
        {
            var ok = OrganisationId.TryParse(ValidShort, out var id);
            await Assert.That(ok).IsTrue();
            await Assert.That(id).IsNotNull();
        }

        [Test]
        public async Task EquivalentForms_AreEqual()
        {
            // 10-digit, 12-digit-with-16-prefix, and hyphenated all canonicalise to the same thing.
            var a = OrganisationId.Parse(ValidShort);
            var b = OrganisationId.Parse(ValidLong);
            var c = OrganisationId.Parse(ValidWithHyphen);
            await Assert.That(a).IsEqualTo(b);
            await Assert.That(b).IsEqualTo(c);
            await Assert.That(a.GetHashCode()).IsEqualTo(b.GetHashCode());
        }
    }

    public class ParsableContract
    {
        [Test]
        public async Task IParsable_TryParse_DelegatesToConvenience()
        {
            var ok = TryParseGeneric<OrganisationId>(ValidShort, out var id);
            await Assert.That(ok).IsTrue();
            await Assert.That(id).IsNotNull();
        }

        [Test]
        public async Task ISpanParsable_TryParse_AcceptsSpan()
        {
            var ok = OrganisationId.TryParse(ValidShort.AsSpan(), CultureInfo.InvariantCulture, out var id);
            await Assert.That(ok).IsTrue();
            await Assert.That(id).IsNotNull();
        }

        [Test]
        public async Task ISpanParsable_Parse_ThrowsOnInvalidSpan()
        {
            await Assert.That(() => OrganisationId.Parse("garbage".AsSpan(), CultureInfo.InvariantCulture))
                .Throws<InvalidIdNumberException>();
        }

        private static bool TryParseGeneric<T>(string input, out T? value) where T : IParsable<T>
        {
            return T.TryParse(input, null, out value);
        }
    }

    public class Properties
    {
        [Test]
        public async Task Form_DerivedFromFirstTwoDigits()
        {
            // Telefonaktiebolaget LM Ericsson. The 556xxx and 559xxx ranges are
            // Aktiebolag (form 49), NOT EuropakooperativEgtsEric — see OrganisationId.Form remarks
            // and the 556/559 regression suite below.
            var id = OrganisationId.Parse(ValidShort);
            await Assert.That(id.Form).IsEqualTo(OrganisationForm.AktiebolagOvriga);
        }

        [Test]
        public async Task NumberType_LegalPerson()
        {
            var id = OrganisationId.Parse(ValidShort);
            await Assert.That(id.NumberType).IsEqualTo(OrganisationNumberType.LegalPerson);
        }

        [Test]
        public async Task Form_LegalPersonWithPersonShapedMiddleDigits_NotMisclassifiedAsPhysical()
        {
            // An Aktiebolag — positions 2-3 = "61" coincidentally falls
            // in the [61,91] samordningsnummer day-offset range, but this is a legal-person
            // orgnummer (parsed without _personCentury). Form must NOT return None.
            var id = OrganisationId.Parse(LegalPersonNumbers.OtherAktiebolag.Digits);
            await Assert.That(id.Form).IsNotEqualTo(OrganisationForm.None);
            await Assert.That(id.NumberType).IsEqualTo(OrganisationNumberType.LegalPerson);
        }
    }

    public class Formatting
    {
        [Test]
        public async Task LongFormat_LegalPerson_TenDigitsNoPrefix()
        {
            var id = OrganisationId.Parse(ValidShort);
            // Per Lag 1974:174 §4, organisationsnummer is 10 digits; "16" is input-only legacy.
            await Assert.That(id.LongFormat()).IsEqualTo(LegalPersonNumbers.Aktiebolag.Digits);
        }

        [Test]
        public async Task LongFormat_LegalPerson_EqualsShortFormat()
        {
            var id = OrganisationId.Parse(ValidShort);
            await UnprintedAssert.AreEqual(id.LongFormat(), id.ShortFormat()).ConfigureAwait(false);
        }

        [Test]
        public async Task ShortFormat_TenDigits()
        {
            var id = OrganisationId.Parse(ValidShort);
            await Assert.That(id.ShortFormat()).IsEqualTo(ValidShort);
        }

        [Test]
        public async Task Format_ShortFormatWithStandardSeparator_HyphenAtSix()
        {
            var id = OrganisationId.Parse(ValidShort);
            await Assert.That(id.Format(PnrFormat.ShortFormatWithStandardSeparator))
                .IsEqualTo(LegalPersonNumbers.Aktiebolag.WithHyphen);
        }

        [Test]
        public async Task Format_LongFormatWithStandardSeparator_LegalPersonNoSixteenPrefix()
        {
            var id = OrganisationId.Parse(ValidShort);
            await Assert.That(id.Format(PnrFormat.LongFormatWithStandardSeparator))
                .IsEqualTo(LegalPersonNumbers.Aktiebolag.WithHyphen);
        }

        [Test]
        public async Task Format_LongFormatWithSeparator_NeverPlus()
        {
            // Orgnummer don't have age semantics — separator is always '-'.
            var id = OrganisationId.Parse(ValidShort);
            var formatted = id.Format(PnrFormat.LongFormatWithSeparator);
            await UnprintedAssert.HasSeparator(formatted, '-').ConfigureAwait(false);
        }

        [Test]
        public async Task Format_InvalidEnumValue_ThrowsArgumentOutOfRange()
        {
            var id = OrganisationId.Parse(ValidShort);
            await Assert.That(() => id.Format((PnrFormat)999))
                .Throws<ArgumentOutOfRangeException>();
        }
    }

    public class FromValidatedFactory
    {
        [Test]
        public async Task FromValidated_ValidLegalPerson_ReturnsOrganisationId()
        {
            // Telefonaktiebolaget LM Ericsson. Pre-2015 Aktiebolag (form 49)
            // despite the "55" first-two-digit prefix.
            var id = OrganisationId.FromValidated(LegalPersonNumbers.Aktiebolag.Digits);

            await Assert.That(id.Form).IsEqualTo(OrganisationForm.AktiebolagOvriga);
            await Assert.That(id.LongFormat()).IsEqualTo(LegalPersonNumbers.Aktiebolag.Digits);
            await Assert.That(id.NumberType).IsEqualTo(OrganisationNumberType.LegalPerson);
        }
    }

    /// <summary>
    ///     Regression: <see cref="OrganisationId.Form" /> previously returned
    ///     <see cref="OrganisationForm.EuropakooperativEgtsEric" /> for all orgnummer
    ///     starting with "55", including the pre-2015 Aktiebolag range <c>556…</c>
    ///     and the post-2015 Aktiebolag range <c>559…</c>. Per Bolagsverket's
    ///     2015-01-12 announcement, both sub-ranges are Aktiebolag (form 49).
    /// </summary>
    public class FormRecognises556And559AsAktiebolag
    {
        public static IEnumerable<string> FormFor556And559PrefixIsAktiebolagOvrigaInputs()
        {
            yield return LegalPersonNumbers.Aktiebolag.Digits; // Telefonaktiebolaget LM Ericsson (pre-2015)
            yield return LegalPersonNumbers.OtherAktiebolag.Digits; // Synthetic 556 from fixture row
            yield return LegalPersonNumbers.Aktiebolag559.Digits; // Post-2015 issuance from fixture row
        }

        [Test]
        [MethodDataSource(nameof(FormFor556And559PrefixIsAktiebolagOvrigaInputs))]
        public async Task Form_For_556_And_559_Prefix_Is_AktiebolagOvriga(string orgnr)
        {
            var id = OrganisationId.Parse(orgnr);
            await Assert.That(id.Form).IsEqualTo(OrganisationForm.AktiebolagOvriga);
            await Assert.That(id.NumberType).IsEqualTo(OrganisationNumberType.LegalPerson);
        }

        [Test]
        public async Task Form_For_GenuineEuropakooperativRange_IsEuropakooperativEgtsEric()
        {
            // The faker's third and fourth digits are 21-32, so the number starts with 552 or 553: in the
            // genuine Europakooperativ sub-range, outside the 556/559 Aktiebolag carve-outs.
            var tenDigits = OrganisationIdFaker.WithSeed(1)
                .Generate(OrganisationForm.EuropakooperativEgtsEric).LongFormat();
            await Assert.That(tenDigits.AsSpan(0, 3) is "552" or "553").IsTrue();

            var id = OrganisationId.Parse(tenDigits);
            await Assert.That(id.Form).IsEqualTo(OrganisationForm.EuropakooperativEgtsEric);
            await Assert.That(id.NumberType).IsEqualTo(OrganisationNumberType.LegalPerson);
        }
    }

    public class EnskildFirma
    {
        // Personnummer-shape Enskild firma orgnummer, born 1890-01-01.
        private static readonly string EnskildFirmaPersonShape = OfficialNumbers.Centenarian.Long;

        // Samordningsnummer-shape Enskild firma, born 2000-06-06 (encoded day 66).
        private static readonly string EnskildFirmaCoordShape = OfficialNumbers.ModernSamordningsnummer.Long;

        [Test]
        public async Task PersonnummerShape_Parses()
        {
            var id = OrganisationId.Parse(EnskildFirmaPersonShape);
            await Assert.That(id.NumberType).IsEqualTo(OrganisationNumberType.PhysicalPerson);
            await Assert.That(id.Form).IsEqualTo(OrganisationForm.None);
            await UnprintedAssert.AreEqual(id.ShortFormat(), OfficialNumbers.Centenarian.Short).ConfigureAwait(false);
        }

        [Test]
        public async Task SamordningsnummerShape_Parses()
        {
            var id = OrganisationId.Parse(EnskildFirmaCoordShape);
            await Assert.That(id.NumberType).IsEqualTo(OrganisationNumberType.PhysicalPerson);
            await Assert.That(id.Form).IsEqualTo(OrganisationForm.None);
            await Assert.That(id.ShortFormat()).IsEqualTo(OfficialNumbers.ModernSamordningsnummer.Short);
        }

        [Test]
        public async Task PlusSeparator_Accepted()
        {
            // '+' is written from the calendar year the bearer turns 100.
            var id = OrganisationId.Parse(OfficialNumbers.Centenarian.LongWithPlus);
            await Assert.That(id).IsNotNull();
            await Assert.That(id.NumberType).IsEqualTo(OrganisationNumberType.PhysicalPerson);
        }

        [Test]
        public async Task SePrefix_Accepted()
        {
            var id = OrganisationId.Parse($"SE{OfficialNumbers.Centenarian.Long}");
            await Assert.That(id).IsNotNull();
        }

        [Test]
        public async Task TenDigitForm_Rejected()
        {
            // 10-digit personnummer-shape input has no explicit century — reject as ambiguous.
            await Assert.That(OrganisationId.IsValid(OfficialNumbers.Centenarian.Short)).IsFalse();
        }

        [Test]
        public async Task InvalidCenturyForLegal_Rejected()
        {
            // Legal-person 12-digit form requires "16" prefix; "19" is not valid for a legal-person orgnummer.
            await Assert.That(OrganisationId.IsValid(LegalPersonNumbers.Aktiebolag.WithPersonCentury)).IsFalse();
        }

        [Test]
        public async Task LongFormat_TenDigitsRegardlessOfShape()
        {
            // Per Lag (1974:174) §4, organisationsnummer is always 10 digits.
            // The 12-digit personnummer view of Enskild firma is available via ToPhysicalPersonId().
            var id = OrganisationId.Parse(EnskildFirmaPersonShape);
            await UnprintedAssert.AreEqual(id.LongFormat(), OfficialNumbers.Centenarian.Short).ConfigureAwait(false);
        }

        [Test]
        public async Task LongFormat_EqualsShortFormat()
        {
            var id = OrganisationId.Parse(EnskildFirmaPersonShape);
            await UnprintedAssert.AreEqual(id.LongFormat(), id.ShortFormat()).ConfigureAwait(false);
        }

        [Test]
        public async Task ToPhysicalPersonId_LongFormat_HasRealCentury()
        {
            // The 12-digit personnummer view IS available via the cross-conversion.
            var org = OrganisationId.Parse(EnskildFirmaPersonShape);
            var person = org.ToPhysicalPersonId();
            await Assert.That(person).IsNotNull();
            await Assert.That(person!.LongFormat()).IsEqualTo(OfficialNumbers.Centenarian.Long);
        }

        [Test]
        public async Task ToPhysicalPersonId_EnskildFirma_ReturnsCorrectSubtype()
        {
            // Smoke test for the short-circuit factory path: confirms the result is a
            // PersonalId (not CoordinationId) and decodes the expected BirthDate.
            var org = OrganisationId.Parse(EnskildFirmaPersonShape);
            var person = org.ToPhysicalPersonId();
            await Assert.That(person).IsTypeOf<PersonalId>();
            await Assert.That(person!.BirthDate).IsEqualTo(new DateOnly(1890, 1, 1));
        }

        [Test]
        public async Task ShortFormat_DropsCentury()
        {
            var id = OrganisationId.Parse(EnskildFirmaPersonShape);
            await UnprintedAssert.AreEqual(id.ShortFormat(), OfficialNumbers.Centenarian.Short).ConfigureAwait(false);
        }

        [Test]
        public async Task Format_LongFormatWithStandardSeparator_TenDigitsHyphenated()
        {
            var id = OrganisationId.Parse(EnskildFirmaPersonShape);
            await UnprintedAssert.AreEqual(id.Format(PnrFormat.LongFormatWithStandardSeparator), OfficialNumbers.Centenarian.ShortWithHyphen)
                .ConfigureAwait(false);
        }

        [Test]
        public async Task Format_LongFormatWithSeparator_PlusForCentenarianEnskildFirma()
        {
            // Born 1890, age 136+ today → '+' separator (Swedish convention)
            var id = OrganisationId.Parse(EnskildFirmaPersonShape);
            var formatted = id.Format(PnrFormat.LongFormatWithSeparator);
            await UnprintedAssert.AreEqual(formatted, OfficialNumbers.Centenarian.ShortWithPlus).ConfigureAwait(false);
        }

        [Test]
        public async Task ToString_IsTheTenDigitForm()
        {
            var id = OrganisationId.Parse(EnskildFirmaPersonShape);
            await UnprintedAssert.AreEqual(id.ToString(), OfficialNumbers.Centenarian.Short).ConfigureAwait(false);
        }

        [Test]
        public async Task SixteenPrefixOnPersonShape_Rejected()
        {
            // Century "16" with personnummer-shape month/day.
            // Must be rejected: no one is born in 1600-something.
            await Assert.That(OrganisationId.IsValid($"16{OfficialNumbers.Centenarian.Short}")).IsFalse();
        }
    }

    public class RoundTripString
    {
        public static IEnumerable<SoleTrader> SoleTraderKinds() => SoleTraders.All;

        [Test]
        public async Task LegalPerson_IsTheTenDigitNumber()
        {
            var id = OrganisationId.Parse(ValidShort);
            await Assert.That(id.ToRoundTripString()).IsEqualTo(ValidShort);
        }

        [Test]
        public async Task LegalPerson_FromSixteenPrefixedInput_DropsThePrefix()
        {
            var id = OrganisationId.Parse(ValidLong);
            await Assert.That(id.ToRoundTripString()).IsEqualTo(ValidShort);
        }

        [Test]
        public async Task LegalPerson_ParsesBackToAnEqualValue()
        {
            var original = OrganisationId.Parse(ValidWithHyphen);
            await Assert.That(OrganisationId.Parse(original.ToRoundTripString())).IsEqualTo(original);
        }

        [Test]
        [MethodDataSource(nameof(SoleTraderKinds))]
        public async Task SoleTrader_IsTheBearersTwelveDigitNumber(SoleTrader kind)
        {
            var number = SoleTraders.Number(kind);
            var id = OrganisationId.Parse(number.Long);
            await UnprintedAssert.AreEqual(id.ToRoundTripString(), number.Long).ConfigureAwait(false);
        }

        [Test]
        [MethodDataSource(nameof(SoleTraderKinds))]
        public async Task SoleTrader_FromSeparatedInput_IsTheBearersTwelveDigitNumber(SoleTrader kind)
        {
            var number = SoleTraders.Number(kind);
            var id = OrganisationId.Parse(number.LongWithHyphen);
            await UnprintedAssert.AreEqual(id.ToRoundTripString(), number.Long).ConfigureAwait(false);
        }

        [Test]
        [MethodDataSource(nameof(SoleTraderKinds))]
        public async Task SoleTrader_ParsesBackToAnEqualValue(SoleTrader kind)
        {
            var original = OrganisationId.Parse(SoleTraders.Number(kind).Long);
            var roundTripped = OrganisationId.Parse(original.ToRoundTripString());
            await UnprintedAssert.AreEqual(roundTripped, original).ConfigureAwait(false);
        }

        [Test]
        [MethodDataSource(nameof(SoleTraderKinds))]
        public async Task SoleTrader_IsThePhysicalPersonIdsLongFormat(SoleTrader kind)
        {
            var id = OrganisationId.Parse(SoleTraders.Number(kind).Long);
            await UnprintedAssert.AreEqual(id.ToRoundTripString(), id.ToPhysicalPersonId()!.LongFormat())
                .ConfigureAwait(false);
        }
    }

    public class TimeProviderFormatting
    {
        // Enskild firma born 1895-06-01 — bears a real personnummer century;
        // written with the "+" separator from 1995-01-01 (Stockholm).
        private static readonly string EnskildFirmaHundredIn1995 = OfficialNumbers.HundredIn1995.Long;

        private static FakeTimeProvider StockholmFake(DateTimeOffset utcNow)
        {
            return new FakeTimeProvider(utcNow);
        }

        [Test]
        public async Task Format_LongFormatWithSeparator_BeforeCentenaryYearInStockholm_UsesHyphen()
        {
            // 1994-12-31 23:59:59 CET (UTC 22:59:59) — the year before the bearer turns 100, separator '-'.
            var fake = StockholmFake(new DateTimeOffset(1994, 12, 31, 22, 59, 59, TimeSpan.Zero));
            var id = OrganisationId.Parse(EnskildFirmaHundredIn1995);
            var formatted = id.Format(PnrFormat.LongFormatWithSeparator, fake);

            await UnprintedAssert.HasSeparator(formatted, '-').ConfigureAwait(false);
        }

        [Test]
        public async Task Format_LongFormatWithSeparator_FromCentenaryYearInStockholm_UsesPlus()
        {
            // 1994-12-31 23:00 UTC = 1995-01-01 00:00 CET — Stockholm entered the year
            // the bearer turns 100, separator '+'.
            var fake = StockholmFake(new DateTimeOffset(1994, 12, 31, 23, 0, 0, TimeSpan.Zero));
            var id = OrganisationId.Parse(EnskildFirmaHundredIn1995);
            var formatted = id.Format(PnrFormat.LongFormatWithSeparator, fake);

            await UnprintedAssert.HasSeparator(formatted, '+').ConfigureAwait(false);
        }

        [Test]
        public async Task Format_NullTimeProvider_Throws()
        {
            var id = OrganisationId.Parse(EnskildFirmaHundredIn1995);
            await Assert.That(() => id.Format(PnrFormat.LongFormatWithSeparator, null!))
                .Throws<ArgumentNullException>();
        }

        [Test]
        public async Task Format_LegalPerson_TimeProviderHasNoEffect_AlwaysHyphen()
        {
            // Legal-person orgnummer never use '+' regardless of time provider —
            // the centenarian convention is Enskild-firma-only.
            var fake = StockholmFake(new DateTimeOffset(1995, 5, 31, 22, 30, 0, TimeSpan.Zero));
            var id = OrganisationId.Parse(ValidShort);
            var formatted = id.Format(PnrFormat.LongFormatWithSeparator, fake);

            await UnprintedAssert.HasSeparator(formatted, '-').ConfigureAwait(false);
        }
    }

    public class ParsingWithExplicitToday
    {
        // Enskild firma born 1895-06-01 — bears a real personnummer century;
        // written with the "+" separator from 1995-01-01.
        private static readonly string EnskildFirmaHundredIn1995 = OfficialNumbers.HundredIn1995.Long;

        [Test]
        public async Task Parse_StringDateOnly_ReturnsValidOrganisationId()
        {
            var today = new DateOnly(2026, 5, 10);
            var id = OrganisationId.Parse(ValidShort, today);
            await Assert.That(id.LongFormat()).IsEqualTo(ValidShort);
        }

        [Test]
        public async Task TryParse_StringDateOnly_TodayIgnored_ProducesSameResultAsZeroArg()
        {
            // OrganisationId.TryParse has no clock dependency; today is API-consistency-only.
            var ok1 = OrganisationId.TryParse(ValidShort, new DateOnly(2026, 5, 10), out var withFar);
            var ok2 = OrganisationId.TryParse(ValidShort, new DateOnly(1900, 1, 1), out var withNear);

            await Assert.That(ok1).IsTrue();
            await Assert.That(ok2).IsTrue();
            await Assert.That(withFar).IsEqualTo(withNear);
        }

        [Test]
        public async Task Parse_SpanDateOnly_EquivalentToStringOverload()
        {
            var today = new DateOnly(2026, 5, 10);
            var fromString = OrganisationId.Parse(ValidShort, today);
            var fromSpan = OrganisationId.Parse(ValidShort.AsSpan(), today);
            await Assert.That(fromSpan).IsEqualTo(fromString);
        }

        [Test]
        public async Task TryParse_SpanDateOnly_EmptyInput_ReturnsFalse()
        {
            var ok = OrganisationId.TryParse(ReadOnlySpan<char>.Empty, new DateOnly(2026, 5, 10), out var result);
            await Assert.That(ok).IsFalse();
            await Assert.That(result).IsNull();
        }

        [Test]
        public async Task Format_LegalPerson_DateOnly_NoSeparatorFlipRegardlessOfDate()
        {
            var legal = OrganisationId.Parse(ValidShort);
            var farFuture = legal.Format(PnrFormat.LongFormatWithSeparator, new DateOnly(2099, 1, 1));
            var farPast = legal.Format(PnrFormat.LongFormatWithSeparator, new DateOnly(1900, 1, 1));
            await UnprintedAssert.HasSeparator(farFuture, '-').ConfigureAwait(false);
            await Assert.That(farFuture).IsEqualTo(farPast);
        }

        [Test]
        public async Task Format_EnskildFirmaCentenarian_DateOnly_SeparatorFlipsOnFirstDayOfCentenaryYear()
        {
            var enskild = OrganisationId.Parse(EnskildFirmaHundredIn1995);

            var lastDayBefore = enskild.Format(PnrFormat.LongFormatWithSeparator, new DateOnly(1994, 12, 31));
            var firstDay = enskild.Format(PnrFormat.LongFormatWithSeparator, new DateOnly(1995, 1, 1));

            await UnprintedAssert.HasSeparator(lastDayBefore, '-').ConfigureAwait(false);
            await UnprintedAssert.HasSeparator(firstDay, '+').ConfigureAwait(false);
        }
    }
}
