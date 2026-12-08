namespace Civitas.Id.Sweden.AspNetCore.Tests.Extensions;

/// <summary>
/// The two <c>AddCivitasIdSwedenAspNetCore</c> overloads that take options, each of which registers its own
/// validation, so every validation rule is tested through both.
/// </summary>
public enum RegistrationOverload
{
    /// <summary>The <c>Action&lt;CivitasIdSwedenAspNetCoreOptions&gt;</c> overload.</summary>
    Action,

    /// <summary>The <c>IConfiguration</c> overload, binding from a configuration section.</summary>
    Configuration
}
