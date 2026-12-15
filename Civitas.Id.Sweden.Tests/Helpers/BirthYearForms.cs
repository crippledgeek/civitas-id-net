namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>Further written forms of numbers that differ by their birth year.</summary>
internal static class BirthYearForms
{
    extension(BirthYearCases cases)
    {
        /// <summary>The forms without a century: no separator, hyphen and plus.</summary>
        public IReadOnlyList<string> ShortForms(int twoDigitYear)
        {
            var text = (cases.Draft with { Century = null, Year = twoDigitYear }).Render();
            return [text, OfficialNumber.Separated(text, "-"), OfficialNumber.Separated(text, "+")];
        }
    }

    /// <summary>The twelve digits with a separator, a prefix or padding.</summary>
    public static IReadOnlyList<string> DecoratedForms(string text)
    {
        return [OfficialNumber.Separated(text, "-"), OfficialNumber.Separated(text, "+"), $"SE{text}", $" {text} "];
    }
}
