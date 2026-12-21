using System.ComponentModel.DataAnnotations;
using Civitas.Id.Sweden.Core;

namespace Civitas.Id.Sweden.DataAnnotations.Tests;

/// <summary>Numbers whose birth date lacks a part are valid. A number is never printed.</summary>
public class UnknownBirthDatePartsTests
{
    [Test]
    public async Task CoordinationId_IsValid()
    {
        await AssertValidAsync(new ValidCoordinationIdAttribute(), UnknownBirthDateParts.People).ConfigureAwait(false);
    }

    [Test]
    public async Task SoleTrader_IsValid()
    {
        await AssertValidAsync(new ValidOrganisationIdAttribute(), UnknownBirthDateParts.SoleTraders).ConfigureAwait(false);
    }

    [Test]
    public async Task SwedishOfficialId_IsValid()
    {
        await AssertValidAsync(new ValidSwedishOfficialIdAttribute(), UnknownBirthDateParts.People).ConfigureAwait(false);
    }

    private static async Task AssertValidAsync(ValidationAttribute sut, IReadOnlyList<SwedishOfficialId> ids)
    {
        var context = new ValidationContext(new object());

        await Assert.That(ids.IndexesWhere(id => sut.GetValidationResult(id.ToRoundTripString(), context) is not null)).IsEmpty();
    }
}
