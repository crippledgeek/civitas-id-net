using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Fakers;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Civitas.Id.Sweden.EntityFrameworkCore.Tests.Converters;

/// <summary>
///     What every EF Core converter of an ID type has in common: it stores the ID's round-trip string in a non-Unicode
///     column of 12 characters, reads it back as an equal ID, and throws for an empty string.
/// </summary>
public class SwedishIdValueConverterTests
{
    public static IEnumerable<Func<GivenId>> ConvertersWithTheirId()
    {
        yield return static () => new GivenId(new PersonalIdConverter(), PersonalIdFaker.Default.Generate());
        yield return static () => new GivenId(new CoordinationIdConverter(), CoordinationIdFaker.Default.Generate());
        // A sole trader's number, because its round-trip string (12 digits) differs from its long format (10).
        yield return static () =>
            new GivenId(new OrganisationIdConverter(), OrganisationIdFaker.Default.GeneratePersonNumber());
    }

    /// <summary>A converter and an ID of its type, named in test output by their types alone.</summary>
    public sealed record GivenId(ValueConverter Converter, SwedishOfficialId Id)
    {
        /// <inheritdoc />
        public override string ToString() => $"{Converter.GetType().Name}, {Id.GetType().Name}";
    }

    [Test]
    [MethodDataSource(nameof(ConvertersWithTheirId))]
    public async Task Types_AreTheIdAndString(GivenId given)
    {
        ArgumentNullException.ThrowIfNull(given);
        await Assert.That(given.Converter.ModelClrType).IsEqualTo(given.Id.GetType());
        await Assert.That(given.Converter.ProviderClrType).IsEqualTo(typeof(string));
    }

    [Test]
    [MethodDataSource(nameof(ConvertersWithTheirId))]
    public async Task MappingHints_DeclareTwelveNonUnicodeCharacters(GivenId given)
    {
        ArgumentNullException.ThrowIfNull(given);
        await Assert.That(given.Converter.MappingHints?.Size).IsEqualTo(12);
        await Assert.That(given.Converter.MappingHints?.IsUnicode).IsFalse();
    }

    [Test]
    [MethodDataSource(nameof(ConvertersWithTheirId))]
    public async Task ConvertToProvider_WritesTheRoundTripString(GivenId given)
    {
        ArgumentNullException.ThrowIfNull(given);
        var written = given.Converter.ConvertToProvider(given.Id) as string;
        await Assert.That(written == given.Id.ToRoundTripString()).IsTrue();
    }

    [Test]
    [MethodDataSource(nameof(ConvertersWithTheirId))]
    public async Task ConvertFromProvider_ReadsBackAnEqualId(GivenId given)
    {
        ArgumentNullException.ThrowIfNull(given);
        var read = given.Converter.ConvertFromProvider(given.Converter.ConvertToProvider(given.Id));
        await Assert.That(given.Id.Equals(read)).IsTrue();
    }

    [Test]
    [MethodDataSource(nameof(ConvertersWithTheirId))]
    public async Task ConvertFromProvider_EmptyString_Throws(GivenId given)
    {
        ArgumentNullException.ThrowIfNull(given);
        await Assert.That(() => given.Converter.ConvertFromProvider(string.Empty)).Throws<InvalidIdNumberException>();
    }
}
