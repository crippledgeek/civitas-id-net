using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Civitas.Id.Sweden.Core;

namespace Civitas.Id.Sweden.Tests.Core;

/// <summary>A birth date with unknown parts keeps what is known, and never fills in the rest.</summary>
public class PartialBirthDateTests
{
    private static readonly DateOnly LeapDay = new(2024, 2, 29);

    public static IEnumerable<Func<(PartialBirthDate Date, BirthDatePrecision Precision)>> EveryPrecision()
    {
        yield return () => (PartialBirthDate.Unknown, BirthDatePrecision.Unknown);
        yield return () => (PartialBirthDate.OfYear(1984), BirthDatePrecision.Year);
        yield return () => (PartialBirthDate.OfYearMonth(1984, 7), BirthDatePrecision.YearMonth);
        yield return () => (PartialBirthDate.Of(LeapDay), BirthDatePrecision.Day);
    }

    /// <summary>Texts that are not a birth date in one of the three forms.</summary>
    public static IEnumerable<string> OtherTexts() =>
    [
        "", "0000", "984", "19840", "198407", "1984-7", "1984-00", "1984-13", "1984-07-00",
        "1984-07-32", "2023-02-29", " 1984", "1984 ", "1984-07-05T00:00:00", "\u0661\u0669\u0668\u0664"
    ];

    public class Parts
    {
        [Test]
        [MethodDataSource(typeof(PartialBirthDateTests), nameof(EveryPrecision))]
        public async Task Precision_IsTheLastKnownPart(PartialBirthDate date, BirthDatePrecision precision)
        {
            await Assert.That(date.Precision).IsEqualTo(precision);
        }

        [Test]
        [Arguments(null, null, null)]
        [Arguments(1984, null, null)]
        [Arguments(1984, 7, null)]
        [Arguments(1984, 7, 5)]
        public async Task KnownParts_AreKept_AndUnknownOnesAreNull(int? year, int? month, int? day)
        {
            var date = new PartialBirthDate(year, month, day);

            await Assert.That(date.Year).IsEqualTo(year);
            await Assert.That(date.Month).IsEqualTo(month);
            await Assert.That(date.Day).IsEqualTo(day);
        }

        [Test]
        public async Task Factories_GiveOnlyTheirParts()
        {
            await Assert.That(PartialBirthDate.Unknown).IsEqualTo(new PartialBirthDate(null, null, null));
            await Assert.That(PartialBirthDate.OfYear(1984)).IsEqualTo(new PartialBirthDate(1984, null, null));
            await Assert.That(PartialBirthDate.OfYearMonth(1984, 7)).IsEqualTo(new PartialBirthDate(1984, 7, null));
            await Assert.That(PartialBirthDate.Of(LeapDay)).IsEqualTo(new PartialBirthDate(2024, 2, 29));
        }

        [Test]
        public async Task Default_IsUnknown()
        {
            await Assert.That(default(PartialBirthDate)).IsEqualTo(PartialBirthDate.Unknown);
        }

        [Test]
        public async Task DifferentPrecision_IsNotEqual()
        {
            await Assert.That(PartialBirthDate.OfYearMonth(1984, 1)).IsNotEqualTo(PartialBirthDate.OfYear(1984));
        }

        [Test]
        public async Task NoPart_HasAPublicSetter()
        {
            await Assert.That(typeof(PartialBirthDate).GetProperties().Where(p => p.SetMethod is not null)).IsEmpty();
        }
    }

    public class Limits
    {
        [Test]
        [Arguments(1, 1, 1)]
        [Arguments(9999, 12, 31)]
        [Arguments(2023, 2, 28)]
        [Arguments(2024, 2, 29)]
        [Arguments(2024, 4, 30)]
        public async Task LastPossibleValues_AreAccepted(int year, int month, int day)
        {
            await Assert.That(new PartialBirthDate(year, month, day).TryGetDate(out var date)).IsTrue();
            await Assert.That(date).IsEqualTo(new DateOnly(year, month, day));
        }

        [Test]
        [Arguments(0, null, null, "year")]
        [Arguments(10000, null, null, "year")]
        [Arguments(0, 1, 1, "year")]
        [Arguments(0, 7, 0, "year")]
        [Arguments(10000, 1, -1, "year")]
        [Arguments(1984, 0, null, "month")]
        [Arguments(1984, 13, null, "month")]
        [Arguments(1984, 13, 1, "month")]
        [Arguments(null, 7, null, "month")]
        [Arguments(null, 7, 1, "month")]
        [Arguments(1984, null, 1, "day")]
        [Arguments(null, null, 1, "day")]
        [Arguments(1984, 7, 0, "day")]
        [Arguments(1984, 7, 32, "day")]
        [Arguments(2024, 4, 31, "day")]
        [Arguments(2023, 2, 29, "day")]
        [Arguments(2024, 2, 30, "day")]
        public async Task ImpossibleParts_AreRejected_AndTheWrongOneIsNamed(int? year, int? month, int? day, string wrong)
        {
            var thrown = await Assert.That(() => new PartialBirthDate(year, month, day)).Throws<ArgumentOutOfRangeException>();
            await Assert.That(thrown!.ParamName).IsEqualTo(wrong);
            await Assert.That(thrown.ActualValue).IsNull();
        }

        [Test]
        public async Task Factories_CheckTheirParts()
        {
            await Assert.That(() => PartialBirthDate.OfYear(0)).Throws<ArgumentOutOfRangeException>();
            await Assert.That(() => PartialBirthDate.OfYearMonth(1984, 13)).Throws<ArgumentOutOfRangeException>();
        }
    }

    public class WholeDate
    {
        [Test]
        [MethodDataSource(typeof(PartialBirthDateTests), nameof(EveryPrecision))]
        public async Task IsGiven_OnlyWhenEveryPartIsKnown(PartialBirthDate date, BirthDatePrecision precision)
        {
            var isWhole = precision == BirthDatePrecision.Day;

            await Assert.That(date.TryGetDate(out var whole)).IsEqualTo(isWhole);
            await Assert.That(whole).IsEqualTo(isWhole ? LeapDay : default);
        }
    }

    public class AsText
    {
        [Test]
        [Arguments("0001", 1, null, null)]
        [Arguments("1984", 1984, null, null)]
        [Arguments("1984-07", 1984, 7, null)]
        [Arguments("1984-07-05", 1984, 7, 5)]
        public async Task KnownParts_AreRead(string text, int year, int? month, int? day)
        {
            var date = new PartialBirthDate(year, month, day);

            await Assert.That(PartialBirthDate.Parse(text, null)).IsEqualTo(date);
            await Assert.That(PartialBirthDate.Parse(text.AsSpan(), null)).IsEqualTo(date);
            await Assert.That(PartialBirthDate.TryParse(text, null, out var tried)).IsTrue();
            await Assert.That(tried).IsEqualTo(date);
        }

        [Test]
        [MethodDataSource(typeof(PartialBirthDateTests), nameof(OtherTexts))]
        public async Task AnythingElse_IsRejected_WithoutTheValue(string text)
        {
            await Assert.That(PartialBirthDate.TryParse(text, null, out var tried)).IsFalse();
            await Assert.That(tried).IsEqualTo(PartialBirthDate.Unknown);
            var thrown = await Assert.That(() => PartialBirthDate.Parse(text, null)).Throws<FormatException>();
            await Assert.That(thrown!.Message).DoesNotContain("84");
            await Assert.That(() => PartialBirthDate.Parse(text.AsSpan(), null)).Throws<FormatException>();
        }

        [Test]
        public async Task Null_IsRejected()
        {
            await Assert.That(PartialBirthDate.TryParse(null, null, out _)).IsFalse();
            await Assert.That(static () => PartialBirthDate.Parse(null!, null)).Throws<ArgumentNullException>();
        }
    }

    public class InJson
    {
        private static readonly JsonTypeInfo<PartialBirthDate> Generated = PartialBirthDateJsonContext.Default.PartialBirthDate;

        public static IEnumerable<Func<(PartialBirthDate Date, string Json)>> Texts()
        {
            yield return () => (PartialBirthDate.Unknown, "null");
            yield return () => (PartialBirthDate.OfYear(1984), "\"1984\"");
            yield return () => (PartialBirthDate.OfYear(1), "\"0001\"");
            yield return () => (PartialBirthDate.OfYearMonth(1984, 7), "\"1984-07\"");
            yield return () => (PartialBirthDate.Of(LeapDay), "\"2024-02-29\"");
        }

        public static IEnumerable<string> OtherJson() =>
        [
            .. OtherTexts().Select(static text => $"\"{text}\""), "1984", "true", "[1984]", """{"Year":1984}"""
        ];

        [Test]
        [MethodDataSource(nameof(Texts))]
        public async Task KnownParts_AreWritten_AndReadBack(PartialBirthDate date, string json)
        {
            await Assert.That(JsonSerializer.Serialize(date)).IsEqualTo(json);
            await Assert.That(JsonSerializer.Serialize(date, Generated)).IsEqualTo(json);
            await Assert.That(JsonSerializer.Deserialize<PartialBirthDate>(json)).IsEqualTo(date);
            await Assert.That(JsonSerializer.Deserialize(json, Generated)).IsEqualTo(date);
        }

        [Test]
        [MethodDataSource(nameof(OtherJson))]
        public async Task AnythingElse_IsRejected_WithoutTheValue(string json)
        {
            var thrown = await Assert.That(() => JsonSerializer.Deserialize<PartialBirthDate>(json)).Throws<JsonException>();
            await Assert.That(thrown!.Message).DoesNotContain("84");
            await Assert.That(() => JsonSerializer.Deserialize(json, Generated)).Throws<JsonException>();
        }

        /// <summary>The Thai culture counts years in another calendar, 543 years ahead.</summary>
        [Test]
        public async Task Year_DoesNotDependOnTheCulture()
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("th-TH");
            var date = PartialBirthDate.OfYearMonth(1984, 7);

            await Assert.That(JsonSerializer.Serialize(date)).IsEqualTo("\"1984-07\"");
            await Assert.That(JsonSerializer.Deserialize<PartialBirthDate>("\"1984-07\"")).IsEqualTo(date);
        }

        [Test]
        public async Task OptionalDate_ReadsNullAsNoValue()
        {
            await Assert.That(JsonSerializer.Deserialize<PartialBirthDate?>("null")).IsNull();
            await Assert.That(JsonSerializer.Deserialize<PartialBirthDate?>("\"1984\"")).IsEqualTo(PartialBirthDate.OfYear(1984));
        }
    }
}

/// <summary>Source-generated metadata, as an application with native AOT uses.</summary>
[JsonSerializable(typeof(PartialBirthDate))]
internal sealed partial class PartialBirthDateJsonContext : JsonSerializerContext;
