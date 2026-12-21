using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Fakers;

/// <summary>The gender a person's number shows.</summary>
[PublicAPI]
public enum IdGender
{
    /// <summary>The digit before the check digit is odd.</summary>
    Male,

    /// <summary>The digit before the check digit is even.</summary>
    Female
}
