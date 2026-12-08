namespace Civitas.Id.Sweden.Json.Tests.Extensions;

/// <summary>
/// The two <c>AddCivitasIdSwedenJson</c> overloads that take options, each of which registers its own
/// validation, so every validation rule is tested through both.
/// </summary>
public enum RegistrationOverload
{
    /// <summary>The <c>Action&lt;CivitasIdSwedenJsonOptions&gt;</c> overload.</summary>
    Action,

    /// <summary>The <c>IConfiguration</c> overload, binding from a configuration section.</summary>
    Configuration
}
