using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;

namespace Civitas.Id.Sweden.Tests.Helpers;

/// <summary>
///     That every entry point of one parsed type rejects a text, and the reason the throwing ones give.
/// </summary>
/// <param name="Parsed">The type whose entry points are asked, as <see cref="Type.Name" /> prefixes the probes' names.</param>
/// <param name="Reason">The reason a throwing entry point gives.</param>
internal sealed record ExpectedRejection(Type Parsed, InvalidIdNumberReason Reason)
{
    /// <summary>A text that <typeparamref name="T" /> rejects for <paramref name="reason" />.</summary>
    public static ExpectedRejection For<T>(InvalidIdNumberReason reason)
        where T : SwedishOfficialId
    {
        return new ExpectedRejection(typeof(T), reason);
    }

    /// <summary>A text that every type rejects for <paramref name="reason" />.</summary>
    public static IReadOnlyList<ExpectedRejection> ByEveryType(InvalidIdNumberReason reason)
    {
        return [For<PersonalId>(reason), For<CoordinationId>(reason), For<OrganisationId>(reason), ByAny(reason)];
    }

    /// <summary>
    ///     What <see cref="SwedishOfficialId" /> reports for a text that its last type rejects for
    ///     <paramref name="reason" />: only an empty text and a wrong length are the same for every type.
    /// </summary>
    public static ExpectedRejection ByAny(InvalidIdNumberReason reason)
    {
        return For<SwedishOfficialId>(reason is InvalidIdNumberReason.Empty or InvalidIdNumberReason.InvalidLength
            ? reason
            : InvalidIdNumberReason.UnsupportedIdType);
    }

    /// <summary>
    ///     The entry points, by name and how they answer, that do not reject <paramref name="text" /> as expected: those
    ///     that do not throw accept it or leave a result, and those that throw give another reason. Empty when every one
    ///     rejects it. A name never holds the text.
    /// </summary>
    /// <exception cref="InvalidOperationException">A probe asks no entry point of an expected type.</exception>
    public static IReadOnlyList<string> NotRejected(string text, IEnumerable<ExpectedRejection> expected)
    {
        return NotRejected(ProbedText.Of(text), expected);
    }

    /// <summary>The entry points, among those <paramref name="probed" /> holds, that do not reject as expected.</summary>
    public static IReadOnlyList<string> NotRejected(ProbedText probed, IEnumerable<ExpectedRejection> expected)
    {
        return [.. expected.SelectMany(rejection => rejection.NotRejected(probed.For(rejection.Parsed)))];
    }

    /// <inheritdoc cref="NotRejected(string, IEnumerable{ExpectedRejection})" />
    public static IReadOnlyList<string> NotRejected(string text, params ExpectedRejection[] expected)
    {
        return NotRejected(text, expected.AsEnumerable());
    }

    /// <summary>The entry points among <paramref name="results" /> that do not reject as this expects.</summary>
    public IReadOnlyList<string> NotRejected(TypeResults results)
    {
        return
        [
            .. results.Tries.Where(answer => answer.Accepted).Select(answer => $"{answer.Name} accepts"),
            .. results.Tries.Where(answer => answer is { Accepted: false, LeftResult: true })
                .Select(answer => $"{answer.Name} rejects and leaves a result"),
            .. results.Throws.Where(answer => answer.Reason != Reason)
                .Select(answer => $"{answer.Name} throws {answer.Reason?.ToString() ?? "nothing"}, expected {Reason}")
        ];
    }
}
