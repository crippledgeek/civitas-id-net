using Civitas.Id.Sweden.Format;

namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>The <see cref="PnrFormat" /> value the tests pass where an undefined one must be rejected.</summary>
internal static class UndefinedFormat
{
    /// <summary>A value no <see cref="PnrFormat" /> member has.</summary>
    public const PnrFormat Value = (PnrFormat)99;
}
