using System.ComponentModel.DataAnnotations;
using System.Reflection;

namespace Civitas.Id.Sweden.DataAnnotations.Tests;

/// <summary>
///     What the four attributes share through <see cref="SwedishIdValidationAttribute{TId}" />, read through
///     <see cref="ValidationAttribute.IsValid(object)" />, which passes no context, and through
///     <see cref="ValidationAttribute.GetValidationResult" />, which passes one. A number is never printed.
/// </summary>
public class SwedishIdValidationAttributeTests
{
    private const string Malformed = "not-an-id";
    private const string MemberName = "Field";
    private const string Custom = "Bad {0}.";
    private const string CustomForField = "Bad Field.";
    private const string ResourceForField = "Resource Field.";
    private const string Shown = "Shown name";

    // A value of a type no attribute accepts.
    private const int WrongType = 42;

    // Each attribute's member in the two models. The names are equal, but each model's properties are named once so
    // that they count as used: Validator reads them by reflection.
    private static readonly Dictionary<AttributeKind, AnnotatedMembers> Members = new()
    {
        [AttributeKind.Personal] = new AnnotatedMembers(nameof(Annotated.Personal), nameof(Plain.Personal)),
        [AttributeKind.Coordination] = new AnnotatedMembers(nameof(Annotated.Coordination), nameof(Plain.Coordination)),
        [AttributeKind.Organisation] = new AnnotatedMembers(nameof(Annotated.Organisation), nameof(Plain.Organisation)),
        [AttributeKind.Official] = new AnnotatedMembers(nameof(Annotated.Official), nameof(Plain.Official))
    };

    private static ValidationContext Named => new(new object()) { MemberName = MemberName };

    private static class MessageResource
    {
        internal static string Message => "Resource {0}.";
    }

    private static List<ValidationResult> Validate(object instance)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(instance, new ValidationContext(instance), results, true);
        return results;
    }

    [Test]
    [MethodDataSource(typeof(AttributeKind), nameof(AttributeKind.All))]
    public async Task WithoutContext_ReturnsTheVerdict(AttributeKind kind)
    {
        ArgumentNullException.ThrowIfNull(kind);
        var sut = kind.Create();

        await Assert.That(sut.IsValid(kind.Accepted)).IsTrue();
        await Assert.That(sut.IsValid(kind.AcceptedInstance)).IsTrue();
        await Assert.That(sut.IsValid(null)).IsTrue();
        await Assert.That(sut.IsValid(Malformed)).IsFalse();
        await Assert.That(sut.IsValid(WrongType)).IsFalse();
    }

    [Test]
    [MethodDataSource(typeof(AttributeKind), nameof(AttributeKind.All))]
    public async Task WithContext_KeepsItsMessages(AttributeKind kind)
    {
        ArgumentNullException.ThrowIfNull(kind);
        var sut = kind.Create();
        var unnamed = new ValidationContext(new object());

        await Assert.That(sut.GetValidationResult(kind.Accepted, Named) is null).IsTrue();
        await Assert.That(sut.GetValidationResult(kind.AcceptedInstance, Named) is null).IsTrue();
        await Assert.That(sut.GetValidationResult(null, Named) is null).IsTrue();
        await Assert.That(sut.GetValidationResult(Malformed, Named)?.ErrorMessage)
            .IsEqualTo(kind.DefaultText(MemberName));
        await Assert.That(sut.GetValidationResult(Malformed, unnamed)?.ErrorMessage)
            .IsEqualTo(kind.DefaultText(unnamed.DisplayName));
        await Assert.That(sut.GetValidationResult(WrongType, Named)?.ErrorMessage)
            .IsEqualTo(kind.DefaultText(MemberName));
    }

    [Test]
    [MethodDataSource(typeof(AttributeKind), nameof(AttributeKind.All))]
    public async Task DefaultMessage_KeepsItsText(AttributeKind kind)
    {
        ArgumentNullException.ThrowIfNull(kind);
        var sut = kind.Create();

        await Assert.That(sut.FormatErrorMessage(MemberName)).IsEqualTo(kind.DefaultText(MemberName));
    }

    [Test]
    [MethodDataSource(typeof(AttributeKind), nameof(AttributeKind.All))]
    public async Task CustomMessage_IsUsed(AttributeKind kind)
    {
        ArgumentNullException.ThrowIfNull(kind);
        var sut = kind.Create();
        sut.ErrorMessage = Custom;

        await Assert.That(sut.FormatErrorMessage(MemberName)).IsEqualTo(CustomForField);
        await Assert.That(sut.GetValidationResult(Malformed, Named)?.ErrorMessage).IsEqualTo(CustomForField);
        await Assert.That(sut.GetValidationResult(WrongType, Named)?.ErrorMessage).IsEqualTo(CustomForField);
        await Assert.That(sut.IsValid(Malformed)).IsFalse();
    }

    [Test]
    [MethodDataSource(typeof(AttributeKind), nameof(AttributeKind.All))]
    public async Task ResourceMessage_IsUsed(AttributeKind kind)
    {
        ArgumentNullException.ThrowIfNull(kind);
        var sut = kind.Create();
        sut.ErrorMessageResourceType = typeof(MessageResource);
        sut.ErrorMessageResourceName = nameof(MessageResource.Message);

        await Assert.That(sut.GetValidationResult(Malformed, Named)?.ErrorMessage).IsEqualTo(ResourceForField);
        await Assert.That(sut.GetValidationResult(WrongType, Named)?.ErrorMessage).IsEqualTo(ResourceForField);
    }

    [Test]
    [MethodDataSource(typeof(AttributeKind), nameof(AttributeKind.All))]
    public async Task MisconfiguredMessage_Throws(AttributeKind kind)
    {
        ArgumentNullException.ThrowIfNull(kind);
        var both = kind.Create();
        both.ErrorMessage = Custom;
        both.ErrorMessageResourceType = typeof(MessageResource);
        both.ErrorMessageResourceName = nameof(MessageResource.Message);
        var nameOnly = kind.Create();
        nameOnly.ErrorMessageResourceName = nameof(MessageResource.Message);

        await Assert.That(() => both.GetValidationResult(Malformed, Named)).Throws<InvalidOperationException>();
        await Assert.That(() => nameOnly.GetValidationResult(Malformed, Named)).Throws<InvalidOperationException>();
    }

    [Test]
    [MethodDataSource(typeof(AttributeKind), nameof(AttributeKind.All))]
    public async Task MisconfiguredMessage_LeavesTheVerdict(AttributeKind kind)
    {
        ArgumentNullException.ThrowIfNull(kind);
        var sut = kind.Create();
        sut.ErrorMessage = Custom;
        sut.ErrorMessageResourceType = typeof(MessageResource);
        sut.ErrorMessageResourceName = nameof(MessageResource.Message);

        await Assert.That(sut.IsValid(kind.Accepted)).IsTrue();
        await Assert.That(sut.IsValid(Malformed)).IsFalse();
        await Assert.That(sut.IsValid(WrongType)).IsFalse();
    }

    [Test]
    [MethodDataSource(typeof(AttributeKind), nameof(AttributeKind.All))]
    public async Task WithDisplayName_UsesTheDisplayName(AttributeKind kind)
    {
        ArgumentNullException.ThrowIfNull(kind);
        var member = Members[kind].WithDisplayName;
        var result = Validate(new Annotated()).Single(r => r.MemberNames.Contains(member));

        await Assert.That(result.ErrorMessage).IsEqualTo(kind.DefaultText(Shown));
        await Assert.That(result.MemberNames.Single()).IsEqualTo(member);
    }

    [Test]
    [MethodDataSource(typeof(AttributeKind), nameof(AttributeKind.All))]
    public async Task WithoutDisplayName_UsesTheMemberName(AttributeKind kind)
    {
        ArgumentNullException.ThrowIfNull(kind);
        var member = Members[kind].WithoutDisplayName;
        var result = Validate(new Plain()).Single(r => r.MemberNames.Contains(member));

        await Assert.That(result.ErrorMessage).IsEqualTo(kind.DefaultText(member));
        await Assert.That(result.MemberNames.Single()).IsEqualTo(member);
    }

    [Test]
    [MethodDataSource(typeof(AttributeKind), nameof(AttributeKind.All))]
    public async Task WithoutMemberName_UsesTheDisplayNameAndNamesNoMember(AttributeKind kind)
    {
        ArgumentNullException.ThrowIfNull(kind);
        var context = new ValidationContext(new object()) { DisplayName = Shown };
        var result = kind.Create().GetValidationResult(Malformed, context);

        await Assert.That(result?.ErrorMessage).IsEqualTo(kind.DefaultText(Shown));
        await Assert.That(result!.MemberNames.Any()).IsFalse();
    }

    [Test]
    [MethodDataSource(typeof(AttributeKind), nameof(AttributeKind.All))]
    public async Task TypeMismatch_NamesTheMember(AttributeKind kind)
    {
        ArgumentNullException.ThrowIfNull(kind);
        var shown = new ValidationContext(new object()) { DisplayName = Shown, MemberName = MemberName };
        var result = kind.Create().GetValidationResult(WrongType, shown);

        await Assert.That(result?.ErrorMessage).IsEqualTo(kind.DefaultText(Shown));
        await Assert.That(result!.MemberNames.Single()).IsEqualTo(MemberName);
    }

    // The targets are declared once, on the base class; the compiler applies them to the derived attributes too.
    [Test]
    [MethodDataSource(typeof(AttributeKind), nameof(AttributeKind.All))]
    public async Task Usage_IsPropertyFieldOrParameter_Once(AttributeKind kind)
    {
        ArgumentNullException.ThrowIfNull(kind);
        var usage = kind.Create().GetType().GetCustomAttribute<AttributeUsageAttribute>(inherit: true);

        await Assert.That(usage?.ValidOn)
            .IsEqualTo(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter);
        await Assert.That(usage!.AllowMultiple).IsFalse();
    }

    [Test]
    public async Task PersonalId_GeneratedValid_Passes_AndEveryDefectFails()
    {
        var sut = AttributeKind.Personal.Create();

        await Assert.That(sut.IsValid(GeneratedNumbers.ValidPersonnummer)).IsTrue();
        await Assert.That(GeneratedNumbers.InvalidPersonnummer().IndexesWhere(sut.IsValid)).IsEmpty();
    }

    private sealed record AnnotatedMembers(string WithDisplayName, string WithoutDisplayName);

    private sealed class Annotated
    {
        [Display(Name = Shown)][ValidPersonalId] public string Personal { get; init; } = Malformed;

        [Display(Name = Shown)][ValidCoordinationId] public string Coordination { get; init; } = Malformed;

        [Display(Name = Shown)][ValidOrganisationId] public string Organisation { get; init; } = Malformed;

        [Display(Name = Shown)][ValidSwedishOfficialId] public string Official { get; init; } = Malformed;
    }

    private sealed class Plain
    {
        [ValidPersonalId] public string Personal { get; init; } = Malformed;

        [ValidCoordinationId] public string Coordination { get; init; } = Malformed;

        [ValidOrganisationId] public string Organisation { get; init; } = Malformed;

        [ValidSwedishOfficialId] public string Official { get; init; } = Malformed;
    }
}
