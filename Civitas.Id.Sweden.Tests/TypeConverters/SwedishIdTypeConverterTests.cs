using System.ComponentModel;
using System.Globalization;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Fakers;
using Civitas.Id.Sweden.Tests.Helpers;
using Civitas.Id.Sweden.TypeConverters;

namespace Civitas.Id.Sweden.Tests.TypeConverters;

/// <summary>
///     What every converter of an ID type leaves to <see cref="TypeConverter" />: a value to write that is not
///     its ID type.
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

    // Every converter but SwedishOfficialId's, with an ID of another type.
    public static IEnumerable<Func<AnotherId>> ConvertersWithAnotherId()
    {
        yield return static () => new AnotherId(new PersonalIdTypeConverter(), OrganisationIdFaker.Default.Generate());
        yield return static () => new AnotherId(new CoordinationIdTypeConverter(), PersonalIdFaker.Default.Generate());
        yield return static () =>
            new AnotherId(new OrganisationIdTypeConverter(), CoordinationIdFaker.Default.Generate());
    }

    /// <summary>A converter and an ID it does not convert, named in test output by their types alone.</summary>
    public sealed record AnotherId(TypeConverter Converter, SwedishOfficialId Id)
    {
        /// <inheritdoc />
        public override string ToString() => $"{Converter.GetType().Name}, {Id.GetType().Name}";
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
    public async Task ConvertTo_String_WritesAnIdOfAnotherTypeAsItsText(AnotherId given)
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
