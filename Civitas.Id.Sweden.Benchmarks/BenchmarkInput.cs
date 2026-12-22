using JetBrains.Annotations;

namespace Civitas.Id.Sweden.Benchmarks;

/// <summary>
///     A benchmark's input text with the label the results show for it. The text is a generated number, which may be a
///     real person's, so <see cref="ToString" /> gives only the label.
/// </summary>
/// <param name="Label">The form of the number, shown in the results.</param>
/// <param name="Text">The text to parse.</param>
[PublicAPI]
public sealed record BenchmarkInput(string Label, string Text)
{
    /// <inheritdoc />
    public override string ToString() => Label;
}
