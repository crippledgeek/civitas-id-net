using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Tests.Helpers;

namespace Civitas.Id.Sweden.Tests.Core;

/// <summary>
///     The static members of one kind of person's number, and the published numbers its tests read, so that both kinds
///     face the same tests. The overloads are named one by one because only the format-provider ones are reachable
///     through <see cref="ISpanParsable{TSelf}" />.
/// </summary>
/// <typeparam name="TId">The kind of number.</typeparam>
internal sealed record PersonIdType<TId>
    where TId : PhysicalPersonId
{
    public required Func<string?, bool> IsValid { get; init; }
    public required Func<string, TId> Parse { get; init; }
    public required ParserProbe.TryRead<TId> TryParse { get; init; }
    public required Func<string, DateOnly, TId> ParseOn { get; init; }
    public required TryReadOn<string?, DateOnly, TId> TryParseOn { get; init; }
    public required Func<ReadOnlySpan<char>, DateOnly, TId> ParseSpanOn { get; init; }
    public required TryReadOn<ReadOnlySpan<char>, DateOnly, TId> TryParseSpanOn { get; init; }
    public required Func<string, TimeProvider, TId> ParseWith { get; init; }
    public required TryReadOn<string?, TimeProvider, TId> TryParseWith { get; init; }

    /// <summary>A generated number of a person born on the date.</summary>
    public required Func<DateOnly, TId> Born { get; init; }

    /// <summary>A number of a person who was 100 before the tests were written.</summary>
    public required OfficialNumber Centenarian { get; init; }

    /// <summary>A number like <see cref="Centenarian" /> of the other gender.</summary>
    public required OfficialNumber OtherGender { get; init; }

    /// <summary>A number of a person born in 2000.</summary>
    public required OfficialNumber Modern { get; init; }

    /// <summary>A valid number of the other kind of person's number, which this kind must reject.</summary>
    public required OfficialNumber OtherKind { get; init; }
}
