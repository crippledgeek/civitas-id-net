using System.Globalization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Format;
using Civitas.Id.Sweden.Internal;
using Civitas.Id.Sweden.Tests.Helpers;

namespace Civitas.Id.Sweden.Tests.Core;

/// <summary>What both kinds of person's number must do. The derived classes name the kind and its numbers.</summary>
/// <typeparam name="TId">The kind of number.</typeparam>
public abstract class PhysicalPersonIdTests<TId>
    where TId : PhysicalPersonId, ISpanParsable<TId>
{
    /// <summary>Any date: the inputs read on it carry their century or are null.</summary>
    private static DateOnly Today => new(2026, 5, 10);

    private static DateOnly FarFuture => new(2099, 1, 1);
    private static DateOnly FarPast => new(1900, 1, 1);

    private protected abstract PersonIdType<TId> Type { get; }

    private string Long => Type.Centenarian.Long;

    [Test]
    public async Task IsValid_AcceptsKnownValid()
    {
        string[] inputs = [Long, Type.Modern.Long, Type.Modern.Short, Type.Modern.ShortWithHyphen];

        await Assert.That(inputs.IndexesWhere(input => !Type.IsValid(input))).IsEmpty();
    }

    [Test]
    [Arguments(null)]
    [Arguments("")]
    [Arguments("   ")]
    [Arguments("abc")]
    public async Task IsValid_RejectsInvalid(string? input)
    {
        await Assert.That(Type.IsValid(input)).IsFalse();
    }

    [Test]
    public async Task IsValid_RejectsWrongChecksum()
    {
        await Assert.That(Type.IsValid(Type.Centenarian.WithWrongCheckDigit)).IsFalse();
    }

    [Test]
    public async Task IsValid_RejectsTheOtherKindsDay()
    {
        await Assert.That(Type.IsValid(Type.OtherKind.Long)).IsFalse();
    }

    [Test]
    public async Task IsValid_RejectsOrganisationMonth()
    {
        // An aktiebolag's number after a person's century: its month, 60, is a legal person's
        await Assert.That(Type.IsValid(LegalPersonNumbers.Aktiebolag.WithPersonCentury)).IsFalse();
    }

    [Test]
    public async Task TryParse_Valid_ReturnsTrue()
    {
        var ok = Type.TryParse(Long, out var id);
        await Assert.That(ok).IsTrue();
        await Assert.That(id).IsNotNull();
    }

    [Test]
    public async Task TryParse_Invalid_ReturnsFalse()
    {
        var ok = Type.TryParse("nonsense", out var id);
        await Assert.That(ok).IsFalse();
        await Assert.That(id).IsNull();
    }

    [Test]
    public async Task Parse_Valid_ReturnsInstance()
    {
        await Assert.That(Type.Parse(Long)).IsNotNull();
    }

    [Test]
    public async Task Parse_Invalid_ThrowsInvalidIdNumberException()
    {
        await Assert.That(() => Type.Parse("nonsense")).Throws<InvalidIdNumberException>();
    }

    [Test]
    public async Task Parse_Null_ThrowsArgumentNullException()
    {
        await Assert.That(() => Type.Parse(null!)).Throws<ArgumentNullException>();
    }

    [Test]
    public async Task PlusSeparator_ResolvesToPreviousCentury()
    {
        // '+' is written from the calendar year the person turns 100, so the short form's year moves back a century.
        var id = Type.Parse(Type.Centenarian.ShortWithPlus);
        await UnprintedAssert.AreEqual(id.LongFormat(), Long).ConfigureAwait(false);
    }

    [Test]
    public async Task ShortForm_ResolvesToTheCenturyOfToday()
    {
        // Born in 2000, so on any day the tests run the short form is read in the same century.
        var modern = Type.Modern;
        string[] inputs = [modern.Short, modern.ShortWithHyphen];

        await Assert.That(inputs.IndexesWhere(input => Type.Parse(input).LongFormat() != modern.Long)).IsEmpty();
    }

    [Test]
    public async Task LongAndPlusForms_AreEqual()
    {
        var a = Type.Parse(Long);
        var b = Type.Parse(Type.Centenarian.ShortWithPlus);
        await UnprintedAssert.AreEqual(a, b).ConfigureAwait(false);
        await Assert.That(a.GetHashCode()).IsEqualTo(b.GetHashCode());
    }

    [Test]
    public async Task Parse_StringDateOnly_TwelveDigit_ParsesRegardlessOfToday()
    {
        // 12-digit input has explicit century; today is irrelevant for century inference.
        var idFar = Type.ParseOn(Long, FarFuture);
        var idNear = Type.ParseOn(Long, FarPast);
        await UnprintedAssert.AreEqual(idFar, idNear).ConfigureAwait(false);
        await UnprintedAssert.AreEqual(idFar.KnownBirthDate, Type.Centenarian.KnownBirthDate).ConfigureAwait(false);
    }

    [Test]
    public async Task TryParse_StringDateOnly_NullInput_ReturnsFalseAndNullResult()
    {
        var ok = Type.TryParseOn(null, Today, out var result);
        await Assert.That(ok).IsFalse();
        await Assert.That(result).IsNull();
    }

    [Test]
    public async Task TryParse_StringDateOnly_ValidInput_ReturnsTrueAndNonNullResult()
    {
        var ok = Type.TryParseOn(Long, Today, out var result);
        await Assert.That(ok).IsTrue();
        await Assert.That(result).IsNotNull();
    }

    [Test]
    public async Task Parse_SpanDateOnly_EquivalentToStringOverload()
    {
        var fromString = Type.ParseOn(Long, Today);
        var fromSpan = Type.ParseSpanOn(Long.AsSpan(), Today);
        await UnprintedAssert.AreEqual(fromSpan, fromString).ConfigureAwait(false);
    }

    [Test]
    public async Task TryParse_SpanDateOnly_EquivalentToStringOverload()
    {
        var okString = Type.TryParseOn(Long, Today, out var fromString);
        var okSpan = Type.TryParseSpanOn(Long.AsSpan(), Today, out var fromSpan);

        await Assert.That(okString).IsTrue();
        await Assert.That(okSpan).IsTrue();
        await UnprintedAssert.AreEqual(fromSpan, fromString).ConfigureAwait(false);
    }

    [Test]
    public async Task Parse_NullTimeProvider_Throws()
    {
        await Assert.That(() => Type.ParseWith(Type.Modern.ShortWithHyphen, null!)).Throws<ArgumentNullException>();
    }

    [Test]
    public async Task TryParse_TimeProvider_InvalidInput_ReturnsFalse()
    {
        var ok = Type.TryParseWith("not-a-pnr", MidYear.ClockIn(2026), out var id);
        await Assert.That(ok).IsFalse();
        await Assert.That(id).IsNull();
    }

    [Test]
    public async Task TryParse_NullTimeProvider_Throws()
    {
        await Assert.That(() => Type.TryParseWith(Type.Modern.ShortWithHyphen, null!, out _))
            .Throws<ArgumentNullException>();
    }

    [Test]
    public async Task IParsable_Parse_DelegatesToConvenience()
    {
        await UnprintedAssert.AreEqual(GenericParsing.Parse<TId>(Long), Type.Parse(Long))
            .ConfigureAwait(false);
    }

    [Test]
    public async Task IParsable_TryParse_DelegatesToConvenience()
    {
        var ok = GenericParsing.TryParse<TId>(Long, out var id);
        await Assert.That(ok).IsTrue();
        await Assert.That(id).IsNotNull();
    }

    [Test]
    public async Task ISpanParsable_Parse_AcceptsValidSpan()
    {
        await Assert.That(TId.Parse(Long.AsSpan(), CultureInfo.InvariantCulture)).IsNotNull();
    }

    [Test]
    public async Task ISpanParsable_TryParse_AcceptsSpan()
    {
        var ok = TId.TryParse(Long.AsSpan(), CultureInfo.InvariantCulture, out var id);
        await Assert.That(ok).IsTrue();
        await Assert.That(id).IsNotNull();
    }

    [Test]
    public async Task ISpanParsable_Parse_ThrowsOnInvalidSpan()
    {
        await Assert.That(() => TId.Parse("garbage".AsSpan(), CultureInfo.InvariantCulture))
            .Throws<InvalidIdNumberException>();
    }

    [Test]
    public async Task ISpanParsable_TryParse_ReturnsFalseOnInvalid()
    {
        var ok = TId.TryParse("nonsense".AsSpan(), CultureInfo.InvariantCulture, out var id);
        await Assert.That(ok).IsFalse();
        await Assert.That(id).IsNull();
    }

    [Test]
    public async Task KnownBirthDate_IsThePublishedDate()
    {
        await UnprintedAssert.AreEqual(Type.Parse(Long).KnownBirthDate, Type.Centenarian.KnownBirthDate)
            .ConfigureAwait(false);
    }

    [Test]
    public async Task Gender_FollowsTheGenderDigit()
    {
        OfficialNumber[] samples = [Type.Centenarian, Type.OtherGender];

        await Assert.That(samples.Select(sample => sample.IsFemale).Distinct().Count()).IsEqualTo(samples.Length);
        await Assert.That(samples.IndexesWhere(sample => Type.Parse(sample.Long).IsFemale != sample.IsFemale)).IsEmpty();
        await Assert.That(samples.IndexesWhere(sample => Type.Parse(sample.Long).IsMale == sample.IsFemale)).IsEmpty();
    }

    [Test]
    public async Task LongFormat_TwelveDigits()
    {
        await UnprintedAssert.AreEqual(Type.Parse(Long).LongFormat(), Long).ConfigureAwait(false);
    }

    [Test]
    public async Task ShortFormat_TenDigits()
    {
        await UnprintedAssert.AreEqual(Type.Parse(Long).ShortFormat(), Type.Centenarian.Short).ConfigureAwait(false);
    }

    [Test]
    public async Task Format_LongFormat()
    {
        await UnprintedAssert.AreEqual(Type.Parse(Long).Format(PnrFormat.LongFormat), Long).ConfigureAwait(false);
    }

    [Test]
    public async Task Format_ShortFormat()
    {
        await UnprintedAssert.AreEqual(Type.Parse(Long).Format(PnrFormat.ShortFormat), Type.Centenarian.Short)
            .ConfigureAwait(false);
    }

    [Test]
    public async Task Format_LongFormatWithStandardSeparator_AlwaysHyphen()
    {
        await UnprintedAssert.AreEqual(
                Type.Parse(Long).Format(PnrFormat.LongFormatWithStandardSeparator), Type.Centenarian.LongWithHyphen)
            .ConfigureAwait(false);
    }

    [Test]
    public async Task Format_ShortFormatWithStandardSeparator_AlwaysHyphen()
    {
        OfficialNumber[] samples = [Type.Centenarian, Type.Modern];

        await Assert.That(samples.IndexesWhere(sample =>
                Type.Parse(sample.Long).Format(PnrFormat.ShortFormatWithStandardSeparator) != sample.ShortWithHyphen))
            .IsEmpty();
    }

    [Test]
    public async Task Format_LongFormatWithSeparator_PlusForCentenarian()
    {
        await UnprintedAssert.AreEqual(
                Type.Parse(Long).Format(PnrFormat.LongFormatWithSeparator), Type.Centenarian.LongWithPlus)
            .ConfigureAwait(false);
    }

    [Test]
    public async Task Format_ShortFormatWithSeparator_PlusForCentenarian()
    {
        await UnprintedAssert.AreEqual(
                Type.Parse(Long).Format(PnrFormat.ShortFormatWithSeparator), Type.Centenarian.ShortWithPlus)
            .ConfigureAwait(false);
    }

    [Test]
    public async Task Format_LongFormatWithSeparator_HyphenForUnderHundred()
    {
        var modern = Type.Modern;
        await UnprintedAssert.AreEqual(
                Type.Parse(modern.Long).Format(PnrFormat.LongFormatWithSeparator), modern.LongWithHyphen)
            .ConfigureAwait(false);
    }

    [Test]
    public async Task Format_InvalidEnumValue_ThrowsArgumentOutOfRange()
    {
        var id = Type.Parse(Long);
        await Assert.That(() => id.Format(UndefinedFormat.Value)).Throws<ArgumentOutOfRangeException>();
    }

    [Test]
    public async Task Format_NullTimeProvider_Throws()
    {
        var id = Type.Parse(Type.Modern.Long);
        await Assert.That(() => id.Format(PnrFormat.LongFormatWithSeparator, null!))
            .Throws<ArgumentNullException>();
    }

    [Test]
    public async Task Format_NonSeparatorEnumValue_UsesProviderForConsistencyButResultIsTimeIndependent()
    {
        // ShortFormat has no '+' or '-', so the clock cannot change it.
        var id = Type.Parse(Type.Modern.Long);

        await UnprintedAssert.AreEqual(
                id.Format(PnrFormat.ShortFormat, MidYear.ClockIn(2026)), id.Format(PnrFormat.ShortFormat))
            .ConfigureAwait(false);
    }

    [Test]
    public async Task ZeroArgFormat_LongFormatWithSeparator_DelegatesThroughSwedenClock()
    {
        // Born a hundred years and a day ago, so the person turns 100 this year or turned 100 earlier.
        var birthDate = SwedenClock.Today().AddYears(-CentenarySeparator.CentenaryAge).AddDays(-1);
        var formatted = Type.Born(birthDate).Format(PnrFormat.LongFormatWithSeparator);

        await UnprintedAssert.HasSeparator(formatted, '+').ConfigureAwait(false);
    }
}
