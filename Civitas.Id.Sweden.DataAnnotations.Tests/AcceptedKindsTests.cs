using Civitas.Id.Sweden.Core;

namespace Civitas.Id.Sweden.DataAnnotations.Tests;

/// <summary>
///     Which kinds of number each attribute accepts, as text and as an instance. A number is never printed: each row is
///     named by the attribute and the kind of value.
/// </summary>
public class AcceptedKindsTests
{
    private static readonly Sample PersonnummerText = new("personnummer text", AttributeKind.Personal.Accepted);

    private static readonly Sample SamordningsnummerText =
        new("samordningsnummer text", AttributeKind.Coordination.Accepted);

    private static readonly Sample LegalPersonText =
        new("legal person's number text", AttributeKind.Organisation.Accepted);

    private static readonly Sample EmptyText = new("empty text", string.Empty);

    private static readonly Sample PersonalIdInstance =
        new(nameof(PersonalId), AttributeKind.Personal.AcceptedInstance);

    private static readonly Sample CoordinationIdInstance =
        new(nameof(CoordinationId), AttributeKind.Coordination.AcceptedInstance);

    private static readonly Sample OrganisationIdInstance =
        new(nameof(OrganisationId), AttributeKind.Organisation.AcceptedInstance);

    // A personnummer or samordningsnummer is also a sole trader's organisation number, so the organisation attribute
    // accepts both as text; as instances, each attribute accepts only its own type.
    public static IEnumerable<Func<Judgement>> Judgements()
    {
        yield return static () => new Judgement(AttributeKind.Personal, PersonnummerText, true);
        yield return static () => new Judgement(AttributeKind.Personal, SamordningsnummerText, false);
        yield return static () => new Judgement(AttributeKind.Personal, LegalPersonText, false);
        yield return static () => new Judgement(AttributeKind.Personal, EmptyText, false);
        yield return static () => new Judgement(AttributeKind.Personal, PersonalIdInstance, true);
        yield return static () => new Judgement(AttributeKind.Personal, CoordinationIdInstance, false);
        yield return static () => new Judgement(AttributeKind.Personal, OrganisationIdInstance, false);

        yield return static () => new Judgement(AttributeKind.Coordination, PersonnummerText, false);
        yield return static () => new Judgement(AttributeKind.Coordination, SamordningsnummerText, true);
        yield return static () => new Judgement(AttributeKind.Coordination, LegalPersonText, false);
        yield return static () => new Judgement(AttributeKind.Coordination, EmptyText, false);
        yield return static () => new Judgement(AttributeKind.Coordination, PersonalIdInstance, false);
        yield return static () => new Judgement(AttributeKind.Coordination, CoordinationIdInstance, true);
        yield return static () => new Judgement(AttributeKind.Coordination, OrganisationIdInstance, false);

        yield return static () => new Judgement(AttributeKind.Organisation, PersonnummerText, true);
        yield return static () => new Judgement(AttributeKind.Organisation, SamordningsnummerText, true);
        yield return static () => new Judgement(AttributeKind.Organisation, LegalPersonText, true);
        yield return static () => new Judgement(AttributeKind.Organisation, EmptyText, false);
        yield return static () => new Judgement(AttributeKind.Organisation, PersonalIdInstance, false);
        yield return static () => new Judgement(AttributeKind.Organisation, CoordinationIdInstance, false);
        yield return static () => new Judgement(AttributeKind.Organisation, OrganisationIdInstance, true);

        yield return static () => new Judgement(AttributeKind.Official, PersonnummerText, true);
        yield return static () => new Judgement(AttributeKind.Official, SamordningsnummerText, true);
        yield return static () => new Judgement(AttributeKind.Official, LegalPersonText, true);
        yield return static () => new Judgement(AttributeKind.Official, EmptyText, false);
        yield return static () => new Judgement(AttributeKind.Official, PersonalIdInstance, true);
        yield return static () => new Judgement(AttributeKind.Official, CoordinationIdInstance, true);
        yield return static () => new Judgement(AttributeKind.Official, OrganisationIdInstance, true);
    }

    [Test]
    [MethodDataSource(nameof(Judgements))]
    public async Task Attribute_JudgesTheKindOfValue(Judgement given)
    {
        ArgumentNullException.ThrowIfNull(given);

        await Assert.That(given.Kind.Create().IsValid(given.Sample.Value)).IsEqualTo(given.Accepted);
    }

    /// <summary>A value of one kind, named in test output by <see cref="Label" /> alone.</summary>
    public sealed record Sample(string Label, object Value)
    {
        /// <inheritdoc />
        public override string ToString()
        {
            return Label;
        }
    }

    /// <summary>Whether an attribute accepts a kind of value.</summary>
    public sealed record Judgement(AttributeKind Kind, Sample Sample, bool Accepted)
    {
        /// <inheritdoc />
        public override string ToString()
        {
            return $"{Kind} {(Accepted ? "accepts" : "rejects")} {Sample}";
        }
    }
}
