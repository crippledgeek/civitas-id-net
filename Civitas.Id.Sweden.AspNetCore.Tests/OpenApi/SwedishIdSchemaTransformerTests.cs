using System.Text.RegularExpressions;
using Civitas.Id.Sweden.AspNetCore.OpenApi;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Fakers;
using Civitas.Id.Sweden.Fakers.Internal;
using Microsoft.OpenApi;

namespace Civitas.Id.Sweden.AspNetCore.Tests.OpenApi;

/// <summary>
/// Unit-tests <see cref="SwedishIdSchemaTransformer.ApplyMetadata(OpenApiSchema, Type)"/>
/// directly because <c>OpenApiSchemaTransformerContext</c> has no public
/// constructor in Microsoft.AspNetCore.OpenApi 10.0.x. End-to-end coverage
/// via a <c>WebApplicationFactory</c> host is deferred to Task 3.8.
/// </summary>
public class SwedishIdSchemaTransformerTests
{
    // Any seed: the tests assert the generated text's length before using it.
    private const int Seed = 1;

    public class ApplyMetadata
    {
        [Test]
        public async Task PersonalId_SetsPersonnummerFormat()
        {
            var schema = new OpenApiSchema();
            SwedishIdSchemaTransformer.ApplyMetadata(schema, typeof(PersonalId));

            await Assert.That(schema.Type).IsEqualTo(JsonSchemaType.String);
            await Assert.That(schema.Format).IsEqualTo("personnummer");
            await Assert.That(schema.Pattern).IsNotNull();
            await Assert.That(schema.Example).IsNotNull();
            await Assert.That(schema.Description).IsNotNull();
        }

        [Test]
        public async Task CoordinationId_SetsSamordningsnummerFormat()
        {
            var schema = new OpenApiSchema();
            SwedishIdSchemaTransformer.ApplyMetadata(schema, typeof(CoordinationId));

            await Assert.That(schema.Type).IsEqualTo(JsonSchemaType.String);
            await Assert.That(schema.Format).IsEqualTo("samordningsnummer");
        }

        [Test]
        public async Task OrganisationId_SetsOrganisationsnummerFormat()
        {
            var schema = new OpenApiSchema();
            SwedishIdSchemaTransformer.ApplyMetadata(schema, typeof(OrganisationId));

            await Assert.That(schema.Type).IsEqualTo(JsonSchemaType.String);
            await Assert.That(schema.Format).IsEqualTo("organisationsnummer");
        }

        [Test]
        public async Task OrganisationId_PatternMatchesWhatToRoundTripStringWritesForALegalPerson()
        {
            var written = OrganisationId.Parse(LegalPersonNumbers.Aktiebolag.Digits).ToRoundTripString();
            await Assert.That(Matches(written)).IsTrue();
        }

        [Test]
        [MethodDataSource(typeof(SoleTraders), nameof(SoleTraders.All))]
        public async Task OrganisationId_PatternMatchesWhatToRoundTripStringWritesForASoleTrader(SoleTrader kind)
        {
            // The serialisers write a sole trader's 12-digit number (#95); a 10-digit-only pattern rejected it.
            var written = OrganisationId.Parse(SoleTraders.Number(kind).Long).ToRoundTripString();
            await Assert.That(Matches(written)).IsTrue();
        }

        [Test]
        public async Task OrganisationId_PatternMatchesALegalPersonWithAHyphen()
        {
            await Assert.That(Matches(LegalPersonNumbers.Aktiebolag.WithHyphen)).IsTrue();
        }

        [Test]
        public async Task OrganisationId_PatternMatchesALegalPersonWithTheSixteenPrefix()
        {
            await Assert.That(Matches(LegalPersonNumbers.Aktiebolag.WithSixteenPrefix)).IsTrue();
        }

        [Test]
        [MethodDataSource(typeof(SoleTraders), nameof(SoleTraders.All))]
        public async Task OrganisationId_PatternMatchesASoleTraderWithAHyphen(SoleTrader kind)
        {
            await Assert.That(Matches(SoleTraders.Number(kind).LongWithHyphen)).IsTrue();
        }

        [Test]
        public async Task OrganisationId_PatternRejectsNineDigits()
        {
            var text = new OrganisationIdFaker(Seed).Generate(IdDefect.TooShort).Text;
            await Assert.That(text.Length).IsEqualTo(9);
            await Assert.That(Matches(text)).IsFalse();
        }

        [Test]
        public async Task OrganisationId_PatternRejectsElevenDigits()
        {
            var text = new OrganisationIdFaker(Seed).Generate(IdDefect.TooLong).Text;
            await Assert.That(text.Length).IsEqualTo(11);
            await Assert.That(Matches(text)).IsFalse();
        }

        [Test]
        public async Task OrganisationId_PatternRejectsThirteenDigits()
        {
            var text = new PersonalIdFaker(Seed).Generate(IdDefect.TooLong).Text;
            await Assert.That(text.Length).IsEqualTo(13);
            await Assert.That(Matches(text)).IsFalse();
        }

        private static bool Matches(string text)
        {
            return Regex.IsMatch(text, OrganisationIdPattern());
        }

        private static string OrganisationIdPattern()
        {
            var schema = new OpenApiSchema();
            SwedishIdSchemaTransformer.ApplyMetadata(schema, typeof(OrganisationId));
            return schema.Pattern!;
        }

        [Test]
        public async Task SwedishOfficialId_SetsPolymorphicFormat()
        {
            var schema = new OpenApiSchema();
            SwedishIdSchemaTransformer.ApplyMetadata(schema, typeof(SwedishOfficialId));

            await Assert.That(schema.Type).IsEqualTo(JsonSchemaType.String);
            await Assert.That(schema.Format).IsEqualTo("swedish-official-id");
        }

        [Test]
        public async Task PhysicalPersonId_SetsPersonFormat()
        {
            var schema = new OpenApiSchema();
            SwedishIdSchemaTransformer.ApplyMetadata(schema, typeof(PhysicalPersonId));

            await Assert.That(schema.Type).IsEqualTo(JsonSchemaType.String);
            await Assert.That(schema.Format).IsEqualTo("swedish-person-id");
        }

        /// <summary>Each described type with the number its example must be.</summary>
        public static IEnumerable<(Type Type, string Example)> Examples()
        {
            yield return (typeof(PersonalId), OfficialNumbers.Centenarian.Long);
            yield return (typeof(CoordinationId), OfficialNumbers.CentenarianSamordningsnummer.Long);
            yield return (typeof(PhysicalPersonId), OfficialNumbers.Centenarian.Long);
            yield return (typeof(OrganisationId), LegalPersonNumbers.Aktiebolag.Digits);
            yield return (typeof(SwedishOfficialId), OfficialNumbers.Centenarian.Long);
        }

        [Test]
        [MethodDataSource(nameof(Examples))]
        public async Task Example_IsAPinnedTestNumber(Type type, string example)
        {
            var schema = new OpenApiSchema();
            SwedishIdSchemaTransformer.ApplyMetadata(schema, type);

            await Assert.That(schema.Example!.GetValue<string>()).IsEqualTo(example);
        }

        [Test]
        public async Task UnrelatedType_LeavesSchemaUntouched()
        {
            var schema = new OpenApiSchema();
            SwedishIdSchemaTransformer.ApplyMetadata(schema, typeof(string));

            await Assert.That(schema.Format).IsNull();
            await Assert.That(schema.Pattern).IsNull();
            await Assert.That(schema.Example).IsNull();
        }
    }

    public class Construction
    {
        [Test]
        public async Task DefaultConstructor_DoesNotThrow()
        {
            var sut = new SwedishIdSchemaTransformer();
            await Assert.That(sut).IsNotNull();
        }
    }
}
