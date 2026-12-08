namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>
///     The two overloads of a companion package's <c>AddCivitasIdSweden…</c> extension that take options. Each
///     registers its own validation, so every validation rule is tested through both.
/// </summary>
public enum RegistrationOverload
{
    /// <summary>The overload taking an <c>Action</c> that configures the options.</summary>
    Action,

    /// <summary>The overload taking an <c>IConfiguration</c> section to bind the options from.</summary>
    Configuration
}
