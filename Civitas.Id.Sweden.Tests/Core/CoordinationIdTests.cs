using System.Globalization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Internal;
using Civitas.Id.Sweden.Tests.Helpers;
using Microsoft.Extensions.Time.Testing;

namespace Civitas.Id.Sweden.Tests.Core;

/// <summary>
///     Tests for <see cref="CoordinationId" />, grouped by concern via nested classes
///     (Phil Haack pattern; TUnit-supported).
/// </summary>
public class CoordinationIdTests
{
    // Male, born 1914-01-08 (encoded day 68).
    private static readonly string ValidPin12 = OfficialNumbers.CentenarianSamordningsnummer.Long;
    private static readonly string ValidPin10 = OfficialNumbers.CentenarianSamordningsnummer.Short;

    // Female, born 1914-06-05 (encoded day 65)
    private static readonly string ValidPinFemale = OfficialNumbers.CentenarianFemaleSamordningsnummer.Long;

    public class Parsing
    {
        public static IEnumerable<string> IsValidAcceptsKnownValidInputs()
        {
            yield return ValidPin12;
            yield return OfficialNumbers.ModernSamordningsnummer.ShortWithHyphen;
        }

        [Test]
        [MethodDataSource(nameof(IsValidAcceptsKnownValidInputs))]
        public async Task IsValid_AcceptsKnownValid(string input)
        {
            await Assert.That(CoordinationId.IsValid(input)).IsTrue();
        }

        [Test]
        [Arguments(null)]
        [Arguments("")]
        [Arguments("abc")]
        public async Task IsValid_RejectsInvalid(string? input)
        {
            await Assert.That(CoordinationId.IsValid(input)).IsFalse();
        }

        [Test]
        public async Task Parse_Valid_ReturnsInstance()
        {
            var id = CoordinationId.Parse(ValidPin12);
            await Assert.That(id).IsNotNull();
        }

        [Test]
        public async Task Parse_Invalid_ThrowsInvalidIdNumberException()
        {
            await Assert.That(() => CoordinationId.Parse("nonsense"))
                .Throws<InvalidIdNumberException>();
        }

        [Test]
        public async Task Parse_Null_ThrowsArgumentNullException()
        {
            await Assert.That(() => CoordinationId.Parse(null!))
                .Throws<ArgumentNullException>();
        }

        [Test]
        public async Task RejectsPersonalIdDay()
        {
            // A real day, not one + 60 — a personnummer, not coordination
            await Assert.That(CoordinationId.IsValid(OfficialNumbers.Centenarian.Long)).IsFalse();
        }

        [Test]
        public async Task RejectsOrganisationMonth()
        {
            // An aktiebolag's number after a person's century: its month, 60, is a legal person's
            await Assert.That(CoordinationId.IsValid(LegalPersonNumbers.Aktiebolag.WithPersonCentury)).IsFalse();
        }

        [Test]
        public async Task TryParse_Valid_ReturnsTrue()
        {
            var ok = CoordinationId.TryParse(ValidPin12, out var id);
            await Assert.That(ok).IsTrue();
            await Assert.That(id).IsNotNull();
        }

        [Test]
        public async Task TryParse_Invalid_ReturnsFalse()
        {
            var ok = CoordinationId.TryParse("garbage", out var id);
            await Assert.That(ok).IsFalse();
            await Assert.That(id).IsNull();
        }
    }

    public class ParsingWithExplicitToday
    {
        [Test]
        public async Task Parse_StringDateOnly_TwelveDigit_ParsesRegardlessOfToday()
        {
            // 12-digit input has explicit century; today is irrelevant for century inference.
            var idFar = CoordinationId.Parse(ValidPin12, new DateOnly(2099, 1, 1));
            var idNear = CoordinationId.Parse(ValidPin12, new DateOnly(1900, 1, 1));
            await Assert.That(idFar).IsEqualTo(idNear);
            await Assert.That(idFar.WholeBirthDate().Year).IsEqualTo(1914);
        }

        [Test]
        public async Task TryParse_StringDateOnly_NullInput_ReturnsFalseAndNullResult()
        {
            var ok = CoordinationId.TryParse(null, new DateOnly(2026, 5, 10), out var result);
            await Assert.That(ok).IsFalse();
            await Assert.That(result).IsNull();
        }

        [Test]
        public async Task TryParse_StringDateOnly_ValidInput_ReturnsTrueAndNonNullResult()
        {
            var ok = CoordinationId.TryParse(ValidPin12, new DateOnly(2026, 5, 10), out var result);
            await Assert.That(ok).IsTrue();
            await Assert.That(result).IsNotNull();
        }

        [Test]
        public async Task Parse_SpanDateOnly_EquivalentToStringOverload()
        {
            var today = new DateOnly(2026, 5, 10);
            var fromString = CoordinationId.Parse(ValidPin12, today);
            var fromSpan = CoordinationId.Parse(ValidPin12.AsSpan(), today);
            await Assert.That(fromSpan).IsEqualTo(fromString);
        }

        [Test]
        public async Task TryParse_SpanDateOnly_EquivalentToStringOverload()
        {
            var today = new DateOnly(2026, 5, 10);

            var okString = CoordinationId.TryParse(ValidPin12, today, out var fromString);
            var okSpan = CoordinationId.TryParse(ValidPin12.AsSpan(), today, out var fromSpan);

            await Assert.That(okString).IsTrue();
            await Assert.That(okSpan).IsTrue();
            await Assert.That(fromSpan).IsEqualTo(fromString);
        }

        [Test]
        public async Task DateOnlyParse_AndTimeProviderParse_AreEquivalentForSameStockholmDate()
        {
            // FakeTimeProvider pinned to UTC noon on 2026-05-10 → Stockholm civil date 2026-05-10 (CEST 14:00).
            var today = new DateOnly(2026, 5, 10);
            var fake = new FakeTimeProvider(new DateTimeOffset(2026, 5, 10, 12, 0, 0, TimeSpan.Zero));

            var fromDateOnly = CoordinationId.Parse(ValidPin12, today);
            var fromTimeProvider = CoordinationId.Parse(ValidPin12, fake);

            await Assert.That(fromDateOnly).IsEqualTo(fromTimeProvider);
        }
    }

    public class ParsableContract
    {
        [Test]
        public async Task IParsable_TryParse_DelegatesToConvenience()
        {
            var ok = TryParseGeneric<CoordinationId>(ValidPin12, out var id);
            await Assert.That(ok).IsTrue();
            await Assert.That(id).IsNotNull();
        }

        [Test]
        public async Task ISpanParsable_TryParse_AcceptsSpan()
        {
            var ok = CoordinationId.TryParse(ValidPin12.AsSpan(), CultureInfo.InvariantCulture, out var id);
            await Assert.That(ok).IsTrue();
            await Assert.That(id).IsNotNull();
        }

        [Test]
        public async Task ISpanParsable_Parse_AcceptsSpan()
        {
            var id = CoordinationId.Parse(ValidPin12.AsSpan(), CultureInfo.InvariantCulture);
            await Assert.That(id).IsNotNull();
        }

        [Test]
        public async Task ISpanParsable_Parse_InvalidThrows()
        {
            await Assert.That(() => CoordinationId.Parse("nope".AsSpan(), CultureInfo.InvariantCulture))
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
        public async Task BirthDate_DecodesEncodedDay()
        {
            // Encoded day 68 → real day 8
            var id = CoordinationId.Parse(ValidPin12);
            await Assert.That(id.WholeBirthDate()).IsEqualTo(new DateOnly(1914, 1, 8));
        }

        [Test]
        public async Task IsMale_ForOddGenderDigit()
        {
            // Gender digit '9' (position 10), odd → male
            var id = CoordinationId.Parse(ValidPin12);
            await Assert.That(id.IsMale).IsTrue();
            await Assert.That(id.IsFemale).IsFalse();
        }

        [Test]
        public async Task IsFemale_ForEvenGenderDigit()
        {
            // Gender digit '8' (position 10), even → female
            var id = CoordinationId.Parse(ValidPinFemale);
            await Assert.That(id.IsFemale).IsTrue();
            await Assert.That(id.IsMale).IsFalse();
        }
    }

    public class Formatting
    {
        [Test]
        public async Task LongFormat_TwelveDigitsWithEncodedDay()
        {
            var id = CoordinationId.Parse(ValidPin12);
            await Assert.That(id.LongFormat()).IsEqualTo(ValidPin12);
        }

        [Test]
        public async Task ShortFormat_TenDigitsWithEncodedDay()
        {
            var id = CoordinationId.Parse(ValidPin12);
            await UnprintedAssert.AreEqual(id.ShortFormat(), ValidPin10).ConfigureAwait(false);
        }

        [Test]
        public async Task Format_LongFormatWithStandardSeparator()
        {
            var id = CoordinationId.Parse(ValidPin12);
            await Assert.That(id.Format(PnrFormat.LongFormatWithStandardSeparator))
                .IsEqualTo(OfficialNumbers.CentenarianSamordningsnummer.LongWithHyphen);
        }

        [Test]
        public async Task Format_ShortFormatWithStandardSeparator()
        {
            var id = CoordinationId.Parse(ValidPin12);
            await UnprintedAssert.AreEqual(id.Format(PnrFormat.ShortFormatWithStandardSeparator), OfficialNumbers.CentenarianSamordningsnummer.ShortWithHyphen)
                .ConfigureAwait(false);

            var under100 = CoordinationId.Parse(OfficialNumbers.ModernSamordningsnummer.Long);
            await UnprintedAssert.AreEqual(under100.Format(PnrFormat.ShortFormatWithStandardSeparator), OfficialNumbers.ModernSamordningsnummer.ShortWithHyphen)
                .ConfigureAwait(false);
        }

        [Test]
        public async Task Format_LongFormatWithSeparator_PlusForCentenarian()
        {
            var id = CoordinationId.Parse(ValidPin12);
            var formatted = id.Format(PnrFormat.LongFormatWithSeparator);
            await Assert.That(formatted).EndsWith("+2396");
        }

        [Test]
        public async Task Format_InvalidEnumValue_ThrowsArgumentOutOfRange()
        {
            var id = CoordinationId.Parse(ValidPin12);
            await Assert.That(() => id.Format(UndefinedFormat.Value))
                .Throws<ArgumentOutOfRangeException>();
        }
    }

    public class TimeProviderParsing
    {
        private static FakeTimeProvider StockholmFake(DateTimeOffset utcNow)
        {
            return new FakeTimeProvider(utcNow);
        }

        [Test]
        public async Task Parse_TwoDigitYear_UsesProviderYearForCenturyInference()
        {
            var fake = StockholmFake(new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero));
            var id = CoordinationId.Parse(OfficialNumbers.ModernSamordningsnummer.ShortWithHyphen, fake);
            await Assert.That(id.WholeBirthDate()).IsEqualTo(OfficialNumbers.ModernSamordningsnummer.BirthDate);
        }

        /// <summary>
        ///     A bare null or default selects the format provider overload, not a clock and not the year 1. Only a number
        ///     without its century would be read differently in the year 1.
        /// </summary>
        [Test]
        public async Task BareNullOrDefault_ReadsTheNumberAsWithoutIt()
        {
            var text = OfficialNumbers.ModernSamordningsnummer.ShortWithHyphen;
            var expected = CoordinationId.Parse(text);

            // The bare null and default are the test, and the provider is ignored.
            // ReSharper disable InvocationIsCultureSensitive, PreferConcreteValueOverDefault
            await UnprintedAssert.AreEqual(CoordinationId.Parse(text, null), expected).ConfigureAwait(false);
            await UnprintedAssert.AreEqual(CoordinationId.Parse(text, default), expected).ConfigureAwait(false);
            _ = CoordinationId.TryParse(text, null, out var fromNull);
            _ = CoordinationId.TryParse(text, default, out var fromDefault);
            // ReSharper restore InvocationIsCultureSensitive, PreferConcreteValueOverDefault
            await UnprintedAssert.AreEqual(fromNull, expected).ConfigureAwait(false);
            await UnprintedAssert.AreEqual(fromDefault, expected).ConfigureAwait(false);
        }

        /// <summary>The overload takes a span, in which a null text is an empty one.</summary>
        [Test]
        public async Task NullTextAndBareNull_IsRejectedAsEmpty()
        {
            string? text = null;

            // ReSharper disable once InvocationIsCultureSensitive -- the bare null is the test; the provider is ignored
            var exception = await Assert.That(() => CoordinationId.Parse(text, null)).Throws<InvalidIdNumberException>();
            await Assert.That(exception!.Reason).IsEqualTo(InvalidIdNumberReason.Empty);
        }

        [Test]
        public async Task Parse_NullTimeProvider_Throws()
        {
            await Assert.That(() => CoordinationId.Parse(OfficialNumbers.ModernSamordningsnummer.ShortWithHyphen, (TimeProvider)null!))
                .Throws<ArgumentNullException>();
        }

        [Test]
        public async Task TryParse_TwoDigitYear_UsesProviderYearForCenturyInference()
        {
            var fake = StockholmFake(new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero));
            var ok = CoordinationId.TryParse(OfficialNumbers.ModernSamordningsnummer.ShortWithHyphen, fake, out var id);
            await Assert.That(ok).IsTrue();
            await Assert.That(id!.WholeBirthDate()).IsEqualTo(OfficialNumbers.ModernSamordningsnummer.BirthDate);
        }

        [Test]
        public async Task TryParse_InvalidInput_ReturnsFalse()
        {
            var fake = StockholmFake(new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero));
            var ok = CoordinationId.TryParse("not-a-pnr", fake, out var id);
            await Assert.That(ok).IsFalse();
            await Assert.That(id).IsNull();
        }

        [Test]
        public async Task TryParse_NullTimeProvider_Throws()
        {
            await Assert.That(() => CoordinationId.TryParse(OfficialNumbers.ModernSamordningsnummer.ShortWithHyphen, (TimeProvider)null!, out _))
                .Throws<ArgumentNullException>();
        }
    }

    public class TimeProviderFormatting
    {
        private static readonly string EighteenIn2018 = OfficialNumbers.ModernSamordningsnummer.Long;

        private static FakeTimeProvider StockholmFake(DateTimeOffset utcNow)
        {
            return new FakeTimeProvider(utcNow);
        }

        [Test]
        public async Task Format_NullTimeProvider_Throws()
        {
            var id = CoordinationId.Parse(EighteenIn2018);
            await Assert.That(() => id.Format(PnrFormat.LongFormatWithSeparator, null!))
                .Throws<ArgumentNullException>();
        }

        [Test]
        public async Task Format_NonSeparatorEnumValue_UsesProviderForConsistencyButResultIsTimeIndependent()
        {
            var fake = StockholmFake(new DateTimeOffset(2026, 6, 15, 12, 0, 0, TimeSpan.Zero));
            var id = CoordinationId.Parse(EighteenIn2018);

            var withProvider = id.Format(PnrFormat.ShortFormat, fake);
            var withoutProvider = id.Format(PnrFormat.ShortFormat);

            await Assert.That(withProvider).IsEqualTo(withoutProvider);
        }
    }

    public class StockholmPin
    {
        [Test]
        public async Task ZeroArgFormat_LongFormatWithSeparator_DelegatesThroughSwedenClock()
        {
            var today = SwedenClock.Today();
            // Born a hundred years and a day ago, so the person turns 100 this year or turned 100 earlier.
            var birthDate = today.AddYears(-CentenarySeparator.CentenaryAge).AddDays(-1);
            var id = CoordinationId.Parse(GeneratedNumbers.CoordinationPerson(birthDate).LongFormat());
            var formatted = id.Format(PnrFormat.LongFormatWithSeparator);

            await UnprintedAssert.HasSeparator(formatted, '+').ConfigureAwait(false);
        }
    }
}
