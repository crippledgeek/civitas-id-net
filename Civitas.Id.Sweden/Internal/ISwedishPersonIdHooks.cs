using Civitas.Id.Sweden.Core;

namespace Civitas.Id.Sweden.Internal;

/// <summary>
///     Internal CRTP hook contract for the
///     <c>PhysicalPersonId.ParseCore&lt;TSelf&gt;</c>
///     generic dispatcher. Mirrors the BCL pattern
///     (<c>IBinaryIntegerParseAndFormatInfo&lt;TSelf&gt;</c> in
///     <c>System.Private.CoreLib/src/System/Number.Parsing.cs</c>) — internal,
///     CRTP-constrained, exclusively dispatched through the generic constraint.
///     NOT public API.
/// </summary>
/// <typeparam name="TSelf">The sealed-record subtype implementing this contract.</typeparam>
// ReSharper disable once TypeParameterCanBeVariant
internal interface ISwedishPersonIdHooks<TSelf>
    where TSelf : PhysicalPersonId, ISwedishPersonIdHooks<TSelf>
{
    /// <summary>
    ///     Whether this kind of number can have the month and the day as written, with the day of a samordningsnummer
    ///     60 higher than the calendar day. It does not check that the month has the day.
    /// </summary>
    static abstract bool HasDateDigits(int month, int encodedDay);

    /// <summary>
    ///     Constructs the sealed subtype from a validated 12-digit normalised string.
    /// </summary>
    /// <param name="normalised12">A canonical 12-digit normalised body (YYYYMMDDXXXX).</param>
    static abstract TSelf FromValidated(string normalised12);
}
