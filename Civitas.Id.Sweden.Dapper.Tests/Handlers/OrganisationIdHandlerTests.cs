using System.Data;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;
using Microsoft.Data.Sqlite;

namespace Civitas.Id.Sweden.Dapper.Tests.Handlers;

public class OrganisationIdHandlerTests
{
    private static readonly string LegalAktiebolag = LegalPersonNumbers.Aktiebolag.Digits;
    private static readonly string EnskildFirma12 = OfficialNumbers.Modern.Long;

    // Return type is the interface to mirror how the handler is invoked in production.
#pragma warning disable CA1859
    private static IDbDataParameter NewParameter() => new SqliteParameter();
#pragma warning restore CA1859

    public class SetValueBehavior
    {
        [Test]
        public async Task SetValue_LegalPerson_Writes10DigitForm()
        {
            var p = NewParameter();
            OrganisationIdHandler.Default.SetValue(p, OrganisationId.Parse(LegalAktiebolag));

            await Assert.That(p.Value).IsEqualTo(LegalAktiebolag);
        }

        [Test]
        public async Task SetValue_EnskildFirma_Writes12DigitForm()
        {
            var p = NewParameter();
            OrganisationIdHandler.Default.SetValue(p, OrganisationId.Parse(EnskildFirma12));

            await Assert.That(p.Value).IsEqualTo(EnskildFirma12);
        }

        [Test]
        public async Task SetValue_LegalPerson_SetsDbTypeAnsiString()
        {
            var p = NewParameter();
            OrganisationIdHandler.Default.SetValue(p, OrganisationId.Parse(LegalAktiebolag));

            await Assert.That(p.DbType).IsEqualTo(DbType.AnsiString);
        }

        [Test]
        public async Task SetValue_LegalPerson_SetsSizeTo12()
        {
            var p = NewParameter();
            OrganisationIdHandler.Default.SetValue(p, OrganisationId.Parse(LegalAktiebolag));

            await Assert.That(p.Size).IsEqualTo(12);
        }

        [Test]
        public async Task SetValue_WithNullValue_WritesDbNull()
        {
            var p = NewParameter();
            OrganisationIdHandler.Default.SetValue(p, value: null);

            await Assert.That(p.Value).IsEqualTo(DBNull.Value);
        }

        [Test]
        public async Task SetValue_WithNullParameter_ThrowsArgumentNullException()
        {
            await Assert.That(() =>
                OrganisationIdHandler.Default.SetValue(parameter: null!, value: OrganisationId.Parse(LegalAktiebolag)))
                .Throws<ArgumentNullException>();
        }
    }

    public class ParseBehavior
    {
        [Test]
        public async Task Parse_LegalPersonString_RoundTrips()
        {
            var parsed = OrganisationIdHandler.Default.Parse(LegalAktiebolag);

            await Assert.That(parsed).IsEqualTo(OrganisationId.Parse(LegalAktiebolag));
        }

        [Test]
        public async Task Parse_EnskildFirma12DigitString_RoundTrips()
        {
            var parsed = OrganisationIdHandler.Default.Parse(EnskildFirma12);

            await Assert.That(parsed).IsEqualTo(OrganisationId.Parse(EnskildFirma12));
        }

        [Test]
        public async Task Parse_WithNonStringObject_ThrowsDataException()
        {
            await Assert.That(() => OrganisationIdHandler.Default.Parse(value: 12345))
                .Throws<DataException>();
        }

        [Test]
        public async Task Parse_WithInvalidString_ThrowsInvalidIdNumberException()
        {
            await Assert.That(() => OrganisationIdHandler.Default.Parse(value: "not an organisation number"))
                .Throws<InvalidIdNumberException>();
        }
    }

    public class RoundTrip
    {
        // A sole trader's 10-digit form drops the century and cannot be parsed back; the
        // handler writes OrganisationId.ToRoundTripString so every stored value reads back.
        private static OrganisationId? WriteThenRead(OrganisationId original)
        {
            var p = NewParameter();
            OrganisationIdHandler.Default.SetValue(p, original);
            return OrganisationIdHandler.Default.Parse(p.Value!);
        }

        [Test]
        public async Task LegalPerson_ReadsBackEqual()
        {
            var original = OrganisationId.Parse(LegalAktiebolag);

            await Assert.That(WriteThenRead(original)).IsEqualTo(original);
        }

        [Test]
        public async Task EnskildFirma_ReadsBackEqual()
        {
            var original = OrganisationId.Parse(EnskildFirma12);

            await Assert.That(WriteThenRead(original)).IsEqualTo(original);
        }

        // Verifies PeOrgNr "16NNNNNNNNNN" input is NOT reintroduced on output.
        [Test]
        public async Task SetValue_PeOrgNrPrefixedInput_StripsLegalPersonPrefix()
        {
            var p = NewParameter();
            OrganisationIdHandler.Default.SetValue(p, OrganisationId.Parse(LegalPersonNumbers.Aktiebolag.WithSixteenPrefix));

            await Assert.That(p.Value).IsEqualTo(LegalAktiebolag);
        }
    }

    public class DefaultSingleton
    {
        [Test]
        public async Task Default_ReturnsSameInstanceAcrossAccesses()
        {
            var a = OrganisationIdHandler.Default;
            var b = OrganisationIdHandler.Default;

            await Assert.That(ReferenceEquals(a, b)).IsTrue();
        }
    }
}
