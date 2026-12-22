namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>
///     <see cref="IParsable{TSelf}" /> called the way generic callers call it, with the null provider, which the ID
///     types ignore.
/// </summary>
internal static class GenericParsing
{
    /// <summary><see cref="IParsable{TSelf}.Parse" /> with the null provider.</summary>
    public static T Parse<T>(string input) where T : IParsable<T>
    {
        return T.Parse(input, null);
    }

    /// <summary><see cref="IParsable{TSelf}.TryParse" /> with the null provider.</summary>
    public static bool TryParse<T>(string input, out T? value) where T : IParsable<T>
    {
        return T.TryParse(input, null, out value);
    }
}
