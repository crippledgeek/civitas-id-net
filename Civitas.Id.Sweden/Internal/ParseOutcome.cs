using System.Diagnostics.CodeAnalysis;
using System.Text;
using Civitas.Id.Sweden.Core;
using Civitas.Id.Sweden.Errors;

namespace Civitas.Id.Sweden.Internal;

/// <summary>
///     What parsing gave: the ID, or the first rule that the input broke. The entry points that throw and those that
///     do not both read it, so they cannot disagree.
/// </summary>
/// <typeparam name="T">The ID type.</typeparam>
internal readonly record struct ParseOutcome<T>
    where T : SwedishOfficialId
{
    private readonly T? _value;

    private ParseOutcome(T? value, InvalidIdNumberReason reason)
    {
        _value = value;
        Reason = reason;
    }

    /// <summary>Why the input was rejected; <see cref="InvalidIdNumberReason.Unknown" /> when it was not.</summary>
    public InvalidIdNumberReason Reason { get; }

    /// <summary>The input is the number <paramref name="value" />.</summary>
    public static ParseOutcome<T> Success(T value)
    {
        return new ParseOutcome<T>(value, InvalidIdNumberReason.Unknown);
    }

    /// <summary>The input is rejected for <paramref name="reason" />.</summary>
    public static ParseOutcome<T> Failure(InvalidIdNumberReason reason)
    {
        return new ParseOutcome<T>(null, reason);
    }

    /// <summary>The answer of a <c>TryParse</c>.</summary>
    public bool TryGet([NotNullWhen(true)] out T? value)
    {
        value = _value;
        return value is not null;
    }

    /// <summary>The answer of a <c>Parse</c>.</summary>
    /// <param name="input">The text that was parsed.</param>
    /// <exception cref="InvalidIdNumberException">The input was rejected.</exception>
    public T OrThrow(string input)
    {
        return _value ?? throw new InvalidIdNumberException(input, Reason);
    }

    /// <inheritdoc cref="OrThrow(string)" />
    /// <param name="utf8Input">
    ///     The bytes that were parsed. Only as many are decoded as the characters that the exception counts can take.
    /// </param>
    public T OrThrow(ReadOnlySpan<byte> utf8Input)
    {
        if (_value is not null) return _value;

        var counted = Math.Min(utf8Input.Length, Encoding.UTF8.GetMaxByteCount(SwedishIdParsing.MaxInputLength));
        throw new InvalidIdNumberException(Encoding.UTF8.GetString(utf8Input[..counted]), Reason);
    }
}
