using System.Data;
using System.Diagnostics;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Civitas.Id.Sweden.Fakers;
using Dapper;
using Microsoft.Data.Sqlite;

namespace Civitas.Id.Sweden.Dapper.Tests.Handlers;

/// <summary>
///     What every Dapper handler of an ID type has in common, driven through <see cref="SqlMapper.ITypeHandler" /> as
///     Dapper calls it: it writes the ID's round-trip string to an AnsiString parameter of size 12, reads it back as an
///     equal ID, and rejects what is not the text of one. A number is never printed.
/// </summary>
public class SwedishIdTypeHandlerTests
{
    public static IEnumerable<Func<GivenId>> IdsOfEveryKind()
    {
        yield return static () => new GivenId(PersonalIdFaker.Default.Generate());
        yield return static () => new GivenId(CoordinationIdFaker.Default.Generate());
        // A sole trader's number, because its round-trip string (12 digits) differs from its long format (10).
        yield return static () => new GivenId(OrganisationIdFaker.Default.GeneratePersonNumber());
        // A legal person's number, because its text (10 digits) is shorter than the parameter's size.
        yield return static () => new GivenId(OrganisationIdFaker.Default.GenerateOrganisationNumber());
    }

    public static IEnumerable<Func<StoredForm>> NumbersWithTheirStoredForm()
    {
        yield return static () => new StoredForm(
            nameof(PersonalId), PersonalId.Parse(OfficialNumbers.Centenarian.Long), OfficialNumbers.Centenarian.Long);
        yield return static () => new StoredForm(
            nameof(CoordinationId),
            CoordinationId.Parse(OfficialNumbers.CentenarianSamordningsnummer.Long),
            OfficialNumbers.CentenarianSamordningsnummer.Long);
        yield return static () => new StoredForm(
            "legal person",
            OrganisationId.Parse(LegalPersonNumbers.Aktiebolag.Digits),
            LegalPersonNumbers.Aktiebolag.Digits);
        yield return static () => new StoredForm(
            "sole trader", OrganisationId.Parse(OfficialNumbers.Modern.Long), OfficialNumbers.Modern.Long);
        // The 16 prefix of SCB's and Skatteverket's file formats is not part of the number and is not written back.
        yield return static () => new StoredForm(
            "legal person read with the 16 prefix",
            OrganisationId.Parse(LegalPersonNumbers.Aktiebolag.WithSixteenPrefix),
            LegalPersonNumbers.Aktiebolag.Digits);
    }

    /// <summary>An ID, named in test output by its kind alone.</summary>
    public sealed record GivenId(SwedishOfficialId Id)
    {
        public SqlMapper.ITypeHandler Handler => HandlerOf(Id);

        /// <inheritdoc />
        public override string ToString() => Id switch
        {
            OrganisationId { IsPersonNumber: true } => "sole trader",
            OrganisationId => "legal person",
            _ => Id.GetType().Name
        };
    }

    /// <summary>A number from the data files and the text it is stored as, named in test output by its label.</summary>
    public sealed record StoredForm(string Label, SwedishOfficialId Id, string Text)
    {
        /// <inheritdoc />
        public override string ToString() => Label;
    }

    private static SqlMapper.ITypeHandler HandlerOf(SwedishOfficialId id) => id switch
    {
        PersonalId => PersonalIdHandler.Default,
        CoordinationId => CoordinationIdHandler.Default,
        OrganisationId => OrganisationIdHandler.Default,
        _ => throw new UnreachableException($"No handler for {id.GetType().Name}.")
    };

    [Test]
    [MethodDataSource(nameof(IdsOfEveryKind))]
    public async Task Default_IsOneInstance(GivenId given)
    {
        ArgumentNullException.ThrowIfNull(given);
        var first = given.Handler;

        await Assert.That(given.Handler).IsSameReferenceAs(first);
    }

    [Test]
    [MethodDataSource(nameof(IdsOfEveryKind))]
    public async Task SetValue_WritesTheRoundTripString(GivenId given)
    {
        ArgumentNullException.ThrowIfNull(given);
        var parameter = new SqliteParameter();
        given.Handler.SetValue(parameter, given.Id);

        await Assert.That(parameter.Value as string == given.Id.ToRoundTripString()).IsTrue();
    }

    [Test]
    [MethodDataSource(nameof(NumbersWithTheirStoredForm))]
    public async Task SetValue_WritesTheStoredForm(StoredForm given)
    {
        ArgumentNullException.ThrowIfNull(given);
        var parameter = new SqliteParameter();
        HandlerOf(given.Id).SetValue(parameter, given.Id);

        await Assert.That(parameter.Value as string == given.Text).IsTrue();
    }

    [Test]
    [MethodDataSource(nameof(IdsOfEveryKind))]
    public async Task SetValue_TypesTheParameterAsAnsiStringOfTwelve(GivenId given)
    {
        ArgumentNullException.ThrowIfNull(given);
        var parameter = new SqliteParameter();
        given.Handler.SetValue(parameter, given.Id);

        await Assert.That(parameter.DbType).IsEqualTo(DbType.AnsiString);
        await Assert.That(parameter.Size).IsEqualTo(12);
    }

    [Test]
    [MethodDataSource(nameof(IdsOfEveryKind))]
    public async Task SetValue_Null_WritesDbNullToATypedParameter(GivenId given)
    {
        ArgumentNullException.ThrowIfNull(given);
        var parameter = new SqliteParameter();
        given.Handler.SetValue(parameter, value: null!);

        await Assert.That(parameter.Value).IsEqualTo(DBNull.Value);
        await Assert.That(parameter.DbType).IsEqualTo(DbType.AnsiString);
        await Assert.That(parameter.Size).IsEqualTo(12);
    }

    // Dapper passes a null ID to the handler as DBNull.
    [Test]
    [MethodDataSource(nameof(IdsOfEveryKind))]
    public async Task SetValue_DbNull_WritesDbNullToATypedParameter(GivenId given)
    {
        ArgumentNullException.ThrowIfNull(given);
        var parameter = new SqliteParameter();
        given.Handler.SetValue(parameter, DBNull.Value);

        await Assert.That(parameter.Value).IsEqualTo(DBNull.Value);
        await Assert.That(parameter.DbType).IsEqualTo(DbType.AnsiString);
        await Assert.That(parameter.Size).IsEqualTo(12);
    }

    // A value of another type must fail, not be written as NULL.
    [Test]
    [MethodDataSource(nameof(IdsOfEveryKind))]
    public async Task SetValue_AValueOfAnotherType_Throws(GivenId given)
    {
        ArgumentNullException.ThrowIfNull(given);
        await Assert.That(() => given.Handler.SetValue(new SqliteParameter(), string.Empty))
            .Throws<InvalidCastException>();
    }

    [Test]
    [MethodDataSource(nameof(IdsOfEveryKind))]
    public async Task SetValue_WithoutAParameter_Throws(GivenId given)
    {
        ArgumentNullException.ThrowIfNull(given);
        await Assert.That(() => given.Handler.SetValue(parameter: null!, given.Id)).Throws<ArgumentNullException>();
    }

    [Test]
    [MethodDataSource(nameof(IdsOfEveryKind))]
    public async Task Parse_ReadsBackAnEqualId(GivenId given)
    {
        ArgumentNullException.ThrowIfNull(given);
        var read = given.Handler.Parse(given.Id.GetType(), given.Id.ToRoundTripString());

        await Assert.That(given.Id.Equals(read)).IsTrue();
    }

    [Test]
    [MethodDataSource(nameof(IdsOfEveryKind))]
    public async Task Parse_ANonString_ThrowsNamingTheIdType(GivenId given)
    {
        ArgumentNullException.ThrowIfNull(given);
        var thrown = await Assert.That(() => given.Handler.Parse(given.Id.GetType(), value: 0))
            .Throws<DataException>();

        await Assert.That(thrown!.Message).IsEqualTo($"Cannot convert System.Int32 to {given.Id.GetType().Name}.");
    }

    [Test]
    [MethodDataSource(nameof(IdsOfEveryKind))]
    public async Task Parse_AStringThatIsNotAnId_Throws(GivenId given)
    {
        ArgumentNullException.ThrowIfNull(given);
        await Assert.That(() => given.Handler.Parse(given.Id.GetType(), string.Empty))
            .Throws<InvalidIdNumberException>();
    }

    [Test]
    [MethodDataSource(nameof(IdsOfEveryKind))]
    public async Task Parse_Null_Throws(GivenId given)
    {
        ArgumentNullException.ThrowIfNull(given);
        await Assert.That(() => given.Handler.Parse(given.Id.GetType(), value: null!))
            .Throws<ArgumentNullException>();
    }
}
