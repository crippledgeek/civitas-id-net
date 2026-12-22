using Civitas.Id.Sweden.Core;

namespace Civitas.Id.Sweden.Dapper.Tests.Fixtures;

public sealed class Customer : ITestEntity
{
    public Guid Id { get; init; }
    public PersonalId TaxpayerId { get; init; } = null!;
    public PersonalId? OptionalSecondaryId { get; init; }
}

public sealed class CoordinationHolder : ITestEntity
{
    public Guid Id { get; init; }
    public CoordinationId CoordId { get; init; } = null!;
    public CoordinationId? OptionalCoord { get; init; }
}

public sealed class Company : ITestEntity
{
    public Guid Id { get; init; }
    public OrganisationId OrgId { get; init; } = null!;
    public OrganisationId? OptionalSubsidiaryOrgId { get; init; }
}
