using System.ComponentModel;
using System.Globalization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Fakers;
using Civitas.Id.Sweden.Tests.Helpers;
using Civitas.Id.Sweden.TypeConverters;

namespace Civitas.Id.Sweden.Tests.TypeConverters;

/// <summary>
///     What every converter of an ID type has in common: it converts to and from a <see cref="string" />, and leaves
///     every other conversion, and a value to write that is not its ID type, to <see cref="TypeConverter" />.
/// </summary>
public class SwedishIdTypeConverterTests
{
    public static IEnumerable<Func<TypeConverter>> Converters()
    {
        yield return static () => new PersonalIdTypeConverter();
        yield return static () => new CoordinationIdTypeConverter();
        yield return static () => new OrganisationIdTypeConverter();
        yield return static () => new SwedishOfficialIdTypeConverter();
    }

    // Every converter with an ID of its own type.
    public static IEnumerable<Func<GivenId>> ConvertersWithTheirId()
    {
        yield return static () => new GivenId(new PersonalIdTypeConverter(), PersonalIdFaker.Default.Generate());
        yield return static () =>
            new GivenId(new CoordinationIdTypeConverter(), CoordinationIdFaker.Default.Generate());
        yield return static () =>
            new GivenId(new OrganisationIdTypeConverter(), OrganisationIdFaker.Default.Generate());
        yield return static () =>
            new GivenId(new SwedishOfficialIdTypeConverter(), PersonalIdFaker.Default.Generate());
    }

    // Every converter but SwedishOfficialId's, with an ID of another type. A sole trader's number is the one whose
    // ToString (10 digits) differs from its round-trip form (12), so those rows fail if the type check is widened.
    public static IEnumerable<Func<GivenId>> ConvertersWithAnotherId()
    {
        yield return static () =>
            new GivenId(new PersonalIdTypeConverter(), OrganisationIdFaker.Default.GeneratePersonNumber());
        yield return static () =>
            new GivenId(new CoordinationIdTypeConverter(), OrganisationIdFaker.Default.GeneratePersonNumber());
        yield return static () =>
            new GivenId(new OrganisationIdTypeConverter(), CoordinationIdFaker.Default.Generate());
    }

    /// <summary>A converter and an ID, named in test output by their types alone.</summary>
    public sealed record GivenId(TypeConverter Converter, SwedishOfficialId Id)
    {
        /// <inheritdoc />
        public override string ToString() => $"{Converter.GetType().Name}, {Id.GetType().Name}";
    }

    [Test]
    [MethodDataSource(nameof(Converters))]
    public async Task CanConvertFrom_String_Only(TypeConverter sut)
    {
        ArgumentNullException.ThrowIfNull(sut);
        await Assert.That(sut.CanConvertFrom(typeof(string))).IsTrue();
        await Assert.That(sut.CanConvertFrom(typeof(int))).IsFalse();
    }

    [Test]
    [MethodDataSource(nameof(Converters))]
    public async Task CanConvertTo_String_Only(TypeConverter sut)
    {
        ArgumentNullException.ThrowIfNull(sut);
        await Assert.That(sut.CanConvertTo(typeof(string))).IsTrue();
        await Assert.That(sut.CanConvertTo(typeof(int))).IsFalse();
    }

    [Test]
    [MethodDataSource(nameof(Converters))]
    public async Task ConvertFrom_AnotherValue_Throws(TypeConverter sut)
    {
        ArgumentNullException.ThrowIfNull(sut);
        await Assert.That(() => sut.ConvertFrom(null, CultureInfo.InvariantCulture, 42))
            .Throws<NotSupportedException>();
    }

    [Test]
    [MethodDataSource(nameof(ConvertersWithTheirId))]
    public async Task ConvertTo_AnotherType_Throws(GivenId given)
    {
        ArgumentNullException.ThrowIfNull(given);
        await Assert.That(() => given.Converter.ConvertTo(null, CultureInfo.InvariantCulture, given.Id, typeof(int)))
            .Throws<NotSupportedException>();
    }

    [Test]
    [MethodDataSource(nameof(Converters))]
    public async Task ConvertTo_String_WritesAnotherValueAsItsText(TypeConverter sut)
    {
        ArgumentNullException.ThrowIfNull(sut);
        const int other = 42;
        var result = sut.ConvertTo(null, CultureInfo.InvariantCulture, other, typeof(string));
        await Assert.That(result).IsEqualTo(other.ToString(CultureInfo.InvariantCulture));
    }

    [Test]
    [MethodDataSource(nameof(ConvertersWithAnotherId))]
    public async Task ConvertTo_String_WritesAnIdOfAnotherTypeAsItsText(GivenId given)
    {
        ArgumentNullException.ThrowIfNull(given);
        var result = given.Converter.ConvertTo(null, CultureInfo.InvariantCulture, given.Id, typeof(string));
        await UnprintedAssert.AreEqual(result, given.Id.ToString()).ConfigureAwait(false);
    }

    [Test]
    [MethodDataSource(nameof(Converters))]
    public async Task ConvertTo_String_WritesNullAsEmpty(TypeConverter sut)
    {
        ArgumentNullException.ThrowIfNull(sut);
        var result = sut.ConvertTo(null, CultureInfo.InvariantCulture, null, typeof(string));
        await Assert.That(result).IsEqualTo(string.Empty);
    }
}
