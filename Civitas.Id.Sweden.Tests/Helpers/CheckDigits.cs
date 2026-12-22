using Civitas.Id.Sweden.Fakers.Internal;

namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>Makes a number invalid by its check digit alone.</summary>
internal static class CheckDigits
{
    private const int OneHigher = 1;

    /// <summary>The digits with the last one raised by one, nine becoming zero.</summary>
    public static readonly Func<string, string> Replaced = DefectCatalog.CheckDigitRaisedBy(OneHigher);
}
