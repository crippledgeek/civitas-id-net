using System.Reflection;
using Civitas.Id.Sweden.Fakers;

namespace Civitas.Id.Sweden.Tests.Fakers;

/// <summary>
///     What other assemblies can reach in the Fakers package. The test assemblies can reach its internal members, so
///     calling a member would not show that it is public.
/// </summary>
public sealed class PublicSurfaceTests
{
    private static readonly string[] ExpectedTypes =
    [
        "CoordinationIdFaker", "GeneratedId", "IIdFaker`1", "IOrganisationIdFaker", "IPersonIdFaker`1", "IdDefect",
        "IdGender", "IdValidity", "InvalidGeneratedId", "OrganisationIdFaker", "PersonIdFaker`1", "PersonalIdFaker",
        "SwedishOfficialIdFaker", "ValidGeneratedId"
    ];

    [Test]
    public async Task Types_AreTheAgreedOnes()
    {
        var names = typeof(PersonalIdFaker).Assembly.GetExportedTypes()
            .Select(type => $"{type.Namespace}.{type.Name}");

        await Assert.That(names).IsEquivalentTo(ExpectedTypes.Select(name => $"Civitas.Id.Sweden.Fakers.{name}"));
    }

    [Test]
    [Arguments(typeof(PersonalIdFaker), new[]
    {
        "PersonalId()", "PersonalId(DateOnly)", "PersonalId(Int32, Int32, Int32)",
        "GeneratedId(IdValidity, DateOnly?, IdGender?)", "InvalidGeneratedId(IdDefect, DateOnly?, IdGender?)"
    })]
    [Arguments(typeof(CoordinationIdFaker), new[]
    {
        "CoordinationId()", "CoordinationId(DateOnly)", "CoordinationId(Int32, Int32, Int32)",
        "GeneratedId(IdValidity, DateOnly?, IdGender?)", "InvalidGeneratedId(IdDefect, DateOnly?, IdGender?)",
        "CoordinationId(PartialBirthDate, IdGender?)"
    })]
    [Arguments(typeof(OrganisationIdFaker), new[]
    {
        "OrganisationId()", "OrganisationId(DateOnly)", "OrganisationId(Int32, Int32, Int32)",
        "OrganisationId(OrganisationNumberSeries)", "GeneratedId(IdValidity)", "InvalidGeneratedId(IdDefect)"
    })]
    public async Task Generate_HasTheAgreedOverloads(Type faker, string[] expected)
    {
        ArgumentNullException.ThrowIfNull(faker);

        // Distinct: reflection also lists the base's Generate(DateOnly), which CoordinationIdFaker hides with its own.
        var overloads = faker.GetMethods().Where(method => method.Name == "Generate").Select(Signature).Distinct();

        await Assert.That(overloads).IsEquivalentTo(expected);
    }

    /// <summary>Only a faker makes a result, so a valid one is valid and an invalid one has the defect it names.</summary>
    [Test]
    [Arguments(typeof(GeneratedId))]
    [Arguments(typeof(ValidGeneratedId))]
    [Arguments(typeof(InvalidGeneratedId))]
    public async Task Results_HaveNoPublicConstructor(Type result)
    {
        ArgumentNullException.ThrowIfNull(result);

        await Assert.That(result.GetConstructors()).IsEmpty();
    }

    /// <summary>
    ///     An argument that does not say its type, as <c>new(1985, 1, 31)</c> does not either, is a birth date,
    ///     whichever other overloads there are. The birth date <c>default</c> is one that every faker rejects.
    /// </summary>
    [Test]
    public async Task Generate_ArgumentWithoutTypeName_IsABirthDate()
    {
        Action[] calls =
        [
            () => PersonalIdFaker.Default.Generate(default),
            () => CoordinationIdFaker.Default.Generate(default),
            () => OrganisationIdFaker.Default.Generate(default)
        ];

        foreach (var call in calls)
        {
            var thrown = await Assert.That(call).ThrowsExactly<ArgumentOutOfRangeException>();
            await Assert.That(thrown!.ParamName).IsEqualTo("birthDate");
        }
    }

    private static string Signature(MethodInfo method)
    {
        return $"{method.ReturnType.Name}({string.Join(", ", method.GetParameters().Select(TypeName))})";
    }

    private static string TypeName(ParameterInfo parameter)
    {
        return Nullable.GetUnderlyingType(parameter.ParameterType) is { } value
            ? $"{value.Name}?"
            : parameter.ParameterType.Name;
    }
}
