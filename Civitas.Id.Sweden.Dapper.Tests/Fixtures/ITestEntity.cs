namespace Civitas.Id.Sweden.Dapper.Tests.Fixtures;

/// <summary>An entity in <c>TestEntities</c>, stored with its id as the primary key.</summary>
public interface ITestEntity
{
    /// <summary>The primary key.</summary>
    Guid Id { get; }
}
