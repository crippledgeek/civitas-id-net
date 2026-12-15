using System.Text.RegularExpressions;
using Civitas.Id.Sweden.AspNetCore.OpenApi;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Internal;
using Microsoft.OpenApi;

namespace Civitas.Id.Sweden.AspNetCore.Tests.OpenApi;

/// <summary>
/// Unit-tests <see cref="SwedishIdSchemaTransformer.ApplyMetadata(OpenApiSchema, Type)"/>
/// directly because <c>OpenApiSchemaTransformerContext</c> has no public
/// constructor in Microsoft.AspNetCore.OpenApi 10.0.x. <c>OpenApiOptInTests</c>
/// checks that the metadata reaches the emitted document.
/// </summary>
public class SwedishIdSchemaTransformerTests
{
    private static OpenApiSchema Describe(Type type)
    {
        var schema = new OpenApiSchema();
        SwedishIdSchemaTransformer.ApplyMetadata(schema, type);
        return schema;
    }

    public class ApplyMetadata
    {
        [Test]
        [Arguments(typeof(PersonalId), "personnummer", "Swedish personal ID (personnummer).")]
        [Arguments(typeof(CoordinationId), "samordningsnummer", "Swedish coordination number (samordningsnummer).")]
        [Arguments(typeof(PhysicalPersonId), "swedish-person-id",
            "Swedish person number, either a personnummer or a samordningsnummer.")]
        [Arguments(typeof(OrganisationId), "organisationsnummer", "Swedish organisation number (organisationsnummer).")]
        [Arguments(typeof(SwedishOfficialId), "swedish-official-id",
            "Swedish official ID — any of personnummer, samordningsnummer, or organisationsnummer.")]
        public async Task IdType_SetsStringFormatAndDescription(Type type, string format, string description)
        {
            var schema = Describe(type);

            await Assert.That(schema.Type).IsEqualTo(JsonSchemaType.String);
            await Assert.That(schema.Format).IsEqualTo(format);
            await Assert.That(schema.Description).IsEqualTo(description);
        }

        [Test]
        [Arguments(typeof(PersonalId))]
        [Arguments(typeof(CoordinationId))]
        [Arguments(typeof(PhysicalPersonId))]
        [Arguments(typeof(OrganisationId))]
        [Arguments(typeof(SwedishOfficialId))]
        public async Task Example_IsAPinnedTestNumber(Type type)
        {
            var expected = type == typeof(OrganisationId) ? LegalPersonNumbers.Aktiebolag.Digits
                : type == typeof(CoordinationId) ? OfficialNumbers.CentenarianSamordningsnummer.Long
                : OfficialNumbers.Centenarian.Long;

            await UnprintedAssert.AreEqual(Describe(type).Example!.GetValue<string>(), expected);
        }

        [Test]
        public async Task UnrelatedType_LeavesSchemaUntouched()
        {
            var schema = Describe(typeof(string));

            await Assert.That(schema.Format).IsNull();
            await Assert.That(schema.Pattern).IsNull();
            await Assert.That(schema.Example).IsNull();
        }
    }

    // A failure names the form and the edit, never the number: a form without a century can read as another person's.
    public class Pattern
    {
        /// <summary>
        ///     What an edit puts into a number: each part of the structure, so that one can be doubled or moved, and
        ///     what only looks like one. The last two are a digit outside ASCII and whitespace.
        /// </summary>
        private static readonly string[] Parts = ["0", "00", "0000", "-", "+", "SE", "se", "s", "e", "\u0660", " "];

        private static readonly Dictionary<Type, Subject> Subjects = new()
        {
            [typeof(PersonalId)] = new Subject(static text => PersonalId.TryParse(text, out _), Personnummer()),
            [typeof(CoordinationId)] = new Subject(
                static text => CoordinationId.TryParse(text, out _), Samordningsnummer()),
            [typeof(PhysicalPersonId)] = new Subject(
                static text => SwedishOfficialId.TryParseAny(text, out var id) && id is PhysicalPersonId,
                [.. Personnummer(), .. Samordningsnummer()]),
            [typeof(OrganisationId)] = new Subject(
                static text => OrganisationId.TryParse(text, out _),
                [.. LegalPerson(), .. SoleTraders.All.SelectMany(static kind => LongForms($"{kind}", SoleTraders.Number(kind)))]),
            [typeof(SwedishOfficialId)] = new Subject(
                static text => SwedishOfficialId.TryParseAny(text, out _),
                [.. Personnummer(), .. Samordningsnummer(), .. LegalPerson()])
        };

        public static IEnumerable<Type> Types()
        {
            return Subjects.Keys;
        }

        [Test]
        [MethodDataSource(nameof(Types))]
        public async Task EveryWrittenForm_ParsesAndMatches(Type type)
        {
            var (parses, forms) = Subjects[type];
            var pattern = Describe(type).Pattern!;

            await Assert.That(Names(forms, form => !parses(form.Text))).IsEmpty();
            await Assert.That(Names(forms, form => !Regex.IsMatch(form.Text, pattern))).IsEmpty();
        }

        // The parser trims the text. The pattern leaves whitespace out on purpose: a client should not send it.
        [Test]
        [MethodDataSource(nameof(Types))]
        public async Task EveryEditOfAWrittenForm_MatchesOnlyTheParsersStructure(Type type)
        {
            var pattern = Describe(type).Pattern!;
            Form[] edited = [.. Subjects[type].Forms.SelectMany(Edits)];

            await Assert.That(Names(edited, form =>
                Regex.IsMatch(form.Text, pattern) != (HasStructure(form.Text) && form.Text.Trim() == form.Text))).IsEmpty();
        }

        private static bool HasStructure(string text)
        {
            return SwedishIdParsing.TryMatchSpan(text, out _);
        }

        /// <summary>The form with one character left out or replaced, or one part put in, at every position.</summary>
        private static IEnumerable<Form> Edits(Form form)
        {
            var (name, text) = form;
            for (var i = 0; i <= text.Length; i++)
            {
                foreach (var part in Parts)
                    yield return new Form($"{name}, '{part}' put in at {i}", text.Insert(i, part));
                if (i == text.Length) yield break;

                var without = text.Remove(i, 1);
                yield return new Form($"{name}, without character {i}", without);
                foreach (var part in Parts)
                    yield return new Form($"{name}, '{part}' in place of character {i}", without.Insert(i, part));
            }
        }

        private static string[] Names(IEnumerable<Form> forms, Func<Form, bool> failing)
        {
            return [.. forms.Where(failing).Select(form => form.Name)];
        }

        private static Form[] Personnummer()
        {
            return PersonForms("personnummer", OfficialNumbers.Centenarian);
        }

        private static Form[] Samordningsnummer()
        {
            return PersonForms("samordningsnummer", OfficialNumbers.CentenarianSamordningsnummer);
        }

        private static Form[] PersonForms(string kind, OfficialNumber number)
        {
            return
            [
                .. LongForms(kind, number),
                .. WithAndWithoutSe(
                [
                    new Form($"{kind}, 10 digits", number.Short),
                    new Form($"{kind}, 10 digits with hyphen", number.ShortWithHyphen),
                    new Form($"{kind}, 10 digits with plus", number.ShortWithPlus)
                ])
            ];
        }

        /// <summary>The forms with a century, which are the only ones a sole trader's number has.</summary>
        private static Form[] LongForms(string kind, OfficialNumber number)
        {
            return WithAndWithoutSe(
            [
                new Form($"{kind}, 12 digits", number.Long),
                new Form($"{kind}, 12 digits with hyphen", number.LongWithHyphen),
                new Form($"{kind}, 12 digits with plus", number.LongWithPlus)
            ]);
        }

        private static Form[] LegalPerson()
        {
            var number = LegalPersonNumbers.Aktiebolag;
            return WithAndWithoutSe(
            [
                new Form("legal person, 10 digits", number.Digits),
                new Form("legal person, 10 digits with hyphen", number.WithHyphen),
                new Form("legal person, 10 digits with plus", number.WithPlus),
                new Form("legal person, 16 prefix", number.WithSixteenPrefix),
                new Form("legal person, 16 prefix with hyphen", "16" + number.WithHyphen),
                new Form("legal person, 16 prefix with plus", "16" + number.WithPlus)
            ]);
        }

        private static Form[] WithAndWithoutSe(Form[] forms)
        {
            return [.. forms, .. forms.Select(form => new Form($"{form.Name}, SE", "SE" + form.Text))];
        }

        private sealed record Form(string Name, string Text);

        private sealed record Subject(Predicate<string> Parses, Form[] Forms);
    }
}
